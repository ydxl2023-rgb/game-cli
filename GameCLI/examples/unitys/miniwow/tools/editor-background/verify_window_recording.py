"""Exercise direct recording on isolated native windows, then passively record the current Unity window.

Does not enter Play, click Unity, change resolution, or touch player storage.
"""
import argparse
import copy
import ctypes
from ctypes import wintypes
import datetime
import importlib.util
import io
import json
import os
from pathlib import Path
import subprocess
import threading
import time
from types import SimpleNamespace

from window_recording import (FFMPEG, WindowRecording, find_game_region, reuse_video, write_json,
                              index_direct_recordings, capture_summary, sha)
import sys

ROOT = Path(__file__).resolve().parents[2]


class NativeFixture:
    """A separate no-focus test window; its GDI animation does not certify Unity GPU playback."""

    def __init__(self, width, height, game_view=False):
        self.size = (width, height)
        self.game_view = game_view
        self.fade = False
        self.ready = threading.Event()
        self.thread = threading.Thread(target=self.run)
        self.thread.start()
        if not self.ready.wait(5):
            raise RuntimeError("Native recording fixture failed to create a window.")

    def geometry(self):
        width, height = self.size[0] - 40, self.size[1] - 60 - 46
        game_width = height * 9 / 16
        return {"target": [(width - game_width) / 2, 46, game_width, height],
                "viewport": [0, 46, width, height], "renderSize": [1080, 1920], "pixelsPerPoint": 1}

    def run(self):
        self.native = ctypes.WinDLL("user32")
        self.native.DefWindowProcW.restype = ctypes.c_ssize_t
        self.native.DefWindowProcW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
        self.native.CreateWindowExW.restype = wintypes.HWND
        self.native.CreateWindowExW.argtypes = [wintypes.DWORD, wintypes.LPCWSTR, wintypes.LPCWSTR,
                                               wintypes.DWORD, ctypes.c_int, ctypes.c_int,
                                               ctypes.c_int, ctypes.c_int, wintypes.HWND,
                                               wintypes.HMENU, wintypes.HINSTANCE, wintypes.LPVOID]
        self.native.SetWindowPos.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.c_int, ctypes.c_int,
                                           ctypes.c_int, ctypes.c_int, wintypes.UINT]
        self.native.PostMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
        self.native.ShowWindow.argtypes = [wintypes.HWND, ctypes.c_int]
        self.native.GetDC.restype = wintypes.HDC
        self.native.GetDC.argtypes = [wintypes.HWND]
        self.native.FillRect.argtypes = [wintypes.HDC, ctypes.POINTER(wintypes.RECT), wintypes.HBRUSH]
        self.native.ReleaseDC.argtypes = [wintypes.HWND, wintypes.HDC]
        self.native.DestroyWindow.argtypes = [wintypes.HWND]
        gdi = ctypes.WinDLL("gdi32")
        gdi.CreateSolidBrush.restype = wintypes.HBRUSH
        gdi.DeleteObject.argtypes = [wintypes.HGDIOBJ]
        colors = [0x2222bb, 0x22bb22, 0xbb2222]
        counter = 0
        self.handle = self.native.CreateWindowExW(0x08000080, "STATIC", "Recording timing fixture",
            0x92000000, 20, 20, *self.size, None, None, None, None)
        if not self.handle:
            return
        if self.game_view:
            dc = self.native.GetDC(self.handle)
            border = wintypes.RECT(0, 0, *self.size)
            brush = gdi.CreateSolidBrush(0xff00ff)
            self.native.FillRect(dc, ctypes.byref(border), brush)
            self.native.ReleaseDC(self.handle, dc)
            gdi.DeleteObject(brush)
            self.view = self.native.CreateWindowExW(0, "STATIC", "UnityEditor.GameView", 0x50000000,
                20, 30, self.size[0] - 40, self.size[1] - 60, self.handle, None, None, None)
            if not self.view:
                return
        self.ready.set()
        message = wintypes.MSG()
        self.exit = threading.Event()
        try:
            while not self.exit.wait(.1):
                while self.native.PeekMessageW(ctypes.byref(message), None, 0, 0, 1):
                    self.native.TranslateMessage(ctypes.byref(message))
                    self.native.DispatchMessageW(ctypes.byref(message))
                if not self.game_view:
                    dc = self.native.GetDC(self.handle)
                    rect = wintypes.RECT(0, 0, *self.size)
                    brush = gdi.CreateSolidBrush(colors[(counter // 7) % len(colors)])
                    self.native.FillRect(dc, ctypes.byref(rect), brush)
                    self.native.ReleaseDC(self.handle, dc)
                    gdi.DeleteObject(brush)
                if self.game_view:
                    dc = self.native.GetDC(self.view)
                    toolbar = wintypes.RECT(0, 0, self.size[0] - 40, 46)
                    brush = gdi.CreateSolidBrush(0x00ff00)
                    self.native.FillRect(dc, ctypes.byref(toolbar), brush)
                    gdi.DeleteObject(brush)
                    viewport = wintypes.RECT(0, 46, self.size[0] - 40, self.size[1] - 60)
                    brush = gdi.CreateSolidBrush(0x242424)
                    self.native.FillRect(dc, ctypes.byref(viewport), brush)
                    gdi.DeleteObject(brush)
                    x, y, width, height = self.geometry()["target"]
                    viewport = wintypes.RECT(round(x), round(y), round(x + width), round(y + height))
                    gray = (counter % 20) * 10 if self.fade else 0
                    brush = gdi.CreateSolidBrush(gray * 0x010101)
                    self.native.FillRect(dc, ctypes.byref(viewport), brush)
                    gdi.DeleteObject(brush)
                    self.native.ReleaseDC(self.view, dc)
                counter += 1
        finally:
            self.native.DestroyWindow(self.handle)

    def cover(self):
        # An owned, opaque no-activate window is deliberately absent from the target capture.
        self.overlay = self.native.CreateWindowExW(0x08000080, "STATIC", "Occlusion verification",
            0x90000000, 20, 20, *self.size, self.handle, None, None, None)
        self.native.SetWindowPos(self.overlay, wintypes.HWND(-1), 20, 20, *self.size, 0x10)

    def close(self):
        if getattr(self, "overlay", None):
            self.native.DestroyWindow(self.overlay)
        self.exit.set()
        self.thread.join(timeout=3)


def verify_entry_commands(output):
    """Use separate CLI processes, a black native GameView, and immutable old-index sentinels."""
    fixture = NativeFixture(480, 800, game_view=True)
    work = output / "entry-work"
    runtime = work / "runtime-review"
    runtime.mkdir(parents=True)
    media = work / "media"
    media.mkdir()
    old_index = media / "MEDIA-INDEX.json"
    old_index.write_text('Historical index must remain unchanged.\n', encoding="utf-8")
    old_hash = sha(old_index)
    write_json(runtime / "recording-legacy.json", {"label": "old", "source": str(work / "absent-old-JPGs")})
    active = None

    def command(label):
        code = ("import sys,json;sys.path.insert(0," + repr(str(Path(__file__).resolve().parent)) + ");"
                "from window_recording import record_command;"
                "print(json.dumps(record_command(lambda *args: {'endpoint': {'pid': " + str(os.getpid())
                + "}, 'returnSummary': " + repr(json.dumps(fixture.geometry())) + "},"
                + repr(str(runtime)) + "," + repr(label) + ")))" )
        process = subprocess.run([sys.executable, "-B", "-c", code], capture_output=True,
                                 text=True, encoding="utf-8", timeout=40)
        if process.returncode:
            raise RuntimeError(process.stderr)
        return json.loads(process.stdout)

    try:
        active = command("cross-process-black")
        assert json.loads((Path(active["source"]) / "capture.json").read_text(encoding="utf-8"))["status"] == "recording"
        fixture.fade = True
        time.sleep(.7)
        closed = command(None)
        assert closed["source"] == active["source"] and closed["frames"] >= 2
        manifest = Path(closed["manifest"])
        before = sha(manifest)
        assert command(None) == closed and sha(manifest) == before, "Repeated record-end changed closed evidence."
        first_index = index_direct_recordings(work, media)
        second_index = index_direct_recordings(work, media)
        assert first_index["videos"] == second_index["videos"] == 1
        row = json.loads(Path(first_index["index"]).read_text(encoding="utf-8"))[0]
        source = Path(active["source"]) / "capture.mp4"
        assert os.path.samefile(source, row["video"]), "Review is a second physical copy."
        assert sha(old_index) == old_hash, "Historical index was overwritten."
        summary = capture_summary(manifest)
        assert summary["frameCountKind"] == "encoded-video" and not summary["originalFrameZip"]
        # Execute the real encoder adapters with only their migration constants redirected
        # into this test directory. No migration, old capture, or Unity business flow runs.
        for name in ("home-structure", "battle-structure"):
            fake_here = output / (name + "-source")
            fake_here.mkdir()
            (fake_here / "MEDIA-INDEX.json").write_text("historical adapter index", encoding="utf-8")
            adapter = ROOT / "tools" / name / "encode_video.py"
            code = ("import sys,types,runpy;from pathlib import Path;"
                    "m=types.ModuleType('migrate');m.ROOT=Path(" + repr(str(ROOT)) + ");"
                    "m.HERE=Path(" + repr(str(fake_here)) + ");m.WORK=Path(" + repr(str(work)) + ");"
                    "sys.modules['migrate']=m;sys.argv=[" + repr(str(adapter)) + "];"
                    "runpy.run_path(" + repr(str(adapter)) + ",run_name='__main__')")
            process = subprocess.run([sys.executable, "-B", "-c", code], capture_output=True,
                                     text=True, encoding="utf-8", timeout=40)
            assert process.returncode == 0, process.stderr
            assert json.loads(process.stdout)["videos"] == 1
            assert (fake_here / "MEDIA-INDEX.json").read_text(encoding="utf-8") == "historical adapter index"
        exact_case = output / "exact-adapter"
        exact_case.mkdir()
        write_json(exact_case / "raw-manifest.json", json.loads(manifest.read_text(encoding="utf-8")))
        for unused in range(2):
            process = subprocess.run([sys.executable, "-B", str(ROOT / "tools/first-battle/fidelity/exact/encode_capture.py"),
                                      str(exact_case)], capture_output=True, text=True, encoding="utf-8", timeout=40)
            assert process.returncode == 0, process.stderr
            assert json.loads(process.stdout)["captureKind"] == "window-video"
        assert os.path.samefile(source, exact_case / "review.mp4")
        collision = media / "existing-other.mp4"
        collision.write_bytes(b"existing unrelated evidence")
        try:
            reuse_video(manifest, collision)
        except FileExistsError:
            assert collision.read_bytes() == b"existing unrelated evidence"
        else:
            raise AssertionError("An existing output was overwritten.")
        assert not list(runtime.rglob("*.jpg")) and not list(runtime.rglob("*.zip"))
        return [{"case": "standalone-record-and-end", "passed": True, "record": active, "closed": closed},
                {"case": "repeat-end-and-index-preserve-evidence", "passed": True,
                 "firstIndex": first_index, "secondIndex": second_index, "historicalIndexUnchanged": True},
                {"case": "one-physical-video-and-no-original-frame-archive", "passed": True,
                 "video": str(source), "summary": summary, "jpgOrZipFiles": 0},
                {"case": "home-battle-and-exact-encoder-adapters", "passed": True,
                 "actualAdapterScriptsExecuted": 3, "historicalAdapterIndexesUnchanged": True}]
    finally:
        if active and not Path(active["manifest"]).exists():
            command(None)
        fixture.close()


def verify_geometry_monitor(output):
    """Drive the production monitor with transient and persistent native-state observations."""
    initial = {"hwnd": 101, "clientSize": [480, 800], "minimized": False}
    view = {"hwnd": 202, "rect": [20, 30, 440, 740], "dpi": 96, "toolbarPixels": 46}
    good = {"window": initial, "gameView": view}

    def changed(window=None, game_view=None):
        state = copy.deepcopy(good)
        state["window"].update(window or {})
        state["gameView"].update(game_view or {})
        return state

    larger = changed(window={"clientSize": [560, 900]})
    outside = changed(window={"clientSize": [400, 700]})
    moved = changed(game_view={"rect": [30, 30, 440, 740]})
    scaled = changed(game_view={"dpi": 144, "toolbarPixels": 69})
    child = changed(game_view={"hwnd": 303})
    handle = changed(window={"hwnd": 404})
    minimized = changed(window={"minimized": True})
    unreadable = {"readError": "injected native query failure"}
    cases = [
        ("main-growth-with-fixed-game", [larger, larger], False, False),
        ("replacement-child-with-fixed-viewport", [child, child], False, False),
        ("transient-read-recovers", [unreadable, good], False, True),
        ("transient-invalid-region-recovers", [outside, good], False, True),
        ("persistent-region-outside-client", [outside, outside], True, True),
        ("persistent-game-view-move", [moved, moved], True, True),
        ("persistent-dpi-change", [scaled, scaled], True, True),
        ("persistent-main-handle-change", [handle, handle], True, True),
        ("persistent-minimized", [minimized, minimized], True, True),
        ("persistent-query-failure", [unreadable, unreadable], True, True),
    ]
    checks = []
    for label, samples, must_stop, review in cases:
        folder = output / label
        folder.mkdir()
        recorder = WindowRecording(folder, 1, [45, 76, 390, 694], view)
        recorder.initial = initial
        recorder.metadata = {"geometryReviewRequired": False}
        recorder.process = SimpleNamespace(poll=lambda: None, stdin=io.BytesIO())
        observations = iter(copy.deepcopy(samples))
        ticks = iter([False] * len(samples) + [True])
        recorder.finish = SimpleNamespace(wait=lambda unused: next(ticks))
        recorder._observe_geometry = lambda: next(observations)
        recorder._watch()
        assert bool(recorder.problem) == must_stop, (label, recorder.problem)
        assert bool(recorder.process.stdin.getvalue()) == must_stop, label
        assert recorder.metadata["geometryReviewRequired"] == review, label
        events = [json.loads(line) for line in (folder / "geometry-events.jsonl").read_text(encoding="utf-8").splitlines()]
        assert all("before" in event and "after" in event and "unix" in event for event in events)
        if must_stop:
            assert [event["action"] for event in events] == ["suspected", "confirmed-stop"], label
        elif review:
            assert [event["action"] for event in events] == ["suspected", "recovered-review-required"], label
        else:
            assert [event["action"] for event in events] == ["continued"], label
        checks.append({"case": label, "passed": True, "stopped": must_stop,
                       "geometryReviewRequired": review, "scope": "production monitor with injected observations"})
    return checks


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--skip-unity", action="store_true")
    parser.add_argument("--entries-only", action="store_true")
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/WindowRecording" / (
        datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-verification")
    output = output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    report = {"unityMutations": False, "playerStorageWrites": False, "checks": []}
    print(str(output), flush=True)
    try:
        if args.entries_only:
            report["checks"] = verify_entry_commands(output)
            report["passed"] = True
            print(json.dumps({"passed": True, "checks": len(report["checks"]), "output": str(output)}))
            return
        report["checks"].extend(verify_geometry_monitor(output))
        fixture = NativeFixture(480, 800, game_view=True)
        recorder = None
        try:
            # The real native GameView child is completely black when localization runs.
            selection = find_game_region(os.getpid(), fixture.geometry())
            assert selection["region"] == [45, 76, 390, 694]
            recorder = WindowRecording(output / "black-and-fade", os.getpid(),
                                       selection["region"], selection["gameView"])
            recorder.start()
            time.sleep(.5)
            fixture.fade = True
            time.sleep(2.5)
            assert find_game_region(os.getpid(), fixture.geometry()) == selection, "Content changed the recording region."
            manifest = recorder.stop()
            write_json(output / "black-and-fade-raw-manifest.json", manifest)
            stream = subprocess.check_output([str(FFMPEG), "-v", "error", "-i",
                str(recorder.folder / "capture.mp4"), "-vf", "fps=4,scale=1:1", "-pix_fmt", "rgb24",
                "-f", "rawvideo", "-"], timeout=20)
            rgb = [list(stream[i:i + 3]) for i in range(0, len(stream), 3)]
            assert max(rgb[0]) <= 3, "The black opening was lost or the Editor border leaked into the video."
            # Tiny YUV420 resampling samples allow a few RGB levels of conversion error;
            # the bright green toolbar and magenta outer panel have 255-level chroma.
            assert all(max(sample) - min(sample) <= 6 for sample in rgb), "Colored toolbar or outer panel was recorded."
            assert max(max(sample) for sample in rgb) > 70, "Grayscale fade did not advance."
            report["checks"].append({"case": "black-opening-and-grayscale-fade", "passed": True,
                "selection": selection, "rgbSamples": rgb, "validation": manifest["validation"],
                "scope": "real native GameView child fixture; black localization succeeds, colored toolbar and outer panel excluded"})
        finally:
            if recorder and recorder.process and recorder.process.poll() is None:
                recorder.stop()
            fixture.close()

        for label, size in (("portrait", (320, 568)), ("long-screen", (320, 712))):
            fixture = NativeFixture(*size)
            recorder = WindowRecording(output / label, os.getpid(), [0, 0, *size])
            try:
                if label == "portrait":
                    try:
                        WindowRecording(output / "missing-region", os.getpid()).start()
                    except ValueError as error:
                        assert "verified game region" in str(error)
                        assert not (output / "missing-region").exists()
                        report["checks"].append({"case": "no-full-window-fallback", "passed": True})
                    else:
                        raise AssertionError("Recording started without a verified game region.")
                recorder.start()
                fixture.cover()
                time.sleep(2.5)
                manifest = recorder.stop()
                write_json(output / (label + "-raw-manifest.json"), manifest)
                # Compare tiny decoded samples entirely inside the occluded period, not just the opening frame.
                stream = subprocess.check_output([str(FFMPEG), "-v", "error", "-ss", "2", "-i",
                    str(recorder.folder / "capture.mp4"), "-t", "1.5", "-vf", "fps=4,scale=1:1",
                    "-pix_fmt", "rgb24", "-f", "rawvideo", "-"], timeout=20)
                rgb = [list(stream[i:i + 3]) for i in range(0, len(stream), 3)]
                dominant = {max(range(3), key=lambda c: sample[c]) for sample in rgb}
                assert len(dominant) >= 2, "Covered fixture froze or overlay replaced its animation."
                assert manifest["validation"]["probe"]["streams"][0]["height"] == size[1]
                report["checks"].append({"case": label, "scope": "animated GDI fixture under opaque owned overlay",
                    "size": size, "rgbSamples": rgb, "validation": manifest["validation"], "passed": True})
            finally:
                if recorder.process and recorder.process.poll() is None:
                    recorder.stop()
                fixture.close()

        fixture = NativeFixture(480, 800, game_view=True)
        selection = find_game_region(os.getpid(), fixture.geometry())
        recorder = WindowRecording(output / "unrelated-main-resize", os.getpid(),
                                   selection["region"], selection["gameView"])
        try:
            recorder.start()
            fixture.native.SetWindowPos(fixture.handle, None, 20, 20, 560, 900, 0x10)
            time.sleep(1)
            assert recorder.problem is None and recorder.process.poll() is None
            manifest = recorder.stop()
            write_json(output / "unrelated-main-resize-raw-manifest.json", manifest)
            events = [json.loads(line) for line in (recorder.folder / "geometry-events.jsonl").read_text(encoding="utf-8").splitlines()]
            assert any(event["action"] == "continued" and event["before"]["window"]["clientSize"] != event["after"]["window"]["clientSize"] for event in events)
            assert not manifest["capture"]["geometryReviewRequired"]
            report["checks"].append({"case": "actual-main-resize-with-fixed-game", "passed": True,
                "scope": "real native parent resize and unchanged child viewport; FFmpeg continues and fully decodes",
                "events": events, "validation": manifest["validation"]})
        finally:
            if recorder.process and recorder.process.poll() is None:
                recorder.stop()
            fixture.close()

        fixture = NativeFixture(320, 568)
        recorder = WindowRecording(output / "resize-rejection", os.getpid(), [0, 0, 320, 568])
        try:
            recorder.start()
            fixture.native.SetWindowPos(fixture.handle, None, 20, 20, 320, 500, 0x10)
            deadline = time.monotonic() + 3
            while recorder.problem is None and time.monotonic() < deadline:
                time.sleep(.1)
            try:
                recorder.stop()
            except RuntimeError as error:
                assert "outside the Editor client area" in str(error)
                assert not (recorder.folder / "done").exists()
                events = [json.loads(line) for line in (recorder.folder / "geometry-events.jsonl").read_text(encoding="utf-8").splitlines()]
                assert [event["action"] for event in events] == ["suspected", "confirmed-stop"]
                assert events[-1]["after"]["window"]["clientSize"] == [320, 500]
                report["checks"].append({"case": "invalid-capture-bounds-rejected", "error": str(error),
                    "events": events, "passed": True})
            else:
                raise AssertionError("Resize was silently accepted.")
        finally:
            if recorder.process and recorder.process.poll() is None:
                recorder.stop()
            fixture.close()

        if not args.skip_unity:
            specification = importlib.util.spec_from_file_location("shared_review", ROOT / "tools/chapter-one-closeout/acceptance/run_battle.py")
            module = importlib.util.module_from_spec(specification)
            specification.loader.exec_module(module)
            session = module.Review.__new__(module.Review)
            session.output = output / "unity"
            session.output.mkdir()
            before = session.cli("run", "status")
            if not before["isPlaying"]:
                report["checks"].append({"case": "shared-Unity-entry", "skipped": True,
                    "reason": "No live game. Do not enter Play or guess its target rectangle for a passive check."})
                report["passed"] = True
                return
            session.begin_recording("passive-window")
            try:
                time.sleep(3)
            finally:
                session.end_recording()
            after = session.cli("run", "status")
            keys = ["isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"]
            assert all(before[key] == after[key] for key in keys), "Unity state changed concurrently; inspect evidence."
            original = json.loads((session.output / "passive-window-raw-manifest.json").read_text(encoding="utf-8"))
            review = reuse_video(session.output / "passive-window-raw-manifest.json", session.output / "review.mp4")
            assert os.path.samefile(session.output / "review.mp4", Path(original["source"]) / original["video"])
            assert not list(session.output.rglob("*.jpg"))
            report["checks"].append({"case": "shared-Unity-entry", "before": before, "after": after,
                "capture": original["capture"], "validation": original["validation"], "review": review,
                "jpgFiles": 0, "passed": True, "scope": "passive capture; no Play or business acceptance claim"})
        report["passed"] = True
    except BaseException as error:
        report.update(passed=False, error=str(error))
        raise
    finally:
        write_json(output / "verification.json", report)
    print(json.dumps({"passed": True, "checks": len(report["checks"]), "output": str(output)}))


if __name__ == "__main__":
    main()
