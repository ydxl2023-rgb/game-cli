"""Verify automatic Editor activation and background movie completion using protected paid-video bytes."""
import argparse
import ctypes
from ctypes import wintypes
import datetime
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/chapter-one-closeout"))
from session import Session
import protect


class BackgroundSession(Session):
    """Always capture the current user before testing; never reuse historical protection."""

    def __init__(self):
        self.output = ROOT / "client/Library/GameCLI/EditorBackground" / (
            datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-verify")
        self.output.mkdir(parents=True, exist_ok=False)
        self.protection = protect.capture()
        self.backup = None
        self.save("protection", self.protection)


def run(session, fixture):
    native = ctypes.WinDLL("user32")
    native.GetForegroundWindow.restype = wintypes.HWND
    native.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
    session.save("fixture-source", {"path": str(fixture), "sha256": hashlib.sha256(fixture.read_bytes()).hexdigest(),
                                   "scope": "retained paid-video fixture; not a new natural chapter run"})
    session.start()
    pid = session.cli("ping")["endpoint"]["pid"]
    session.call("MiniwowPrebattleProbe", "RestoreUser", str(fixture))
    session.call("MiniwowSessionProbe", "ClickStart")
    session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                      "actual Home readiness")
    samples = []
    before = None
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        state = session.observe()
        if before is None:
            before = state
            assert before["save"]["recruit"]["pendingHorn"] == 60112, "Use a real paid60112 video fixture."
        movie_state = json.loads(session.call("MiniwowChapterProbe", "ObserveMovies"))
        foreground_pid = wintypes.DWORD()
        native.GetWindowThreadProcessId(native.GetForegroundWindow(), ctypes.byref(foreground_pid))
        movies = [movie for movie in movie_state["movies"] if movie["name"] == "UIRecruit"]
        samples.append({"background": foreground_pid.value != pid, "movies": movies,
                        "tracked": state["tracked"], "pendingHorn": state["save"]["recruit"]["pendingHorn"]})
        session.save("samples", samples)
        print(json.dumps({"background": samples[-1]["background"], "tracked": state["tracked"],
                          "players": [[movie["frame"], movie["isPlaying"]] for movie in movies]}), flush=True)
        if state["save"]["recruit"]["pendingHorn"] == 0:
            assert 60112 in state["save"]["recruit"]["completed"]
            assert state["save"]["items"].get("83010", 0) == before["save"]["items"].get("83010", 0)
            assert any(task["id"] == 60112 and task["status"] == "Claimed" for task in state["tasks"])
            frames = [movie["frame"] for sample in samples if sample["background"]
                      for movie in sample["movies"] if movie["isPlaying"] and movie["frame"] > 0]
            assert len(frames) >= 3 and frames[-1] > frames[0], "Need actual advancing video frames in background."
            records = [json.loads(line) for line in (session.output / "video-startup-guard.jsonl").read_text().splitlines()]
            assert len(records) == 1 and records[0]["recovered"] and records[0]["foregroundRestored"]
            console = session.cli("console", "--type", "error", "--count", "20")
            session.save("console", console)
            assert console["totalCount"] == 0
            session.save("completed-state", state)
            return {"passed": True, "backgroundFrames": frames, "activationSeconds": records[0]["activationSeconds"],
                    "foregroundRestored": True, "naturalMovieCompletion": True, "noAdditionalHornCharge": True,
                    "scope": "Editor environment/tooling regression; not independent chapter acceptance"}
        time.sleep(.35)
    raise RuntimeError("Paid movie did not naturally complete within the scoped environment check.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fixture", type=Path, required=True)
    arguments = parser.parse_args()
    fixture = arguments.fixture.resolve(strict=True)
    session = BackgroundSession()
    print(str(session.output), flush=True)
    try:
        result = run(session, fixture)
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        raise
    finally:
        session.finish()
    result["userRestored"] = True
    session.save("result", result)
    print(json.dumps(result), flush=True)
