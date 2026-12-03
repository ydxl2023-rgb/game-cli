"""Independent actual opening skip/cancel, native preparation exit and old completed-chapter acceptance."""
from pathlib import Path
import argparse
import contextlib
import json
import time
from run_chapter import ChapterReview, CLIENT


class OpeningReview(ChapterReview):
    @contextlib.contextmanager
    def protected_case(self, label):
        with super().protected_case(label):
            self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))
            self.call("OpeningLifecycleObserver", "Begin")
            try:
                yield
            finally:
                self.save(label + "-native-lifecycle", json.loads(self.call("OpeningLifecycleObserver", "End")))

    def restart(self, label):
        self.save(label + "-before-restart-lifecycle", json.loads(self.call("OpeningLifecycleObserver", "End")))
        after = super().restart(label)
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))
        self.call("OpeningLifecycleObserver", "Begin")
        return after

    def movies(self):
        state = json.loads(self.call("MiniwowChapterProbe", "ObserveMovies"))
        with (self.output / "movies.jsonl").open("a", encoding="utf-8") as log:
            log.write(json.dumps(state) + "\n")
        return state

    def movie(self):
        return next((row for row in self.movies()["movies"] if row["name"].startswith("UIHomeOpening")), None)

    def fresh(self, label):
        self.call("MiniwowPrebattleProbe", "PrepareReplay", str(self.output / (label + "-new-player.json")))
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "natural opening Home")
        self.phase("Movie")

    def cleanup(self, label):
        self.call("MiniwowTaskProbe", "Return")
        self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "return Login")
        def read():
            value = json.loads(self.call("MiniwowOpeningProbe", "CleanupSnapshot"))
            return value if all(value[name] == 0 for name in ("movies", "overlays", "scenes", "runtimes", "textures")) else None
        self.save(label + "-cleanup", self.wait(read, "release opening resources"))
        actual = json.loads(self.call("OpeningLifecycleObserver", "Resources"))
        self.save(label + "-actual-native-resources", actual)
        assert not any(row["exists"] for row in actual["players"]) and actual["liveScreenReferences"] == 0

    def skip_cancel(self):
        with self.protected_case("skip-cancel"):
            self.fresh("skip-cancel")
            first = self.wait(lambda: (row if (row := self.movie()) and row["isPlaying"] and row["frame"] > 0 else None),
                              "actual native frames", timeout=30)
            self.save("skip-cancel-first-frame", first)
            self.capture("skip-cancel-movie")
            self.click("SkipClick")
            paused = self.wait(lambda: (row if (row := self.movie()) and not row["isPlaying"] else None), "actual skip pause")
            assert any(row["name"] == "ConfirmClick" for row in self.state()["buttons"])
            time.sleep(.7)
            later = self.movie()
            paused_music = json.loads(self.call("OpeningLifecycleObserver", "Snapshot"))[-1]
            self.save("skip-cancel-paused", {"before": paused, "after": later})
            self.save("skip-cancel-paused-music", paused_music)
            assert not later["isPlaying"] and abs(later["time"] - paused["time"]) < .15
            assert paused_music["musicPlaying"] is False
            self.click("CancelClick")
            resumed = self.wait(lambda: (row if (row := self.movie()) and row["isPlaying"]
                                         and row["time"] > later["time"] + .1 else None), "native resumed frames")
            self.save("skip-cancel-resumed", resumed)
            resumed_music = json.loads(self.call("OpeningLifecycleObserver", "Snapshot"))[-1]
            self.save("skip-cancel-resumed-music", resumed_music)
            assert resumed_music["musicPlaying"] is True and resumed_music["musicSamples"] > paused_music["musicSamples"]
            self.click("SkipClick")
            self.click("ConfirmClick")
            intro = self.phase("Introduction")
            first_task = next(row for row in intro["tasks"] if row["id"] == 60001)
            assert first_task["status"] == "Active" and first_task["progress"] == 0
            self.cleanup("skip-cancel")

    def native_boundary(self, requested):
        label = "prepare-" + requested.lower()
        with self.protected_case(label):
            self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))
            self.call("OpeningBoundaryObserver", "Arm", requested)
            try:
                self.call("MiniwowPrebattleProbe", "PrepareReplay", str(self.output / (label + "-new-player.json")))
                self.call("MiniwowSessionProbe", "ClickStart")
                def read():
                    value = json.loads(self.call("OpeningBoundaryObserver", "Snapshot"))
                    return value if value["applied"] or value["missed"] else None
                boundary = self.wait(read, "real native preparation boundary", timeout=60)
                self.save(label + "-boundary", boundary)
                if boundary["missed"]:
                    # No delayed/fake preparation or synthetic error is introduced to manufacture coverage.
                    self.save(label + "-result", {"status": "incomplete", "reason": "Native preparation finished before an actual input window was observed."})
                    return
                assert any(not frame["isPrepared"] for frame in boundary["frames"])
                if requested == "Return":
                    self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "preparation exit Login")
                    self.wait(lambda: all(value == 0 for value in json.loads(self.call("MiniwowOpeningProbe", "CleanupSnapshot")).values()),
                              "preparation-exit resources released")
                    time.sleep(.8)
                    self.save(label + "-late-callbacks", self.movies())
                    assert not self.movies()["movies"]
                    actual = json.loads(self.call("OpeningLifecycleObserver", "Resources"))
                    self.save(label + "-actual-native-resources", actual)
                    assert not any(row["exists"] for row in actual["players"]) and actual["liveScreenReferences"] == 0
                else:
                    prepared = self.wait(lambda: (row if (row := self.movie()) and row["isPrepared"] else None), "native prepare complete")
                    time.sleep(.6)
                    after = self.movie()
                    self.save(label + "-prepared-paused", {"prepared": prepared, "later": after})
                    assert not after["isPlaying"] and abs(after["time"] - prepared["time"]) < .15
                    assert any(row["name"] == "ConfirmClick" for row in self.state()["buttons"])
                    self.click("CancelClick")
                    self.wait(lambda: (row if (row := self.movie()) and row["isPlaying"] and row["frame"] > 0 else None),
                              "preparation-skip cancellation resumes real video")
                    self.click("SkipClick")
                    self.click("ConfirmClick")
                    self.phase("Introduction")
                    self.cleanup(label)
                self.save(label + "-result", {"status": "passed"})
            finally:
                self.save(label + "-observer-end", json.loads(self.call("OpeningBoundaryObserver", "End")))

    def completed_old_chapter(self):
        with self.protected_case("old-completed-chapter"):
            # Use the retained actual old current-user checkpoint, not a hand-authored replacement.
            before = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
            village = json.loads(before["home.homeentity.village"])
            tasks = json.loads(before["task.taskcollectionentity.chapterid"])
            assert tasks["chapterId"] == 1 and all(row["status"] == 2 for row in tasks["tasks"])
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "old completed chapter Home")
            after = self.state("old-completed-chapter-loaded")
            assert after["chapter"] == 2 and after["tracked"] == 60212
            assert after["save"]["items"] == village["items"]
            assert after["save"]["receipts"] == village["receipts"]
            assert not any(row["isPlaying"] for row in self.movies()["movies"])
            self.probe("RepeatClaim")
            assert self.state()["save"]["items"] == village["items"]
            loaded = self.restart("old-completed-chapter-second-login")
            assert loaded["chapter"] == 2 and loaded["save"]["items"] == village["items"]
            self.cleanup("old-completed-chapter")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--protection", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--observer", type=Path, required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Preparation only; execute after explicit frozen reviewer handoff.")
    review = OpeningReview(args)
    review.skip_cancel()
    review.native_boundary("Skip")
    review.native_boundary("Return")
    review.completed_old_chapter()
    review.save("scoped-result", {"completed": True, "wholeAcceptanceComplete": False,
                                   "note": "Read per-boundary status; missed real preparation windows remain incomplete."})


if __name__ == "__main__":
    main()
