"""MW-075 runner. The default path is offline; --execute requires the exclusive editor lease."""
from contextlib import contextmanager
from datetime import datetime, timezone
from pathlib import Path
from types import SimpleNamespace
import argparse
import base64
import json
import signal
import subprocess
import sys
import time
import traceback

from prepare import ROOT, CACHE, HERE, sha
sys.path.insert(0, str(ROOT / 'tools/random-dungeon-system'))
from batch import Routes, protect_current_user, verify_original, key
from smoke import namespace
from protect_current_user import canonical, digest
from window_recording import start_capture, finish_capture, FFMPEG
from cases import execute, GROUPS

CLIENT = ROOT / 'client'
BACKUP = CLIENT / 'Library/MW024-player-backup.json'
RUNS = CLIENT / 'Library/GameCLI/ShopMarket/runs'


def read(path):
    return json.loads(path.read_bytes())


def check_tool(label):
    assert __debug__, 'Assertions required'
    assert label.isascii() and label.replace('-', '').replace('_', '').isalnum()
    manifest = read(CACHE / label / 'review.json')
    dll = Path(manifest['dll'])
    assert sha(dll) == manifest['sha256']
    for path, match in {**manifest['sources'], **manifest['references']}.items():
        assert sha(ROOT / path) == match, 'Rebuild observer for changed reference ' + path
    assert FFMPEG.is_file() and FFMPEG.with_name('ffprobe.exe').is_file()
    assert (CLIENT / 'Library/UnityCLI/UnityCLI.exe').is_file()
    record = next(r for r in read(ROOT / 'tools/growth-capability-batch/NEXT-INPUTS.json')['inputs']
                  if r['key'] == 'natural-green-complete')
    path = ROOT / record['path']
    assert path.stat().st_size == record['bytes'] and sha(path) == record['sha256']
    return dll, record


def movement(manifest, marks):
    """Measure decoded content changes without transcoding, replacing or repairing the original video."""
    source = Path(manifest['source'])
    assert manifest['captureKind'] == 'window-video' and manifest['capture']['status'] == 'closed'
    assert manifest['capture']['exit'] == manifest['validation']['decodeExit'] == 0
    pts = [float(line.split()[0]) for line in (source / manifest['timestampIndex']).read_text().splitlines()]
    command = [str(FFMPEG), '-hide_banner', '-loglevel', 'error', '-i', str(source / manifest['video']),
               '-vf', 'scale=54:96:flags=area,format=gray', '-fps_mode', 'passthrough',
               '-enc_time_base', '1:1000000', '-f', 'rawvideo', '-']
    data = subprocess.check_output(command, timeout=120)
    stride = 54 * 96
    assert len(data) == len(pts) * stride and len(pts) >= 2
    frames = [data[i:i + stride] for i in range(0, len(data), stride)]
    origin = manifest['capture']['inputStartUnix']
    observations = []
    for mark in marks:
        offset = mark['stamp'] / 10000000 - 62135596800 - origin
        idx = min(range(len(pts)), key=lambda i: abs(pts[i] - offset))
        observations.append(dict(mark, targetPts=offset, nearestVideoPts=pts[idx], videoFrame=idx))
    maximum = max(sum(abs(a-b) > 12 for a,b in zip(frames[0],frame)) for frame in frames[1:])
    return dict(origin=origin, first=pts[0], last=pts[-1], frames=len(pts),
                maxChangedPixels=maximum, totalSamplePixels=stride, pointers=observations,
                changed=maximum > stride * .03, independentVisualReviewRequired=True)


class Review(Routes):
    def __init__(self, args, output):
        self.arguments = args
        self.protection = read(args.protection)
        self.output = output
        self.backup = None
        self.monitors = []
        self.marks = []
        self.sequence = 0
        self.group = 'initial'
        self.capture_failure = False
        self.save('protection', self.protection)

    def note(self, label, data):
        self.sequence += 1
        self.save(f'{self.sequence:03}-{self.group}-{label}', data)
        return data

    def parsed(self, member, *values):
        if member == 'Navigation' and values == (60018,):
            return super().parsed('ShopHospitalNavigation')
        return super().parsed(member, *values)

    def walk_to(self, resident):
        # Preserve every route even when an isolated case revisits the same building.
        original = self.output
        target = original / f'{self.sequence:03}-{self.group}-walk-{resident}'
        target.mkdir()
        self.output = target
        try:
            super().walk_to(resident)
        finally:
            self.output = original

    def view(self, label=None):
        value = self.parsed('ShopLayout')
        return self.note(label, value) if label else value

    def press(self, owner, name='', identity=0, click=True, timeout=16):
        def probe(send):
            return self.parsed('ShopPointer', owner, name, identity, send)
        label = '-'.join([owner, name, str(identity)])
        available = self.wait(lambda: probe(False), 'native top raycast: ' + label, timeout)
        if not click:
            return self.note('ready-' + label, available)
        # A read may be polled; a mutation never repeats.
        result = self.note('pointer-' + label, probe(True))
        assert result and result['result']['accepted'], (label, result)
        self.marks.append(result)
        return result

    @contextmanager
    def video(self, label, resize=False):
        if self.capture_failure:
            raise RuntimeError('Shared capture unavailable')
        self.cli('screenshot', '--dst', str(self.output / (label + '-visible.png')))
        self.marks = []
        started = time.monotonic()
        try:
            recorder = start_capture(self.cli, self.output / (label + '-window-video'), resize)
        except BaseException:
            self.capture_failure = True
            raise
        self.monitors.append(recorder)
        try:
            self.save(label + '-selection', recorder.selection)
            yield
        finally:
            stopping = time.monotonic()
            try:
                manifest = finish_capture(recorder, self.output / (label + '-manifest.json'))
                changes = movement(manifest, self.marks)
                self.save(label + '-pts', changes)
                if not changes['changed']:
                    raise RuntimeError('No substantial frame change; review PID, viewport, region and time progression.')
            except BaseException:
                self.capture_failure = True
                raise
            finally:
                self.save(label + '-capture-time', dict(recordingSeconds=stopping-started,
                                                         sealingAndValidationSeconds=time.monotonic()-stopping))

    def stable(self):
        return self.wait_read(lambda: s if (s:=self.cli('run', 'status'))['isPlaying'] ==
                              s['isPlayingOrWillChangePlaymode'] else None, 'stable editor', 120)

    def cleanup(self):
        errors = {}
        def attempt(label, action):
            try:
                return action()
            except BaseException:
                errors[label] = traceback.format_exc()
                self.save('cleanup-issues', errors)
                return None

        for i, recorder in enumerate(self.monitors):
            if recorder.process.poll() is None:
                attempt(f'finish-{i}', lambda:finish_capture(recorder, self.output/f'cleanup-{i}-manifest.json'))
        status = attempt('state', self.stable)
        if status and not status['isPlaying'] and BACKUP.exists():
            # Unity can be stopped between the two halves of full_restart.
            attempt('restore-domain', lambda:self.cli('run', 'play'))
            attempt('restore-login', lambda:self.wait_read(
                lambda:self.call('MiniwowPrebattleProbe','IsLoginReady').lower() == 'true', 'cleanup Login', 90))
            status = attempt('restore-state', self.stable)
        if status and status['isPlaying']:
            if status['isPaused']:
                attempt('resume', lambda:self.cli('run', 'resume'))
            attempt('return', self.login)
            attempt('release', lambda:self.wait_read(lambda:not json.loads(
                self.call('MiniwowRuntimeProbe','Snapshot'))['instances'], 'all runtime instances retired', 30))
            original = read(Path(self.protection['completeNamespace']))
            for name, row in original.items():
                if name.startswith('unity.player_session'):
                    value = base64.b64decode(row['value']).rstrip(b'\0').decode('utf-8')
                    attempt('restore-' + name, lambda:self.call('UnityEngine.PlayerPrefs','SetString',
                                                                 name.rsplit('_h',1)[0], value))
            if BACKUP.exists():
                attempt('typed-restore', lambda:self.call('MiniwowFirstBattleProbe','Restore'))
                if self.backup:
                    def compare():
                        fingerprint = json.loads(self.call('MiniwowBattleSessionProbe','Fingerprint'))
                        self.save('typed-restored', fingerprint)
                        assert fingerprint == json.loads(self.backup['fingerprint'])
                    attempt('typed-compare', compare)
            attempt('persist', lambda:self.call('UnityEngine.PlayerPrefs','Save'))
            attempt('stop', lambda:self.cli('run','stop'))
            attempt('stopped', lambda:self.wait_read(lambda:not (s:=self.cli('run','status'))['isPlaying']
                                                      and not s['isPlayingOrWillChangePlaymode'], 'Stop', 90))
        status = attempt('post-stop', self.stable)
        if status and not status['isPlaying'] and status['isPaused']:
            attempt('unpause', lambda:self.cli('run','resume'))
        final = attempt('final-editor', self.stable)
        console = attempt('final-console', lambda:self.cli('console','--type','error','--count','100'))
        self.save('final-editor', final)
        self.save('final-console', console)
        actual = namespace()
        typed = json.loads(self.call('MiniwowChapterProbe', 'CapturePreferences'))
        if self.protection.get('store') != 'isolated-sqlite':
            raise RuntimeError('Stale protection record')
        result = dict(exactNamespace=actual == read(Path(self.protection['completeNamespace'])),
                      exactTyped=typed == read(Path(self.protection['typed'])), namespaceHash=digest(canonical(actual)),
                      typedHash=digest(canonical(typed)), backupActive=BACKUP.exists(),
                      recordingPids=[rec.process.pid for rec in self.monitors if rec.process.poll() is None],
                      editor=final, errors=errors, protection=str(self.arguments.protection))
        self.save('restoration', result)
        verify_original(self.arguments.protection)
        assert result['exactNamespace'] and result['exactTyped'] and not result['backupActive']
        assert not result['recordingPids'] and not errors and final and console
        assert not any(final[k] for k in ('isPlaying','isPlayingOrWillChangePlaymode','isPaused'))
        assert console['totalCount'] == 0, console
        print('Exact typed and complete namespace restoration verified; Stopped/unpaused.', flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('observer')
    parser.add_argument('mode', choices=['preflight','round1','round2','round3'])
    parser.add_argument('--groups', nargs='+', choices=GROUPS)
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    dll, record = check_tool(args.observer)
    if not args.execute:
        print('Offline only. Observer, source hashes, references, CLI executable, FFmpeg and checkpoint verified.')
        return
    assert not BACKUP.exists(), 'Preserve the existing backup before any editor operation'
    if args.mode in ('preflight','round1'):
        assert not args.groups
    else:
        assert args.groups, 'Specify only failed, unverified or affected groups'
    stamp = datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-%f')
    output = RUNS / (stamp + '-' + args.mode)
    output.mkdir(parents=True, exist_ok=False)
    print(output, flush=True)
    started = time.monotonic()
    saved = Path(protect_current_user()['protection'])
    verify_original(saved)
    r = Review(SimpleNamespace(mode=args.mode, observer=dll, protection=saved), output)
    r.save('observer', read(dll.with_name('review.json')))
    r.save('source', record)
    r.save('tools', {f.name:sha(f) for f in HERE.iterdir() if f.suffix in ('.py','.cs')})
    def cancel(signum, frame):
        raise KeyboardInterrupt('Stopped by signal ' + str(signum))
    for sig in (signal.SIGTERM,signal.SIGINT,signal.SIGBREAK):
        signal.signal(sig, cancel)
    try:
        r.start()
        execute(r, ROOT / record['path'], args.mode, args.groups)
    except BaseException:
        r.save('failure', traceback.format_exc())
        raise
    finally:
        for sig in (signal.SIGTERM,signal.SIGINT,signal.SIGBREAK):
            signal.signal(sig, signal.SIG_IGN)
        try:
            r.cleanup()
        finally:
            r.save('duration', dict(seconds=time.monotonic()-started))


if __name__ == '__main__':
    main()
