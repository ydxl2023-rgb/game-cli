"""Record the verified Unity window directly with the existing FFmpeg gdigrab backend."""
import ctypes
from ctypes import wintypes
import datetime
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import threading
import time


FFMPEG = Path(__file__).resolve().parents[5] / ".codex/skills/analyze-video/bin/ffmpeg.exe"


def write_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def select_window(windows, pid, bound=None):
    """Only a verified recording can retain its original target through auxiliary Editor dialogs."""
    if bound is not None:
        matches=[w for w in windows if w['hwnd']==bound['hwnd'] and w['pid']==pid==bound['pid']]
        if len(matches)!=1 or matches[0]['clientSize']!=bound['clientSize']:
            raise RuntimeError('Original Editor window or geometry lost')
        selected=matches[0]
        if len(windows)>1:
            selected=dict(selected, auxiliary=[w['hwnd'] for w in windows if w['hwnd']!=bound['hwnd']])
        return selected
    if len(windows)!=1:
        raise RuntimeError("Window recording requires one visible main Editor window: " + str(windows))
    return windows[0]


def window_state(pid, require_drawable=True, bound=None):
    """Read the unique visible, unowned Editor window without changing focus or layout."""
    native = ctypes.WinDLL("user32", use_last_error=True)
    native.SetProcessDPIAware()
    native.GetWindow.restype = wintypes.HWND
    native.GetWindow.argtypes = [wintypes.HWND, wintypes.UINT]
    native.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
    native.IsWindowVisible.argtypes = [wintypes.HWND]
    native.IsIconic.argtypes = [wintypes.HWND]
    native.GetClientRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
    native.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
    native.GetForegroundWindow.restype = wintypes.HWND
    windows = []

    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def collect(handle, unused):
        owner = wintypes.DWORD()
        native.GetWindowThreadProcessId(handle, ctypes.byref(owner))
        if owner.value == pid and native.IsWindowVisible(handle) and not native.GetWindow(handle, 4):
            rect = wintypes.RECT()
            if not native.GetClientRect(handle, ctypes.byref(rect)):
                return True
            title = ctypes.create_unicode_buffer(1024)
            native.GetWindowTextW(handle, title, len(title))
            windows.append({"pid": pid, "hwnd": int(handle), "title": title.value,
                            "clientSize": [rect.right - rect.left, rect.bottom - rect.top],
                            "foreground": native.GetForegroundWindow() == handle,
                            "minimized": bool(native.IsIconic(handle))})
        return True

    native.EnumWindows(collect, 0)
    state = select_window(windows, pid, bound)
    if require_drawable and (state["minimized"] or min(state["clientSize"]) <= 0):
        raise RuntimeError("Editor is minimized or has no drawable client area; no recording started.")
    return state


def game_view_state(pid, main=None):
    """Locate the live native GameView child; never focus or open a hidden Game tab."""
    main = main if main is not None else window_state(pid)
    native = ctypes.WinDLL("user32")
    native.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
    native.IsWindowVisible.argtypes = [wintypes.HWND]
    native.GetClientRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
    native.MapWindowPoints.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.POINTER(wintypes.POINT), wintypes.UINT]
    native.GetDpiForWindow.argtypes = [wintypes.HWND]
    views = []

    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def collect(handle, unused):
        title = ctypes.create_unicode_buffer(256)
        native.GetWindowTextW(handle, title, len(title))
        if title.value == "UnityEditor.GameView" and native.IsWindowVisible(handle):
            rect = wintypes.RECT()
            origin = wintypes.POINT()
            native.GetClientRect(handle, ctypes.byref(rect))
            native.MapWindowPoints(handle, main["hwnd"], ctypes.byref(origin), 1)
            dpi = native.GetDpiForWindow(handle)
            views.append({"hwnd": int(handle), "rect": [origin.x, origin.y, rect.right, rect.bottom],
                          "dpi": dpi, "toolbarPixels": round(46 * dpi / 96)})
        return True

    native.EnumChildWindows(wintypes.HWND(main["hwnd"]), collect, 0)
    if len(views) != 1:
        raise RuntimeError("A single visible docked Game View is required; no full-Editor fallback.")
    return views[0]


def find_game_region(pid, geometry, resolution_changes=False):
    """Use Unity's rendered target rectangle, independent of its pixel colors."""
    view = game_view_state(pid)
    left, top, width, height = view["rect"]
    scale = geometry["pixelsPerPoint"]
    x, y, w, h = [value * scale for value in geometry["target"]]
    vx, vy, vw, vh = [value * scale for value in geometry["viewport"]]
    if min(w, h, vw, vh) <= 0 or x < vx - 1 or y < vy - 1 or x + w > vx + vw + 1 or y + h > vy + vh + 1:
        raise RuntimeError("Game View zoom clips the rendered target; select a fitted view before recording.")
    if resolution_changes:
        # Explicit size-roundtrip cases retain the widest supported portrait canvas.
        # Ordinary fixed-size recordings never include these gray side margins.
        w = max(w, vh * 9 / 16)
        x = vx + (vw - w) / 2
        y, h = vy, vh
    # Unity rounds the target origin and size independently when drawing it.
    # Rounding both endpoints can include an extra column of the gray viewport.
    x0, y0 = round(x), round(y)
    x1, y1 = x0 + round(w), y0 + round(h)
    if x0 < 0 or y0 < 0 or x1 > width or y1 > height or x1 <= x0 or y1 <= y0:
        raise RuntimeError("Unity's rendered target lies outside the visible native Game View.")
    return {"region": [left + x0, top + y0, x1 - x0, y1 - y0], "gameView": view,
            "geometry": geometry, "resolutionChanges": resolution_changes,
            "mechanism": "Unity GameView targetInParent / viewInParent, mapped to native pixels; no color gate or fixed side margin"}


def capture_selection(cli, pid, resolution_changes=False):
    response = cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "GameViewGeometry", "--args-json", "[]")
    geometry = json.loads(response["returnSummary"])
    return find_game_region(pid, geometry, resolution_changes)


def validate_video(video):
    """Decode the complete video and return its actual presentation timestamps."""
    probe = json.loads(subprocess.check_output([
        str(FFMPEG.with_name("ffprobe.exe")), "-v", "error", "-select_streams", "v:0",
        "-show_entries", "format=duration:stream=width,height,nb_frames:frame=best_effort_timestamp_time,pkt_duration_time",
        "-show_frames", "-of", "json", str(video)], encoding="utf-8", timeout=90))
    frames = probe.pop("frames", [])
    stamps = [float(row["best_effort_timestamp_time"]) for row in frames]
    if len(stamps) < 2 or any(right <= left for left, right in zip(stamps, stamps[1:])):
        raise RuntimeError("Video has fewer than two frames or non-increasing presentation timestamps.")
    decoded = subprocess.run([str(FFMPEG), "-hide_banner", "-v", "error", "-xerror",
                              "-i", str(video), "-map", "0:v:0", "-f", "null", "-"],
                             capture_output=True, text=True, encoding="utf-8", timeout=90)
    if decoded.returncode:
        raise RuntimeError("Video did not decode completely: " + decoded.stderr)
    return {"probe": probe, "frames": len(stamps), "firstPts": stamps[0], "lastPts": stamps[-1],
            "decodeExit": decoded.returncode}, frames


class WindowRecording:
    """Own one FFmpeg process. No Unity mutation, image sequence, archive, or deletion."""

    def __init__(self, folder, pid, region=None, game_view=None):
        self.folder = Path(folder)
        self.pid = pid
        self.region = region
        self.game_view = game_view
        self.process = None
        self.finish = threading.Event()
        self.problem = None
        self.stop_requested = None

    def start(self):
        self.initial = window_state(self.pid, bound=getattr(self, "previous_window", None))
        width, height = self.initial["clientSize"]
        if self.region is None:
            raise ValueError("A verified game region is required; full-window recording is disabled.")
        region = self.region
        if (len(region) != 4 or any(type(value) is not int for value in region)
                or min(region[:2]) < 0 or min(region[2:]) <= 0
                or region[0] + region[2] > width or region[1] + region[3] > height):
            raise ValueError("Recording region must be an integer x,y,width,height inside the Unity client area.")
        self.folder.mkdir(parents=True, exist_ok=False)
        (self.folder / "geometry-events.jsonl").touch(exist_ok=False)
        self.started = time.time()
        self.metadata = {"schemaVersion": 1, "captureKind": "window-video", "status": "starting",
                         "window": self.initial, "region": region, "requestedStartUnix": self.started,
                         "requestedStartUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                         "captureScope": ("verified Game View game region; excludes Editor panels and toolbars"
                                          if self.game_view is not None else "explicit isolated native test fixture"),
                         "gameView": self.game_view,
                         "regionSelection": getattr(self, "selection", None),
                         "geometryEvents": "geometry-events.jsonl", "geometryReviewRequired": False,
                         "fpsCeiling": 24, "maximumSeconds": 240,
                         "nativeGameResolution": getattr(self, "selection", {}).get("geometry", {}).get("renderSize"),
                         "unityFrameClock": False,
                         "timeModel": "gdigrab wall-clock timestamps preserved as VFR; no fixed-fps reinterpretation"}
        command = [str(FFMPEG), "-hide_banner", "-n", "-loglevel", "info", "-f", "gdigrab",
                   "-framerate", "24", "-draw_mouse", "0", "-offset_x", str(region[0]),
                   "-offset_y", str(region[1]), "-video_size", f"{region[2]}x{region[3]}",
                   "-i", "hwnd=" + str(self.initial["hwnd"]), "-t", "240",
                   "-vf", "showinfo,pad=ceil(iw/2)*2:ceil(ih/2)*2", "-fps_mode", "vfr",
                   "-enc_time_base", "1:1000000",
                   "-c:v", "libx264", "-threads", "2", "-bf", "0", "-preset", "fast",
                   "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
                   "-progress", str(self.folder / "progress.txt"), str(self.folder / "capture.mp4")]
        self.metadata["command"] = command
        write_json(self.folder / "capture.json", self.metadata)
        self.log = (self.folder / "ffmpeg.log").open("w", encoding="utf-8")
        try:
            self.process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.DEVNULL,
                                            stderr=self.log, creationflags=subprocess.CREATE_NO_WINDOW)
            self.monitor = threading.Thread(target=self._watch, daemon=True)
            self.monitor.start()
            deadline = time.monotonic() + 12
            while time.monotonic() < deadline:
                if self.process.poll() is not None or self.problem:
                    raise RuntimeError("FFmpeg failed during startup; inspect " + str(self.folder))
                progress = self.folder / "progress.txt"
                if progress.exists() and re.search(r"frame=\s*[1-9]", progress.read_text(encoding="utf-8")):
                    self.metadata["status"] = "recording"
                    write_json(self.folder / "capture.json", self.metadata)
                    return
                time.sleep(.1)
            raise RuntimeError("FFmpeg produced no frame within 12 seconds; preserve startup evidence.")
        except BaseException:
            self._request_stop()
            self.finish.set()
            if self.process:
                self.process.wait(timeout=15)
            self.log.close()
            self.metadata["status"] = "failed"
            write_json(self.folder / "capture.json", self.metadata)
            raise

    def _request_stop(self):
        if self.process and self.process.poll() is None:
            try:
                self.process.stdin.write(b"q\n")
                self.process.stdin.flush()
            except (BrokenPipeError, OSError):
                pass

    def _observe_geometry(self):
        sample = {"observedUnix": time.time()}
        try:
            sample["window"] = window_state(self.pid, require_drawable=False,
                                            bound=self.initial if getattr(self, "retain_target", False) else None)
            if self.game_view is not None and not sample["window"]["minimized"]:
                sample["gameView"] = game_view_state(self.pid, sample["window"])
        except Exception as error:
            sample["readError"] = str(error)
        return sample

    def _geometry_issue(self, sample):
        if sample.get("readError"):
            return "Window geometry could not be read: " + sample["readError"]
        current = sample["window"]
        if current["hwnd"] != self.initial["hwnd"]:
            return "FFmpeg's target Editor window handle changed; end this segment."
        if current["minimized"] or min(current["clientSize"]) <= 0:
            return "Editor is minimized or has no drawable client area; end this segment."
        x, y, width, height = self.region
        if x + width > current["clientSize"][0] or y + height > current["clientSize"][1]:
            return "The recorded game region is outside the Editor client area; end this segment."
        if self.game_view is not None:
            view = sample["gameView"]
            if any(view.get(key) != self.game_view.get(key) for key in ("rect", "dpi", "toolbarPixels")):
                return "Game View viewport or DPI changed; capture coordinates need revalidation."
        return None

    def _geometry_event(self, action, before, after, reason):
        event = {"unix": time.time(), "action": action, "reason": reason,
                 "before": before, "after": after, "recordedRegion": self.region}
        with (self.folder / "geometry-events.jsonl").open("a", encoding="utf-8") as output:
            output.write(json.dumps(event, ensure_ascii=False) + "\n")
        return event

    def _watch(self):
        previous = {"window": self.initial, "gameView": self.game_view}
        pending = None
        while not self.finish.wait(.2) and self.process.poll() is None:
            try:
                sample = self._observe_geometry()
                issue = self._geometry_issue(sample)
                if issue:
                    self.metadata["geometryReviewRequired"] = True
                    if pending is None:
                        pending = sample
                        self._geometry_event("suspected", previous, sample, issue)
                        continue
                    event = self._geometry_event("confirmed-stop", pending, sample, issue)
                    self.metadata["geometryFailure"] = event
                    self.problem = issue + " See geometry-events.jsonl for both observations."
                    self._request_stop()
                    return
                if pending is not None:
                    self._geometry_event("recovered-review-required", pending, sample,
                                         "The next observation is valid; inspect the uncertain interval in the video.")
                    pending = None
                # Foreground/title changes and a replacement child HWND do not move the capture.
                changed = any(sample["window"][key] != previous["window"][key]
                              for key in ("hwnd", "clientSize", "minimized"))
                if (changed or sample.get("gameView") != previous.get("gameView")
                        or sample["window"].get("auxiliary") != previous["window"].get("auxiliary")):
                    self._geometry_event("continued", previous, sample,
                                         "Capture bounds and Game View viewport remain valid.")
                previous = sample
            except Exception as error:
                self.problem = "Recording geometry monitor failed: " + str(error)
                self._request_stop()
                return

    def stop(self):
        if self.stop_requested is None:
            self.stop_requested = time.time()
        self._request_stop()
        code = self.process.wait(timeout=20)
        completed = time.time()
        self.finish.set()
        self.monitor.join(timeout=2)
        self.log.close()
        self.metadata.update(status="closed", stopRequestedUnix=self.stop_requested, processExitedUnix=completed, exit=code)
        try:
            if code or self.problem:
                raise RuntimeError(self.problem or "FFmpeg exited with code " + str(code))
            validation, frames = validate_video(self.folder / "capture.mp4")
            text = (self.folder / "ffmpeg.log").read_text(encoding="utf-8")
            match = re.search(r"Duration: N/A, start: ([0-9.]+)", text)
            if not match:
                raise RuntimeError("Missing gdigrab wall-clock origin; do not claim a verified time mapping.")
            origin = float(match[1])
            samples = [float(value) for value in re.findall(r"\bn:\s*\d+\s+pts:\s*\d+\s+pts_time:([-+\d.e]+)", text)]
            if len(samples) < 2 or any(right <= left for left, right in zip(samples, samples[1:])):
                raise RuntimeError("Missing or non-increasing source capture timestamps.")
            validation.update(sourceSamples=len(samples), sourceFirstPts=samples[0], sourceLastPts=samples[-1],
                              finalPtsErrorSeconds=abs(validation["lastPts"] - samples[-1]),
                              maximumPtsErrorSeconds=max(abs(float(frame["best_effort_timestamp_time"]) - stamp)
                                                         for frame, stamp in zip(frames, samples)),
                              requestedStopOffset=self.stop_requested - origin,
                              actualLastSampleUnix=origin + samples[-1])
            write_json(self.folder / "validation.json", validation)
            if validation["maximumPtsErrorSeconds"] > .002 or validation["frames"] != len(samples):
                raise RuntimeError("Video lost capture frames or changed their final presentation time.")
            if origin + samples[-1] > completed + .1:
                raise RuntimeError("Source timestamps extend beyond the actual capture process lifetime.")
            self.metadata["inputStartUnix"] = origin
            write_json(self.folder / "clock.json", {"inputStartUnix": origin,
                       "timeModel": self.metadata["timeModel"], "unityFrameClock": False,
                       "captureTsvColumns": ["capturePts"],
                       "tsvColumns": ["videoPts", "duration"]})
            (self.folder / "capture-timestamps.tsv").write_text("".join(
                format(stamp, ".6f") + "\n" for stamp in samples), encoding="utf-8")
            (self.folder / "video-timestamps.tsv").write_text("".join(
                row["best_effort_timestamp_time"] + "\t" + row.get("pkt_duration_time", "") + "\n"
                for row in frames), encoding="utf-8")
            (self.folder / "done").write_text(str(len(frames)), encoding="utf-8")
        except BaseException as error:
            self.metadata.update(status="failed", error=str(error))
            raise
        finally:
            write_json(self.folder / "capture.json", self.metadata)
        files = [{"name": path.name, "size": path.stat().st_size, "sha256": sha(path)}
                 for path in sorted(self.folder.iterdir()) if path.is_file()]
        return {"schemaVersion": 2, "captureKind": "window-video", "source": str(self.folder),
                "video": "capture.mp4", "timestampIndex": "video-timestamps.tsv",
                "captureTimestampIndex": "capture-timestamps.tsv",
                "files": files, "frames": validation["frames"], "validation": validation,
                "capture": self.metadata, "acceptanceStatus": "not-evaluated"}


def reuse_video(manifest_path, target):
    """Verify a closed direct capture and hard-link an unchanged review alias on the same volume."""
    manifest_path = Path(manifest_path).resolve()
    target = Path(target).resolve()
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    source = Path(manifest["source"])
    if manifest.get("captureKind") != "window-video":
        raise ValueError("This manifest is not a direct window recording.")
    for row in manifest["files"]:
        path = source / row["name"]
        if path.stat().st_size != row["size"] or sha(path) != row["sha256"]:
            raise RuntimeError("Source evidence changed: " + str(path))
    if manifest["capture"]["status"] != "closed" or not (source / "done").exists():
        raise RuntimeError("Direct recording is not closed and validated.")
    original = source / manifest["video"]
    validation, unused = validate_video(original)
    if target.exists():
        if not os.path.samefile(original, target):
            raise FileExistsError("Review output already contains other data: " + str(target))
    else:
        os.link(original, target)
    return {"captureKind": "window-video", "source": str(source), "file": str(target), "video": str(target),
            "sourceManifest": str(manifest_path), "sourceManifestSha256": sha(Path(manifest_path)),
            "sha256": sha(original), "sourceVideoUnchanged": True, "reviewIsHardLink": True,
            "viewingOnlyVerticalFlip": False, "actualTimestamps": True, "exit": 0,
            "frames": validation["frames"], "seconds": float(validation["probe"]["format"]["duration"]),
            "probe": validation["probe"], "sourceIndexSHA256": sha(source / manifest["timestampIndex"]),
            "timeModel": manifest["capture"]["timeModel"],
            "geometryReviewRequired": manifest["capture"].get("geometryReviewRequired", False)}


def start_capture(cli, folder, resolution_changes=False):
    """Start the same game-only backend for both session and standalone callers."""
    pid = cli("ping")["endpoint"]["pid"]
    selection = capture_selection(cli, pid, resolution_changes)
    recorder = WindowRecording(Path(folder).resolve(), pid, selection["region"], selection["gameView"])
    recorder.selection = selection
    recorder.start()
    return recorder


def finish_capture(recorder, manifest_path):
    """Close, validate and identify the direct video without creating an original-frame ZIP."""
    manifest = recorder.stop()
    write_json(Path(manifest_path), manifest)
    return manifest


def capture_summary(manifest_path):
    """Describe encoded video frames truthfully, without claiming retained JPGs or native resolution."""
    path = Path(manifest_path).resolve()
    manifest = json.loads(path.read_text(encoding="utf-8"))
    source = Path(manifest["source"])
    video = source / manifest["video"]
    return {"captureKind": "window-video", "frames": manifest["frames"], "frameCountKind": "encoded-video",
            "duration": float(manifest["validation"]["probe"]["format"]["duration"]),
            "video": str(video), "sha256": sha(video), "sourceManifest": str(path),
            "sourceManifestSha256": sha(path), "captureSize": [
                manifest["validation"]["probe"]["streams"][0][key] for key in ("width", "height")],
            "originalFrameZip": False, "acceptanceStatus": "not-evaluated",
            "geometryReviewRequired": manifest["capture"].get("geometryReviewRequired", False)}


def new_capture_case(base):
    """Give a reusable diagnostic run a fresh case directory, preserving all earlier evidence."""
    path = Path(base)
    return path.with_name(path.name + "-" + datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ"))


def _worker_paths(folder):
    return (folder.with_name(folder.name + "-stop.request"),
            folder.with_name(folder.name + "-raw-manifest.json"),
            folder.with_name(folder.name + "-worker-error.json"))


def _capture_worker(folder, pid, selection):
    stop, manifest, error = _worker_paths(folder)
    recorder = None
    try:
        recorder = WindowRecording(folder, pid, selection["region"], selection["gameView"])
        recorder.selection = selection
        recorder.start()
        while not stop.exists() and recorder.process.poll() is None and not recorder.problem:
            time.sleep(.1)
        finish_capture(recorder, manifest)
    except BaseException as failure:
        write_json(error, {"error": str(failure), "folder": str(folder)})
        if recorder and recorder.process and recorder.process.poll() is None:
            recorder.stop()
        raise


def start_detached_capture(cli, folder, resolution_changes=False):
    """Keep the recorder alive between separate record and record-end CLI processes."""
    folder = Path(folder).resolve()
    pid = cli("ping")["endpoint"]["pid"]
    selection = capture_selection(cli, pid, resolution_changes)
    if folder.exists():
        raise FileExistsError(folder)
    unused_stop, unused_manifest, error = _worker_paths(folder)
    with folder.with_name(folder.name + "-worker.log").open("x", encoding="utf-8") as log:
        worker = subprocess.Popen([sys.executable, "-B", str(Path(__file__).resolve()),
                                   "--capture-worker", str(folder), str(pid), json.dumps(selection)],
                                  stdin=subprocess.DEVNULL, stdout=log, stderr=log,
                                  creationflags=subprocess.CREATE_NO_WINDOW)
    deadline = time.monotonic() + 18
    while time.monotonic() < deadline:
        if error.exists():
            raise RuntimeError(error.read_text(encoding="utf-8"))
        state = folder / "capture.json"
        if state.exists():
            try:
                data = json.loads(state.read_text(encoding="utf-8"))
            except json.JSONDecodeError:
                time.sleep(.05)
                continue
            if data["status"] == "recording":
                return folder
        if worker.poll() is not None:
            raise RuntimeError("Recording worker exited; inspect " + str(folder))
        time.sleep(.1)
    _worker_paths(folder)[0].touch(exist_ok=True)
    raise RuntimeError("Recording worker did not become ready; stop requested, evidence preserved.")


def stop_detached_capture(folder):
    folder = Path(folder).resolve()
    stop, manifest, error = _worker_paths(folder)
    if not manifest.exists():
        stop.touch(exist_ok=True)
    deadline = time.monotonic() + 120
    while time.monotonic() < deadline:
        if error.exists():
            raise RuntimeError(error.read_text(encoding="utf-8"))
        if manifest.exists():
            try:
                return json.loads(manifest.read_text(encoding="utf-8"))
            except json.JSONDecodeError:
                pass
        time.sleep(.1)
    raise RuntimeError("Recorder is not closed; preserve worker files and retry record-end.")


def record_command(cli, output, label=None, resolution_changes=False):
    """Adapt the existing record/record-end commands; no background cleanup or capacity checks."""
    output = Path(output).resolve()
    pointer = output / "active-window-recording.json"
    if label is not None:
        if pointer.exists():
            previous = json.loads(pointer.read_text(encoding="utf-8"))
            unused_stop, manifest, error = _worker_paths(Path(previous["source"]))
            if not manifest.exists() and not error.exists():
                raise RuntimeError("Close the preceding window recording with record-end first.")
        folder = new_capture_case(output / "capture-video")
        item = {"source": str(folder), "label": label, "captureKind": "window-video",
                "manifest": str(_worker_paths(folder)[1])}
        write_json(pointer, item)
        try:
            start_detached_capture(cli, folder, resolution_changes)
        except BaseException as failure:
            if not folder.exists():
                write_json(_worker_paths(folder)[2], {"error": str(failure), "folder": str(folder)})
            raise
        write_json(output / ("recording-" + folder.name + ".json"), item)
        return item
    item = json.loads(pointer.read_text(encoding="utf-8"))
    manifest = stop_detached_capture(item["source"])
    return {"source": item["source"], "manifest": item["manifest"], "frames": manifest["frames"]}


def index_direct_recordings(work, output):
    """Publish a new video index without touching historical JPG captures or their existing index."""
    output = Path(output).resolve()
    rows = []
    for recording in sorted((Path(work) / "runtime-review").glob("recording-*.json")):
        data = json.loads(recording.read_text(encoding="utf-8"))
        if data.get("captureKind") != "window-video":
            continue
        manifest = Path(data["manifest"])
        if not manifest.exists():
            raise RuntimeError("Recording is not closed; run record-end before indexing: " + str(recording))
        record = reuse_video(manifest, output / (recording.stem + ".mp4"))
        record.update(recording=str(recording.resolve()), label=data["label"], frameCount=record["frames"],
                      metadata=record["probe"], sourceKind="direct game-area video; no JPG sequence")
        rows.append(record)
    if not rows:
        return None
    target = new_capture_case(output / "MEDIA-INDEX").with_suffix(".json")
    write_json(target, rows)
    return {"videos": len(rows), "directory": str(output), "index": str(target)}


if __name__ == "__main__":
    if len(sys.argv) != 5 or sys.argv[1] != "--capture-worker":
        raise SystemExit("Internal entry: --capture-worker <new-folder> <verified-editor-pid> <geometry-json>")
    _capture_worker(Path(sys.argv[2]).resolve(), int(sys.argv[3]), json.loads(sys.argv[4]))
