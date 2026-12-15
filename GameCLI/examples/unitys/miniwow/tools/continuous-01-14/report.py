"""Read the original evidence. A completed execution is never an acceptance signature."""
from pathlib import Path
from statistics import median
import csv
import json
from preflight_chain import BASE, HERE, read, digest
from media import read_segment


def lines(path):
    return [json.loads(line) for line in path.read_bytes().splitlines()] if path.exists() else []


def checked_restore(run):
    restoration = read(run/'restoration.json')
    assert restoration['exactTyped'] and restoration['exactNamespace'] and not restoration['errors']
    assert not restoration['recordingPids'] and not restoration['backupActive']
    assert not any(restoration['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    protected = read(run/'protection.json')
    for left,right,h in [('archive','mirror','sha256'),('typed','typedMirror','typedSha256'),
                         ('completeNamespace','completeNamespaceMirror','completeNamespaceSha256')]:
        assert digest(Path(protected[left])) == digest(Path(protected[right])) == protected[h]
    assert read(run/'typed-restored.json') == json.loads(read(run/'typed-backup.json')['fingerprint'])


def checkpoints(run, source, legacy, issues):
    parent = source['sha256']
    if digest(Path(source['path'])) != parent or source['mode'] != run.parent.name:
        issues.add('source-mismatch')
        return []
    if legacy:
        records = [read(path) for path in sorted(run.glob('*-checkpoint.json'),
                                                 key=lambda p:int(p.name.split('-')[0]))]
        folder = run
        files = set(folder.glob('*-natural-preferences.json'))
    else:
        records = lines(run/'transactions.jsonl')
        folder = run/'checkpoints'
        files = set(folder.glob('*.json'))
    verified = []
    for record in records:
        path = Path(record['path']).resolve()
        if (path.parent != folder or path not in files or digest(path) != record['sha256']
                or (not legacy and record['parent'] != parent)):
            issues.add('broken-checkpoint-chain')
            break
        files.remove(path)
        parent = record['sha256']
        verified.append(record)
    if files or not verified:
        issues.add('missing-checkpoint-record')
    return verified


def paired_actions(actions, issues):
    """Never turn unknown/cancel into an acknowledged click or a safe retry."""
    seen, pending, confirmed, unknown = set(), {}, [], set()
    for row in actions:
        kinds = set(row) & {'request','result','unknown','cancel','cancelUnknown'}
        if len(kinds) != 1:
            issues.add('invalid-journal-row')
            continue
        kind = kinds.pop()
        item = row[kind]
        if kind in ('unknown','cancel','cancelUnknown'):
            key = item.get('id') if isinstance(item,dict) else item
            issues.add('unresolved-action')
            if isinstance(key,str):
                unknown.add(key)
            continue
        key = item.get('id')
        if not key:
            issues.add('missing-action-id')
            continue
        if kind == 'request':
            if key in seen or pending:
                issues.add('duplicate-or-overlapping-request')
            seen.add(key)
            pending[key] = item
            continue
        request = pending.pop(key,None)
        if (not request or item.get('request') != request or not item.get('done')
                or key in unknown or item.get('name') != request.get('name')):
            issues.add('unmatched-result')
            continue
        if item.get('accepted') is not True or item.get('dispatched') is not request['click']:
            issues.add('rejected-or-partial-action')
            continue
        phases = [e for e in item['events'] if e['phase'] != 'scroll']
        if not request['click']:
            if phases:
                issues.add('unexpected-pointer')
            continue
        if ([e['phase'] for e in phases] != ['down','up','click']
                or not all(e['frame']==item['frame'] and e['accepted'] for e in phases)
                or item.get('stamp',0) <= 2**53):
            issues.add('invalid-pointer')
            continue
        confirmed.append(item)
    if pending:
        issues.add('unpaired-request')
    return confirmed, len(unknown | pending.keys())


def native_actions(rows, issues):
    # Specialized probes do not share the pointer contract. Count paired
    # calls for separate review, without claiming dispatch or acceptance.
    seen, pending = set(), set()
    for row in rows:
        key = row.get('token')
        if not key or ('reply' in row)==('member' in row):
            issues.add('invalid-native-row')
        elif 'member' in row:
            if key in seen or pending:
                issues.add('duplicate-or-overlapping-native')
            seen.add(key)
            pending.add(key)
        elif key in pending:
            pending.remove(key)
        else:
            issues.add('unmatched-native-reply')
    if pending:
        issues.add('unpaired-native')
    return len(seen)


def legacy_actions(run, raw, issues):
    # Old Pointer had one accepted response, without the newer down/up/click phases.
    clicks = [read(p) for p in sorted(run.glob('*-click-*.json'))]
    replies = []
    for row in raw:
        args = row['args']
        if 'Chapter076Observer' in args and 'Pointer' in args and json.loads(args[-1])[-1]:
            replies.append(json.loads(json.loads(row['stdout'])['data']['returnSummary']))
    marked = [p for path in sorted(run.glob('*-pts.json')) for p in read(path)['pointers']]
    if not clicks or clicks != replies or len(marked) != len(clicks):
        issues.add('legacy-click-count')
    confirmed = []
    for click, reply, mark in zip(clicks,replies,marked):
        if (click==reply and click['accepted'] and click['hit'] and click['stamp']>2**53
                and all(mark.get(k)==v for k,v in click.items())):
            confirmed.append(click)
        else:
            issues.add('legacy-click-mismatch')
    return confirmed


def recordings(run, legacy, clicks, issues):
    clips, dispatches, failed, boundaries = [], [], [], []
    missing = errors = 0
    for root in sorted(run.glob('recordings-*')):
        path = root/'video-index.json'
        data = read(path) if path.exists() else {}
        if not data:
            issues.add('missing-index')
        errors += len(data.get('errors',[]))
        boundaries.extend(data.get('boundaries',[]))
        available = {p.name:p for p in root.glob('clip-*') if p.is_dir()}
        for clip in data.get('clips',[]):
            folder = available.get(clip['clip'])
            try:
                if not folder or read(folder/'sealed.json') != clip:
                    raise ValueError('seal')
                manifest = folder/'manifest.json'
                if digest(manifest) != clip['manifestSha256']:
                    raise ValueError('manifest')
                meta, _ = read_segment(read(manifest))
                if (Path(meta['video']).resolve() != folder/'window-video/capture.mp4'
                        or any(meta[k]!=clip[k] for k in ('sha256','ptsSha256','frames','first','last'))):
                    raise ValueError('clip')
            except (OSError,ValueError,RuntimeError,KeyError):
                issues.add('invalid-clip')
                continue
            available.pop(clip['clip'])
            clips.append(clip)
        expected = {e['where'] for e in data.get('errors',[]) if e['where'].startswith('clip-')
                    and e['where'][5:].isdigit()}
        for name in sorted(expected | available.keys()):
            raw = root/name/'window-video/capture.mp4'
            identity = f'{raw.stat().st_size}:{digest(raw)}' if raw.is_file() else 'absent'
            failed.append(f'{root.name}/{name}:{identity}')
        for event in data.get('events',[]):
            if event.get('review')=='missing' or event.get('gaps') or not event.get('intervals'):
                missing += 1
            if event['label']=='dispatch':
                dispatches.append(event['data'])
    if legacy:
        for path in sorted(run.glob('*-manifest.json')):
            meta, _ = read_segment(read(path))
            timing = read(path.with_name(path.name.replace('-manifest.json','-capture-time.json')))
            meta['processingSeconds'] = timing['sealingAndValidationSeconds']
            clips.append(meta)
    elif clicks != dispatches:
        issues.add('dispatch-index-mismatch')
    if errors or failed or missing or not clips:
        issues.add('media-incomplete')
    # VFR intervals can overlap across rolling clips. Do not count overlap twice.
    span = 0
    previous = 0
    for c in sorted(clips,key=lambda item:item['first']):
        span += max(0,c['last']-max(previous,c['first']))
        previous = max(previous,c['last'])
    return dict(mp4=' '.join(c['sha256'] for c in clips), failedClips=' '.join(failed),
                mediaErrors=errors, missingEvents=missing, frames=sum(c['frames'] for c in clips),
                videoSpanSeconds=round(span,3), boundariesSeconds=' '.join(
                    str(round(b['gap'],6)) for b in boundaries),
                firstDelayMs=round(1000*clips[0]['delay'],1) if clips else '',
                processingSeconds=round(sum(c['processingSeconds'] for c in clips),3))


def outcome(run, issues):
    if (run/'failure.json').exists():
        return 'exception'
    marker = run/'completed.json'
    if not marker.exists() or read(marker).get('independentSignoff') is not False:
        issues.add('no-completion-marker')
    return 'incomplete' if issues else 'completed'


def transient(row):
    try:
        return not json.loads(row['stdout']).get('ok')
    except (TypeError,ValueError):
        return True


def review(run):
    if not __debug__:
        raise RuntimeError('Evidence verification requires assertions')
    run = run.resolve()
    issues = set()
    legacy = run.parent.name=='baseline'
    checked_restore(run)
    source = read(run/'source.json')
    records = checkpoints(run,source,legacy,issues)
    raw = lines(run/'unity.jsonl')
    actions = lines(run/'actions.jsonl')
    clicks, unresolved = paired_actions(actions,issues)
    if legacy:
        clicks = legacy_actions(run,raw,issues)
    elif not actions:
        issues.add('no-actions')
    elif records and records[-1]['monotonic'] < actions[-1]['monotonic']:
        issues.add('checkpoint-before-last-action')
    if (run/'observation-error.json').exists():
        issues.add('observation-error')
    media = recordings(run,legacy,clicks,issues)
    timing = lines(run/'timing.jsonl')
    waits = lines(run/'waits.jsonl')
    native = lines(run/'native.jsonl')
    native_count = native_actions(native,issues)
    if not timing or not raw:
        issues.add('missing-cli')
    seconds = [t['elapsed'] for t in timing]
    result = outcome(run,issues)
    return dict(mode=run.parent.name,run=run.name,seconds=round(read(run/'duration.json')['seconds'],3),
                cli=len(raw),timedCli=len(seconds),cliSeconds=round(sum(seconds),3),
                medianMs=round(1000*median(seconds),1) if seconds else '',
                maxMs=round(1000*max(seconds),1) if seconds else '',
                transient=sum(map(transient,raw)),waitSeconds=round(sum(w['seconds'] for w in waits),3) if waits else '',
                waitsUnmet=sum(not w['met'] for w in waits) if waits else '',
                source=source['sha256'],checkpoints=len(records),
                lastCheckpoint=records[-1]['sha256'] if records else '',
                confirmedPointers=len(clicks),pointerEvidence='legacy-accepted' if legacy else 'same-frame',
                unresolved=unresolved,nativeCallsForReview=native_count,
                console=read(run/'final-console.json')['totalCount'],restored=True,
                rawResult=result,issues=' '.join(sorted(issues)),**media)


def summarize(run):
    try:
        return review(run)
    except (AssertionError, OSError, KeyError, TypeError, AttributeError, ValueError, RuntimeError) as error:
        # A crash can leave a run without duration or restoration. Never
        # suppress that run or expose sensitive raw exceptions in the CSV.
        return dict(mode=run.parent.name,run=run.name,seconds='',restored='unverified',
                    rawResult='incomplete',issues='unverified-'+type(error).__name__)


if __name__=='__main__':
    if not __debug__:
        raise RuntimeError('Evidence verification requires assertions')
    results = [summarize(p) for p in sorted((BASE/'Continuous').glob('*/*')) if p.is_dir()
               and ((p/'source.json').exists() or (p/'duration.json').exists())]
    with (HERE/'runs.csv').open('w',encoding='utf-8-sig',newline='') as stream:
        writer = csv.DictWriter(stream,fieldnames=dict.fromkeys(key for row in results for key in row))
        writer.writeheader()
        writer.writerows(results)
    for result in results:
        print(result['run'],result['seconds'],result['rawResult'],result['issues'])
