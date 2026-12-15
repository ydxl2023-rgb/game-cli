"""Continuous, local-only GameView evidence for the protected chapter runner."""
from bisect import bisect_left, bisect_right
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
import ctypes
from datetime import datetime, timezone
import json
from pathlib import Path
import shutil
import sys
import threading
import time

TOOLS = Path(__file__).resolve().parents[1]
CACHE = (TOOLS.parent / 'client/Library/GameCLI').resolve()
sys.path.insert(0, str(TOOLS / 'editor-background'))
import window_recording as wr


def reserve(base, prefix):
    # Business labels are data only. Even repeated names, slashes and device
    # names can never select a filesystem path.
    for number in range(1, 1000000):
        path = base / f'{prefix}-{number:06}'
        try:
            path.mkdir()
            return path
        except FileExistsError:
            continue
    raise FileExistsError(base)


def publish(path, value):
    tmp = path.with_suffix('.tmp')
    with tmp.open('x', encoding='utf8') as output:
        json.dump(value, output, ensure_ascii=False, indent=2, allow_nan=False)
    tmp.rename(path)


def now():
    return dict(unix=time.time(), monotonic=time.monotonic(),
                utc=datetime.now(timezone.utc).isoformat())


def system_times():
    idle, kernel, user = (ctypes.c_ulonglong() for _ in range(3))
    if not ctypes.windll.kernel32.GetSystemTimes(
            ctypes.byref(idle), ctypes.byref(kernel), ctypes.byref(user)):
        return None
    return idle.value, kernel.value+user.value


def read_segment(manifest):
    source = Path(manifest['source'])
    video = source / manifest['video']
    capture = manifest['capture']
    validation = manifest['validation']
    stream = validation['probe']['streams'][0]
    size = [stream[k] for k in ('width', 'height')]
    if (capture['status'] != 'closed' or capture['exit'] or validation['decodeExit']
            or not (source / 'done').exists() or capture.get('geometryReviewRequired')
            or capture.get('captureKind') != 'window-video' or not capture.get('gameView')
            or size != [n + n % 2 for n in capture['region'][2:]]
            or validation['maximumPtsErrorSeconds'] > .002):
        raise RuntimeError('Unverified capture. Keep MP4 for manual review: ' + str(source))
    hashes = {item['name']: item['sha256'] for item in manifest['files']}
    timestamps = source / manifest['timestampIndex']
    if wr.sha(video) != hashes[video.name] or wr.sha(timestamps) != hashes[timestamps.name]:
        raise RuntimeError('Changed original: ' + str(source))
    pts = [float(row.split()[0]) for row in timestamps.read_text().splitlines()]
    if (len(pts) != validation['frames'] or len(pts) != validation['sourceSamples']
            or len(pts) < 2 or any(a >= b for a, b in zip(pts, pts[1:]))):
        raise RuntimeError('Invalid frame index: ' + str(source))
    origin = capture['inputStartUnix']
    return dict(video=str(video), sha256=hashes[video.name], ptsSha256=hashes[timestamps.name],
                size=size, logical=capture['nativeGameResolution'], origin=origin,
                delay=origin+pts[0]-capture['requestedStartUnix'], frames=len(pts),
                first=origin+pts[0], last=origin+pts[-1], firstPts=pts[0], lastPts=pts[-1],
                maxPtsError=validation['maximumPtsErrorSeconds'],
                finalPtsError=validation['finalPtsErrorSeconds'],
                maxFrameInterval=max(b-a for a,b in zip(pts, pts[1:]))), pts


def locate(start, end, clips, context=1.0):
    """Return actual frame numbers and PTS, preserving overlaps and gaps."""
    if end < start:
        return dict(intervals=[], gaps=[[start,end]], review='missing')
    slices, gaps = [], []
    cursor = start
    for meta, pts in clips:
        first, last, origin = meta['first'], meta['last'], meta['origin']
        if last < start-context or first > end+context:
            continue
        a = max(0, bisect_right(pts, start-context-origin)-1)
        b = min(len(pts)-1, bisect_left(pts, end+context-origin))
        part = dict(clip=meta['clip'], startFrame=a, endFrame=b,
                    startPts=pts[a], endPts=pts[b], nearest=[])
        for target in sorted({start, end}):
            if first <= target <= last:
                pos = min(len(pts)-1, bisect_left(pts, target-origin))
                idx = min((max(0, pos-1), pos), key=lambda i: abs(origin+pts[i]-target))
                part['nearest'].append(dict(unix=target, frame=idx, pts=pts[idx],
                                            offset=origin+pts[idx]-target))
        slices.append(part)
        if first > end or last < start:
            continue
        if first > cursor:
            gaps.append([cursor, first])
        # Record sparse capture conservatively. A missing interval can never
        # be signed off simply because the neighbouring frames decoded.
        for i in range(a, b):
            left, right = origin+pts[i], origin+pts[i+1]
            if right-left > .125 and left < end and right > cursor:
                gaps.append([max(cursor,left), min(end,right)])
        cursor = max(cursor, last)
    if cursor < end or (start == end and not any(s['nearest'] for s in slices)):
        gaps.append([cursor, end])
    return dict(intervals=slices, gaps=gaps, review='missing' if gaps else 'pending')


def seal(recorder, folder, started, stopped, reason):
    tick = time.monotonic()
    manifest = wr.finish_capture(recorder, folder/'manifest.json')
    meta, pts = read_segment(manifest)
    from runner import movement  # shared shop-market-system comparator, loaded by route
    changes = movement(manifest, [])
    meta.update(clip=folder.name, manifestSha256=wr.sha(folder/'manifest.json'),
                start=started, stop=stopped, reason=reason, movement=changes,
                lowChangeWarning=not changes['changed'],
                processingSeconds=time.monotonic()-tick)
    meta['clockDrift'] = (stopped['unix'] - started['unix']
                          - (stopped['monotonic'] - started['monotonic']))
    if abs(meta['clockDrift']) > .1:
        raise RuntimeError('Unreliable wall clock ' + folder.name)
    publish(folder/'sealed.json', meta)
    return meta, pts


class Media:
    def __init__(self, cli, output, roll_seconds=180):
        base = Path(output).resolve()
        if not base.is_relative_to(CACHE) or not 2 <= roll_seconds <= 210:
            raise ValueError('Use a local GameCLI run folder and a 2–210 s interval')
        self.root = reserve(base, 'recordings')
        self.cli, self.roll_seconds = cli, roll_seconds
        self.active = None
        self.last_event = 0
        self.closed = False
        self.jobs, self.events, self.errors = [], [], []
        self.lock = threading.RLock()
        self.done = threading.Event()
        self.pool = ThreadPoolExecutor(max_workers=1, thread_name_prefix='seal-video')
        self.monitor = threading.Thread(target=self._watch, daemon=True)
        self.monitor.start()

    def _log(self, kind, **data):
        with (self.root/'timeline.jsonl').open('a', encoding='utf8') as out:
            out.write(json.dumps(dict(**now(), kind=kind, data=data), ensure_ascii=False)+'\n')

    def _error(self, where, error):
        self.errors.append(dict(where=where, error=repr(error), **now()))
        self._log('failure', failure=self.errors[-1])

    def _open(self, resize, previous=None):
        folder = reserve(self.root, 'clip')
        started = now()
        recorder = None
        try:
            if previous is None:
                pid=self.cli('ping')['endpoint']['pid']
                selection=wr.capture_selection(self.cli,pid,resize)
                recorder=wr.WindowRecording(folder/'window-video',pid,selection['region'],selection['gameView'])
                recorder.selection=selection
                recorder.retain_target=True
                recorder.start()
            else:
                # No UnityCLI on the background thread. Reuse the selection
                # only while the same verified HWND and GameView are present.
                issue = previous._geometry_issue(previous._observe_geometry())
                if issue:
                    raise RuntimeError(issue)
                recorder = wr.WindowRecording(folder/'window-video', previous.pid,
                                              previous.region, previous.game_view)
                recorder.previous_window=previous.initial
                recorder.retain_target=True
                recorder.selection = previous.selection
                recorder.start()
                if recorder.initial['hwnd'] != previous.initial['hwnd']:
                    raise RuntimeError('Recording window replaced during roll')
            self._log('opened', clip=folder.name, pid=recorder.process.pid, started=started)
            return recorder, folder, started
        except BaseException as error:
            if recorder and recorder.process and recorder.process.poll() is None:
                self._retire((recorder, folder, started), 'startup-failed')
            self._error(folder.name, error)
            raise

    def _retire(self, active, reason):
        recorder, folder, started = active
        stopped = now()
        unexpected = recorder.process.poll() is not None
        recorder.stop_requested = stopped['unix']
        recorder._request_stop()
        try:
            recorder.process.wait(timeout=20)
        except BaseException as error:
            if recorder.process.poll() is None:
                recorder.process.kill()
                recorder.process.wait(timeout=5)
            self._error(folder.name, error)
            raise
        finally:
            job = self.pool.submit(seal, recorder, folder, started, stopped, reason)
            self.jobs.append((folder, job))
            if unexpected and not self.errors:
                self._error(folder.name, 'premature recorder exit')
            self._log('stopped', clip=folder.name, reason=reason,
                      queued=sum(not job.done() for _, job in self.jobs),
                      freeBytes=shutil.disk_usage(self.root).free, stopped=stopped)

    def _watch(self):
        last_cpu, last_sample = system_times(), time.monotonic()
        while not self.done.wait(.25):
            with self.lock:
                if self.errors or not self.active:
                    continue
                recorder, folder, started = self.active
                try:
                    if time.monotonic()-last_sample >= 5:
                        cpu, last_sample = system_times(), time.monotonic()
                        busy = None
                        if last_cpu and cpu and cpu[1] > last_cpu[1]:
                            busy = 1-(cpu[0]-last_cpu[0])/(cpu[1]-last_cpu[1])
                        last_cpu = cpu
                        self._log('resource', busy=busy, freeBytes=shutil.disk_usage(self.root).free,
                                  queued=sum(not job.done() for _, job in self.jobs))
                    if recorder.problem or recorder.process.poll() is not None:
                        self._error(folder.name, recorder.problem or 'premature recorder exit')
                        # One replacement for subsequent diagnostic coverage.
                        # The incident still blocks the next protected input.
                        if not recorder.problem:
                            self.roll('unexpected-exit')
                    elif time.monotonic()-started['monotonic'] >= self.roll_seconds:
                        self.roll()
                except BaseException as error:
                    self._error('watch', error)

    def roll(self, reason='roll'):
        with self.lock:
            if not self.active:
                raise RuntimeError('Cannot roll without a recording')
            previous = self.active
            self.active = self._open(previous[0].selection['resolutionChanges'], previous[0])
            self._retire(previous, reason)

    def check(self):
        with self.lock:
            if self.closed:
                raise RuntimeError('Media session closed')
            for folder, job in self.jobs:
                if job.done() and job.exception() and not self.errors:
                    self._error(folder.name, job.exception())
            if self.active:
                recorder = self.active[0]
                if recorder.problem or recorder.process.poll() is not None:
                    raise RuntimeError(recorder.problem or 'Capture unexpectedly stopped')
                if shutil.disk_usage(self.root).free < 512 * 1024**2:
                    raise RuntimeError('Less than 512 MiB left for evidence')
            if self.errors:
                raise RuntimeError(self.errors)

    def event(self, label, /, **data):
        observed = now()
        target = ((data['stamp'] - 621355968000000000) / 10000000
                  if isinstance(data.get('stamp'), int) else observed['unix'])
        with self.lock:
            self.last_event = time.monotonic()
            row = dict(id=len(self.events)+1, label=label, start=target, end=target,
                       observed=observed, data=data)
            self.events.append(row)
            self._log('event', **row)

    @contextmanager
    def segment(self, label, resize=False):
        with self.lock:
            self.check()
            if self.active and self.active[0].selection['resolutionChanges'] != resize:
                self.pause()
            if not self.active:
                self.active = self._open(resize)
            row = dict(id=len(self.events)+1, label=label, start=time.time())
            self.events.append(row)
            self._log('begin', **row)
        try:
            yield
        except BaseException as error:
            row['exception'] = type(error).__name__
            raise
        finally:
            row['end'] = time.time()
            with self.lock:
                self.last_event = time.monotonic()
                self._log('end', **row)

    def pause(self):
        with self.lock:
            if self.active:
                # Leave three nominal frame intervals for the last marker.
                # Actual coverage is determined from the sealed VFR index.
                tail = self.last_event+.125-time.monotonic()
                if tail > 0:
                    time.sleep(tail)
                previous, self.active = self.active, None
                self._retire(previous, 'pause')

    def close(self):
        if self.closed:
            return
        self.done.set()
        self.monitor.join()
        try:
            self.pause()
        finally:
            self.pool.shutdown(wait=True)
            self.closed = True
            clips = []
            for folder, job in self.jobs:
                if job.exception():
                    self._error(folder.name, job.exception())
                else:
                    clips.append(job.result())
            for row in self.events:
                if 'end' in row:
                    row.update(locate(row['start'], row['end'], clips))
                else:
                    row.update(review='missing')
            publish(self.root/'video-index.json', dict(
                clips=[meta for meta, _ in clips], events=self.events, errors=self.errors,
                boundaries=[dict(before=a['clip'], after=b['clip'],
                                 gap=b['first']-a['last'], reason=a['reason'])
                            for (a,_),(b,_) in zip(clips,clips[1:])]))
        if self.errors:
            raise RuntimeError(self.errors)
