"""Independent obtained-page load failure/cancellation on actual committed task transactions.

The task readiness is the existing declared activation fixture; no natural chapter claim.
Only an external one-resource UILoader test gate supplies a declared failure or delay.
"""
import argparse
import hashlib
import json
from pathlib import Path
import time
import traceback
from run_early import EarlyReview, namespace
from s2_runner import check_manifest


class LifecycleReview(EarlyReview):
    def lifecycle(self, label=None):
        value = json.loads(self.call("HeroRewardLifecycleObserver", "Snapshot"))
        if label:
            self.save(label, value)
        return value

    def exercise(self, kind):
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("before independent reward lifecycle input")
        self.install_exact_input()
        baseline = self.state(kind + "-before-claim")
        root = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        assert self.task(60753)["status"] == "Completed"
        self.begin_recording("actual-hero-reward-" + kind)
        self.call("HeroRewardLifecycleObserver", "Arm")
        self.click("TaskClick")
        held = self.wait(lambda: value if (value := self.lifecycle())["heldRequests"] == 1
            and value["rewardLoading"] else None, "actual held obtained-page request", 20)
        self.save(kind + "-actual-committed-load-held", held)
        assert 138 in held["save"]["recruit"]["heroes"]
        assert len(held["save"]["recruit"]["pendingRewards"]) == 1
        if kind == "declared-load-failure":
            self.call("HeroRewardLifecycleObserver", "Release", True)
            failed = self.wait(lambda: value if not (value := self.lifecycle())["rewardLoading"]
                and not value["resourceLoading"] else None, "normal null-resource completion", 20)
            self.save(kind + "-actual-failure-and-retained-transaction", failed)
            assert not failed["rewardPages"] and failed["homeVisible"] > 0
            self.unchanged({"save": held["save"]}, {"save": failed["save"]})
            errors = self.cli("console", "--type", "error", "--count", "100")
            self.save(kind + "-expected-injection-original-play-console", errors)
            assert errors["totalCount"] == errors["returnedCount"] == 1
            assert all(row["message"].splitlines()[0] == "Unable to load UI resource: assets/data/widgets/recruit/uiheroreward.prefab"
                for row in errors["entries"])
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
            self.call("HeroRewardLifecycleObserver", "Resume")
        else:
            self.return_login("real session cancellation while original obtained-page request is held")
            immediate = self.lifecycle(kind + "-immediate-after-real-return")
            assert not immediate["rewardLoading"] and not immediate["rewardPages"]
            self.call("HeroRewardLifecycleObserver", "Release", False)
            delayed = self.wait(lambda: value if not (value := self.lifecycle())["resourceLoading"]
                else None, "actual delayed successful resource completion", 25)
            self.save(kind + "-late-resource-did-not-recreate-page", delayed)
            assert not delayed["rewardPages"] and not delayed["rewardLoading"]
            self.console(kind + "-late-resource-original-play-console")
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "actual Home reentry resumes retained reward", 45)
        resumed = self.wait(lambda: value if (value := self.lifecycle())["rewardPages"] else None,
            "actual retained obtained-page resumes", 25)
        self.save(kind + "-actual-healthy-reopen", resumed)
        self.unchanged({"save": held["save"]}, {"save": resumed["save"]})
        self.capture(kind + "-actual-recovered-hero138")
        self.click("CloseClick")
        self.wait(lambda: not self.lifecycle()["save"]["recruit"]["pendingRewards"],
            "real native acknowledgement clears only pending presentation", 20)
        self.reward_idle(kind + "-ordinary-gold-reward", set(), root["rootChildren"])
        self.console(kind + "-original-play-after-natural-cleanup-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        after = self.lifecycle(kind + "-full-restart-no-regrant")
        assert 138 in after["save"]["recruit"]["heroes"]
        assert not after["save"]["recruit"]["pendingRewards"] and not after["rewardPages"]
        assert after["save"]["items"] == held["save"]["items"]
        assert after["save"]["recruit"]["regularCount"] == baseline["save"]["recruit"]["regularCount"]
        self.console(kind + "-restarted-console")
        self.save(kind + "-scoped-result", {"passed": True, "naturalChapterEvidence": False,
            "transactionActualClaim": 60753, "declaredTaskReadinessFixture": True,
            "externalLoaderInjectionOnly": True, "naturalRewardCleanupObserved": True,
            "fullRestartNoRegrant": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    args = parser.parse_args()
    args.mode = "reward-lifecycle"
    args.stage = 101003
    args.input_kind = "declared-boundary-fixture"
    args.input_origin = "Original R activation138 fixture; actual60753 claim and declared external UILoader failure/delay; no natural chapter/hero-income assertion."
    args.record_video = True
    args.skip_restart = False
    origin = json.loads(args.input.with_suffix(".origin.json").read_text(encoding="utf-8"))
    assert origin["fixtureSha256"] == hashlib.sha256(args.input.read_bytes()).hexdigest()
    session = LifecycleReview(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        setup = session.cli("console", "--type", "error", "--count", "100")
        session.save("preserved-before-business-console", setup)
        if setup["totalCount"]:
            assert setup["totalCount"] == setup["returnedCount"] == 1
            assert all(row["message"].splitlines()[0] == "Unable to load UI resource: assets/data/widgets/recruit/uiheroreward.prefab"
                and "HeroRewardLifecycleObserver/RewardGate" in row["message"] for row in setup["entries"])
            session.call("MiniwowUiAdaptationProbe", "ClearConsole")
        session.console("clean-pre-business-console")
        session.exercise("declared-load-failure")
        session.exercise("actual-return-delayed-success")
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        session.save("original-play-console-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        session.end_recording()
        status = session.wait_read(lambda: session.cli("run", "status"), "stable restoration status", 90)
        if status["isPlaying"] and session.backup is None:
            assert session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true"
            session.backup = json.loads(session.call("MiniwowFirstBattleProbe", "Backup"))
            session.save("setup-only-failure-typed-backup", session.backup)
        if session.backup is not None:
            session.restore_latest()
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "100"))


if __name__ == "__main__":
    main()
