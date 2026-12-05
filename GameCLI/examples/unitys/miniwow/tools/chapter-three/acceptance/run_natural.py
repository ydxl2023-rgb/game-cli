"""Independent third-chapter route using existing protected sessions and rendered-frame recording.

Run only after M explicitly transfers the shared Unity lease with a frozen candidate.
The sole input is the retained natural end-of-chapter-two bytes. No gameplay fields
are edited, no random seed is selected, and no arrival or animation is fabricated.
"""
import argparse
import base64
import hashlib
import json
import re
from pathlib import Path
import subprocess
import sys
import time
import traceback
import winreg

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/multi-party-battle/acceptance"))
from run_natural_i01 import NaturalSession
from s2_runner import check_manifest, open_recruit, assert_draw, reveal_and_acknowledge

INPUT_SHA = "636ce654f95e19e3d3ee5ac0c0f942cdfbbc80bf45fcb6e6fec76f92e73a6ba1"


def namespace():
    result = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Unity\UnityEditor\GameCLI\Miniwow") as key:
        for index in range(winreg.QueryInfoKey(key)[1]):
            name, value, kind = winreg.EnumValue(key, index)
            result[name] = {"type": kind, "value": base64.b64encode(value).decode() if isinstance(value, bytes) else value}
    return result


class Review(NaturalSession):
    def full_restart(self):
        self.cli("run", "stop")
        self.wait_read(lambda: not (state := self.cli("run", "status"))["isPlaying"]
            and not state["isPlayingOrWillChangePlaymode"], "full Stop complete", 30)
        self.cli("run", "play")
        retries = []

        def viewport():
            try:
                self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
                return True
            except RuntimeError as error:
                message = str(error)
                if not any(text in message for text in ["The operation was canceled", "A task was canceled",
                    "unauthorized", "Missing or invalid token", "The pipe closed before a complete frame was read"]):
                    raise
                retries.append({"time": time.monotonic(), "error": message,
                    "scope": "Idempotent viewport environment restoration during actual Editor domain transition only"})
                return None

        self.wait(viewport, "viewport bridge stable after actual Editor domain transition", 90)
        self.save("restart-viewport-environment-" + str(time.monotonic_ns()), retries)
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "Login ready after full restart", 45)
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
            "Home ready after full restart", 45)

    def load_observer(self):
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))

    def chapter(self, label=None):
        value = json.loads(self.call("ChapterReviewObserver", "Snapshot"))
        if label:
            self.save(label, value)
        return value

    def plain(self, label=None):
        value = json.loads(self.call("MiniwowChapterProbe", "Observe"))
        if label:
            self.save(label, value)
        return value

    def task(self, task_id, value=None):
        return next(row for row in (value or self.state())["tasks"] if row["id"] == task_id)

    def console(self, label):
        value = self.cli("console", "--type", "error", "--count", "100")
        self.save(label, value)
        assert value["totalCount"] == 0, "Preserve original-Play errors before teardown."

    def latest_archive_compatibility(self):
        record = json.loads(self.arguments.protection.read_text(encoding="utf-8"))
        native = json.loads(Path(record["archive"]).read_text(encoding="utf-8"))["values"]
        typed = {name.rsplit("_h", 1)[0]: base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8")
            for name, row in native.items() if row.get("present") and row["type"] == 3}
        before = json.loads(typed["home.homeentity.village"])
        archived_tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
        self.save("C07-latest-original-chapter3-archive", archived_tasks)
        assert archived_tasks["chapterId"] == 3
        assert all(next(row for row in archived_tasks["tasks"] if row["id"] == task)["status"] == 2
            for task in [60321, 60325, 60327, 60329])
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
            "original user archive Home for independent migration and old-report check", 45)
        self.load_observer()
        current = self.state("C07-S01-latest-original-recovered-without-grant")
        self.assert_page_ledger_unchanged(before, current["save"], "C07-S01-original-passive-change-audit")
        for field in ["items", "receipts", "settlementLevel", "recruit", "deployment", "passedStages", "fightReceipts", "lastFight"]:
            assert before.get(field) == current["save"].get(field), field
        assert self.chapter()["chapter"] == 4 and self.chapter()["tracked"] == 60432
        contract = json.loads(self.call("ChapterReviewObserver", "SerializationContract"))
        self.save("S01-distinct-actions-and-whole-report-roundtrip", contract)
        assert contract["actionRoundTripEqual"] and contract["fullReportCaptureEqual"]
        self.console("C07-S01-current-original-archive-console")
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "normal Login before untouched natural60321 bytes", 45)

    def reward_idle(self, label, expected_ids, expected_children):
        seen = set()
        trace = []
        ownership = []

        def idle():
            value = self.parsed("TaskRewardPresentation")
            trace.append(value)
            detail = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
            ownership.append({key: detail.get(key) for key in ["exists", "instance", "playback", "queue", "tracked", "rootChildren"]})
            for page in value:
                sources = {image["source"] for instance in page["instances"] for image in instance["images"]}
                seen.update(row["id"] for row in page["bindings"] if row["source"] in sources)
            ready = (value and all(not page["playing"] and not page["pending"]
                and not page["instances"] for page in value) and detail.get("exists")
                and not detail["playback"] and detail["queue"] == 0 and detail["tracked"] == 0
                and detail["rootChildren"] == expected_children)
            return value if ready else None

        result = self.wait(idle, "natural reward queue and instances clear", 20)
        self.save(label + "-reward-trace", trace)
        self.save(label + "-reward-root-ownership-and-natural-destruction", ownership)
        self.save(label + "-reward-idle", result)
        assert set(expected_ids) <= seen, (expected_ids, seen)
        self.console(label + "-same-play-console-immediately-after-idle")

    def unchanged(self, before, after):
        for field in ["items", "receipts", "settlementLevel", "recruit", "blacksmith",
                      "heroGold", "heroGoldById", "deployment", "passedStages", "fightReceipts"]:
            assert before["save"].get(field) == after["save"].get(field), field

    def wait_result_entry(self, label):
        trace = []

        def complete():
            current = self.chapter()
            trace.append(current)
            pages = [page for page in current["pages"] if page["type"] == "UIHomeSettlementUpgrade"]
            if not pages:
                return None
            roots = [animator for animator in pages[0]["animators"] if animator["root"]]
            return current if roots and all(animator["isOpen"] and not animator["loop"]
                and animator["normalizedTime"] >= 1 for animator in roots) else None

        result = self.wait(complete, "original single Open entry naturally finishes, decorations may loop", 20)
        self.save(label + "-natural-entry-scalar-trace", trace)
        self.save(label + "-natural-entry-completed", result)
        self.console(label + "-same-play-after-natural-entry")
        return result

    def assert_original_boss_condition(self, label, boss_id):
        source = next(row for row in json.loads((ROOT / "research/config-study/tables/tbbattle.json")
            .read_text(encoding="utf-8")) if row["ID"] == boss_id)
        expected = source["SceneName"] + source["BattleName"] + "通关"
        value = self.chapter()
        main = next(page for page in value["pages"] if page["type"] == "UIHomeSettlement")
        actual = next(text["text"] for text in main["texts"] if text["name"] == "Requirement")
        plain = re.sub(r"<[^>]+>", "", actual)
        self.save(label, {"boss": boss_id, "sourceSceneName": source["SceneName"],
            "sourceBattleName": source["BattleName"], "expected": expected, "rendered": actual,
            "renderedPlain": plain, "matchesOriginalGetConditionDesc": plain == expected})
        assert plain == expected, (plain, expected)

    def claim(self, task_id, amounts):
        before = self.state(str(task_id) + "-before-hand-claim")
        assert self.task(task_id, before)["status"] == "Completed"
        assert self.chapter()["tracked"] == task_id
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        assert baseline["exists"] and not baseline["playback"] and baseline["queue"] == 0 and baseline["tracked"] == 0
        self.save(str(task_id) + "-reward-root-before-claim", baseline)
        self.click("TaskClick")
        after = self.state(str(task_id) + "-after-hand-claim")
        assert self.task(task_id, after)["status"] == "Claimed"
        for item in set(before["save"]["items"]) | set(after["save"]["items"]):
            assert after["save"]["items"].get(item, 0) == before["save"]["items"].get(item, 0) + amounts.get(item, 0), item
        assert set(after["save"]["receipts"]) - set(before["save"]["receipts"]) == {task_id}
        self.reward_idle(str(task_id), {int(item) for item in amounts}, baseline["rootChildren"])
        self.call("ChapterReviewObserver", "DuplicateClaim", task_id)
        self.unchanged(after, self.state(str(task_id) + "-duplicate-intent-no-regrant"))
        self.console(str(task_id) + "-duplicate-same-play-console")
        self.checkpoint(str(task_id) + "-claimed")

    def dialogue_and_upgrade(self):
        self.begin_recording("chapter3-dialogue-and-village-upgrade")
        opening = self.state("natural60321-loaded-business")
        rules = self.chapter("natural60321-loaded-rules")
        assert rules["chapter"] == 3 and rules["tracked"] == 60321
        assert rules["level"] == 1 and rules["capacity"] == 4
        assert opening["save"]["recruit"]["regularCount"] == 1
        assert opening["save"]["items"]["81001"] == 3
        assert self.task(60321, opening)["status"] == "Active"
        self.click("TaskClick")
        original = next(row for row in json.loads((ROOT / "research/config-study/tables/tbconversation.json")
            .read_text(encoding="utf-8")) if row["GroupID"] == 3037)
        self.wait(lambda: any(row["name"] == "Dialogue" and row["text"] == original["Content"]
            for row in self.plain()["texts"]), "original3037 actual typed content", 55)
        self.save("original3037-rendered-identity", json.loads(self.call("TaskDialogueReviewObserver", "Snapshot")))
        self.capture("original3037-before-final-continue")
        before = self.state("60321-before-final-continue")
        self.click("ContinueClick")
        completed = self.state("60321-completed-before-claim")
        assert self.task(60321, completed)["status"] == "Completed"
        assert completed["save"]["items"] == before["save"]["items"]
        assert completed["save"]["receipts"] == before["save"]["receipts"]
        self.claim(60321, {"70001": 10})
        assert self.task(60325)["status"] == "Active" and self.task(60325)["progress"] == 1
        self.click("LeaderPlate")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "actual original settlement page", 20)
        self.capture("original-settlement-level1-preview")
        before = self.state("level1-before-real-upgrade")
        self.chapter("level1-upgrade-button-and-source-content")
        self.click("UpgradeClick")
        self.wait(lambda: any(page["type"] == "UIHomeSettlementUpgrade" for page in self.chapter()["pages"]),
            "original successful晋升result page", 20)
        after = self.state("level2-after-real-upgrade")
        assert after["save"]["settlementLevel"] == 2
        assert after["save"]["items"]["70001"] == before["save"]["items"]["70001"] - 1100
        for item in set(before["save"]["items"]) | set(after["save"]["items"]):
            if item != "70001":
                assert before["save"]["items"].get(item) == after["save"]["items"].get(item), item
        assert self.task(60325, after)["status"] == "Completed"
        assert self.chapter("level2-real-success-content")["capacity"] == 6
        self.wait_result_entry("level2-real-result")
        self.capture("original-settlement-level2-success")
        self.click("ResultCloseClick")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "success background closes only result", 15)
        self.assert_original_boss_condition("level2-original101003-condition", 101003)
        self.click("UpgradeClick")
        self.unchanged(after, self.state("real2-no101003-second-upgrade-rejected"))
        self.chapter("level2-real-next-101003-requirement")
        self.click("CloseClick")
        self.call("ChapterReviewObserver", "RepeatLevel")
        self.unchanged(after, self.state("level2-absolute-repeat-no-charge-no-claim"))
        self.checkpoint("natural-level2-completed-before60325-claim")
        self.claim(60325, {"70008": 300, "81001": 1})
        self.end_recording()

    def recruit_two(self):
        self.begin_recording("chapter3-two-real-regular-recruits")
        self.walk_to(60004)
        open_recruit(self, ["HornClick"])
        for index in [2, 3]:
            before = self.state("regular-before-" + str(index))
            self.click("DrawClick")
            after = self.state("regular-committed-" + str(index))
            self.save("regular-independent-ledger-" + str(index), assert_draw(before, after))
            reveal_and_acknowledge(self, "chapter3-" + str(index))
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "recruitment returns true town input", 20)
        assert self.state()["save"]["recruit"]["regularCount"] == 3
        self.claim(60327, {"70001": 100})
        self.deploy_naturally()
        self.end_recording()

    def forge_gate(self, expected, label):
        self.walk_to(60002)
        before = self.state(label + "-before")
        forge = json.loads(self.call("EquipmentReviewObserver", "Snapshot"))
        assert forge["available"] == expected
        self.save(label + "-actual-forge-pointer", json.loads(self.call("MiniwowFacilityProbe", "InspectButton", "ForgeClick")))
        self.click("ForgeClick")
        time.sleep(.4)
        actual = json.loads(self.call("EquipmentReviewObserver", "Snapshot"))
        self.save(label + "-actual-state", actual)
        assert (actual["pages"] == 1) == expected
        self.capture(label + "-actual-gate")
        self.unchanged(before, self.state(label + "-after-open"))
        if expected:
            self.click("CloseClick")
        else:
            notice = self.plain(label + "-actual-locked-feedback-and-close-button")
            assert any(row["name"] == "CloseFeedbackClick" for row in notice["buttons"])
            self.click("CloseFeedbackClick")
            self.unchanged(before, self.state(label + "-after-real-notice-dismissal"))
        assert self.state()["save"]["buildings"].get("60002", 0) == 0

    def complete(self):
        self.dialogue_and_upgrade()
        self.recruit_two()
        self.arguments.record_video = True
        self.arguments.skip_restart = True
        before = self.state("before101002-first-clear")
        self.battle()
        after = self.state("101002-first-clear-returned")
        assert 101002 in after["save"]["passedStages"] and 101002 not in before["save"]["passedStages"]
        assert after["save"]["items"].get("81001", 0) == before["save"]["items"].get("81001", 0) + 3
        assert after["save"]["items"].get("70008", 0) == before["save"]["items"].get("70008", 0) + 100
        assert self.task(60329, after)["status"] == "Completed"
        self.begin_recording("chapter3-last-claim-iron-gates-and-chapter4-stop")
        self.click("LeaderPlate")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "real2 post101002 settlement check", 20)
        assert not self.chapter("real2-passed101002-still-requires101003")["eligible"]
        self.click("UpgradeClick")
        self.unchanged(after, self.state("real101002-cannot-pay-for3"))
        self.click("CloseClick")
        self.forge_gate(False, "60329-completed-not-claimed-iron-locked")
        self.claim(60329, {"70001": 800, "83008": 3})
        final = self.state("all-four-claimed-natural-chapter4")
        chapter = self.chapter("chapter4-dispatched-HUD60432")
        assert chapter["chapter"] == 4 and chapter["tracked"] == 60432
        assert all(self.task(task_id, final)["status"] == "Claimed" for task_id in [60321, 60325, 60327, 60329])
        self.forge_gate(True, "60329-claimed-iron-natural-repair-page")
        self.console("natural-final-before-any-stop-console")
        self.checkpoint("natural-four-claimed-60432-before-restart")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        restarted = self.state("natural-final-full-stop-play-persisted")
        for field in ["settlementLevel", "items", "receipts", "recruit", "deployment", "passedStages", "fightReceipts", "lastFight"]:
            assert final["save"].get(field) == restarted["save"].get(field), field
        assert self.chapter()["chapter"] == 4 and self.chapter()["tracked"] == 60432
        assert restarted["save"]["items"]["70001"] == 21010
        assert restarted["save"]["items"].get("70008", 0) == 400
        assert restarted["save"]["items"]["81001"] == 5
        assert restarted["save"]["items"].get("83008", 0) == 3
        assert self.task(60432, restarted)["status"] == "Active"
        self.console("natural-final-restarted-console")
        self.capture("natural-final60432-after-full-stop-play")
        self.checkpoint("natural-final60432")
        self.save("natural-runtime-result", {"passed": True, "notFullAcceptanceVerdict": True,
            "route": "60321->60325->60327->101002->60329->60432->fullStopPlay",
            "syntheticGameplayFields": [], "regularSuccessfulCallsAdded": 2,
            "level3NaturalClaimed": False, "fourthChapterBusinessExecuted": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--run", action="store_true")
    args = parser.parse_args()
    args.mode = "chapter3-natural"
    args.stage = 101002
    args.speed = 2
    args.expected_win = "yes"
    args.input_kind = "natural-checkpoint"
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == INPUT_SHA
    if not args.run:
        print(json.dumps({"candidate": check_manifest(args.manifest), "inputSha": INPUT_SHA,
            "scope": "Offline only; no Unity call or case pass."}))
        return
    session = Review(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        session.latest_archive_compatibility()
        session.install_exact_input()
        session.complete()
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.save("original-play-error-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
            session.state("failure-business-state")
            session.capture("failure")
        except Exception:
            session.save("failure-read", {"traceback": traceback.format_exc()})
        raise
    finally:
        session.end_recording()
        status = session.wait_read(lambda: session.cli("run", "status"),
            "stable status for protected restoration after any domain transition", 90)
        if status["isPlaying"]:
            session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "100"))
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("full-namespace-after", namespace())


if __name__ == "__main__":
    main()
