"""Read-only receipt composition plus real UI acknowledgement/movie completion for dual-pending priority.

Both inputs are explicitly declared composite fixtures, never natural chapter evidence.
"""
import argparse
import hashlib
import json
from pathlib import Path
import traceback
from run_reward_lifecycle import LifecycleReview
from run_early import namespace
from s2_runner import check_manifest, wait_button


class PriorityReview(LifecycleReview):
    def priority(self, kind):
        source = self.arguments.input_directory / (kind + ".json")
        origin = json.loads(source.with_suffix(".origin.json").read_text(encoding="utf-8"))
        assert origin["fixtureSha256"] == hashlib.sha256(source.read_bytes()).hexdigest()
        self.arguments.input = source
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("before declared dual-pending " + kind)
        self.install_exact_input()
        self.begin_recording("actual-paid-" + kind + "-before-activation-queue")
        before = self.lifecycle(kind + "-actual-paid-owner-before-reward")
        root = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        assert len(before["save"]["recruit"]["pendingRewards"]) == 1
        assert not before["rewardPages"]
        if kind == "call":
            assert before["save"]["recruit"]["pendingCall"] != 0 and before["callPages"] == 1
            wait_button(self, "ResultCloseClick", 40)
            self.capture("dual-call-actual-paid-result-priority")
            self.click("ResultCloseClick")
            acknowledged = self.lifecycle("call-actual-paid-result-acknowledged")
            assert acknowledged["save"]["recruit"]["pendingCall"] == 0
            assert acknowledged["save"]["items"] == before["save"]["items"]
            assert acknowledged["save"]["recruit"]["callReceipts"] == before["save"]["recruit"]["callReceipts"]
            self.click("CloseClick")
        else:
            assert before["save"]["recruit"]["pendingHorn"] == 60112
            assert self.task(60112)["status"] == "Active" and 60112 not in before["save"]["receipts"]
            self.save("horn-actual-unclaimed-task-before-natural-movie", self.task(60112))

            def movie_finished():
                self.observe()
                current = self.lifecycle()
                return current if current["save"]["recruit"]["pendingHorn"] == 0 else None

            completed = self.wait(movie_finished, "original paid horn movie natural completion", 65)
            self.save("horn-actual-natural-completion-and-auto-claim", completed)
            self.wait(lambda: self.task(60112)["status"] == "Claimed", "original AutoClaim60112 event queue", 20)
            self.save("horn-actual-task-auto-claimed", self.task(60112))
        shown = self.wait(lambda: value if (value := self.lifecycle())["rewardPages"] else None,
            "same-Play activation queue after paid owner finishes", 25)
        self.save(kind + "-same-play-original-activation-page", shown)
        assert shown["save"]["recruit"]["pendingRewards"] == before["save"]["recruit"]["pendingRewards"]
        assert shown["save"]["recruit"]["regularCount"] == before["save"]["recruit"]["regularCount"]
        self.capture("dual-" + kind + "-actual-activation-after-paid-owner")
        self.click("CloseClick")
        self.wait(lambda: not self.lifecycle()["save"]["recruit"]["pendingRewards"],
            "actual activation acknowledgement after priority", 20)
        self.reward_idle(kind + "-priority-original-rewards-natural-cleanup", set(), root["rootChildren"])
        self.end_recording()
        self.console(kind + "-same-play-priority-and-acknowledgement-console")
        self.full_restart()
        self.load_observer()
        final = self.lifecycle(kind + "-priority-complete-restart")
        assert not final["rewardPages"] and not final["save"]["recruit"]["pendingRewards"]
        assert final["save"]["recruit"]["pendingCall"] == final["save"]["recruit"]["pendingHorn"] == 0
        self.console(kind + "-priority-restarted-console")
        self.save(kind + "-priority-scoped-result", {"passed": True, "naturalChapterEvidence": False,
            "declaredCompositeInput": True, "paidReceiptSourcesRetained": True,
            "actualSamePlayPaidOwnerBeforeActivation": True, "actualFullRestartNoRegrant": True,
            "hornTaskInitiallyActiveAndUnclaimed": kind == "horn"})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input-directory"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--kind", nargs="+", choices=["call", "horn"], default=["call", "horn"])
    args = parser.parse_args()
    args.mode = "reward-priority"
    args.stage = 101003
    args.input_kind = "declared-boundary-fixture"
    args.input_origin = "Explicit dual-pending composite; actual independently retained paid receipt fields and activation queue; no natural acquisition/chapter claim."
    args.record_video = True
    args.skip_restart = False
    session = PriorityReview(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        session.console("priority-clean-pre-business-console")
        for kind in args.kind:
            session.priority(kind)
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        session.save("original-play-console-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        session.end_recording()
        if session.backup is not None:
            session.restore_latest()
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "100"))


if __name__ == "__main__":
    main()
