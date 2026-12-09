"""Declared settlement and restored-chapter boundaries; never count these inputs as natural progress."""
import argparse
import base64
import copy
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

from run_natural import Review, ROOT, INPUT_SHA, namespace
from s2_runner import check_manifest


class Boundaries(Review):
    def restored_user_chapter(self):
        record = json.loads(self.arguments.protection.read_text(encoding="utf-8"))
        original = json.loads(Path(record["archive"]).read_text(encoding="utf-8"))["values"]
        typed = {name.rsplit("_h", 1)[0]: base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8")
            for name, row in original.items() if row.get("present") and row["type"] == 3}
        tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
        before = json.loads(typed["home.homeentity.village"])
        self.save("C07-original-user-archived-chapter3-receipts", tasks)
        assert tasks["chapterId"] == 3
        assert all(next(row for row in tasks["tasks"] if row["id"] == task)["status"] == 2
            for task in [60321, 60325, 60327, 60329])
        current = self.state("C07-unchanged-original-user-chapter3-restored-to4")
        assert self.chapter()["chapter"] == 4 and self.chapter()["tracked"] == 60432
        for field in ["items", "receipts", "settlementLevel", "recruit", "deployment", "passedStages", "fightReceipts", "lastFight"]:
            assert before.get(field) == current["save"].get(field), field
        self.console("C07-restored-claimed3-no-extra-reward-console")

    def load(self, path, label):
        self.end_recording()
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "Login before exact supplied boundary input", 45)
        self.save(label + "-input-provenance", {"path": str(path.resolve()),
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "notLatestUserRestore": True, "notNaturalChapterEvidence": True})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(path.resolve()))
        self.full_restart()
        self.load_observer()
        self.console(label + "-opening-console")
        return self.state(label + "-actually-loaded")

    def fixture(self, source, label, changes):
        raw = json.loads(source.read_text(encoding="utf-8-sig"))
        village = json.loads(raw["home.homeentity.village"])
        tasks = json.loads(raw["task.taskcollectionentity.chapterid"])
        before_village, before_tasks = copy.deepcopy(village), copy.deepcopy(tasks)
        if "gold" in changes:
            village["items"]["70001"] = changes["gold"]
        if "level" in changes:
            village["settlementLevel"] = changes["level"]
        if "unclaimed60220" in changes:
            next(row for row in tasks["tasks"] if row["id"] == 60220)["status"] = 1
        if "passed101003" in changes:
            village["passedStages"] = sorted(set(village["passedStages"]) | {101003})
        if "gathered101003" in changes:
            village.setdefault("assemblies", {})["101003"] = ["declared-rule-only-assembly-without-victory"]
        raw["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
        raw["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
        path = self.output / (label + "-declared-rule-fixture.json")
        path.write_text(json.dumps(raw, ensure_ascii=False, indent=2), encoding="utf-8")
        self.save(label + "-explicit-fixture-differences", {"source": str(source.resolve()),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(), "changes": changes,
            "villageBefore": before_village, "villageAfter": village,
            "tasksBefore": before_tasks, "tasksAfter": tasks,
            "declaration": "Only isolated rule boundary; no101003 battle, chapter5, or natural level3 acquisition claimed."})
        return path

    def open_settlement(self, label):
        self.click("LeaderPlate")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "actual settlement popup", 20)
        self.chapter(label + "-actual-ui")
        self.capture(label + "-actual-popup")

    def reject(self, path, label, eligible):
        self.load(path, label)
        self.begin_recording(label)
        self.open_settlement(label)
        assert self.chapter()["eligible"] == eligible
        before = self.state(label + "-before-real-click")
        self.click("UpgradeClick")
        self.unchanged(before, self.state(label + "-after-real-click"))
        self.chapter(label + "-feedback")
        self.call("ChapterReviewObserver", "UpgradeIntent")
        self.unchanged(before, self.state(label + "-direct-intent-also-refused"))
        self.click("CloseClick")
        self.console(label + "-original-play-console")
        self.end_recording()

    def exact_success(self, path, label, level, cost, capacity):
        self.load(path, label)
        self.begin_recording(label)
        self.open_settlement(label)
        before = self.state(label + "-before-real-click")
        assert self.chapter()["eligible"]
        self.click("UpgradeClick")
        self.wait(lambda: len(self.chapter()["pages"]) == 2, "success result owned with main popup", 20)
        after = self.state(label + "-after-real-success")
        assert after["save"]["settlementLevel"] == level
        assert after["save"]["items"]["70001"] == before["save"]["items"]["70001"] - cost
        assert self.chapter(label + "-success-rule-and-ui")["capacity"] == capacity
        self.wait_result_entry(label)
        self.capture(label + "-original-result")
        order = [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]
        if level == 3:
            order = list(reversed(order)) + [(1920, True)]
        for index, (height, safe) in enumerate(order):
            self.end_recording()
            self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            self.wait(lambda: self.chapter()["height"] == height, "actual settlement target geometry", 20)
            segment = label + "-geometry-" + str(height) + ("-safe" if safe else "-full") + "-step" + str(index)
            self.begin_recording(segment)
            geometry = self.chapter(segment)
            assert len(geometry["pages"]) == 2
            if height in [1920, 2400]:
                self.capture(segment)
        self.click("ResultCloseClick")
        self.assert_original_boss_condition(label + "-next-level-original-condition", 101003 if level == 2 else 101004)
        self.call("ChapterReviewObserver", "UpgradeIntent")
        self.unchanged(after, self.state(label + "-duplicate-next-gate-no-cost"))
        self.click("CloseClick")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        self.unchanged(after, self.state(label + "-full-stop-play-persisted"))
        assert self.chapter()["capacity"] == capacity
        self.console(label + "-restarted-console")

    def rule_cases(self, source):
        self.load(source, "V02-cancel-and-reopen")
        self.begin_recording("V02-cancel-and-reopen")
        self.open_settlement("V02-cancel")
        before = self.state("V02-cancel-before-close")
        self.click("CloseClick")
        self.wait(lambda: not self.chapter()["pages"], "normal cancel closes original page", 15)
        self.unchanged(before, self.state("V02-cancel-after-close-no-charge"))
        self.open_settlement("V02-reopened")
        self.unchanged(before, self.state("V02-reopen-no-upgrade-or-duplicate"))
        self.click("CloseClick")
        self.end_recording()
        for label, changes, eligible in [
            ("V02-prerequisite60220Completed-notClaimed", {"unclaimed60220": True}, False),
            ("V02-gold1099", {"gold": 1099}, True),
            ("V03-only101001-no101003-rule-fixture", {"level": 2, "gold": 3000}, False),
            ("V03-gathered101003-without-victory", {"level": 2, "gold": 3000, "gathered101003": True}, False),
            ("V03-passed101003-gold2999", {"level": 2, "gold": 2999, "passed101003": True}, True)
        ]:
            self.reject(self.fixture(source, label, changes), label, eligible)

    def cases(self):
        source = self.arguments.input
        assert hashlib.sha256(source.read_bytes()).hexdigest() == INPUT_SHA
        if self.arguments.scope == "all":
            self.rule_cases(source)
        if self.arguments.scope != "level3-ui":
            self.exact_success(self.fixture(source, "V02-exact1100", {"gold": 1100}),
                "V02-exact1100", 2, 1100, 6)
        self.exact_success(self.fixture(source, "V03-exact3000-passed101003",
            {"level": 2, "gold": 3000, "passed101003": True}), "V03-exact3000-passed101003", 3, 3000, 7)
        detached = json.loads(self.call("ChapterReviewObserver", "DetachedCapacityBoundary"))
        self.save("V04-detached-six-seventh-capacity-boundary", detached)
        assert detached["six"] == "Unchanged" and detached["seven"] == "Capacity" and detached["capacity"] == 6
        assert detached["before"] == detached["after"]
        lifecycle_cases = [] if self.arguments.scope == "level3-ui" else [
            (False, "U01-main-loading-return"), (True, "U01-result-loading-return")]
        for upgrade, label in lifecycle_cases:
            path = self.fixture(source, label, {"gold": 1100})
            self.load(path, label)
            self.begin_recording(label)
            if upgrade:
                self.open_settlement(label)
            self.save(label + "-actual-request-return", json.loads(self.call("ChapterReviewObserver", "RequestAndReturn", upgrade)))
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "normal return Login", 45)
            self.wait(lambda: not (value := json.loads(self.call("ChapterReviewObserver", "Lifecycle")))["pages"]
                and not value["loading"], "owned settlement windows and pending loads released", 30)
            self.save(label + "-late-windows-absent", json.loads(self.call("ChapterReviewObserver", "Lifecycle")))
            self.console(label + "-returned-original-play-console")
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home after lifecycle return", 45)
            current = self.state(label + "-Home-recovered")
            assert current["save"]["settlementLevel"] == (2 if upgrade else 1)
            assert current["save"]["items"]["70001"] == (0 if upgrade else 1100)
            assert self.state()["input"]
            self.end_recording()
        self.save("boundary-runtime-result", {"passed": True, "notFullAcceptanceVerdict": True,
            "scope": self.arguments.scope,
            "level3Scope": "Declared passed101003/gold fixture only; no natural101003/chapter5 achievement",
            "fixturesNeverReplaceFinalNaturalChapterEvidence": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--run", action="store_true")
    parser.add_argument("--scope", choices=["all", "ui-lifecycle", "level3-ui"], default="all")
    args = parser.parse_args()
    args.mode = "chapter3-rules-boundaries"
    args.input_kind = "declared-boundary-fixture"
    if not args.run:
        print(json.dumps({"candidate": check_manifest(args.manifest), "scope": "Offline preflight only"}))
        return
    session = Boundaries(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        session.call("MiniwowSessionProbe", "ClickStart")
        session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home ready", 45)
        session.load_observer()
        session.restored_user_chapter()
        session.cases()
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.save("original-play-error-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
        except Exception:
            pass
        raise
    finally:
        session.end_recording()
        status = session.wait_read(lambda: session.cli("run", "status"), "stable protected-finally status", 90)
        if status["isPlaying"]:
            session.finish()
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("full-namespace-after", namespace())
        session.save("after-stop-console", session.wait_read(lambda: session.cli("console", "--type", "error", "--count", "100"),
            "stable post-stop Console", 45))


if __name__ == "__main__":
    main()
