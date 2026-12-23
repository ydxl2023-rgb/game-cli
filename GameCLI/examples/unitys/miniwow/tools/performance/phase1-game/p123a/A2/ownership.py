"""A2 scenarios and offline, per-address checks for the audit22 AuditProbe."""
import csv
import json
import statistics
import struct
import sys
from collections import Counter, defaultdict
from pathlib import Path

PAGES = [('Hero', 'route Heroes', 'ReqHeroClose'),
         ('BattleDeployment', 'ReqHeroDeploy', 'ReqBattleDeploymentClose')]


def plan(rounds):
    # The original run.py supplies boot, login, popup handling and exit.
    yield 1, 'count', 'Home', 0, 'before'
    for page, start, stop in PAGES:
        if page == 'BattleDeployment':
            yield 1.65, 'route Heroes', page, 0, 'parent'
            yield .1, 'check Hero', page, 0, 'parent'
            yield .4, 'count', page, 0, 'parent'
        for i in range(rounds + 1):
            yield 1.65 if not i else .65, start, page, i, 'open'
            yield .06, 'check ' + page, page, i, 'open'
            if i in {0, 1, 30, rounds}:
                yield .4, 'count', page, i, 'open'
            yield .72, stop, page, i, 'close'
            yield .06, 'check ' + page, page, i, 'close'
            if i in {0, 1, 2, rounds} or not i % 10:
                yield .4, 'count', page, i, 'close'
    yield 1.6, 'ReqHeroDeploy', 'shared', 0, 'open'
    yield .1, 'check BattleDeployment', 'shared', 0, 'open'
    yield .8, 'filters', 'shared', 0, 'filter'
    yield .5, 'count', 'shared', 0, 'filter'
    yield 1, 'ReqBattleDeploymentClose', 'shared', 0, 'close'
    yield .1, 'check BattleDeployment', 'shared', 0, 'close'
    yield .1, 'check Hero', 'shared', 0, 'close'
    yield 1, 'route Heroes', 'shared', 0, 'open'
    yield .1, 'check Hero', 'shared', 0, 'open'
    yield .5, 'count', 'shared', 0, 'parent'
    yield 1, 'ReqHeroClose', 'shared', 0, 'close'
    yield .1, 'check Hero', 'shared', 0, 'close'
    yield 1, 'count', 'Home', 0, 'after'


def rows(path):
    return [line.split('\t') for line in path.read_text(encoding='utf-8-sig').splitlines()]


def write_csv(out, name, records):
    with (out / (name + '.csv')).open('x', encoding='utf-8-sig', newline='') as fp:
        writer = csv.DictWriter(fp, fieldnames=list(records[0]))
        writer.writeheader()
        writer.writerows(records)


def require(valid, detail):
    if not valid:
        raise ValueError(detail)


def analyze(folder, rounds, out):
    record = struct.Struct('<iiddi' + 'i' + 'q' * 28 + 'dd')
    frame_data = defaultdict(list)
    for frame in record.iter_unpack((folder / 'frames.bin').read_bytes()):
        frame_data[frame[1]].append(frame)
    notes = rows(folder / 'notes.tsv')
    actions = [r[4] for r in notes if r[0] == 'action']
    require(actions == [r[1] for r in rows(folder / 'steps.tsv')] and actions[-1] == 'exit', 'unfinished')
    require(not any(r[0].startswith('FAIL') for r in notes), 'probe failure')
    setup, = [r for r in notes if r[0] == 'setup']
    require(setup[-2:] == ['False', 'False'] and setup[4] == '1080x1920', setup)
    observed = {(r[0], int(r[1])): r[2:] for r in notes if r[0] in
                ('check', 'objects', 'active', 'cache', 'pending')}
    sequence = list(plan(rounds))
    offset = len(actions) - len(sequence) - 1
    require(actions[offset:-1] == [p[1] for p in sequence], 'unexpected UI action sequence')
    for name, expected in [('Login', True), ('FirstRecharge', False), ('SevenDaySign', False), ('Home', True)]:
        target = 'check ' + name
        last = max(i for i, cmd in enumerate(actions[:offset], 1) if cmd == target)
        require(observed['check', last] == [target, str(expected)], target)
    require(sum(r[0].startswith('filter ') and r[0].endswith(' True') for r in notes) == 6, 'filter results')
    census, samples, summary, changes = [], [], [], []
    values, warm, bindings = {}, {}, {}
    issues = []
    for step, (_, cmd, page, i, state) in enumerate(sequence, offset + 1):
        if cmd.startswith('check '):
            require(observed['check', step] == [cmd, str(state != 'close')], (step, cmd, state))
        meta = dict(step=step, page=page, cycle=i, state=state)
        if cmd in {p[1] for p in PAGES} | {p[2] for p in PAGES}:
            frames = frame_data[step]
            prev = frame_data[step - 1][-1]
            end = frames[-1]
            samples.append(dict(**meta, frames=len(frames), peakMs=max(f[3] for f in frames),
                                gc=end[5] - prev[5], monoBytes=end[7], unityBytes=end[9],
                                focusChanges=sum(f[4] != prev[4] for f in frames),
                                threadBytes=end[6] - prev[6] if end[6] else None))
        if cmd != 'count':
            continue
        cache = rows(folder / f'cache{step}.tsv')
        values[step] = {(path, kind): (int(ref), int(obj)) for path, ref, kind, obj in cache}
        n, refs = map(int, observed['cache', step])
        require(n == len(cache) == len({r[0] for r in cache}), (step, 'key count'))
        require(refs == sum(int(r[1]) for r in cache), (step, 'refs'))
        require(all(int(r[1]) > 0 and int(r[3]) and r[2] != 'null' for r in cache), (step, 'invalid asset'))
        objects, components, registered, driver = map(int, observed['objects', step])
        counts = {t: int(k) for _, t, k in rows(folder / f'objects{step}.tsv')}
        pending = owned = pictures = None
        if ('pending', step) in observed:
            pending = int(observed['pending', step][0])
            require(not pending, (step, 'async loads outstanding', pending))
            warm[step] = {r[0] for r in rows(folder / f'warm{step}.tsv')}
            require(warm[step] <= {r[0] for r in cache}, (step, 'warm without key'))
            owners = rows(folder / f'owners{step}.tsv')
            owned = sorted(r[1] for r in owners if r[0] == 'page')
            bindings[step] = Counter(int(r[4]) for r in owners if r[0] == 'image')
            pictures = sum(bindings[step].values())
            if page in ('Hero', 'BattleDeployment'):
                expected = ['UIHero'] if state == 'parent' else []
                if state == 'open':
                    expected.append('UI' + page)
                if sorted(expected) != owned:
                    issues.append([step, 'scene instances', owned, expected])
        census.append(dict(**meta, objects=objects, components=components, registered=registered,
                           active=int(observed['active', step][0]), gfxBytes=driver,
                           bundles=counts.get('UnityEngine.AssetBundle', 0), keys=n, refs=refs,
                           pending=pending, warm=len(warm[step]) if step in warm else None,
                           pages=owned, images=pictures))
    for page, _, _ in PAGES:
        steps = [c['step'] for c in census if c['page'] == page and c['state'] == 'close']
        first, last = steps[0], steps[-1]
        keys = sorted(set().union(*(values[s].keys() for s in steps)))
        for key in keys:
            counts = [values[s].get(key, (0, 0))[0] for s in steps]
            ids = {values[s][key][1] for s in steps if key in values[s]}
            changes.append(dict(page=page, path=key[0], type=key[1], first=counts[0], last=counts[-1],
                                net=counts[-1] - counts[0], perCycle=(counts[-1] - counts[0]) / rounds,
                                distinctInstances=len(ids), changed=len(set(counts)) > 1,
                                warmFirst=key[0] in warm[first] if first in warm else None,
                                warmLast=key[0] in warm[last] if last in warm else None,
                                imagesFirst=bindings[first][values[first].get(key, (0, 0))[1]] if first in bindings else None,
                                imagesLast=bindings[last][values[last].get(key, (0, 0))[1]] if last in bindings else None,
                                refs=counts))
        data = [r for r in changes if r['page'] == page]
        opened = [r['peakMs'] for r in samples if r['page'] == page and r['cycle'] and r['state'] == 'open']
        require(len(opened) == rounds, 'cycle count')
        summary.append(dict(page=page, hotCycles=rounds, sampledClosedSteps=steps,
                            growth=sum(r['net'] for r in data), changedKeys=sum(r['changed'] for r in data),
                            positiveKeys=sum(r['net'] > 0 for r in data),
                            prefabGrowth=sum(r['net'] for r in data if r['type'] == 'GameObject'),
                            spriteGrowth=sum(r['net'] for r in data if r['type'] == 'Sprite'),
                            hotOpenPeakP50=statistics.median(opened),
                            hotOpenPeakP95=statistics.quantiles(opened, n=100, method='inclusive')[94]))
    out.mkdir(parents=True, exist_ok=False)
    write_csv(out, 'census', census)
    write_csv(out, 'windows', samples)
    write_csv(out, 'keys', sorted(changes, key=lambda r: -r['net']))
    result = dict(input=folder.name, summary=summary, pageIssues=issues, fullCensus=len(warm) == len(census))
    (out / 'summary.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
    print(json.dumps(result))
    return 1 if issues or any(s['changedKeys'] for s in summary) else 0 if result['fullCensus'] else 2


if __name__ == '__main__':
    if sys.argv[1] == 'plan':
        for rounds in (30, 100):
            with Path(__file__).with_name(f'ui{rounds}.tsv').open('x', encoding='utf-8') as output:
                for delay, command, *_ in plan(rounds):
                    output.write(f'{delay}\t{command}\n')
    else:
        folder, rounds, out = sys.argv[1:]
        raise SystemExit(analyze(Path(folder), int(rounds), Path(out)))
