"""A protected Login -> real Home -> Return preflight. No Unity access without --execute."""
import argparse
from contextlib import contextmanager
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/next-capability-batch/acceptance"))
from run_early import EarlyReview, namespace
from session import Session
from window_recording import start_capture, finish_capture
import protect


def verify_original(path):
    item = json.loads(path.read_bytes())
    protect.verify(item)
    for key in ("typed", "completeNamespace"):
        raw = Path(item[key]).read_bytes()
        assert raw == Path(item[key + "Mirror"]).read_bytes()
        assert hashlib.sha256(raw).hexdigest() == item[key + "Sha256"]
    assert namespace() == json.loads(Path(item["completeNamespace"]).read_bytes())
    assert not (ROOT / "client/Library/MW024-player-backup.json").exists()


class HeroReview(EarlyReview):
    # The previous stage's override calls a retired external viewport DLL.
    call = Session.call

    @contextmanager
    def video(self, label, resize=False):
        self.cli("screenshot", "--dst", str(self.output / (label + "-visible.png")))
        recorder = start_capture(self.cli, self.output / (label + "-window-video"), resize)
        try:
            self.save(label + "-selection", recorder.selection)
            yield
        finally:
            manifest = finish_capture(recorder, self.output / (label + "-manifest.json"))
            assert manifest["captureKind"] == "window-video" and manifest["validation"]["decodeExit"] == 0
            assert manifest["capture"]["status"] == "closed" and manifest["capture"]["exit"] == 0

    def preflight(self):
        self.wait_read(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "EnterClick").lower()
                       == "true", "Login raycast ready")
        with self.video("preflight"):
            time.sleep(.8)
            self.save("entry", json.loads(self.call("MiniwowSessionProbe", "ClickStart")))
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                           "Home runtime and opening widget")
            value = self.record("home")
            assert value["save"]["heroId"] > 0 and value["save"]["recruit"]["regularCount"] >= 0
            time.sleep(1)
            self.return_login("preflight")
            time.sleep(.6)
        self.console("preflight-live-errors")


def run(args, review_type, action):
    verify_original(args.protection)
    review = review_type(args)
    print(review.output, flush=True)
    try:
        review.start()
        action(review)
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        raise
    finally:
        status = review.wait_read(lambda: s if (s := review.cli("run", "status"))["isPlaying"]
                                  == s["isPlayingOrWillChangePlaymode"] else None, "stable editor", 120)
        if status["isPlaying"]:
            review.restore_latest()
        status = review.cli("run", "status")
        if status["isPaused"] and not status["isPlaying"]:
            review.cli("run", "resume")
            status = review.cli("run", "status")
        verify_original(args.protection)
        review.save("final-editor", status)
        review.save("final-console", review.cli("console", "--type", "error", "--count", "100"))
        assert not any(status[key] for key in ("isPaused", "isPlaying", "isPlayingOrWillChangePlaymode"))
        print("Restored and verified typed and complete namespace mirrors", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--protection", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if args.execute:
        assert args.protection
        args.mode = "hero-preflight"
        run(args, HeroReview, HeroReview.preflight)
