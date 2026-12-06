"""Scoped independent A/D early runs; default is offline, Unity requires explicit R lease.

Natural-prefix input must be the retained unmodified chapter3 final checkpoint.
Fixed battle and later dialogue inputs must be separately declared fixtures.
Neither a blocked prefix nor a fixture can certify MW-028/029/031.
"""
import argparse
import base64
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/chapter-three/acceptance"))
from run_natural import Review, namespace
from s2_runner import check_manifest, open_recruit, assert_draw, reveal_and_acknowledge
import run_party_review
from run_party_cases import CaseSession

NATURAL_SHA = "47a499cdfcbfc056a7073ff69b1e19c22792703a2123bbc91f15ad227dedf4b6"
PROTECTION_SHA = "d37db8c7ca010e5355766d0268967e47b60b7f5adfb1f06f295cc37234f219be"


def audit_fixed_report(report, captured=None):
    source = next(row for row in json.loads((ROOT / "research/config-study/tables/tbbattle.json")
        .read_text(encoding="utf-8")) if row["ID"] == report["stageId"])
    assert report["stageId"] in [101003, 101004]
    assert report["lanes"] == len(report["formation"]) == 3
    identities = []
    ledger = []
    wins = 0
    for lane in report["formation"]:
        members = lane["members"]
        assert members and [m["slot"] for m in members] == list(range(1, len(members) + 1))
        identities.extend(m["instanceId"] for m in members)
        hp = {m["instanceId"]: m["health"] for m in members}
        maximum = {m["instanceId"]: m["maxHealth"] for m in members}
        assert all(i > 0 for i in hp)
        previous_round = 0
        for encounter in lane["encounters"]:
            enemies = encounter["enemies"]
            identities.extend(e["instanceId"] for e in enemies)
            assert all(e["instanceId"] < 0 for e in enemies)
            allowed = {m["instanceId"] for m in members} | {e["instanceId"] for e in enemies}
            hp.update({e["instanceId"]: e["health"] for e in enemies})
            maximum.update({e["instanceId"]: e["maxHealth"] for e in enemies})
            for round_ in encounter["rounds"]:
                assert round_["number"] > previous_round
                previous_round = round_["number"]
                for action in round_["actions"]:
                    assert action["casterId"] in allowed and hp[action["casterId"]] > 0
                    assert action["laneId"] == lane["id"] and action["waveId"] == encounter["waveId"]
                    assert action["round"] == round_["number"]
                    assert action["playback"]["ID"] == action["playId"]
                    for effect in action["effects"]:
                        for target in effect["targets"]:
                            identity = target["instanceId"]
                            assert identity in allowed
                            before = hp[identity]
                            assert before + target["delta"] == target["health"]
                            assert 0 <= target["health"] <= maximum[identity]
                            hp[identity] = target["health"]
                            ledger.append([identity, before, target["delta"], hp[identity]])
        won = bool(lane["encounters"]) and any(hp[m["instanceId"]] > 0 for m in members)
        won = won and all(hp[e["instanceId"]] == 0 for e in lane["encounters"][-1]["enemies"])
        assert lane["won"] == won
        wins += won
    assert len(identities) == len(set(identities))
    assert report["won"] == (wins >= source["PassedNeedWinTeamNum"])
    return {"stage": report["stageId"], "wonLanes": wins, "orderedHpEffects": len(ledger),
            "identityAndHpLedgerPassed": True, "runtimeOrNaturalChapterClaimed": False,
            "limit": "Numerical formula/skill-choice checks are separately supplied by existing v3 effect auditor; this audit checks identities, ordered HP and original win threshold."}


class EarlyReview(Review):
    def call(self, owner, member, *values):
        if owner == "MiniwowHomeProbe" and member == "SetResolution":
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                "actual Login bridge ready before read-only viewport configuration", 90)
            super().call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))
            environment = json.loads(super().call("FixedBattleReviewObserver", "ViewportEnvironment"))
            self.save("existing-viewport-without-gameview-rebuild-" + str(time.monotonic_ns()), environment)
            assert [environment["width"], environment["height"]] == list(values)
            return ""
        if owner == "MiniwowBattlePartyAudit" and member == "AuditRewards" and self.arguments.mode in [
                "fixed-battle", "natural-fixed-battle", "fixed-boundaries"]:
            return super().call("FixedBattleReviewObserver", "Rewards")
        return super().call(owner, member, *values)

    def click(self, name):
        if self.arguments.mode in ["fixed-battle", "natural-fixed-battle", "random-targets", "fixed-boundaries"] and name in ["SelectClick", "OldRoadClick"]:
            return self.select_stage(self.arguments.stage)
        return super().click(name)

    def prepare_gather(self):
        return CaseSession.prepare_gather(self)

    def cancel_gather(self, label):
        return CaseSession.cancel_gather(self, label)

    def room_titles(self):
        from check_random_targets import audit as audit_random
        original_stage = self.arguments.stage
        original_input = self.arguments.input
        original_kind = self.arguments.input_kind
        original_origin = self.arguments.input_origin
        checks = []
        for stage in [101003, 101004]:
            self.arguments.stage = stage
            if stage == 101003:
                fixture = ROOT / "client/Library/GameCLI/NextCapabilityBatch/acceptance/fixtures-b-candidate02/counts7.json"
                assert hashlib.sha256(fixture.read_bytes()).hexdigest() == "cb058c565fda8d01f1f13ce35cac16dd47f093cbfe7e165d808b23e7e8b56752"
                self.arguments.input = fixture
                self.arguments.input_kind = "declared-boundary-fixture"
                self.arguments.input_origin = "Existing declared counts7 fixture; real138 membership and Swap precede actual skill playback. No natural income/chapter claim."
                self.return_login("before declared138 playback input")
                self.install_exact_input()
                self.open_deployment()
                CaseSession.choose_real_card(self, 138)
                self.click("CloseClick")
            else:
                self.arguments.input = original_input
                self.arguments.input_kind = original_kind
                self.arguments.input_origin = original_origin
                self.return_login("before exact natural continuation reload")
                self.install_exact_input()
            self.begin_recording("actual-room-title-stage" + str(stage))
            before, ready = self.prepare_gather()
            assert ready["report"]["stageId"] == stage
            if stage == 101003:
                pointer = self.parsed("ClickGatheringMember", 138)
                self.save("title138-real-member-pointer", pointer)
                assert pointer["pointer"]["accepted"]
                pointer = self.parsed("ClickGatheringSwap")
                self.save("title138-real-swap-pointer", pointer)
                assert pointer["pointer"]["accepted"] and pointer["selectedHero"] == 138
                ready = self.wait(lambda: value if (value := self.parsed("Gathering"))
                    and value["partyActions"] == 2 and value["ready"] and value["depart"]["hitOwnsCenter"] else None,
                    "actual swapped138 ready for departure", 35)
                self.save("title138-actual-swapped-report-audit", audit_random(ready["report"]))
                self.call("FixedBattleReviewObserver", "BeginSkillObservation")
            frozen_report = self.parsed("Report")
            self.save("title" + str(stage) + "-frozen-report-before-playback", frozen_report)
            pointer = self.parsed("ClickDeparture")
            self.save("title" + str(stage) + "-native-departure", pointer)
            assert pointer["accepted"]
            started = self.wait(lambda: value if (value := self.state())["runtime"]
                and value["runtime"]["ready"] else None, "actual title room creation", 80)
            self.save("title" + str(stage) + "-actual-runtime", started)
            headers = json.loads(self.call("FixedBattleReviewObserver", "RoomHeaders", stage))
            self.save("title" + str(stage) + "-actual-room-headers", headers)
            assert len(headers["rows"]) == 3
            assert all(row["active"] and row["text"] == headers["expected"] for row in headers["rows"])
            self.capture("title" + str(stage) + "-actual-room-headers")
            if stage == 101003:
                def actual_skill():
                    samples = json.loads(self.call("FixedBattleReviewObserver", "SkillObservation"))
                    return samples if any(len(row["playing"]["effects"][0]["targets"]) == 3
                        and row["nextDamage"] >= 1 for row in samples) else None
                samples = self.wait(actual_skill, "actual138 original three-target skill reaches HitTimes", 35)
                self.save("title138-actual-skill-playback-through-hit", samples)
                assert all(row["actorSource"].endswith("hero_20038/Skeleton.asset") for row in samples)
                self.capture("title138-original-fire-skill-actual-playback")
            self.click("ContinueClick")
            faster = self.wait(lambda: value if (value := self.state())["runtime"]
                and value["runtime"]["speed"] == 2 else None, "same actual report speed2", 10)
            self.save("title" + str(stage) + "-actual-speed2", faster)
            assert self.parsed("Report") == frozen_report
            after_headers = json.loads(self.call("FixedBattleReviewObserver", "RoomHeaders", stage))
            self.save("title" + str(stage) + "-headers-after-speed-change", after_headers)
            assert after_headers == headers
            if stage == 101003:
                self.save("title138-actual-skill-observer-released", json.loads(self.call(
                    "FixedBattleReviewObserver", "StopSkillObservation")))
            assert not started["runtime"]["finished"]
            assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                "actual title-session cleanup", 35)
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "Home after actual title-session Return", 35)
            returned = self.state("title" + str(stage) + "-no-settlement-return")
            assert returned["runtime"] is None and not returned["rooms"]
            for field in ["items", "passedStages", "fightReceipts", "lastFight", "blacksmith"]:
                assert returned["save"].get(field) == before["save"].get(field), field
            self.console("title" + str(stage) + "-original-play-console")
            self.end_recording()
            checks.append(headers)
        self.arguments.stage = original_stage
        self.save("actual-room-titles-scoped-result", {"passed": True, "checks": checks,
            "naturalChapterEvidence": False, "settlementTestedHere": False})

    def fixed_boundaries(self):
        if not self.arguments.skip_title_runs:
            self.room_titles()
        initial = self.state("fixed-boundary-actual-legal-input")
        assert initial["save"]["lastFight"]["stageId"] == 101004
        assert {101003, 101004} <= set(initial["save"]["passedStages"])
        retained = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-110334-party-natural-fixed-battle/actual-committed-report.json"
        isolation = json.loads(self.call("FixedBattleReviewObserver", "ReceiptIsolation", str(retained.resolve())))
        self.save("actual-stageA-after-stageB-and-duplicate-receipts", isolation)
        assert isolation["exactUnchanged"]
        assert not any(isolation[key] for key in ["oldAccepted", "latestAccepted", "oldAssemblyAccepted", "latestAssemblyAccepted"])
        archive_root = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
        archives = [archive_root / "candidate02-boundary-inputs/actual-legacy3-report.json",
            archive_root / "candidate02-boundary-inputs/actual-legacy4-report.json",
            archive_root / "20261206-110334-party-natural-fixed-battle/actual-committed-report.json",
            archive_root / "20261206-111052-party-natural-fixed-battle/actual-committed-report.json"]
        for index, path in enumerate(archives):
            value = json.loads(self.call("FixedBattleReviewObserver", "ArchiveRoundTrip", str(path.resolve())))
            value["sourceSha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
            self.save("actual-archive-roundtrip-" + str(index), value)
            assert value["oldFieldsPreserved"] and value["canonicalCaptureEqual"]
            assert value["playbackDefinitionsPresent"] and value["liveAggregateUnchanged"]
        self.console("old-report-and-receipt-original-play-console")
        CaseSession.load_fault(self)
        self.console("new-stage-model-fault-clean-recovery-console")
        CaseSession.interruption(self)
        self.console("new-stage-retired-callbacks-cancel-original-play-console")
        final = self.state("fixed-boundaries-before-restart")
        for field in ["items", "passedStages", "fightReceipts", "lastFight", "blacksmith", "heroGold", "heroGoldById"]:
            assert final["save"].get(field) == initial["save"].get(field), field
        self.full_restart()
        self.load_observer()
        restored = self.state("fixed-boundaries-complete-restart")
        for field in ["items", "passedStages", "fightReceipts", "lastFight", "blacksmith", "deployment", "assemblies"]:
            assert restored["save"].get(field) == final["save"].get(field), field
        self.console("fixed-boundaries-restarted-console")
        self.checkpoint("actual-fixed-boundaries-final")
        self.save("fixed-boundaries-scoped-result", {"passed": True, "stage": self.arguments.stage,
            "realCommittedStageAAfterStageBRejected": True, "duplicateSettlementsAndAssembliesRejected": True,
            "actualArchiveFormats": [3, 4, 5], "actualArchiveRules": [2, 3],
            "actualNewStageGatherFaultImmediateRecoveryCancel": True,
            "actualMidbattleReturnAndRetiredCallbacksAgainstNewOwner": True,
            "extraAssembliesOnlyFromActualReadyAttempts": True, "naturalChapterEvidence": False})

    def select_stage(self, stage):
        """Use the actual bound identity and native row/ScrollRect pointers."""
        for attempt in range(8):
            cards = self.wait(lambda: value if (value := json.loads(self.call(
                "StageListReviewObserver", "Cards"))) else None, "actual stage rows bound", 20)
            self.save("stage-list-" + str(attempt), cards)
            target = next(row for row in cards if row["stageId"] == stage)
            if target["button"]["active"] and target["button"]["interactable"] and target["button"]["hitOwnsCenter"]:
                pointer = json.loads(self.call("StageListReviewObserver", "ClickStage", stage))
                self.save("actual-stage-" + str(stage) + "-pointer", pointer)
                assert pointer["accepted"]
                return pointer
            assert self.call("StageListReviewObserver", "BeginStageScroll", 1).lower() == "true"
            self.save("stage-list-scroll-" + str(attempt), self.wait(lambda: json.loads(self.call(
                "StageListReviewObserver", "StageScrollResult")), "finite native stage drag finishes", 15))
        raise AssertionError("Original stage identity never acquired a real visible pointer: " + str(stage))

    def prepare_natural_party(self):
        before = self.state("natural-battle-before-any-membership")
        owned = {before["save"]["heroId"]} | set(before["save"]["recruit"]["heroes"])
        assert owned == {125, 127, 129, 133, 139, 143}
        self.begin_recording("natural-six-real-membership-preparation")
        self.open_deployment()
        view = self.deployment("natural-six-actual-eligibility-and-capacity")
        assert view["capacity"] == 6
        deployed = {row["ownedHeroId"] for row in view["projectedDeployment"]["slots"]}
        eligible = {row["heroId"] for row in view["owned"] if row["eligible"]}
        assert owned <= eligible, "Every natural participant must be truly eligible; use a legal recovery path if not."
        if self.arguments.party_layout == "fast":
            self.click("FastClick")
        else:
            for identity in [143, 127]:
                if identity not in deployed:
                    CaseSession.choose_real_card(self, identity)
        after = self.state("natural-six-real-membership-committed")
        assert len(after["save"]["deployment"]["slots"]) == 6
        if self.arguments.party_layout == "fast":
            assert all(sum(slot["lane"] == lane for slot in after["save"]["deployment"]["slots"]) == 2
                       for lane in [1, 2, 3])
        assert after["save"]["items"] == before["save"]["items"]
        assert after["save"]["recruit"] == before["save"]["recruit"]
        self.click("CloseClick")
        self.end_recording()

    def natural_upgrade(self):
        before = self.state("natural-real101003-qualified-before-level3")
        assert before["save"]["settlementLevel"] == 2 and 101003 in before["save"]["passedStages"]
        assert self.chapter()["chapter"] == 4 and self.chapter()["tracked"] == 60330
        self.begin_recording("natural-real-passed101003-pay3000-level3-capacity7")
        self.click("LeaderPlate")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "actual settlement level2 page", 20)
        rules = self.chapter("natural-real-level3-qualified-requirement")
        assert rules["eligible"] and rules["capacity"] == 6
        self.assert_original_boss_condition("natural-real-level3-original101003-requirement", 101003)
        self.capture("natural-real-level3-qualified-preview")
        self.click("UpgradeClick")
        self.wait(lambda: any(page["type"] == "UIHomeSettlementUpgrade" for page in self.chapter()["pages"]),
                  "actual paid level3 success result", 20)
        after = self.state("natural-real-level3-paid-transaction")
        assert after["save"]["settlementLevel"] == 3
        assert after["save"]["items"]["70001"] == before["save"]["items"]["70001"] - 3000
        for item in set(before["save"]["items"]) | set(after["save"]["items"]):
            if item != "70001":
                assert before["save"]["items"].get(item) == after["save"]["items"].get(item), item
        for field in ["heroGold", "heroGoldById", "blacksmith", "hospitalRevenue", "innRevenue", "recruit",
                      "receipts", "passedStages", "fightReceipts", "lastFight", "assemblies", "deployment"]:
            assert after["save"].get(field) == before["save"].get(field), field
        assert self.chapter()["capacity"] == 7
        assert self.task(60330)["status"] == "Active"
        self.wait_result_entry("natural-real-level3")
        self.capture("natural-real-level3-capacity7-success")
        self.click("ResultCloseClick")
        self.wait(lambda: len(self.chapter()["pages"]) == 1, "actual level3 success closes to settlement", 15)
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "actual upgraded Home input", 15)
        self.console("natural-real-level3-original-play-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        self.unchanged(after, self.state("natural-real-level3-full-restart"))
        assert self.chapter()["capacity"] == 7 and self.task(60330)["status"] == "Active"
        self.console("natural-real-level3-restarted-console")
        self.checkpoint("natural-real-level3-after-passed101003")
        self.save("natural-level3-scoped-result", {"passed": True, "actualPriorClear": 101003,
            "actualPlayerGoldCost": 3000, "level": 3, "capacity": 7,
            "noTaskFixtureOrChapterJump": True, "stillBlockedTask": 60330,
            "MW028Passed": False, "MW029Passed": False, "MW031Passed": False})

    def return_login(self, label):
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                       "normal Login after " + label, 45)
        self.wait(lambda: not json.loads(self.call("MiniwowRuntimeProbe", "Snapshot"))["instances"],
                  "retiring Home Runtime fully destroyed", 30)

    def rendered_line(self, group, index, label):
        lines = sorted((row for row in json.loads((ROOT / "research/config-study/tables/tbconversation.json")
            .read_text(encoding="utf-8")) if row["GroupID"] == group), key=lambda row: row["ID"])
        expected = lines[index]["Content"]
        actual = self.wait(lambda: pages if (pages := json.loads(self.call("TaskDialogueReviewObserver", "Snapshot")))
            and any(text["name"] == "Dialogue" and text["text"] == expected
                    for page in pages for text in page["texts"]) else None,
            "original dialogue fully reveals naturally", 55)
        self.save(label, {"sourceGroup": group, "sourceLine": lines[index], "actualPages": actual})
        assert len(actual) == 1
        assert json.loads(self.call("EquipmentReviewObserver", "Snapshot"))["pages"] == 0
        return len(lines)

    def natural_prefix(self):
        before = self.state("natural-60432-start")
        assert self.chapter()["chapter"] == 4 and self.chapter()["tracked"] == 60432
        assert {before["save"]["heroId"]} | set(before["save"]["recruit"]["heroes"]) == {125, 129, 133, 139, 143}
        assert before["save"]["recruit"]["regularCount"] == 3
        self.begin_recording("natural-real-forge-repair-and-side-reward")
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "real forge repair page", 25)
        repair_before = self.state("natural-before1100-forge-repair")
        assert repair_before["save"]["buildings"].get("60002", 0) == 0
        self.click("RepairClick")
        repaired = self.wait(lambda: s if (s := self.state())["save"]["buildings"].get("60002") == 1 else None,
                             "real forge becomes level1", 20)
        self.save("natural-repaired-before-any-reward", repaired)
        assert repaired["save"]["items"]["70001"] == repair_before["save"]["items"]["70001"] - 1100
        assert repaired["save"]["items"].get("76002", 0) == repair_before["save"]["items"].get("76002", 0)
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "forge returns Home", 20)
        if self.task(10010)["status"] == "Completed":
            self.claim(10010, {"76002": 10, "81005": 100})
        self.end_recording()
        self.begin_recording("natural3036-interruption-and-original-lines")
        self.click("TaskClick")
        self.rendered_line(3036, 0, "3036-first-line-before-interruption")
        self.console("3036-first-line-original-play-console")
        self.end_recording()
        self.return_login("uncommitted3036")
        self.full_restart()
        self.load_observer()
        assert self.task(60432)["status"] == "Active"
        self.begin_recording("natural3036-restart-completion-and-manual-reward")
        self.click("TaskClick")
        count = self.rendered_line(3036, 0, "3036-first-line-restored-without-completion")
        unpaid = self.state("60432-before-final-confirmations")
        for index in range(count):
            if index:
                self.rendered_line(3036, index, "3036-line-" + str(index))
            self.click("ContinueClick")
        completed = self.wait(lambda: s if self.task(60432, s := self.state())["status"] == "Completed" else None,
                              "last original line alone completes60432", 15)
        assert completed["save"]["items"] == unpaid["save"]["items"]
        assert completed["save"]["receipts"] == unpaid["save"]["receipts"]
        self.claim(60432, {"76001": 30, "76002": 15})
        self.end_recording()
        self.natural_draws()
        final = self.state("natural-prefix-real-C-blocker")
        self.checkpoint("natural-prefix-final")
        assert self.task(60330, final)["status"] == "Active"
        self.save("natural-prefix-result", {"prefixPassed": True, "blockedTask": 60330,
            "reason": "C discovery/fee/random-mode economy decisions remain unapproved; no synthetic event or tax injected.",
            "MW028Passed": False, "MW029Passed": False, "MW031Passed": False,
            "ownedHeroes": sorted({final["save"]["heroId"]} | set(final["save"]["recruit"]["heroes"])),
            "regularCount": final["save"]["recruit"]["regularCount"], "syntheticGameplayFields": []})

    def natural_draws(self):
        self.begin_recording("natural-existing-whistles-real-random-draws")
        self.walk_to(60004)
        open_recruit(self, ["HornClick"])
        results = []
        for index in range(self.arguments.draw_limit):
            before = self.state("natural-draw-before-" + str(index))
            if before["save"]["items"].get("81001", 0) <= 0:
                break
            self.click("DrawClick")
            after = self.state("natural-draw-committed-" + str(index))
            result = assert_draw(before, after)
            assert before["save"].get("deployment") == after["save"].get("deployment")
            results.append(result)
            self.save("natural-draw-ledger-" + str(index), result)
            reveal_and_acknowledge(self, "early-" + str(index))
            self.console("draw-" + str(index) + "-natural-animation-original-play-console")
            if len(results) >= 3 and 127 in after["save"]["recruit"]["heroes"]:
                break
        assert len(results) >= 3, "The supplied legal five-whistle input must permit at least three real draws."
        self.save("natural-draws-outcome", {"results": results, "noSeedEdited": True, "noGuaranteeAdded": True})
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "real recruitment closes", 20)
        self.end_recording()
        before = self.state("natural-before-final-restart")
        self.full_restart()
        self.load_observer()
        self.unchanged(before, self.state("natural-after-final-restart"))
        self.console("natural-prefix-restarted-console")

    def dialogue_fixture(self):
        loaded = self.state("declared60644-input-actually-loaded")
        assert self.chapter()["chapter"] == 5 and self.chapter()["tracked"] == 60644
        assert self.task(60644, loaded)["status"] == "Active"
        self.begin_recording("declared3041-conversation-owner-and-interruption")
        self.click("TaskClick")
        self.rendered_line(3041, 0, "3041-first-line-before-interruption")
        self.console("3041-original-play-before-interruption-console")
        self.end_recording()
        self.return_login("uncommitted3041")
        self.full_restart()
        self.load_observer()
        assert self.task(60644)["status"] == "Active"
        self.begin_recording("declared3041-confirm-and-ordinary60004-ownership")
        self.click("TaskClick")
        count = self.rendered_line(3041, 0, "3041-original-first-line-after-restart")
        before = self.state("60644-before-final-confirmation")
        for index in range(count):
            if index:
                self.rendered_line(3041, index, "3041-original-line-" + str(index))
            self.click("ContinueClick")
        completed = self.wait(lambda: s if self.task(60644, s := self.state())["status"] == "Completed" else None,
                              "original3041 completes only after confirmation", 15)
        assert completed["save"]["items"] == before["save"]["items"]
        definition = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes")
            .read_text(encoding="utf-8"))["data"]["60644"]
        amounts = {str(row["Id"]): row["Num"] for row in definition["Rewards"]}
        self.claim(60644, amounts)
        open_recruit(self, ["HornClick"])
        assert not json.loads(self.call("TaskDialogueReviewObserver", "Snapshot"))
        self.capture("60004-ordinary-call-after-dialogue-is-claimed")
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "ordinary60004 page closes", 20)
        self.console("declared3041-original-play-final-console")
        self.end_recording()
        self.save("dialogue60644-scoped-result", {"passed": True,
            "declaredPrerequisiteFixture": True, "naturalChapterEvidence": False,
            "originalDialogueGroup": 3041, "ordinary60004CallThenOwnsResident": True,
            "MW028Passed": False, "MW029Passed": False, "MW031Passed": False})

    def restore_latest(self):
        self.end_recording()
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("final protected restore")
        target = json.loads((self.arguments.protection.parent / "full-native-namespace-stopped.json")
            .read_text(encoding="utf-8"))
        for name, row in target.items():
            if name.startswith("unity.player_session"):
                value = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8")
                key = name.rsplit("_h", 1)[0]
                self.call("UnityEngine.PlayerPrefs", "SetString", key, value)
                assert self.call("UnityEngine.PlayerPrefs", "GetString", key) == value
        self.call("UnityEngine.PlayerPrefs", "Save")
        self.finish()
        actual = namespace()
        self.save("full-native-namespace-restored", actual)
        self.save("restoration-summary", {"exactNamespaceRestored": actual == target,
            "nativeValues": len(actual), "soleRestorationSource": str(self.arguments.protection),
            "activeBackup": (ROOT / "client/Library/MW024-player-backup.json").exists()})
        assert actual == target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--mode", choices=["natural-prefix", "natural-draws", "dialogue60644", "fixed-battle", "natural-fixed-battle", "natural-upgrade", "fixed-boundaries"], required=True)
    parser.add_argument("--input-sha", help="Exact retained real continuation checkpoint hash for natural-draws.")
    parser.add_argument("--stage", type=int, choices=[101003, 101004], default=101003)
    parser.add_argument("--expected-win", choices=["yes", "no", "observe"], default="observe")
    parser.add_argument("--speed", type=int, choices=[1, 2], default=2)
    parser.add_argument("--party-layout", choices=["manual", "fast"], default="manual")
    parser.add_argument("--draw-limit", type=int, choices=[3, 4, 5], default=5)
    parser.add_argument("--run", action="store_true")
    parser.add_argument("--skip-title-runs", action="store_true",
        help="Continue only remaining boundaries after exact same-candidate title/playback evidence has passed.")
    args = parser.parse_args()
    args.input_kind = "declared-boundary-fixture" if args.mode in ["fixed-battle", "dialogue60644"] else "natural-checkpoint"
    args.record_video = True
    args.skip_restart = False
    if args.mode == "natural-prefix":
        assert hashlib.sha256(args.input.read_bytes()).hexdigest() == NATURAL_SHA
    elif args.mode in ["natural-draws", "natural-fixed-battle", "natural-upgrade", "fixed-boundaries"]:
        assert args.input_sha and hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    elif args.mode == "dialogue60644":
        provenance = json.loads(args.input.with_suffix(".origin.json").read_text(encoding="utf-8"))
        assert provenance["kind"] == "declared-boundary-fixture" and provenance["fixture"] == "dialogue60644"
        assert hashlib.sha256(args.input.read_bytes()).hexdigest() == provenance["fixtureSha256"]
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    protected = json.loads(args.protection.read_text(encoding="utf-8"))
    baseline = json.loads((ROOT / "client/Library/GameCLI/NextCapabilityBatch/20261206-0857-current-user-protection/protection.json")
        .read_text(encoding="utf-8"))
    assert baseline["sha256"] == PROTECTION_SHA
    assert json.loads(Path(protected["archive"]).read_text(encoding="utf-8"))["values"] == json.loads(
        Path(baseline["archive"]).read_text(encoding="utf-8"))["values"]
    assert namespace() == json.loads((args.protection.parent / "full-native-namespace-stopped.json")
        .read_text(encoding="utf-8"))
    if not args.run:
        print(json.dumps({"candidate": check_manifest(args.manifest), "offlineOnly": True,
                          "casesPassed": 0, "mode": args.mode, "inputKind": args.input_kind}))
        return
    session = EarlyReview(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        setup = session.cli("console", "--type", "error", "--count", "100")
        session.save("preserved-pre-business-setup-errors", setup)
        if setup["totalCount"]:
            assert setup["returnedCount"] == setup["totalCount"]
            assert all(("MiniwowFixedBattleSetup.ValidateAliases" in row["message"]
                        and "Export reviewed source model configuration first: 50003" in row["message"])
                       or (args.mode == "natural-draws" and "UIHomeOpening+<PlayRewardQueue>" in row["message"]
                           and "IndexOutOfRangeException" in row["message"])
                       for row in setup["entries"]), "Only separately preserved known failures may be cleared before an unrelated scoped case."
            session.save("known-defect-retained-before-unrelated-case", {
                "rewardDefectRetained": args.mode == "natural-draws", "D01Passed": False,
                "reason": "Original reward failure remains failed; independent recruitment case must start with an explicit clean Console baseline."})
            session.call("MiniwowUiAdaptationProbe", "ClearConsole")
        session.console("clean-pre-business-console")
        session.install_exact_input()
        if args.mode == "natural-prefix":
            session.natural_prefix()
        elif args.mode == "natural-draws":
            loaded = session.state("real-continuation-loaded")
            assert session.task(60432, loaded)["status"] == "Claimed"
            assert loaded["save"]["recruit"]["regularCount"] == 3
            assert loaded["save"]["items"].get("81001") == 5
            session.natural_draws()
            session.checkpoint("natural-draws-continuation-final")
            final = session.state("natural-draws-final")
            session.save("natural-draws-scoped-result", {"passed": True,
                "ownedHeroes": sorted({final["save"]["heroId"]} | set(final["save"]["recruit"]["heroes"])),
                "regularCount": final["save"]["recruit"]["regularCount"],
                "blockedTask": 60330, "rewardDefectPassed": False,
                "MW028Passed": False, "MW029Passed": False, "MW031Passed": False})
        elif args.mode == "dialogue60644":
            session.dialogue_fixture()
        elif args.mode == "natural-upgrade":
            session.natural_upgrade()
        elif args.mode == "fixed-boundaries":
            session.fixed_boundaries()
        else:
            run_party_review.audit = audit_fixed_report
            if args.mode == "natural-fixed-battle":
                session.prepare_natural_party()
            session.battle()
            session.checkpoint("actual-stage" + str(args.stage) + "-postbattle")
            session.console("fixed-battle-return-and-restart-console")
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.save("original-play-console-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
            session.capture("failure")
        except Exception:
            session.save("failure-diagnostic", {"traceback": traceback.format_exc()})
        raise
    finally:
        session.end_recording()
        status = session.wait_read(lambda: session.cli("run", "status"), "stable status before safe restoration", 90)
        if status["isPlaying"] and session.backup is not None:
            session.restore_latest()
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "100"))


if __name__ == "__main__":
    main()
