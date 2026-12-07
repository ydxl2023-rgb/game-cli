"""Recover the verified Windows Editor video startup stall without touching game state."""
import ctypes
from ctypes import wintypes
import json
import sys
import time


class VideoStartupGuard:
    """Briefly activate only this Editor during the first second of its paid movie."""

    def __init__(self, names=("UIRecruit",)):
        self.attempted = set()
        self.names = frozenset(names)

    def observe(self, session, summary):
        if sys.platform != "win32":
            return summary
        state = json.loads(summary)
        if state.get("paused"):
            return summary
        candidates = [movie for movie in state.get("movies", [])
                      if movie.get("name") in self.names and movie.get("active")
                      and movie.get("enabled") and movie.get("clip")
                      and (movie.get("isPaused") or movie.get("isPlaying"))
                      and movie.get("time", 0) <= 1]
        if not candidates:
            return summary
        movie = candidates[0]
        identity = movie["gameObjectId"]
        if identity in self.attempted:
            return summary

        native = ctypes.WinDLL("user32", use_last_error=True)
        native.GetForegroundWindow.restype = wintypes.HWND
        native.SetForegroundWindow.argtypes = [wintypes.HWND]
        native.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
        native.IsWindowVisible.argtypes = [wintypes.HWND]
        native.IsWindow.argtypes = [wintypes.HWND]
        native.BringWindowToTop.argtypes = [wintypes.HWND]
        native.GetWindow.argtypes = [wintypes.HWND, wintypes.UINT]
        native.GetWindow.restype = wintypes.HWND
        original = native.GetForegroundWindow()
        pid = session.cli("ping")["endpoint"]["pid"]
        foreground_pid = wintypes.DWORD()
        native.GetWindowThreadProcessId(original, ctypes.byref(foreground_pid))
        if foreground_pid.value == pid:
            return summary
        windows = []

        @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
        def collect(window, unused):
            owner = wintypes.DWORD()
            native.GetWindowThreadProcessId(window, ctypes.byref(owner))
            if owner.value == pid and native.IsWindowVisible(window) and not native.GetWindow(window, 4):
                windows.append(window)
            return True

        native.EnumWindows(collect, 0)
        if len(windows) != 1:
            raise RuntimeError("Video startup guard requires one verified main Editor window; found " + str(len(windows)))
        target = windows[0]
        self.attempted.add(identity)
        record = {"kind": "editor-video-startup", "player": movie["name"], "identity": identity,
                  "pid": pid, "before": movie, "foregroundBefore": int(original or 0),
                  "target": int(target), "recovered": False,
                  "wasStalled": not movie.get("isPlaying") and movie.get("frame", -1) <= 0}
        started = time.monotonic()
        try:
            if not self._activate(native, target):
                raise RuntimeError("Windows declined automatic activation of the verified Unity Editor.")
            deadline = time.monotonic() + 4
            while time.monotonic() < deadline:
                observed = session.cli("call", "--invoke-type", "MiniwowChapterProbe",
                                       "--invoke-member", "ObserveMovies", "--args-json", "[]")["returnSummary"]
                current = json.loads(observed)
                player = next((item for item in current["movies"] if item["gameObjectId"] == identity), None)
                if player and player["isPlaying"] and player["frame"] > 0 and player["time"] > 0:
                    record["after"] = player
                    record["recovered"] = True
                    return observed
                time.sleep(.1)
            raise RuntimeError("Video stayed at its opening frame after automatic Editor activation; inspect native playback evidence.")
        finally:
            if native.GetForegroundWindow() == target and original and native.IsWindow(original):
                self._activate(native, original)
            record["foregroundAfter"] = int(native.GetForegroundWindow() or 0)
            record["foregroundRestored"] = record["foregroundAfter"] == record["foregroundBefore"]
            record["differentWindowPreserved"] = record["foregroundAfter"] not in (record["foregroundBefore"], record["target"])
            record["activationSeconds"] = time.monotonic() - started
            with (session.output / "video-startup-guard.jsonl").open("a", encoding="utf-8") as output:
                output.write(json.dumps(record, ensure_ascii=False) + "\n")
            if record["recovered"] and not record["foregroundRestored"] and not record["differentWindowPreserved"]:
                raise RuntimeError("Video resumed, but the prior foreground window was not restored; inspect the recorded window state.")

    @staticmethod
    def _activate(native, window):
        if native.SetForegroundWindow(window):
            return True
        # Reversible input-queue attachment permits returning focus after activating Unity.
        kernel = ctypes.WinDLL("kernel32")
        current = kernel.GetCurrentThreadId()
        foreground = native.GetWindowThreadProcessId(native.GetForegroundWindow(), None)
        target = native.GetWindowThreadProcessId(window, None)
        attached = []
        try:
            for thread in {foreground, target}:
                if thread and thread != current and native.AttachThreadInput(current, thread, True):
                    attached.append(thread)
            native.BringWindowToTop(window)
            return bool(native.SetForegroundWindow(window))
        finally:
            for thread in attached:
                native.AttachThreadInput(current, thread, False)
