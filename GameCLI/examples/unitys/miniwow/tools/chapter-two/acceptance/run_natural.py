"""Independent first-chapter-to-second-chapter acceptance; execute only after frozen reviewer handoff."""
from pathlib import Path
import argparse
import hashlib
import json
import sys
import subprocess
import time


ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/chapter-one-closeout/acceptance"))
from run_chapter import ChapterReview, ORDER


SECOND = [60212, 60217, 60218, 60219, 60220]


class SecondChapterReview(ChapterReview):
    def __init__(self, args):
        assert args.protection.resolve() == (CLIENT / "Library/GameCLI/ChapterTwo/active-protection.json").resolve()
        super().__init__(args)
        for path in [*HERE.glob("*.py"), *HERE.glob("*.cs")]:
            (self.output / "runner-source-at-start" / path.name).write_bytes(path.read_bytes())

    def prepare_game_view(self):
        super().prepare_game_view()
        if self.args.observer:
            self.wait_read(lambda: self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve())),
                           "read-only external observation assembly available", timeout=30)

    def restore_visible_editor(self, label):
        super().restore_visible_editor(label)
        if getattr(self.args, "native_foreground", False):
            source = HERE / "ensure-editor-foreground.ps1"
            result = subprocess.run(["pwsh.exe", "-File", str(source), "-Output",
                str(self.output / (label + "-native-window.json"))], capture_output=True, text=True,
                encoding="utf-8", timeout=30)
            self.save(label + "-native-window-command", {"exit": result.returncode,
                      "stdout": result.stdout, "stderr": result.stderr})
            assert result.returncode == 0, result.stderr

    def visual(self, label):
        if label == "first-call-result":
            self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "ResultCloseClick").lower() == "true",
                      "actual saved result after original Calling presentation", timeout=30)
        self.save(label + "-native", json.loads(self.call("ChapterTwoObserver", "Snapshot")))
        self.save(label + "-source-graphics", json.loads(self.call("MiniwowIncomeRecruitProbe", "Observe")))
        self.capture(label)

    def phase(self, expected, timeout=90):
        if expected == "Introduction" and getattr(self.args, "skip_opening", False):
            self.click("SkipClick")
            confirm = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            assert confirm["opening"]["confirmVisible"]
            self.save("actual-opening-skip-confirmation", confirm)
            self.capture("actual-opening-skip-confirmation")
            self.click("ConfirmClick")
        try:
            return super().phase(expected, timeout)
        except BaseException:
            self.save("failed-phase-" + expected + "-native-ui",
                      json.loads(self.call("ChapterTwoObserver", "Snapshot")))
            raise

    def fracture(self):
        self.wait(lambda: (value if (value := json.loads(self.call("ChapterTwoObserver", "Snapshot")))["whistle"]
                  and value["whistle"]["elapsed"] >= value["whistle"]["inputDelay"] else None),
                  "source whistle input delay elapsed")
        self.click("FractureClick")
        accepted = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
        assert accepted["whistle"]["fracturing"], accepted["whistle"]
        self.save("actual-whistle-fracture-accepted-" + str(time.monotonic_ns()), accepted)

    def checkpoint(self, label):
        state = self.state(label)
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save(label + "-preferences", preferences)
        self.save(label + "-origin", {"kind": "actual natural progression checkpoint", "injected": False,
                  "candidateSha256": self.args.manifest_sha})
        return state

    def names(self):
        return {button["name"] for button in self.state()["buttons"] if button["interactable"]}

    def console_zero(self, label):
        console = self.cli("console", "--type", "error", "--count", "100")
        self.save(label + "-console", console)
        assert console["totalCount"] == 0, console

    def restart(self, label):
        self.console_zero(label + "-before-stop")
        result = super().restart(label)
        self.console_zero(label + "-after-restart")
        return result

    def second_claim(self, task_id):
        before = self.completed(task_id)
        gold = before["save"]["items"]["70001"]
        self.checkpoint("completed-" + str(task_id))
        after = self.restart("second-completed-" + str(task_id))
        assert after["save"]["items"] == before["save"]["items"]
        self.close_page()
        self.click("TaskClick")
        self.wait(lambda: any(task["id"] == task_id and task["status"] == "Claimed"
                             for task in self.state()["tasks"]), "actual second-chapter receipt " + str(task_id))
        result = self.state("claimed-" + str(task_id))
        expected = 2000 if task_id == 60220 else 10
        assert result["save"]["items"]["70001"] == gold + expected
        return result

    def second_conversation(self, task_id, following=None):
        self.task(task_id)
        self.click("TaskClick")
        until = time.monotonic() + 90
        while time.monotonic() < until:
            state = self.state()
            if task_id == 60218 and "FractureClick" in self.names():
                return state
            if task_id == 60219 and "DrawClick" in self.names():
                self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "DrawClick").lower() == "true",
                          "source summon-door mask released", timeout=30)
                return self.state()
            if state["tracked"] == task_id and state["status"] == "Completed":
                return state
            if following is not None and state["tracked"] == following:
                return state
            for name in ("ContinueClick", "BrotherClick", "HornClick", "RecruitClick", "RecruitCloseClick"):
                if self.press(name):
                    break
            time.sleep(.35)
        raise RuntimeError("Second-chapter original dialogue did not complete: " + str(task_id))

    def second_route(self):
        initial = self.checkpoint("second-initial-natural")
        assert initial["chapter"] == 2 and initial["tracked"] == 60212
        assert all(any(task["id"] == expected and task["status"] == "Claimed"
                       for task in initial["tasks"]) for expected in ORDER)
        initial_save = initial["save"]
        initial_gold = initial_save["items"]["70001"]
        initial_whistles = initial_save["items"].get("81001", 0)
        old_receipts = set(initial_save["receipts"])
        old_heroes = set(initial_save["recruit"]["heroes"])
        assert initial_save["recruit"].get("regularCount", 0) == 0

        if initial["status"] != "Completed":
            self.click("TaskClick")
        income = self.completed(60212)
        self.checkpoint("hospital-collected-before-task-reward")
        collected = income["save"]["items"]["70001"] - initial_gold
        assert collected == initial_save["hospitalRevenue"]
        assert income["save"]["hospitalRevenue"] == 0
        assert income["save"]["hospitalCollections"] >= 1
        self.visual("hospital-real-income")
        self.second_claim(60212)

        self.second_conversation(60217)
        self.visual("brother-completed")
        self.second_claim(60217)

        self.second_conversation(60218)
        self.checkpoint("whistle-idle-pending")
        self.visual("whistle-original-idle")
        before_whistle = self.state()["save"]["items"]
        self.fracture()
        self.visual("whistle-original-sui")
        pending = self.restart("whistle-sui-interrupted")
        assert pending["save"]["items"] == before_whistle
        self.wait(lambda: "FractureClick" in self.names(), "restored original pending whistle")
        self.fracture()
        self.task(60219)
        self.checkpoint("whistle-auto-claimed")
        after_whistle = self.state()
        assert after_whistle["save"]["items"].get("81001", 0) == initial_whistles + 1

        self.second_conversation(60219)
        self.checkpoint("first-call-unpaid")
        self.visual("first-call-original-candidates")
        self.save("first-call-detached-boundaries", json.loads(self.call("MiniwowIncomeRecruitProbe", "CheckFirstCallCandidates")))
        before = self.state()
        self.click("DrawClick")
        called = self.completed(60219)
        self.checkpoint("first-call-committed-unacknowledged")
        assert called["save"]["recruit"]["regularCount"] == 1
        assert called["save"]["recruit"]["pendingCall"] == 139
        assert set(called["save"]["recruit"]["heroes"]) == old_heroes | {139}
        assert called["save"]["items"]["81001"] == before["save"]["items"]["81001"] - 1
        self.wait(lambda: json.loads(self.call("MiniwowIncomeRecruitProbe", "Observe"))["resultSprite"],
                  "real source first-call result sprite loaded", timeout=30)
        self.visual("first-call-result")
        restored = self.restart("first-call-result-unacknowledged")
        assert restored["save"]["items"] == called["save"]["items"]
        assert restored["save"]["recruit"] == called["save"]["recruit"]
        self.wait(lambda: "ResultCloseClick" in self.names(), "restored first-call result")
        self.click("ResultCloseClick")
        self.second_claim(60219)

        self.task(60220)
        self.click("MapClick")
        self.click("StageClick")
        self.click("OldRoadClick")
        self.visual("old-road-selected")
        self.checkpoint("old-road-before-gather")
        self.click("GatherClick")
        assembled = self.completed(60220)
        self.checkpoint("old-road-valid-assembly-unclaimed")
        assert len(assembled["save"]["assemblies"]["101002"]) == 1
        assert 101002 not in assembled["save"]["passedStages"]
        assert assembled["save"]["lastFight"] == initial_save["lastFight"]
        self.visual("old-road-original-assembly")
        before_swap = json.loads(self.call("MiniwowIncomeRecruitProbe", "ObserveAssembly"))
        self.click("Member0")
        self.click("HeroSwap")
        after_swap = self.wait(lambda: (value if (value := json.loads(self.call(
            "MiniwowIncomeRecruitProbe", "ObserveAssembly")))["remaining"] == before_swap["remaining"] - 1 else None),
            "actual old-road exchange and action spending", timeout=30)
        assert before_swap["attemptId"] == after_swap["attemptId"]
        assert before_swap["heroes"] != after_swap["heroes"]
        assert after_swap["stageId"] == 101002 and after_swap["rooms"] == 0 and after_swap["noBattleInputs"]
        self.save("actual-old-road-exchange", {"before": before_swap, "after": after_swap})
        self.visual("old-road-exchanged")
        restored = self.restart("old-road-assembly-unclaimed")
        assert restored["save"]["assemblies"] == assembled["save"]["assemblies"]
        assert restored["save"]["items"] == assembled["save"]["items"]
        self.second_claim(60220)

        final = self.task(60321)
        self.checkpoint("third-chapter-boundary")
        assert final["chapter"] == 3
        assert 101002 not in final["save"]["passedStages"]
        assert old_receipts <= set(final["save"]["receipts"])
        assert final["save"]["items"]["70001"] == initial_gold + collected + 2040
        assert final["save"]["items"]["81001"] == initial_whistles
        assert all(any(task["id"] == expected and task["status"] == "Claimed"
                       for task in final["tasks"]) for expected in SECOND)
        repeated = json.loads(self.call("ChapterTwoBoundaryDriver", "DuplicateSecondClaims"))
        self.save("duplicate-five-second-reward-requests", repeated)
        assert repeated["before"] == repeated["after"], "A repeated second-chapter reward request changed the ledger."
        loaded = self.restart("third-chapter-boundary")
        assert loaded["chapter"] == 3 and loaded["tracked"] == 60321
        assert loaded["save"]["items"] == final["save"]["items"]
        self.visual("third-chapter-boundary-restored")
        self.save("second-economy-audit", {"passed": True, "startingGold": initial_gold,
                  "hospitalCollection": collected, "taskGold": 2040, "taskWhistles": 1,
                  "callWhistles": -1, "endingGold": final["save"]["items"]["70001"],
                  "endingWhistles": final["save"]["items"]["81001"]})

    def route(self):
        if self.args.from_fixture:
            raw = self.args.from_fixture.read_bytes()
            self.save("legacy-fixture-source", {"path": str(self.args.from_fixture.resolve()),
                      "sha256": hashlib.sha256(raw).hexdigest(), "kind": "retained actual first-chapter completion"})
            self.call("MiniwowPrebattleProbe", "RestoreUser", str(self.args.from_fixture.resolve()))
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "legacy Home continuation")
        else:
            super().route()
        self.second_route()

    def scenario(self):
        super().scenario()
        self.console_zero("final-after-stop")
        self.save("scoped-result", {"passed": True,
                  "scope": "independent natural first-and-second chapters" if not self.args.from_fixture
                           else "independent retained-first-chapter continuation",
                  "wholeAcceptanceComplete": False, "finalTask": 60321,
                  "currentUserProtection": str(self.args.protection)})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--from-fixture", type=Path)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--native-foreground", action="store_true")
    parser.add_argument("--skip-opening", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Prepared only: explicit frozen reviewer handoff is required before execution.")
    SecondChapterReview(args).scenario()


if __name__ == "__main__":
    main()
