"""Independent B capability slices using existing Review, Party and Equipment observers.

Default is offline. --run requires a frozen candidate and explicit exclusive R lease.
All later-chapter task/equipment/ownership fixtures remain declared and non-natural.
"""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(Path(__file__).resolve().parent))
from run_early import EarlyReview, namespace, PROTECTION_SHA
from s2_runner import check_manifest
from run_party_cases import CaseSession
from check_random_targets import audit as audit_random_targets
from check_v3_effects import audit_effects


class BReview(EarlyReview):
    def inspect_metadata(self):
        paths = [("BattleEntry/UIBattleEntry.prefab", "UIBattleEntry"),
            ("BattleEntry/UIBattleEntry.prefab", "UIBattleStage"),
            ("BattleEntry/UIBattleStage.prefab", "UIBattleStage"),
            ("Recruit/UIHeroReward.prefab", "UIHeroReward"),
            ("Home/UIHomeOpening.prefab", "UIHomeOpening")]
        observations = []
        for index, (relative, widget) in enumerate(paths):
            path = "Assets/Data/Widgets/" + relative
            before = json.loads(self.call("WidgetInspectorReviewObserver", "Snapshot", path))
            selected = json.loads(self.call("WidgetInspectorReviewObserver", "Select", path, widget))
            self.call("UnityEditorInternal.InternalEditorUtility", "RepaintAllViews")
            time.sleep(.7)
            after = json.loads(self.call("WidgetInspectorReviewObserver", "Snapshot", path))
            self.save("inspector-selection-" + str(index), {"before": before, "selected": selected, "after": after})
            assert before["guid"] == after["guid"]
            assert before["metadata"] == after["metadata"]
            observations.append({"path": path, "widget": widget, "actualNativeSelection": selected["selected"],
                "requestedNativeInspectorRepaint": True, "metadataTypesAndReferencesUnchanged": True,
                "visuallyReviewedInspector": False})
        self.console("inspector-native-selection-and-repaint-original-play-console")
        self.save("inspector-native-selection-scoped-result", {"observations": observations,
            "visualReview": "incomplete", "limit": "Actual Selection and RepaintAllViews with exact Metadata comparison; Computer Use @oai/sky dependency could not resolve in this runtime, so no desktop Inspector visual pass is claimed. Home reward array correctness has separate source/runtime evidence."})

    def activation(self, label=None):
        value = json.loads(self.call("HeroActivationReviewObserver", "Snapshot"))
        if label:
            self.save(label, value)
        assert value["save"] == value["persisted"]
        return value

    def detached(self):
        value = json.loads(self.call("HeroActivationReviewObserver", "DetachedCases", str(self.arguments.input.resolve())))
        self.save("activation-detached-production-transactions", value)
        assert value["livePreferenceUnchanged"] and value["liveEntityUnchanged"] and value["temporaryKeyAbsent"]
        assert len(value["results"]) == 12
        for row in value["results"]:
            assert row["oldPendingDefaultEmpty"] and row["persistedEquals"]
            assert not row["wrongAck"] and not row["repeatedAck"]
            before, after = row["before"], row["after"]
            assert before["recruit"]["regularCount"] == after["recruit"]["regularCount"]
            assert before.get("deployment") == after.get("deployment")
            if row["kind"].startswith("overflow"):
                assert row["error"] == "OverflowException" and row["exactNoCommitOnError"]
                assert row["taskStatus"] == "Completed" and not row["ack"]
                continue
            assert row["claim"] == "Claimed" and row["duplicateClaim"] == "AlreadyClaimed"
            assert row["directDuplicate"] and row["duplicateUnchanged"] and row["ack"]
            assert row["itemId"] == 30000 + row["heroId"]
            assert after["items"].get(str(row["itemId"]), 0) == before["items"].get(str(row["itemId"]), 0)
            assert after["items"].get("70001", 0) == before["items"].get("70001", 0) + 10
            assert set(after["recruit"]["heroes"]) == set(before["recruit"]["heroes"]) | {row["heroId"]}
            pending = after["recruit"]["pendingRewards"]
            assert len(pending) == 1 and pending[0]["heroId"] == row["heroId"]
            assert pending[0]["newHero"] == (row["kind"] != "already-owned")
            expected = 10 if row["kind"] in ["already-owned", "new-with-extra-copy"] else 0
            assert pending[0]["fragments"] == expected
            chip = str(31000 + row["heroId"])
            assert after["items"].get(chip, 0) == before["items"].get(chip, 0) + expected
            assert not row["final"]["recruit"]["pendingRewards"]
        self.console("detached-all-clean-original-play-console")
        self.save("detached-scoped-result", {"passed": True, "cases": 12,
            "parameters": [30127, 30138], "naturalChapterEvidence": False})

    def activation_ui(self):
        self.inspect_metadata()
        before = self.activation("activation138-before-real-task-claim")
        assert 138 not in before["owned"]
        assert self.task(60753)["status"] == "Completed"
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        self.save("activation138-original-reward-root-baseline", baseline)
        self.begin_recording("activation138-actual60753-grant-and-acknowledgement")
        self.click("TaskClick")
        committed = self.wait(lambda: s if len((s := self.activation())["pages"]) == 1 else None,
                              "actual obtained-hero widget is ready", 30)
        self.save("activation138-before-any-result-ack", committed)
        assert set(committed["owned"]) == set(before["owned"]) | {138}
        assert committed["save"]["items"].get("30138", 0) == before["save"]["items"].get("30138", 0)
        assert committed["save"]["items"]["70001"] == before["save"]["items"]["70001"] + 10
        assert committed["save"]["recruit"]["regularCount"] == before["save"]["recruit"]["regularCount"]
        assert committed["save"].get("deployment") == before["save"].get("deployment")
        assert len(committed["save"]["recruit"]["pendingRewards"]) == 1
        assert next(row for row in committed["initialStars"] if row["id"] == 138)["star"] == 1
        self.wait(lambda: any(skeleton["active"] and skeleton["source"].endswith("hero_20038/Skeleton.asset")
            for page in self.activation()["pages"] for skeleton in page["skeletons"]),
            "actual138 model and shader source", 20)
        self.capture("activation138-actual-model-and-initial-star-skills")
        self.checkpoint("actual60753-committed-unacknowledged")
        pending_path = self.output / "actual60753-committed-unacknowledged-natural-preferences.json"
        self.console("activation138-pending-original-play-console")
        self.click("CloseClick")
        self.wait(lambda: not self.activation()["pages"] and not self.activation()["save"]["recruit"]["pendingRewards"],
                  "actual result acknowledgement only clears presentation", 20)
        self.reward_idle("60753-nonhero-gold-after-hero-modal", {70001}, baseline["rootChildren"])
        acknowledged = self.activation("activation138-acknowledged-once")
        self.call("ChapterReviewObserver", "DuplicateClaim", 60753)
        self.unchanged(acknowledged, self.activation("activation138-duplicate-task-no-regrant"))
        self.end_recording()
        self.return_login("acknowledged activation before pending checkpoint restore")
        self.save("pending-checkpoint-provenance", {"path": str(pending_path),
            "sha256": hashlib.sha256(pending_path.read_bytes()).hexdigest(),
            "origin": "Actual production60753 committed bytes captured before native acknowledgement, unchanged.",
            "initialChapterPrerequisiteWasDeclaredFixture": True, "naturalChapterEvidence": False})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(pending_path.resolve()))
        self.full_restart()
        self.load_observer()
        self.begin_recording("activation138-full-restart-restores-actual-durable-pending")
        restored = self.wait(lambda: s if len((s := self.activation())["pages"]) == 1 else None,
                             "durable pending result is automatically restored", 30)
        self.save("activation138-pending-after-complete-stop-play", restored)
        for field in ["items", "recruit", "deployment", "receipts", "heroGold", "heroGoldById"]:
            assert restored["save"].get(field) == committed["save"].get(field), field
        self.capture("activation138-pending-restored-actual-widget")
        self.console("activation138-restored-pending-original-play-console")
        self.click("CloseClick")
        self.wait(lambda: not self.activation()["pages"], "restored result native acknowledgement", 20)
        final = self.activation("activation138-restored-acknowledged")
        assert final["save"]["items"] == committed["save"]["items"]
        assert not final["save"]["recruit"]["pendingRewards"]
        self.end_recording()
        self.full_restart()
        self.load_observer()
        after = self.activation("activation138-acknowledged-full-restart")
        assert 138 in after["owned"] and not after["pages"] and not after["save"]["recruit"]["pendingRewards"]
        self.console("activation138-final-restarted-console")
        self.save("activation-ui-scoped-result", {"passed": True,
            "actualTaskGrant": 60753, "initialChapterPrerequisiteWasDeclaredFixture": True,
            "pendingCheckpointCapturedFromActualCommit": True, "naturalChapterEvidence": False})

    def equipment_counter(self):
        target = self.arguments.target
        hero = 127 if target == 6 else 138
        task = 60540 if target == 6 else 60755
        before = self.activation("counts-before-real-inputs")
        assert before["equippedHeroes"] == target - 1 and before["capacity"] == target
        self.begin_recording("counts" + str(target) + "-real-membership-and-equipment-pointers")
        if target == 7:
            self.open_deployment()
            CaseSession.choose_real_card(self, hero)
            actual = self.activation("counts7-actual-seventh-membership")
            assert len(actual["deployment"]["slots"]) == 7
            assert self.task(60754)["status"] == "Completed"
            self.click("CloseClick")
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "real forged-stock page", 25)
        assert self.task(task)["progress"] == target - 1 and self.task(task)["status"] == "Active"
        self.click("HeroClick")
        self.wait(lambda: any(row["heroId"] == hero for row in self.equipment_state()["rows"]),
                  "real target buyer identity", 20)
        for attempt in range(6):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.save("buyer-drag-" + str(attempt), self.wait(lambda: json.loads(self.call(
                "EquipmentReviewObserver", "BuyerDragResult")), "finite buyer-list drag ends", 15))
        assert self.call("MiniwowEquipmentProbe", "ClickHeroEntry", hero).lower() == "true"
        stock = self.activation()["save"]["blacksmith"]["shelf"]
        assert len(stock) == 1
        identity = stock[0]["id"]
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
        self.wait(lambda: self.equipment_state()["confirmations"] == 1, "real trade confirmation", 20)
        trade_before = self.activation("counts-real-trade-before")
        self.click("ConfirmClick")
        if self.arguments.mode == "equipment-insufficient":
            self.unchanged(trade_before, self.activation("counts-real-insufficient-unchanged"))
            assert self.task(task)["status"] == "Active"
            self.capture("counts-real-personal-wallet-insufficient")
            self.click("CancelClick")
        else:
            after = self.wait(lambda: s if (s := self.activation())["equippedHeroes"] == target else None,
                              "real trade commits final distinct equipped owner", 20)
            self.save("counts-real-trade-committed", after)
            assert self.task(task)["status"] == "Completed"
            assert after["save"]["blacksmith"]["equipped"][str(hero)]["id"] == identity
            assert after["save"]["heroGoldById"][str(hero)] == trade_before["save"]["heroGoldById"][str(hero)] - 113
            assert after["save"]["blacksmith"]["revenue"] == trade_before["save"]["blacksmith"]["revenue"] + 113
            assert after["save"]["items"] == trade_before["save"]["items"]
            self.call("EquipmentReviewObserver", "RetryAction", "Sell")
            self.unchanged(after, self.activation("counts-duplicate-sell-no-change"))
            self.capture("counts-real-equipped-" + str(target))
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "real forge return", 20)
        self.console("counts-original-play-clean-console")
        self.end_recording()
        final = self.activation("counts-before-restart")
        self.full_restart()
        self.load_observer()
        self.unchanged(final, self.activation("counts-after-complete-restart"))
        self.console("counts-restarted-console")
        self.save("equipment-counts-scoped-result", {"passed": True, "target": target,
            "insufficientCase": self.arguments.mode == "equipment-insufficient",
            "initialEquipmentAndPrerequisitesDeclared": True, "finalMembershipAndTradeActual": True,
            "naturalChapterEvidence": False})

    def random_targets(self):
        before_membership = self.activation("random138-before-membership")
        assert 138 in before_membership["owned"] and before_membership["capacity"] == 7
        self.begin_recording("random138-real-membership-gather-and-cancel")
        self.open_deployment()
        CaseSession.choose_real_card(self, 138)
        assert len(self.activation()["deployment"]["slots"]) == 7
        self.click("CloseClick")
        before, ready = CaseSession.prepare_gather(self)
        report = ready["report"]
        self.save("random138-actual-created-report", report)
        frozen = self.parsed("FrozenInputs")
        self.save("random138-actual-frozen-inputs", frozen)
        self.save("random138-original3-actual-report-audit", audit_random_targets(report))
        self.save("random138-actual-report-v3-effects", audit_effects(report, frozen))
        repeated = json.loads(self.call("HeroActivationReviewObserver", "RepeatCapturedResolution"))
        self.save("random138-same-actual-attempt-frozen-order", repeated)
        assert repeated["sameAttempt"] and repeated["exactReportEquality"]
        assert repeated["runtimeReportUnchanged"] and repeated["liveEntityUnchanged"]
        assert repeated["first"] == report
        pointer = self.parsed("ClickGatheringMember", 138)
        self.save("random138-actual-member-popup-pointer", pointer)
        assert pointer["pointer"]["accepted"]
        pointer = self.parsed("ClickGatheringSwap")
        self.save("random138-actual-swap-pointer", pointer)
        assert pointer["pointer"]["accepted"] and pointer["selectedHero"] == 138
        swapped = self.wait(lambda: value if (value := self.parsed("Gathering"))
            and value["partyActions"] == ready["partyActions"] - 1 else None,
            "actual138 same-attempt native swap recalculation", 20)
        self.save("random138-actual-swapped-gathering", swapped)
        assert swapped["report"]["attemptId"] == report["attemptId"]
        assert CaseSession.positions(swapped["report"])[138] != CaseSession.positions(report)[138]
        self.save("random138-original3-swapped-report-audit", audit_random_targets(swapped["report"]))
        swapped_repeat = json.loads(self.call("HeroActivationReviewObserver", "RepeatCapturedResolution"))
        self.save("random138-swapped-original-attempt-seed-forwarding", swapped_repeat)
        assert swapped_repeat["exactReportEquality"] and swapped_repeat["first"] == swapped["report"]
        assert swapped_repeat["sameAttempt"] and swapped_repeat["runtimeReportUnchanged"] and swapped_repeat["liveEntityUnchanged"]
        for maximum in [1, 3]:
            detached = json.loads(self.call("HeroActivationReviewObserver", "DetachedFiveEnemyTargets", maximum))
            self.save("random138-detached-five-enemy-max" + str(maximum), detached)
            assert detached["sameAttempt"] and detached["exactReportEquality"]
            assert detached["runtimeReportUnchanged"] and detached["liveEntityUnchanged"]
            audited = audit_random_targets(detached["first"], maximum, declared_parameter=True)
            assert all(row["livingEnemies"] == 5 for row in audited["groups"])
            self.save("random138-detached-five-enemy-max" + str(maximum) + "-audit", audited)
        self.capture("random138-actual-seven-member-gathering")
        after = CaseSession.cancel_gather(self, "random138")
        for field in ["passedStages", "fightReceipts", "items", "lastFight"]:
            assert after["save"].get(field) == before["save"].get(field), field
        self.console("random138-cancelled-original-play-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        restored = self.state("random138-cancelled-full-restart")
        for field in ["passedStages", "fightReceipts", "items", "lastFight", "deployment"]:
            assert restored["save"].get(field) == after["save"].get(field), field
        self.console("random138-cancelled-restarted-console")
        self.save("random138-scoped-result", {"passed": True, "original138Maximum": 3,
            "detachedGenericMaximums": [1, 3], "detachedLivingEnemyCount": 5,
            "sameActualAttemptFrozenOrder": True, "actualGatheringCancelledWithoutSettlement": True,
            "actual138NativeSwapForwardsOriginalAttemptIdentity": True,
            "actualPlaybackNotCertifiedByThisCase": True, "naturalChapterEvidence": False})

    def reward_adaptation(self):
        initial = self.wait(lambda: value if (value := self.activation())["pages"] else None,
                            "actual saved pending138 page resumes", 30)
        assert initial["save"]["recruit"]["pendingRewards"][0]["heroId"] == 138
        self.begin_recording("actual-pending138-1920-2400-safe-area-layout")
        checks = []
        for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
            self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            geometry = self.wait(lambda: value if (value := json.loads(self.call(
                "HeroActivationReviewObserver", "Geometry"))) and value[0]["height"] == height
                and all(button["hitOwnsCenter"] for button in value[0]["buttons"]) else None,
                "actual reward button layout/raycast at " + str(height), 20)
            for button in geometry[0]["buttons"]:
                assert button["minimum"][0] >= -1 and button["minimum"][1] >= -1
                assert button["maximum"][0] <= 1081 and button["maximum"][1] <= height + 1
            current = self.activation()
            assert current["save"] == initial["save"]
            label = str(height) + ("-safe" if safe else "-full")
            self.save("reward138-geometry-" + label, geometry)
            if height in [1920, 2400]:
                self.capture("reward138-actual-" + label)
            checks.append({"height": height, "safe": safe, "actualRaycast": True})
        self.click("CloseClick")
        self.wait(lambda: not self.activation()["pages"] and not self.activation()["save"]["recruit"]["pendingRewards"],
                  "real2400safe acknowledgement", 15)
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.console("reward138-adaptation-original-play-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        assert not self.activation()["pages"] and not self.activation()["save"]["recruit"]["pendingRewards"]
        self.console("reward138-adaptation-restarted-console")
        self.save("reward-adaptation-scoped-result", {"passed": True, "sizes": checks,
            "actual2400safeAcknowledgement": True, "actual1920AcknowledgementInActivationCase": True,
            "inputIsActualPendingCommitFromDeclaredPrerequisiteCase": True, "naturalChapterEvidence": False})

    def reward_queue_ui(self):
        before = self.wait(lambda: value if (value := self.activation())["pages"] else None,
                           "declared127 pending receipt actual page", 30)
        assert [row["heroId"] for row in before["save"]["recruit"]["pendingRewards"]] == [127, 138]
        self.begin_recording("declared127-new-then138-duplicate-original-page-projection")
        self.wait(lambda: any(skeleton["active"] and skeleton["source"].endswith("hero_20027/Skeleton.asset")
            for page in self.activation()["pages"] for skeleton in page["skeletons"]),
            "127 actual configured Town model", 20)
        self.capture("declared127-actual-model-and-three-skills")
        self.click("CloseClick")
        duplicate = self.wait(lambda: value if len((value := self.activation())["save"]["recruit"]["pendingRewards"]) == 1
            and any(text["name"] == "Fragments" and text["active"] and "10" in text["text"]
                for page in value["pages"] for text in page["texts"]) else None,
            "same actual widget projects committed duplicate10", 20)
        assert not any(skeleton["active"] for page in duplicate["pages"] for skeleton in page["skeletons"])
        assert duplicate["save"]["items"] == before["save"]["items"]
        assert duplicate["save"]["recruit"]["heroes"] == before["save"]["recruit"]["heroes"]
        self.capture("declared138-duplicate10-hides-new-hero-model")
        self.console("reward-queue-original-play-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        restored = self.activation("declared138-duplicate-pending-restored")
        assert restored["save"] == duplicate["save"]
        self.begin_recording("declared138-duplicate-restored-2400safe-acknowledgement")
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
        self.call("EquipmentReviewObserver", "ApplySafeArea", True)
        self.wait(lambda: bool(json.loads(self.call("HeroActivationReviewObserver", "Geometry"))),
                  "duplicate page actual layout ready", 15)
        self.capture("declared138-duplicate10-2400-safe")
        self.click("CloseClick")
        self.wait(lambda: not self.activation()["pages"] and not self.activation()["save"]["recruit"]["pendingRewards"],
                  "actual duplicate acknowledgement without regrant", 15)
        after = self.activation("declared-queue-completely-acknowledged")
        assert after["save"]["items"] == before["save"]["items"]
        assert after["save"]["recruit"]["heroes"] == before["save"]["recruit"]["heroes"]
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.console("reward-queue-final-original-play-console")
        self.end_recording()
        self.save("reward-queue-scoped-result", {"passed": True, "parameters": [127, 138],
            "sameWidgetNewThenDuplicate": True, "duplicatePendingFullRestart": True,
            "actualDuplicateAcknowledgement2400safe": True, "declaredPresentationReceiptsOnly": True,
            "actualTaskGrantEvidence": False, "naturalChapterEvidence": False})

    def dispatch_observation(self):
        origin = json.loads(self.arguments.input.with_suffix(".origin.json").read_text(encoding="utf-8"))
        last, target = origin["lastClaim"], origin["targetTask"]
        before = self.state("dispatch-actual-loaded-task-boundary")
        assert not any(row["id"] == target for row in before["tasks"])
        assert self.task(last, before)["status"] == "Completed" and self.chapter()["tracked"] == last
        definition = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes").read_text(encoding="utf-8"))["data"][str(last)]
        self.begin_recording("declared-task-boundary-real-last-claim-dispatch" + str(target))
        self.claim(last, {str(row["Id"]): row["Num"] for row in definition["Rewards"]})
        dispatched = self.state("dispatch-same-play-target-observation")
        actual = self.task(target, dispatched)
        if self.arguments.expected_replay == "stale":
            assert actual["status"] == "Active" and actual["progress"] == 0
        else:
            assert actual["status"] == "Completed"
        for field in ["passedStages", "assemblies", "lastFight", "fightReceipts"]:
            assert dispatched["save"].get(field) == before["save"].get(field), field
        self.capture("dispatch-same-play-target-" + str(target))
        repeated = json.loads(self.call("FixedBattleReviewObserver", "RepeatProgress", last))
        self.save("dispatch-repeated-absolute-observation", repeated)
        assert repeated["aggregateUnchanged"] and repeated["tasksUnchanged"]
        self.console("dispatch-original-play-console")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        restored = self.state("dispatch-full-restart-target-observation")
        assert self.task(target, restored)["status"] == "Completed"
        self.unchanged(dispatched, restored)
        self.console("dispatch-restarted-console")
        self.save("dispatch-observation-scoped-result", {"target": target, "lastActualManualClaim": last,
            "expectedReplay": self.arguments.expected_replay,
            "samePlayStatus": actual["status"], "samePlayProgress": actual["progress"],
            "afterRestartStatus": self.task(target, restored)["status"],
            "capabilityPassed": self.arguments.expected_replay == "fresh",
            "missingReplayConfirmed": self.arguments.expected_replay == "stale", "naturalChapterEvidence": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--mode", choices=["detached", "activation-ui", "equipment", "equipment-insufficient", "random-targets", "reward-adaptation", "reward-queue-ui", "dispatch-observation"], required=True)
    parser.add_argument("--input-sha")
    parser.add_argument("--expected-replay", choices=["stale", "fresh"], default="stale")
    parser.add_argument("--stage", type=int, choices=[101003, 101004], default=101003)
    parser.add_argument("--target", type=int, choices=[6, 7], default=6)
    parser.add_argument("--run", action="store_true")
    args = parser.parse_args()
    args.input_kind = "declared-boundary-fixture"
    args.input_origin = "Explicit B capability fixture; see sibling .origin.json; no natural chapter claim."
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert json.loads(args.protection.read_text(encoding="utf-8"))["sha256"] == PROTECTION_SHA
    if args.mode == "reward-adaptation":
        assert args.input_sha and hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
        args.input_origin = "Unmodified actual pending60753 commit bytes from an explicitly declared prerequisite activation case; this UI replay never regrants a task."
    elif args.mode != "detached":
        origin = json.loads(args.input.with_suffix(".origin.json").read_text(encoding="utf-8"))
        assert origin["kind"] == "declared-boundary-fixture"
        assert hashlib.sha256(args.input.read_bytes()).hexdigest() == origin["fixtureSha256"]
    if not args.run:
        print(json.dumps({"offlineOnly": True, "candidate": check_manifest(args.manifest), "casesPassed": 0}))
        return
    session = BReview(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(args.manifest))
        session.save("full-namespace-before", namespace())
        session.start()
        setup = session.cli("console", "--type", "error", "--count", "100")
        session.save("preserved-pre-business-console", setup)
        if setup["totalCount"]:
            assert args.mode in ["equipment-insufficient", "random-targets"]
            assert setup["returnedCount"] == setup["totalCount"]
            assert all("KeyNotFoundException" in row["message"] and "60543" in row["message"]
                and "BattleEntrySystem.OnFinished" in row["message"] for row in setup["entries"])
            session.save("known-A-defect-retained-before-unrelated-B", {"A02Passed": False,
                "origin": "20261206-103947-party-natural-fixed-battle/original-play-console-before-teardown.json",
                "scope": "Only exact separately retained missing60543 result-presentation defect cleared before unrelated B capability. This does not change its failed status."})
            session.call("MiniwowUiAdaptationProbe", "ClearConsole")
        session.console("pre-business-console")
        session.install_exact_input()
        if args.mode == "detached":
            session.detached()
        elif args.mode == "activation-ui":
            session.activation_ui()
        elif args.mode == "random-targets":
            session.random_targets()
        elif args.mode == "reward-adaptation":
            session.reward_adaptation()
        elif args.mode == "reward-queue-ui":
            session.reward_queue_ui()
        elif args.mode == "dispatch-observation":
            session.dispatch_observation()
        else:
            session.equipment_counter()
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.save("original-play-error-before-teardown", session.cli("console", "--type", "error", "--count", "100"))
            session.capture("failure")
        except Exception:
            session.save("failure-diagnostic", {"traceback": traceback.format_exc()})
        raise
    finally:
        session.end_recording()
        status = session.wait_read(lambda: session.cli("run", "status"), "stable status before protected restore", 90)
        if status["isPlaying"] and session.backup is not None:
            session.restore_latest()
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "100"))


if __name__ == "__main__":
    main()
