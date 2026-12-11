"""Run one independent hospital scope with the established protected native runner.

Inputs are byte-checked and explicitly labelled; runtime evidence and detached
rule evidence remain separate. Default is offline; no work-order state is written.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import time

from run_hospital import HospitalReview, ROOT, execute, purchase_module


class HospitalBoundaryReview(HospitalReview):
    def assert_released(self, bindings):
        assert all(row["currentModelIsNull"] and not row["stillBoundToOldModel"]
            and row["oldModelSubscriptionCount"] == 0 and not row["oldPageProductionPending"]
            and row["oldPageFlightHandles"] == 0
            and (row["oldPageLists"] is None or row["oldPageLists"] == [0, 0, 0]) for row in bindings)

    def lifecycle(self, identity, active):
        self.call("HospitalReviewObserver", "RequestLifecycle", identity, active)
        field = "hospital" if identity == 10006 else "explore"
        value = self.wait(lambda: current if (current := json.loads(
            self.call("HospitalReviewObserver", "Lifecycle")))[field] == active else None,
            "actual system lifecycle " + field + "=" + str(active), 20)
        self.save(self.stamp("actual-system-lifecycle-" + field + "-" + str(active)), value)
        return value

    def stable(self, seconds, label):
        deadline = time.monotonic() + seconds
        return self.wait(lambda: self.hospital() if time.monotonic() >= deadline else None,
            label, seconds + 15)

    def begin_scope(self):
        self.install_exact_input()
        value = self.hospital("actual-boundary-input-loaded")
        expected = json.loads(json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))["home.homeentity.village"])
        assert value["saved"]["heroId"] == expected["heroId"]
        assert value["saved"]["buildings"] == expected["buildings"], "Reject stale entity input before business."
        assert value["saved"]["recruit"]["heroes"] == expected["recruit"]["heroes"]
        trace = self.output / ("actual-" + self.arguments.case + "-world-frames.jsonl")
        assert self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp(self.arguments.case + "-actual-native-operations"))
        self.scope_initial = value
        return value

    def open_hospital(self):
        self.walk_to(60018)
        self.growth_pointer("UIHomeBuildingEntries", "EnterClick")
        self.wait_page("UIHospital")
        self.save(self.stamp("actual-native-lists"),
            json.loads(self.call("MiniwowHospitalSystemSetup", "InspectLists")))
        self.save(self.stamp("actual-bound-recipes"),
            json.loads(self.call("HospitalReviewObserver", "Recipes")))

    def craft(self, product_id, amount=1):
        for batch in range(amount):
            result = self.pointer_recipe("Hospital", product_id)
            self.save(self.stamp("actual-craft-" + str(product_id) + "-" + str(batch)), result)
            started = time.monotonic()
            self.wait(lambda: time.monotonic() >= started + 3.1, "actual post-commit craft presentation", 8)
        return self.hospital(self.arguments.case + "-after-actual-crafting")

    def services(self):
        saved = self.hospital()["saved"]
        level_id = 60018000 + saved["buildings"]["60018"]
        return sorted([row for row in purchase_module.module.configuration("HomeBuildingGoods").values()
            if row["LevelID"] == level_id], key=lambda row: row["Order"])

    def injury(self, heroes, health):
        value = json.loads(self.call("HospitalReviewObserver", "SetDeclaredHealthSet",
            ",".join(str(hero) for hero in heroes), health))
        expected = copy.deepcopy(value["before"])
        for hero in heroes:
            if hero == expected["heroId"]:
                expected["healthPercent"] = health
            else:
                expected["recruit"]["health"][str(hero)] = health
        assert expected == value["after"], "Only the declared health input can change."
        self.injury_installed = True
        self.injury_fields = ["healthPercent" if hero == expected["heroId"]
            else "recruit.health[" + str(hero) + "]" for hero in heroes]
        self.save(self.stamp("declared-health-input"), value)
        return value

    def completed(self, heroes, excluded=None):
        excluded = excluded or set()
        def ready():
            value = self.hospital()
            receipts = set(value["saved"]["hospital"]["treatmentReceipts"]) - excluded
            visits = []
            for row in self.observed_visits.values():
                if row["heroId"] not in heroes or row["visitId"] not in receipts:
                    continue
                current = value["saved"]["hospital"]["visits"].get(str(row["heroId"]))
                replaced = current is not None and current["visitId"] != row["visitId"]
                if row["phase"] == "Complete" or replaced:
                    visits.append({**row, "completionEvidence": "direct observed Complete" if row["phase"] == "Complete"
                        else "actual next visit observed; Request replaces only after world Complete; raw prior phase retained"})
            return {"state": value, "visits": visits} if set(row["heroId"] for row in visits) == set(heroes) else None

        return self.wait(ready, "actual paid recovery and discharge for " + str(heroes), 150)

    def capacity(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 11
        heroes = [129, 133, 139, 127]
        assert all(hero in initial["saved"]["recruit"]["heroes"] for hero in heroes)
        self.open_hospital()
        self.craft(77102, 4)
        before = self.hospital("before-four-declared-real-patients")
        self.injury(heroes, 20)

        def three_plus_one():
            value = self.hospital()
            visits = [row for row in value["visits"] if row["heroId"] in heroes]
            healing = [row for row in visits if row["phase"] == "Healing"]
            waiting = [row for row in visits if row["phase"] == "Waiting" and row["waitReason"] == "Full"]
            return {"state": value, "healing": healing, "waiting": waiting} if len(healing) == 3 and len(waiting) == 1 else None

        capacity = self.wait(three_plus_one, "three actual paid patients plus fourth full-capacity waiter", 100)
        self.save("actual-capacity-three-paid-plus-fourth-waiting", capacity)
        self.save("actual-capacity-three-native-patient-bindings",
            json.loads(self.call("HospitalReviewObserver", "Patients")))
        retained = json.loads(self.call("HospitalReviewObserver", "RetainWidgetBindings"))
        self.save("actual-nonempty-page-child-bindings-retained", retained)
        self.close_page("UIHospital")
        old_bindings = json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings"))
        self.save("actual-closed-page-old-child-binding-lifetime", old_bindings)
        self.assert_released(old_bindings)
        self.open_hospital()
        self.save("actual-reopened-page-old-child-binding-lifetime",
            json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings")))
        self.call("HospitalReviewObserver", "ReleaseRetainedWidgetBindings")
        assert len({row["heroId"] for row in capacity["healing"]}) == 3
        assert capacity["waiting"][0]["paidGold"] == 0 and capacity["waiting"][0]["startTicks"] == 0
        result = self.completed(heroes)
        after = result["state"]["saved"]
        assert len(result["visits"]) == 4 and all(row["productId"] == 77102 for row in result["visits"])
        for hero in heroes:
            visit = next(row for row in result["visits"] if row["heroId"] == hero)
            assert after["heroGoldById"][str(hero)] == before["saved"]["heroGoldById"][str(hero)] - visit["paidGold"]
            assert after["recruit"]["health"][str(hero)] == 100
        assert after["items"].get("77102", 0) == before["saved"]["items"].get("77102", 0) - 4
        collected = sum(value for receipt, value in after["hospital"]["collectionReceipts"].items()
            if receipt not in before["saved"]["hospital"]["collectionReceipts"])
        assert after["hospitalRevenue"] + collected == before["saved"]["hospitalRevenue"] \
            + sum(row["paidGold"] for row in result["visits"])
        self.save("capacity-four-real-treatments-result", {"passed": True, "result": result,
            "declaredInput": "level11 and future herb77002; four health values only; all medicine really crafted",
            "naturalRegionAcquisitionClaimed": False, "wholeSystemAccepted": False})
        self.save("actual-capacity-list-cleared", json.loads(self.call("HospitalReviewObserver", "Patients")))

    def effects(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 51
        self.open_hospital()
        goods = self.services()
        assert [row["RecoveryPercent"] for row in goods] == [5, 5, 15, 50, 80, 100]
        for row in goods:
            self.craft(row["ProductID"])
        before = self.hospital("actual-six-types-really-crafted-before-injury")
        assert all(before["saved"]["items"].get(str(row["ProductID"]), 0) == 1 for row in goods)
        self.injury([139], 1)
        first = self.completed([139])

        def first_five():
            value = self.hospital()
            rows = [row for row in self.observed_visits.values() if row["heroId"] == 139
                and row["visitId"] in value["saved"]["hospital"]["treatmentReceipts"]]
            return {"state": value, "visits": rows} if len(rows) == 5 \
                and rows[-1]["phase"] == "Complete" else None

        first = self.wait(first_five, "actual ordered first five medicine effects until above80", 180)
        rows = sorted(first["visits"], key=lambda row: row["startTicks"])
        assert [row["productId"] for row in rows] == [row["ProductID"] for row in goods[:5]]
        assert [row["recoveredHealth"] for row in rows] == [5, 5, 15, 50, 24]
        assert rows[0]["endTicks"] == rows[0]["startTicks"], "Oldest level51 medicine must retain zero time."
        excluded = set(first["state"]["saved"]["hospital"]["treatmentReceipts"])
        self.save("actual-five-ordered-effects-and-zero-second-result", first)
        self.injury([139], 1)
        second = self.completed([139], excluded)
        sixth = second["visits"][0]
        assert sixth["productId"] == 77106 and sixth["recoveryPercent"] == 100 and sixth["recoveredHealth"] == 99
        assert second["state"]["saved"]["recruit"]["health"]["139"] == 100
        assert all(second["state"]["saved"]["items"].get(str(row["ProductID"]), 0) == 0 for row in goods)
        self.save("actual-six-medicine-effects-result", {"passed": True, "firstFive": first,
            "sixth": second, "sourceIsDeclaredFutureLevelAndMaterials": True,
            "onlyAdditionalHealthInputs": ["139=1 twice"], "wholeSystemAccepted": False})

    def eligibility(self):
        self.begin_scope()
        self.open_hospital()
        self.craft(77101, 2)
        before = self.hospital("before-real-health-eligibility-boundaries")
        for health in [81, 100, 0]:
            self.injury([139], health)
            value = self.stable(3, "actual health" + str(health) + " never auto-admits nonprimary139")
            assert value["saved"]["heroGoldById"]["139"] == before["saved"]["heroGoldById"]["139"]
            assert value["saved"]["items"].get("77101", 0) == before["saved"]["items"].get("77101", 0)
            assert not any(row["heroId"] == 139 and row["phase"] != "Complete" for row in value["visits"])
            self.save("actual-nonprimary-health-" + str(health) + "-refusal", value)
        excluded = set(before["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 80)
        result = self.completed([139], excluded)
        assert result["visits"][0]["productId"] == 77101
        assert result["visits"][0]["recoveredHealth"] == 5
        assert result["state"]["saved"]["recruit"]["health"]["139"] == 85
        stable = self.stable(3, "above80 remains85 without forced refill or second automatic service")
        assert stable["saved"]["hospital"]["treatmentReceipts"] == result["state"]["saved"]["hospital"]["treatmentReceipts"]
        assert stable["saved"]["items"].get("77101", 0) == result["state"]["saved"]["items"].get("77101", 0)
        self.save("actual-80-threshold-and85-final-health", {"passed": True, "completed": result,
            "stableAboveThreshold": stable, "wholeSystemAccepted": False})

    def tail_effects(self):
        initial = self.begin_scope()
        level = initial["saved"]["buildings"]["60018"]
        assert level in [11, 21, 31, 41]
        self.open_hospital()
        self.craft(77101)
        before = self.hospital("actual-original-oldest-medicine-before-low-health")
        excluded = set(before["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 1)
        result = self.completed([139], excluded)
        visit = result["visits"][0]
        expected = {11: 80, 21: 50, 31: 15, 41: 5}[level]
        assert visit["productId"] == 77101 and visit["recoveryPercent"] == expected
        assert visit["recoveredHealth"] == expected
        assert result["state"]["saved"]["recruit"]["health"]["139"] == 1 + expected
        assert result["state"]["saved"]["items"].get("77101", 0) == 0
        assert result["state"]["saved"]["heroGoldById"]["139"] == before["saved"]["heroGoldById"]["139"] - visit["paidGold"]
        self.save("actual-level-tail-alignment-without-forced-fill", {"passed": True, "level": level,
            "result": result, "declaredInputs": "future level and health139=1 only; oldest herb is lawful original stock",
            "wholeSystemAccepted": False})
        if expected < 80:
            def shortage_waiter():
                value = self.hospital()
                return value if any(row["heroId"] == 139 and row["phase"] == "Waiting"
                    and row["waitReason"] == "NoMedicine" for row in value["visits"]) else None

            waiting = self.wait(shortage_waiter, "actual still-injured hero arrives at medicine-shortage waiting point", 30)
            self.page("UIHospital", "actual-low-health-no-medicine-waiting-feedback")
            self.capture("actual-low-health-no-medicine-waiting-feedback")
            excluded = set(waiting["saved"]["hospital"]["treatmentReceipts"])
            self.craft(77101)
            second = self.completed([139], excluded)
            assert second["visits"][0]["recoveredHealth"] == min(expected, 100 - (1 + expected))
            assert second["state"]["saved"]["heroGoldById"]["139"] == waiting["saved"]["heroGoldById"]["139"] - second["visits"][0]["paidGold"]
            self.save("actual-unpaid-medicine-shortage-then-real-craft-wake", {"waiting": waiting,
                "actualSecondTreatment": second, "additionalSyntheticInjury": False,
                "passed": True, "wholeSystemAccepted": False})

    def zero_world(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 51
        self.open_hospital()
        self.craft(77101)
        self.close_page("UIHospital")
        before = self.hospital("actual-main-world-visible-before-zero-second-heal")
        excluded = set(before["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 80)
        result = self.completed([139], excluded)
        visit = result["visits"][0]
        assert visit["startTicks"] == visit["endTicks"] and visit["paidGold"] == 125
        assert visit["recoveredHealth"] == 5
        assert result["state"]["saved"]["recruit"]["health"]["139"] == 85
        self.stable(3, "actual world payment and5percent float finish independently with Main visible")
        self.save("actual-zero-second-main-world-feedback", {"passed": True, "result": result,
            "hospitalPageClosedBeforeDeclaredHealth": True, "wholeSystemAccepted": False})

    def layering(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 11
        heroes = [129, 133, 139, 127]
        self.injury(heroes, 20)
        def waiting():
            value = self.hospital()
            rows = [row for row in value["visits"] if row["heroId"] in heroes
                and row["phase"] == "Waiting" and row["waitReason"] == "NoMedicine"]
            return value if len(rows) == 4 else None

        waiters = self.wait(waiting, "four real low-health owners wait without medicine", 60)
        assert waiters["world"]["visibility"]["alpha"] == 1
        self.capture("actual-main-four-medicine-shortage-world-captions")
        self.open_hospital()
        hidden = self.hospital("actual-facility-hides-world-parent-alpha-not-business")
        assert hidden["world"]["visibility"]["alpha"] == 0
        self.craft(77102)
        def one_paid():
            value = self.hospital()
            rows = [row for row in value["visits"] if row["heroId"] in heroes and row["phase"] == "Healing"]
            return {"state": value, "visit": rows[0]} if len(rows) == 1 and len(value["uiPatients"]) == 1 else None

        paid = self.wait(one_paid, "real patient Widget continues while world alpha is zero", 30)
        assert paid["state"]["world"]["visibility"]["alpha"] == 0
        self.page("UIHospital", "actual-world-hidden-patient-widget-visible")
        self.capture("actual-world-hidden-patient-widget-visible")
        self.close_page("UIHospital")
        main = self.stable(1, "real return restores current waiting captions without resetting work")
        assert main["world"]["visibility"]["alpha"] == 1
        self.capture("actual-main-restores-current-world-waiting")
        self.open_hospital()
        reopened = self.hospital("actual-facility-reopen-world-hidden-patient-deadline-retained")
        assert reopened["world"]["visibility"]["alpha"] == 0
        result = self.completed([paid["visit"]["heroId"]])
        assert result["visits"][0]["visitId"] == paid["visit"]["visitId"]
        assert result["visits"][0]["endTicks"] == paid["visit"]["endTicks"]
        assert result["state"]["saved"]["hospital"]["treatments"] == initial["saved"]["hospital"]["treatments"] + 1
        assert result["state"]["saved"]["hospital"]["crafts"].get("77102", 0) == 1
        self.close_page("UIHospital")
        final = self.stable(3, "world alpha returns with one actual recovery and no presentation replay")
        assert final["world"]["visibility"]["alpha"] == 1
        assert final["saved"]["hospital"]["treatmentReceipts"] == result["state"]["saved"]["hospital"]["treatmentReceipts"]
        self.save("actual-facility-world-alpha-and-live-patient-boundary", {"passed": True,
            "waiting": waiters, "hidden": hidden, "paidWhileHidden": paid,
            "main": main, "reopened": reopened, "completed": result, "final": final,
            "canvasGroupHidingOnlyNotActiveSelf": True, "wholeSystemAccepted": False})

    def inn_layering(self):
        self.begin_scope()
        def hungry_inn_waiters():
            value = self.hospital()
            waiting = [row for row in value["saved"]["inn"]["visits"].values()
                if row["phase"] == 1 and row["waitReason"] == 3]
            return value if len(waiting) >= 2 and not value["visits"] else None

        before = self.wait(hungry_inn_waiters, "actual healthy heroes wait at Inn without food; no hospital visits", 90)
        assert before["world"]["layers"]["inn"]["alpha"] == 1
        self.capture("actual-main-real-Inn-NoFood-world-captions")
        self.open_hospital()
        inside = self.stable(3, "actual Inn NoFood persists while hospital whole page covers Main")
        assert inside["world"]["layers"]["inn"]["alpha"] == 0
        assert inside["world"]["layers"]["hospital"]["alpha"] == 0
        assert inside["world"]["layers"]["equipment"]["alpha"] == 0
        assert sum(row["phase"] == 1 and row["waitReason"] == 3
            for row in inside["saved"]["inn"]["visits"].values()) >= 2
        self.page("UIHospital", "actual-whole-hospital-with-Inn-NoFood-world-layer-hidden")
        self.capture("actual-whole-hospital-with-Inn-NoFood-world-layer-hidden")
        self.close_page("UIHospital")
        main = self.stable(1, "real close restores current Inn captions with waiting business still alive")
        assert main["world"]["layers"]["inn"]["alpha"] == 1
        self.capture("actual-Main-Inn-captions-restored-without-business-reset")
        assert inside["saved"]["inn"]["mealReceipts"] == before["saved"]["inn"]["mealReceipts"] == main["saved"]["inn"]["mealReceipts"]
        self.save("actual-Inn-NoFood-world-layer-hospital-repro", {"operationsPassed": True,
            "before": before, "inside": inside, "main": main,
            "actualMediaMustConfirmNoChatCoversPage": True, "wholeSystemAccepted": False})

    def automatic(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 51
        self.open_hospital()
        goods = self.services()
        before = self.hospital("before-real-automatic-switch")
        assert not before["saved"]["hospital"]["automatic"]
        self.pointer_page("UIHospital", "AutoClick")
        self.wait(lambda: self.hospital()["saved"]["hospital"]["workId"], "actual first online auto batch", 15)
        self.pointer_recipe("Hospital", 77101)
        self.close_page("UIHospital")

        def target():
            value = self.hospital()
            return value if all(value["saved"]["items"].get(str(row["ProductID"]), 0) == 10 for row in goods) else None

        result = self.wait(target, "actual all six auto targets of10 with real manual concurrency and page closed", 240)
        assert all(result["saved"]["hospital"]["crafts"][str(row["ProductID"])]
            - before["saved"]["hospital"]["crafts"].get(str(row["ProductID"]), 0) == 10 for row in goods)
        assert result["saved"]["hospital"]["automatic"] and result["saved"]["hospital"]["workId"] is None
        self.save("actual-automatic-six-targets-result", {"passed": True, "before": before,
            "after": result, "manualBatches": 1, "automaticBatches": 59,
            "rawTraceMustVerifyOriginalOrderAndThreeSecondCadence": True, "wholeSystemAccepted": False})
        self.end_recording()
        self.begin_recording(self.stamp("automatic-real-consumption-switch-and-exit"))
        self.open_hospital()
        over_target = self.pointer_recipe("Hospital", 77106)
        assert over_target["after"]["saved"]["items"].get("77106", 0) == 11
        above_ten = self.stable(4, "actual manually produced11 is retained and automatic does not subtract or overproduce")
        assert above_ten["saved"]["items"].get("77106", 0) == 11
        assert above_ten["saved"]["hospital"]["workId"] is None
        self.save("actual-existing-stock-above-target-ten-retained", {"pointer": over_target,
            "held": above_ten, "passed": True, "wholeSystemAccepted": False})
        excluded = set(result["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 80)
        consumed = self.completed([139], excluded)
        visit = consumed["visits"][0]
        assert visit["recoveredHealth"] == 5 and visit["productId"] == 77101
        self.wait(lambda: self.hospital()["saved"]["hospital"]["workId"],
            "actual post-consumption online work before exit", 10)
        concurrent = self.pointer_recipe("Hospital", 77101)
        assert concurrent["before"]["saved"]["items"].get("77101", 0) == 9
        assert concurrent["after"]["saved"]["items"].get("77101", 0) == 10
        after_race = self.stable(3.5, "actual manual fills9-to10 while auto work awaits; deadline cannot overproduce")
        assert after_race["saved"]["items"].get("77101", 0) == 10
        assert after_race["saved"]["hospital"]["crafts"] == concurrent["after"]["saved"]["hospital"]["crafts"]
        self.save("actual-consumer-manual-and-pending-auto-target-conservation", {"firstRealConsumption": consumed,
            "actualManual9to10": concurrent, "afterOriginalAutoDeadline": after_race, "passed": True,
            "wholeSystemAccepted": False})
        excluded = set(after_race["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 80)
        self.completed([139], excluded)
        self.wait(lambda: self.hospital()["saved"]["hospital"]["workId"],
            "second actual consumption creates fresh pending work for switch-off interruption", 10)
        self.pointer_page("UIHospital", "AutoClick")
        switched_off = self.hospital("actual-auto-switch-off-clears-uncommitted-work")
        assert not switched_off["saved"]["hospital"]["automatic"]
        assert switched_off["saved"]["hospital"]["workId"] is None
        held = self.stable(4, "actual switch off cancels unfinished work without output")
        assert held["saved"]["hospital"]["crafts"] == switched_off["saved"]["hospital"]["crafts"]
        self.pointer_page("UIHospital", "AutoClick")
        self.wait(lambda: self.hospital()["saved"]["hospital"]["workId"],
            "real reenabled switch starts new pending work", 10)
        self.save("actual-auto-switch-off-and-on-result", {"disabled": switched_off, "held": held,
            "passed": True, "wholeSystemAccepted": False})
        self.end_recording()
        self.return_login("normal exit while automatic work is pending; no offline catchup")
        persisted = json.loads(json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))["home.homeentity.village"])
        assert persisted["hospital"]["automatic"] and persisted["hospital"]["workId"] is None
        self.cli("run", "stop")
        self.wait_read(lambda: not (status := self.cli("run", "status"))["isPlaying"]
            and not status["isPlayingOrWillChangePlaymode"], "actual auto exit fully stopped", 60)
        offline_began = time.monotonic()
        self.wait(lambda: time.monotonic() >= offline_began + 5, "declared real offline interval", 10)
        restart_trace = self.output / "actual-auto-restart-before-Home-birth-frames.jsonl"
        self.startup_trace_pending = restart_trace
        self.full_restart()
        self.load_observer()
        resumed = self.hospital("actual-auto-restart-before-new-online-batch")
        birth_rows = [json.loads(line) for line in restart_trace.read_text(encoding="utf-8-sig").splitlines()]
        birth = next(row for row in birth_rows if row.get("present") and row["saved"].get("hospital") is not None)
        assert birth["saved"]["hospital"]["crafts"] == persisted["hospital"]["crafts"], \
            "An actual synchronous new Home must not receive an offline batch."
        if resumed["saved"]["hospital"]["crafts"] != persisted["hospital"]["crafts"]:
            changed = next(row for row in birth_rows if row.get("present")
                and row["saved"]["hospital"]["crafts"] != persisted["hospital"]["crafts"])
            works = [row for row in birth_rows if row.get("present") and row["saved"]["hospital"]["workId"]]
            assert works and changed["utcTicks"] >= works[0]["saved"]["hospital"]["workEndTicks"]
        assert resumed["saved"]["hospital"]["automatic"]
        self.save("actual-automatic-exit-no-catchup-result", {"passed": True, "persisted": persisted,
            "actualHomeBirth": birth, "resumed": resumed, "actualRestartTrace": str(restart_trace),
            "realOfflineSeconds": time.monotonic() - offline_began,
            "wholeSystemAccepted": False})

    def rules(self):
        self.begin_scope()
        output = self.output / "detached-actual-rule-results.json"
        result = json.loads(self.call("HospitalRulesReview", "Verify", str(output.resolve())))
        self.save("detached-rule-summary", result)
        assert result["passed"] and result["liveUnchanged"]

    def sprites(self):
        self.begin_scope()
        assert self.call("HospitalSpriteReview", "Begin").lower() == "true"
        result = self.wait(lambda: value if (value := json.loads(self.call("HospitalSpriteReview", "Snapshot")))["pending"] == 0
            and len(value["entries"]) == 13 else None, "actual configured thirteen XRes Sprite callbacks", 30)
        self.save("actual-thirteen-XRes-Sprite-loads", result)
        assert all(row["loaded"] and row["actualType"] == "UnityEngine.Sprite"
            and row["actualPath"] == row["path"] for row in result["entries"])

    def random_battle(self):
        audit = HospitalReview.random_battle.__globals__["audit"]
        self.close_pages()
        current = self.ensure_discovery()
        self.arguments.mode = "random-natural"
        self.end_recording()
        self.begin_recording(self.stamp("real-random-income-map-assembly-and-battle"))
        before = self.state(self.stamp("real-random-before-entry"))
        assert before["save"]["items"].get("83008", 0) > 0, "A real retained horn is required; never grant one."
        self.click("MapClick")
        self.native_click("BattleRandomMapCellView")
        self.wait(lambda: any(page["type"] == "BattleRandomEntranceView"
            for page in self.dungeon()["pages"]), "real original random preview", 30)
        self.stable(2.25, "actual stable battle preview while normal passive exploration continues")
        self.capture(self.stamp("real-random-native-preview"))
        preview = self.dungeon(self.stamp("real-random-preview-inputs"))
        assert preview["saved"]["items"].get("83008", 0) == before["save"]["items"].get("83008", 0)
        assert preview["saved"]["fightReceipts"] == before["save"]["fightReceipts"]
        self.save("actual-preview-unrelated-passive-item-changes", {
            "beforeExplore": before["save"]["explore"], "afterExplore": preview["saved"]["explore"],
            "differences": {item: [before["save"]["items"].get(item, 0), preview["saved"]["items"].get(item, 0)]
                for item in set(before["save"]["items"]) | set(preview["saved"]["items"])
                if before["save"]["items"].get(item, 0) != preview["saved"]["items"].get(item, 0)},
            "noGameStateWrittenByThisObservation": True})
        page = next(page for page in preview["pages"] if page["type"] == "BattleRandomEntranceView")
        gather = next(button for button in page["buttons"] if "Gather" in button["name"] or button["name"] == "BattleBtn")
        self.native_click("BattleRandomEntranceView", gather["name"])
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
            and value["depart"]["hitOwnsCenter"] else None, "actual random gathering with declared injured poor owner", 80)
        report = ready["report"]
        assert report["eventId"] == current["eventId"] and report["stageId"] == 201001
        paid = self.state(self.stamp("real-random-paid-and-frozen"))
        assert paid["save"]["items"].get("83008", 0) == before["save"]["items"].get("83008", 0) - 1
        self.save("real-random-preplay-report-audit", audit(report))
        self.save("real-random-frozen-inputs", self.parsed("FrozenInputs"))
        self.save("real-random-departure-pointer", self.parsed("ClickDeparture"))
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["ready"], "real random room assets", 80)
        self.click("ContinueClick")
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["finished"], "real random battle terminal", 600)
        terminal = self.state(self.stamp("real-random-terminal"))
        completed = terminal["save"]["lastFight"]
        assert completed["attemptId"] == report["attemptId"]
        self.save("real-random-conserved-ledger", audit(completed, paid["save"], terminal["save"]))
        self.stable(3.5, "real original random result presentation")
        self.capture(self.stamp("real-random-result"))
        self.click("ContinueClick")
        self.wait(lambda: self.state()["runtime"] is None and self.state()["input"], "real random battle returns Home", 45)
        self.dungeon(self.stamp("real-random-return-before-tax-route"))
        self.console(self.stamp("real-random-current-console"))
        self.end_recording()

        return completed

    def poor_income(self):
        initial = self.begin_scope()
        assert initial["saved"]["heroGoldById"]["138"] == 18
        assert initial["saved"]["buildings"]["60018"] == 1
        self.open_hospital()
        self.craft(77101)
        before = self.hospital("actual-medicine-crafted-for-poor-owner")
        if initial["saved"]["recruit"]["health"].get("138", 100) != 50:
            self.injury([138], 50)

        def poor():
            value = self.hospital()
            return value if any(row["heroId"] == 138 and row["phase"] == "Waiting"
                and row["waitReason"] == "NoGold" and row["paidGold"] == 0 for row in value["visits"]) else None

        waiting = self.wait(poor, "real owned138 wallet18 cannot pay hospital final50", 50)
        held = self.stable(3, "real poor hospital waiter remains unpaid without other-wallet subsidy")
        assert held["saved"]["heroGoldById"]["138"] == 18
        assert held["saved"]["items"].get("77101", 0) == before["saved"]["items"].get("77101", 0)
        self.capture("actual-poor-hospital-waiter-before-real-income")
        self.close_page("UIHospital")
        completed = self.random_battle()
        members = {member["ownedHeroId"] for lane in completed["formation"] for member in lane["members"]}
        assert 138 in members and completed["won"], "A real battle won by actual138 must fund the wake."
        self.begin_recording(self.stamp("actual-earned138-tax-and-hospital-recheck"))
        current = self.hospital("actual138-real-battle-income-before-tax-route")
        taxes = [row for row in current["saved"]["tax"]["entries"].values()
            if row["heroId"] == 138 and row["attemptId"] == completed["attemptId"]]
        assert taxes and sum(row["net"] for row in taxes) >= 32
        result = self.completed([138])
        visit = result["visits"][0]
        assert visit["paidGold"] == 50 and visit["recoveredHealth"] == 50
        assert result["state"]["saved"]["heroGoldById"]["138"] == 18 + sum(row["net"] for row in taxes) - 50
        assert all(row["submitted"] for row in result["state"]["saved"]["tax"]["entries"].values()
            if row["heroId"] == 138 and row["attemptId"] == completed["attemptId"])
        self.save("actual-poor-personal-income-hospital-wake", {"passed": True, "initial": initial,
            "waiting": waiting, "heldWithoutSubsidy": held, "actualWonReport": completed,
            "actualFormation": sorted(members), "actualTaxEntries": taxes, "result": result,
            "moneyInventoryOwnershipOrSeedInjection": False, "wholeSystemAccepted": False})

    def shortage(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 51
        assert all(initial["saved"]["items"].get(str(item), 0) == 0 for item in range(77002, 77007))
        self.open_hospital()
        self.pointer_recipe("Hospital", 77102)
        self.wait_page("UIHospitalMaterialBubble")
        self.capture("actual-future-material-shortage-source-disabled")
        self.page("UIHospitalMaterialBubble", "actual-future-material-shortage-bubble")
        self.close_page("UIHospitalMaterialBubble")
        self.pointer_page("UIHospital", "AutoClick")
        paused = self.wait(lambda: value if (value := self.hospital())["saved"]["items"].get("77101", 0) == 10
            and value["saved"]["hospital"]["workId"] is None else None,
            "actual automatic oldest target then future-herb shortage pause", 80)
        held = self.stable(4, "actual insufficient future herb causes no production or deduction")
        assert held["saved"]["hospital"]["crafts"] == paused["saved"]["hospital"]["crafts"]
        fixture = json.loads(self.call("HospitalReviewObserver", "RestockDeclaredFutureMaterial", 77002, 1))
        expected = copy.deepcopy(fixture["before"])
        expected["items"]["77002"] = expected["items"].get("77002", 0) + 1
        assert fixture["after"] == expected
        self.save("declared-single-future-herb-restock-only", fixture)
        resumed = self.wait(lambda: value if (value := self.hospital())["saved"]["items"].get("77102", 0) == 1
            and value["saved"]["hospital"]["workId"] is None else None,
            "actual online three-second batch resumes after declared raw-herb restock", 20)
        assert resumed["saved"]["items"].get("77002", 0) == 0
        self.save("actual-shortage-pause-and-resume", {"passed": True, "paused": paused,
            "held": held, "declaredFutureHerb": fixture, "resumed": resumed,
            "naturalFutureMaterialAcquisitionClaimed": False, "wholeSystemAccepted": False})

    def paid_unload(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 11
        self.open_hospital()
        self.craft(77102, 2)
        self.injury([139], 50)

        def healing():
            value = self.hospital()
            visit = next((row for row in value["visits"] if row["heroId"] == 139 and row["phase"] == "Healing"), None)
            return {"state": value, "visit": visit} if visit else None

        paid = self.wait(healing, "actual paid nine-second service before system unloading", 60)
        self.close_page("UIHospital")
        self.lifecycle(10006, False)
        inactive = self.stable(11, "real deadline elapses while hospital clock is detached")
        assert inactive["saved"]["heroGoldById"]["139"] == paid["state"]["saved"]["heroGoldById"]["139"]
        assert inactive["saved"]["items"].get("77102", 0) == paid["state"]["saved"]["items"].get("77102", 0)
        self.lifecycle(10006, True)
        first = self.completed([139])
        assert first["visits"][0]["visitId"] == paid["visit"]["visitId"]
        assert first["visits"][0]["endTicks"] == paid["visit"]["endTicks"]
        excluded = set(first["state"]["saved"]["hospital"]["treatmentReceipts"])
        self.injury([139], 50)
        second_paid = self.wait(healing, "second actual paid service before whole-session exit", 60)
        self.end_recording()
        self.return_login("actual paid hospital treatment exits through normal session lifecycle")
        self.cli("run", "stop")
        self.wait_read(lambda: not (value := self.cli("run", "status"))["isPlaying"]
            and not value["isPlayingOrWillChangePlaymode"], "paid-service actual stop", 60)
        deadline = time.monotonic() + 11
        self.wait(lambda: time.monotonic() >= deadline, "actual stopped interval beyond paid deadline", 20)
        self.full_restart()
        self.load_observer()
        self.begin_recording(self.stamp("actual-paid-reload-completes-once"))
        second = self.completed([139], excluded)
        assert second["visits"][0]["visitId"] == second_paid["visit"]["visitId"]
        assert second["visits"][0]["endTicks"] == second_paid["visit"]["endTicks"]
        assert second["state"]["saved"]["heroGoldById"]["139"] == second_paid["state"]["saved"]["heroGoldById"]["139"]
        self.save("actual-paid-unload-and-session-reload-once", {"passed": True, "paid": paid,
            "detached": inactive, "reattached": first, "secondPaid": second_paid,
            "secondComplete": second, "wholeSystemAccepted": False})

    def purchase_competition(self):
        initial = self.begin_scope()
        hero = 127
        equipment = next(row for row in initial["saved"]["blacksmith"]["shelf"] if row["recipeId"] == 110101)
        assert initial["saved"]["blacksmith"]["equipped"][str(hero)]["recipeId"] == 110001
        assert initial["saved"]["items"].get("77101", 0) == 0
        price = purchase_module.module.configuration("BlacksmithRecipe")["110101"]["Price"]
        self.injury([hero], 50)
        def waiting():
            value = self.hospital()
            return value if any(row["heroId"] == hero and row["phase"] == "Waiting"
                and row["waitReason"] == "NoMedicine" for row in value["visits"]) else None

        self.wait(waiting,
            "actual127 waits without medicine before actual better-weapon purchase", 50)
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        for attempt in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                "actual owned127 buyer-list pointer drag", 15)
        self.pointer("ClickHero", hero)
        self.pointer("ClickEquipment", equipment["id"])
        trace = self.output / "actual-purchase-and-hospital-competition-counter-frames.jsonl"
        self.purchase("Start", str(trace.resolve()))
        pointers = json.loads(self.purchase("ConfirmAndClose"))
        self.save("actual-unpaid-hospital-owner-real-purchase-confirm-close", pointers)
        assert pointers["confirm"]["accepted"] and pointers["close"]["accepted"]
        reservation = next(row for row in pointers["confirm"]["after"]["purchases"] if row["heroId"] == hero)
        assert not reservation["committed"]
        sold = self.wait(lambda: value if (value := self.hospital())["saved"]["blacksmith"]["equipped"].get(str(hero), {}).get("id") == equipment["id"]
            else None, "real higher-priority counter arrival and original half-second sale", 120)
        assert sold["saved"]["heroGoldById"][str(hero)] == initial["saved"]["heroGoldById"][str(hero)] - price
        assert sold["saved"]["recruit"]["health"][str(hero)] == 50
        self.stable(8, "original purchase action wait and independent feedback finish")
        self.purchase("Stop")
        self.open_hospital()
        self.craft(77101)
        result = self.completed([hero])
        assert result["state"]["saved"]["heroGoldById"][str(hero)] == initial["saved"]["heroGoldById"][str(hero)] - price - 50
        assert result["visits"][0]["paidGold"] == 50 and result["visits"][0]["recoveredHealth"] == 50
        self.save("actual-unpaid-hospital-yields-real-weapon-purchase-then-treatment", {"passed": True,
            "inputOriginalActuallyForgedEquipment": equipment, "reservation": reservation,
            "actualCounterTrace": str(trace), "sold": sold, "treatment": result,
            "stockWalletReceiptOrSeedInjection": False, "wholeSystemAccepted": False})

    def retired(self):
        self.begin_scope()
        self.lifecycle(10009, False)
        self.injury([139], 50)
        def pending():
            value = self.hospital()
            return value if any(row["heroId"] == 139 and row["phase"] == "GoingToWait"
                for row in value["visits"]) else None

        self.wait(pending,
            "actual unpaid route before ordinary hospital unloading", 40)
        retired = json.loads(self.call("HospitalReviewObserver", "RetainAndUnload", 139))
        self.save("actual-unpaid-route-retired-by-system-unload", retired)
        assert retired["before"]["saved"]["heroGoldById"] == retired["after"]["saved"]["heroGoldById"]
        assert retired["before"]["saved"]["items"] == retired["after"]["saved"]["items"]
        assert not retired["lifecycle"]["hospital"] and not retired["lifecycle"]["treatmentClock"]
        replay = json.loads(self.call("HospitalReviewObserver", "ReplayRetiredRoute"))
        self.save("actual-unloaded-owner-old-route-replay", replay)
        assert replay["before"]["saved"] == replay["after"]["saved"]
        assert replay["before"]["actors"] == replay["after"]["actors"]

        self.lifecycle(10006, True)
        self.stable(1, "ordinary system reattachment creates fresh owner route")
        replay = json.loads(self.call("HospitalReviewObserver", "ReplayRetiredRoute"))
        self.save("actual-reattached-new-owner-rejects-retired-route", replay)
        assert replay["before"]["saved"] == replay["after"]["saved"]
        assert replay["before"]["actors"] == replay["after"]["actors"]
        self.end_recording()
        self.return_login("normal Home destroy while observer retains old route identity")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.hospital().get("present"), "new actual Home after ordinary return", 50)
        replay = json.loads(self.call("HospitalReviewObserver", "ReplayRetiredRoute"))
        self.save("actual-new-home-rejects-old-route-owner", replay)
        assert replay["before"]["saved"] == replay["after"]["saved"]
        assert replay["before"]["actors"] == replay["after"]["actors"]

    def presentation(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 11
        self.open_hospital()
        pair = json.loads(self.call("HospitalReviewObserver", "ClickRecipePair", 77101, 77102))
        self.save("actual-two-distinct-material-pointers-same-frame", pair)
        assert pair["frame"] == pair["finalFrame"]
        for name, raw, product in [("first", 77001, 77101), ("second", 77002, 77102)]:
            click = pair[name]
            assert click["pointer"]["accepted"]
            assert click["after"]["saved"]["items"].get(str(product), 0) == click["before"]["saved"]["items"].get(str(product), 0) + 1
            assert click["after"]["saved"]["items"].get(str(raw), 0) == click["before"]["saved"]["items"].get(str(raw), 0) - 1
        duplicate = json.loads(self.call("HospitalReviewObserver", "ClickRecipe", "Hospital", 77101, True))
        self.save("actual-same-material-pointer-during-three-second-disable", duplicate)
        assert not duplicate["pointer"]["accepted"]
        assert duplicate["before"]["saved"] == duplicate["after"]["saved"]
        self.stable(3.2, "actual two independent half-second flights and shared three-second progress")
        interrupted = json.loads(self.call("HospitalReviewObserver", "ClickRecipePairAndClose", 77101, 77102))
        self.save("actual-two-active-flights-ordinary-close-same-frame", interrupted)
        assert interrupted["pair"]["first"]["pointer"]["accepted"] and interrupted["pair"]["second"]["pointer"]["accepted"]
        assert interrupted["close"]["pointer"]["accepted"]
        closed = self.stable(1, "ordinary page destruction after actual flight interruption")
        bindings = json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings"))
        self.save("actual-mid-flight-close-old-bindings", bindings)
        self.assert_released(bindings)
        before_reopen = closed["saved"]
        self.open_hospital()
        reopened = self.stable(4, "page reopening never resubmits interrupted successful production")
        assert reopened["saved"]["hospital"]["crafts"] == before_reopen["hospital"]["crafts"]
        hospital_items = [str(item) for item in [*range(77001, 77007), *range(77101, 77107)]]
        assert all(reopened["saved"]["items"].get(item, 0) == before_reopen["items"].get(item, 0)
            for item in hospital_items)
        self.save("actual-reopen-nonhospital-passive-item-changes", {"hospitalItemsExactlyUnchanged": True,
            "otherItemDifferences": {item: [before_reopen["items"].get(item, 0), reopened["saved"]["items"].get(item, 0)]
                for item in set(before_reopen["items"]) | set(reopened["saved"]["items"])
                if item not in hospital_items and before_reopen["items"].get(item, 0) != reopened["saved"]["items"].get(item, 0)},
            "beforeExplore": before_reopen["explore"], "afterExplore": reopened["saved"]["explore"]})
        self.save("actual-reopen-old-widget-bindings", json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings")))
        self.call("HospitalReviewObserver", "ReleaseRetainedWidgetBindings")
        self.save("actual-presentation-interruption-economic-result", {"immediateBatches": 4,
            "allRealNativePointers": True, "economicRepeatedAfterReopen": False,
            "bindingCleanupRequiresIndependentReview": True, "wholeSystemAccepted": False})

    def legacy(self):
        initial = self.begin_scope()
        source = json.loads(json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))["home.homeentity.village"])
        assert "hospital" not in source and source["healingEndTicks"] > 0
        primary = source["heroId"]
        result = self.completed([primary])
        visit = result["visits"][0]
        assert visit["endTicks"] == source["healingEndTicks"]
        after = result["state"]["saved"]
        assert after["heroGold"] == source["heroGold"] and after["items"].get("77101", 0) == source["items"].get("77101", 0)
        assert after["hospitalRevenue"] == source["hospitalRevenue"]
        assert after["healthPercent"] == 100
        assert set(after["hospital"]["crafts"]) <= {"77101"}
        assert after["hospital"]["crafts"].get("77101", 0) == source["crafts"]
        held = self.stable(3, "actual legacy completion does not repeat")
        assert held["saved"]["hospital"]["treatmentReceipts"] == after["hospital"]["treatmentReceipts"]
        self.save("actual-paid-old-schema-migration", {"passed": True, "source": source,
            "firstLoaded": initial, "result": result, "held": held, "wholeSystemAccepted": False})
        self.end_recording()
        self.return_login("normal legacy-complete persistence before independent second load")
        self.cli("run", "stop")
        self.wait_read(lambda: not (status := self.cli("run", "status"))["isPlaying"]
            and not status["isPlayingOrWillChangePlaymode"], "legacy second-load actual stop", 60)
        self.full_restart()
        self.load_observer()
        resumed = self.hospital("actual-second-load-does-not-repeat-legacy-migration")
        for field in ["heroGold", "heroGoldById", "healthPercent", "healingEndTicks", "crafts"]:
            assert resumed["saved"][field] == held["saved"][field]
        for field in ["crafts", "treatments", "treatmentReceipts"]:
            assert resumed["saved"]["hospital"][field] == held["saved"]["hospital"][field]
        self.save("actual-legacy-second-load-idempotence", {"passed": True, "first": held,
            "second": resumed, "wholeSystemAccepted": False})

    def quotes(self):
        self.begin_scope()
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.return_login("normal Login for explicit detached all-level quotes")
        output = self.output / "actual-all200-level1050-quotes.json"
        result = json.loads(self.call("HospitalQuoteReview", "Verify", str(self.arguments.expectations.resolve()),
            str(output.resolve())))
        self.save("actual-all-level-quote-summary", result)
        assert result["passed"] and result["originalVillageRestoredExactly"]

    def levels(self):
        initial = self.begin_scope()
        level = initial["saved"]["buildings"]["60018"]
        assert level in [11, 21, 31, 41, 50, 51, 60, 200]
        self.open_hospital()
        page = self.page("UIHospital", "actual-level-" + str(level) + "-page-and-conditions")
        if level in [50, 60]:
            expected = {50: "鍒拌揪鐏扮儸鐭胯剨", 60: "鍒拌揪椋庢毚娴峰哺"}[level]
            assert any(expected in text["text"] for item in page["pages"] for text in item["texts"])
            refused = json.loads(self.call("GrowthPresentationReview", "RejectActualBuilding", 60018, level))
            assert not refused["accepted"] and refused["liveUnchanged"] and refused["preferencesUnchanged"]
            self.save("actual-future-region-upgrade-gate-refusal", refused)
        self.capture("actual-level-" + str(level) + "-hospital")
        self.save("actual-level-native-recipes", json.loads(self.call("HospitalReviewObserver", "Recipes")))
        self.close_page("UIHospital")
        assert self.hospital()["saved"]["buildings"]["60018"] == level
        self.save("actual-level-ui-result", {"passed": True, "level": level,
            "naturalHighLevelAcquisitionClaimed": False, "wholeSystemAccepted": False})

    def upgrade(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"]["60018"] == 1
        assert initial["saved"]["explore"].get("areaLevels", {}).get("1") == 2
        self.open_hospital()
        pointer = self.pointer_page("UIHospital", "UpgradeClick")
        before, after = pointer["before"]["saved"], pointer["after"]["saved"]
        assert after["buildings"]["60018"] == 2
        assert after["items"]["70001"] == before["items"]["70001"] - 280
        stale = json.loads(self.call("GrowthPresentationReview", "RejectActualBuilding", 60018, 1))
        assert not stale["accepted"] and stale["liveUnchanged"] and stale["preferencesUnchanged"]
        self.save("actual-hospital-level1-to2-and-stale-level-refusal", {"actualPointer": pointer,
            "stalePreviousDisplay": stale, "noPrerequisiteOrWalletEdits": True})
        self.craft(77101)
        self.injury([139], 50)
        result = self.completed([139])
        visit = result["visits"][0]
        assert visit["paidGold"] == 52 and visit["recoveredHealth"] == 50
        assert visit["endTicks"] - visit["startTicks"] == 4 * 10000000
        self.save("actual-upgraded-level2-price52-duration4-service", {"passed": True,
            "result": result, "wholeSystemAccepted": False})
        before_collection = self.hospital("actual-current-level2-income52-before-Main-collection")
        assert before_collection["saved"]["hospitalRevenue"] == 52
        self.close_page("UIHospital")
        self.walk_to(60019)
        self.walk_to(60018)
        collected = self.wait(lambda: value if (value := self.hospital())["saved"]["hospitalRevenue"] == 0
            else None, "actual current-candidate Main hospital52 collection", 30)
        assert collected["world"]["visibility"]["alpha"] == 1
        assert collected["saved"]["items"]["70001"] == before_collection["saved"]["items"]["70001"] + 52
        added = set(collected["saved"]["hospital"]["collectionReceipts"]) \
            - set(before_collection["saved"]["hospital"]["collectionReceipts"])
        assert len(added) == 1
        receipt = next(iter(added))
        assert collected["saved"]["hospital"]["collectionReceipts"][receipt] == 52
        repeated = json.loads(self.call("HospitalReviewObserver", "RepeatActualCollection", receipt))
        assert not repeated["accepted"] and repeated["liveExactlyUnchanged"]
        self.save("actual-current-level2-Main-collection52-and-receipt", {"passed": True,
            "before": before_collection, "after": collected, "duplicate": repeated,
            "worldGroupVisibleOnMain": True, "wholeSystemAccepted": False})
        self.wait(lambda: not self.hospital()["world"]["feedback"], "current Main collection52 naturally releases", 15)

    def source_bubbles(self):
        self.begin_scope()
        self.open_hospital()
        locked = json.loads(self.call("HospitalReviewObserver", "DetachedMerchantSourceLocked"))
        assert locked["firstHerbSourceRefused"] and locked["currentRealSourceAvailable"]
        assert locked["liveVillageExactlyUnchanged"] and locked["liveTaskPreferenceExactlyUnchanged"]
        self.save("detached-first-herb-unclaimed-merchant-guard-not-natural-UI", locked)
        def bubble(material):
            return self.wait(lambda: value if (value := json.loads(self.call(
                "HospitalReviewObserver", "MaterialBubble")))["materialId"] == material
                and any(image["sprite"] == value["ItemIcon"] and image["enabled"] for image in value["images"])
                and any(image["sprite"] == value["QualityFrame"] and image["enabled"] for image in value["images"])
                else None, "actual material bubble original artwork " + str(material), 20)
        rows = []
        for height, safe in [(1920, False), (2400, True)]:
            self.close_page("UIHospital")
            self.save(self.stamp("bubble-actual-resolution"), self.cli("call", "--invoke-type", "MiniwowHomeProbe",
                "--invoke-member", "SetResolution", "--args-json", json.dumps([1080, height])))
            self.wait(lambda: self.hospital()["height"] == height, "bubble actual GameView", 20)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            self.open_hospital()
            for material in range(77002, 77007):
                self.pointer_recipe("Hospital", material + 100)
                self.wait_page("UIHospitalMaterialBubble")
                value = bubble(material)
                assert not value["SourceInteractable"] and value["SourceVisible"] and value["SourceText"] == "商人"
                rect = value["safeRect"]
                assert all(rect[0] - 1 <= x <= rect[2] + 1 and rect[1] - 1 <= y <= rect[3] + 1
                    for x, y in value["panelCornersInSafe"])
                pointer = json.loads(self.call("HospitalReviewObserver", "ClickMaterialBubbleSource"))
                assert not pointer["pointer"]["accepted"]
                assert pointer["before"]["saved"]["items"] == pointer["after"]["saved"]["items"]
                self.capture(self.stamp("actual-original-material-bubble-" + str(material) + "-" + str(height)))
                self.page("UIHospitalMaterialBubble", self.stamp("actual-original-material-bubble-native"))
                rows.append({"height": height, "safe": safe, "bubble": value, "actualDisabledPointer": pointer})
                self.call("HospitalReviewObserver", "RetainMaterialBubble")
                self.close_page("UIHospitalMaterialBubble")
                released = json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings"))
                self.assert_released(released)
                self.save(self.stamp("actual-bubble-closed-old-binding"), released)
        self.save("actual-five-future-material-bubbles-and-disabled-sources", {"passed": True, "cases": rows,
            "futureOfferInvented": False, "wholeSystemAccepted": False})
        path = "assets/data/widgets/common/icons/common_bg_23.png"
        self.call("DungeonTaxResourceBoundary", "Arm", path)
        try:
            self.pointer_recipe("Hospital", 77103)
            self.wait_page("UIHospitalMaterialBubble")
            self.wait(lambda: json.loads(self.call("DungeonTaxResourceBoundary", "Snapshot"))["held"] == 1,
                "declared single actual original quality artwork callback held", 10)
            delayed = json.loads(self.call("HospitalReviewObserver", "MaterialBubble"))
            self.call("DungeonTaxResourceBoundary", "RetainActualConsumer")
            self.call("HospitalReviewObserver", "RetainMaterialBubble")
            self.close_page("UIHospitalMaterialBubble")
            old = json.loads(self.call("HospitalReviewObserver", "ReadRetainedWidgetBindings"))
            self.assert_released(old)
            self.call("DungeonTaxResourceBoundary", "RestoreLoaderWhileHeld")
            self.pointer_recipe("Hospital", 77104)
            self.wait_page("UIHospitalMaterialBubble")
            replacement = bubble(77004)
            self.call("DungeonTaxResourceBoundary", "Release", False)
            self.wait(lambda: self.call("HospitalReviewObserver", "MaterialResourcePending", path).lower() == "false",
                "actual original delayed resource completes naturally", 15)
            replay = self.call("DungeonTaxResourceBoundary", "ReplayRetiredConsumer")
            after = bubble(77004)
            for key in ["instance", "materialId", "ItemIcon", "QualityFrame", "ItemName", "ItemCount", "SourceInteractable"]:
                assert after[key] == replacement[key]
            self.save("declared-cold-original-resource-old-consumer-replay", {"passed": True,
                "controlledLoadTimingOnly": True, "delayedOriginal": delayed, "oldBindingReleased": old,
                "currentReplacementBefore": replacement, "originalCallbackAddressReplayed": replay,
                "currentReplacementAfter": after, "naturalNetworkDelayClaimed": False})
            self.capture("actual-replacement-bubble-after-retired-original-callback")
            self.close_page("UIHospitalMaterialBubble")
        finally:
            gate = json.loads(self.call("DungeonTaxResourceBoundary", "Snapshot"))
            if gate["armed"]:
                self.call("DungeonTaxResourceBoundary", "Release", False)
        self.close_page("UIHospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))

    def locked_source(self):
        initial = self.begin_scope()
        assert initial["saved"]["buildings"] == {} and self.task(60101)["status"] == "Active"
        assert self.task(60004)["status"] == "Claimed"
        self.walk_to(60018)
        self.growth_pointer("UIHomeBuildingEntries", "RepairClick")
        repaired = self.wait(lambda: value if (value := self.hospital())["saved"]["buildings"].get("60018") == 1
            else None, "actual repair before60101 hand claim leaves merchant genuinely locked", 30)
        assert repaired["saved"]["items"]["70001"] == initial["saved"]["items"]["70001"] - 280
        assert self.task(60101)["status"] == "Completed"
        if not any(page["active"] for page in self.page("UIHospital")["pages"]):
            self.growth_pointer("UIHomeBuildingEntries", "EnterClick")
        self.wait_page("UIHospital")
        self.pointer_recipe("Hospital", 77101)
        self.wait_page("UIHospitalMaterialBubble")
        value = json.loads(self.call("HospitalReviewObserver", "MaterialBubble"))
        assert value["materialId"] == 77001 and not value["SourceInteractable"]
        source = json.loads(self.call("HospitalReviewObserver", "ClickMaterialBubbleSource"))
        assert not source["pointer"]["accepted"]
        assert source["before"]["saved"] == source["after"]["saved"]
        assert self.task(60101)["status"] == "Completed"
        self.capture("actual-first-herb-source-locked-before60101-claim")
        self.page("UIHospitalMaterialBubble", "actual-first-herb-locked-source-native")
        self.save("actual-lawful-first-herb-source-merchant-locked", {"passed": True,
            "continuedOriginalActualFirstRecruitInput": True, "noSyntheticGameplayFields": True,
            "firstHerbBubble": value, "disabledOriginalSourcePointer": source,
            "task60101": self.task(60101), "liveTaskOrReceiptModification": False,
            "wholeSystemAccepted": False})
        self.close_page("UIHospitalMaterialBubble")
        self.close_page("UIHospital")

    def entry_guards(self):
        self.begin_scope()
        report = self.output / "actual-explicit-building-and-feature-entry-guards.json"
        result = json.loads(self.call("HospitalRulesReview", "VerifyEntryGuards", str(report.resolve())))
        self.save("actual-explicit-entry-guard-summary", result)
        assert result["passed"] and result["liveUnchanged"] and result["typedUnchanged"] and result["nativeUnchanged"]

    def multi_patient_ui(self):
        self.begin_scope()
        self.open_hospital()
        self.craft(77102, 4)
        self.call("EquipmentReviewObserver", "ApplySafeArea", True)
        heroes = [129, 133, 139, 127]
        injury = self.injury(heroes, 20)
        def three_paid():
            value = self.hospital()
            paid = [row for row in value["visits"] if row["heroId"] in heroes and row["phase"] == "Healing"]
            waiting = [row for row in value["visits"] if row["heroId"] in heroes and row["phase"] == "Waiting" and row["waitReason"] == "Full"]
            return value if len(paid) == 3 and len(waiting) == 1 and len(value["uiPatients"]) == 3 \
                and all(any(image["name"] == "Body" and image["enabled"] and image["sprite"] for image in cell["images"]) for cell in value["uiPatients"]) else None
        state = self.wait(three_paid, "actual current UI three bodies plus fourth freeFull waiting", 60)
        geometry = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
        assert len(geometry["cells"]) == 3
        self.assert_patient_clips(geometry)
        order = [cell["anchorMin"][1] for cell in geometry["cells"]]
        assert order == sorted(order, reverse=True)
        self.capture("actual-current-three-patients-and-fourth-full-inset1920")
        self.page("UIHospital", "actual-current-three-patients-native")
        self.pointer_page("UIHospital", "AutoClick")
        self.pointer_page("UIHospital", "AutoClick")
        self.save("actual-current-three-normalized-patients-fourth-full-UI", {"passed": True,
            "healthOnlyDeclaration": injury, "state": state, "actualCellGeometry": geometry,
            "actualSiblingYOrder": order, "allPaidTreatmentsCompletionNotClaimedForThisShortUiScope": True,
            "capacityEconomyInheritedFromUnchangedEntityFullFourTreatmentRun": True,
            "wholeSystemAccepted": False})

    def assert_patient_clips(self, geometry):
        assert geometry["cells"]
        for cell in geometry["cells"]:
            assert any(mask["name"] == "RoomSection" for mask in cell["masks"])
            for element in cell["texts"] + cell["images"]:
                if not element["active"] or ("enabled" in element and not element["enabled"]):
                    continue
                left, bottom, right, top = element["bounds"]
                for mask in cell["masks"]:
                    xmin, ymin, xmax, ymax = mask["bounds"]
                    assert xmin - 1 <= left and right <= xmax + 1 and ymin - 1 <= bottom and top <= ymax + 1, element
                if geometry["TaskVisible"]:
                    for obstacle in geometry["taskObstacles"]:
                        xmin, ymin, xmax, ymax = obstacle["bounds"]
                        assert not (min(right, xmax) - max(left, xmin) > 1 and min(top, ymax) - max(bottom, ymin) > 1), element

    def live_resize_patient(self):
        initial = self.begin_scope()
        hero = initial["saved"]["heroId"]
        self.open_hospital()
        self.craft(77106, 8)
        self.close_page("UIHospital")
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 2400]))
        self.wait(lambda: self.hospital()["height"] == 2400, "live same-cell initial full2400", 20)
        self.open_hospital()
        observed = []
        for attempt in range(16):
            self.call("EquipmentReviewObserver", "ApplySafeArea", False)
            state = self.hospital()
            if state["saved"]["healthPercent"] > 80:
                self.injury([hero], 50)
            self.wait(lambda: self.hospital()["uiPatients"], "actual paid high-range patient", 40)
            full = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
            self.save(self.stamp("actual-upper-band-original-random-bind"), full)
            self.assert_patient_clips(full)
            observed.append(full)
            candidate = next((cell for cell in full["cells"] if cell["normalizedFloorPosition"][1] >= .75
                and int(cell["Countdown"][:-1]) >= 6), None)
            if candidate:
                self.capture("actual-live-high-band-patient-full2400-before-resize")
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, 1920]))
                self.wait(lambda: self.hospital()["height"] == 1920, "same live page changed to1920 without close", 20)
                self.stable(.25, "ordinary live resolution layout reflows")
                applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", True))
                after = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
                self.save("actual-same-live-cell-after2400to1920inset", after)
                self.assert_patient_clips(after)
                same = next(cell for cell in after["cells"] if cell["instance"] == candidate["instance"])
                assert same["heroId"] == hero and same["anchoredPosition"] == candidate["anchoredPosition"]
                assert same["anchorMin"] == candidate["anchorMin"] and same["anchorMax"] == candidate["anchorMax"]
                assert same["normalizedFloorPosition"] == candidate["normalizedFloorPosition"]
                assert after["TaskVisible"]
                self.pointer_recipe("Hospital", 77106, False)
                self.capture("actual-same-live-high-band-patient-1920-inset")
                self.page("UIHospital", "actual-same-live-high-band-patient-native")
                return_states = []
                for return_height in [2400, 1920]:
                    self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                        "--args-json", json.dumps([1080, return_height]))
                    self.wait(lambda: self.hospital()["height"] == return_height, "same live patient actual return height", 20)
                    self.stable(.2, "same instance normal layout on return")
                    self.call("EquipmentReviewObserver", "ApplySafeArea", False)
                    returned = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
                    self.assert_patient_clips(returned)
                    current = next(cell for cell in returned["cells"] if cell["instance"] == candidate["instance"])
                    assert current["anchorMin"] == candidate["anchorMin"] and current["anchorMax"] == candidate["anchorMax"]
                    assert current["normalizedFloorPosition"] == candidate["normalizedFloorPosition"]
                    self.capture(self.stamp("actual-same-live-patient-return-full-" + str(return_height)))
                    self.save(self.stamp("actual-same-live-patient-return-geometry"), returned)
                    return_states.append(returned)
                self.save("actual-live-same-patient2400to1920inset-no-rebind", {"passed": True,
                    "sameInstanceReturnTo2400And1920": return_states,
                    "observedNaturalBinds": observed, "full2400": full, "inset1920": after,
                    "appliedToExistingLivePage": applied, "sameInstanceAndPosition": True,
                    "directPositionSeedClockOrRebindWrites": False, "wholeSystemAccepted": False})
                return
            self.close_page("UIHospital")
            self.open_hospital()
        raise AssertionError("No actual upper-quarter Bind with6seconds remaining in16 ordinary reopens; not covered, no forced position/time.")

    def waiting_status(self):
        initial = self.begin_scope()
        heroes = sorted(set([initial["saved"]["heroId"], *initial["saved"]["recruit"]["heroes"]]))
        self.open_hospital()
        state = self.hospital()
        if len(heroes) == 1 and state["saved"]["healthPercent"] > 80:
            self.injury(heroes, 50)
        def waiting():
            value = self.hospital()
            actual = [row for row in value["visits"] if row["phase"] == "Waiting" and row["waitReason"] != "None"]
            return value if len(actual) == len(heroes) and all(row["paidGold"] == 0 for row in actual) else None
        ready = self.wait(waiting, "actual owned heroes unpaid waiting without medicine", 60)
        rows = []
        self.close_page("UIHospital")
        for height in [1920, 2400]:
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.hospital()["height"] == height, "actual waiting scroll viewport", 20)
            self.open_hospital()
            applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", True))
            self.stable(.25, "native waiting content preferred height updates")
            top = json.loads(self.call("HospitalPointerReview", "WaitingGeometry"))
            assert top["actualText"] == top["WaitingStatus"] and len(top["actualText"].splitlines()) == len(heroes)
            assert top["fontSize"] == 25 and top["generatedLines"] >= len(heroes)
            assert top["TaskVisible"] == (len(heroes) == 1)
            for obstacle in top["taskObstacles"]:
                left, bottom, right, upper = obstacle["bounds"]
                x0, y0, x1, y1 = top["viewport"]
                assert not (min(right, x1) - max(left, x0) > 1 and min(upper, y1) - max(bottom, y0) > 1)
            self.capture(self.stamp("actual-waiting-scroll-top-" + str(height)))
            self.page("UIHospital", self.stamp("actual-waiting-scroll-top-native"))
            drags = []
            if top["contentHeight"] > top["viewportHeight"] + 1:
                for drag in range(6):
                    assert self.call("HospitalPointerReview", "ScrollWaiting", True).lower() == "true"
                    drags.append(self.wait(lambda: json.loads(self.call("HospitalPointerReview", "ScrollResult")), "real waiting-list pointer drag", 12))
                bottom_state = json.loads(self.call("HospitalPointerReview", "WaitingGeometry"))
                assert bottom_state["verticalNormalizedPosition"] <= .05
                assert bottom_state["actualText"] == top["actualText"]
                self.capture(self.stamp("actual-waiting-scroll-bottom-" + str(height)))
                self.page("UIHospital", self.stamp("actual-waiting-scroll-bottom-native"))
            else:
                bottom_state = top
            rows.append({"height": height, "simulatedInsetAppliedToLivePage": applied,
                "top": top, "bottom": bottom_state, "actualPointerDrags": drags})
            self.close_page("UIHospital")
        after = self.hospital()
        for field in ["heroGold", "heroGoldById", "items", "hospitalRevenue"]:
            assert after["saved"][field] == ready["saved"][field]
        assert after["saved"]["hospital"]["treatmentReceipts"] == ready["saved"]["hospital"]["treatmentReceipts"]
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))
        self.save("actual-unpaid-waiting-text-and-real-native-scroll", {"passed": True, "heroes": heroes,
            "before": ready, "after": after, "cases": rows, "ownedHeroOrTaskFixture": False,
            "wholeSystemAccepted": False})

    def low_left_patient(self):
        initial = self.begin_scope()
        hero = initial["saved"]["heroId"]
        self.open_hospital()
        self.craft(77106, 8)
        self.close_page("UIHospital")
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))
        self.wait(lambda: self.hospital()["height"] == 1920, "actual low-left task patient1920", 20)
        self.open_hospital()
        observations = []
        for attempt in range(16):
            self.call("EquipmentReviewObserver", "ApplySafeArea", True)
            state = self.hospital()
            if state["saved"]["healthPercent"] > 80:
                self.injury([hero], 50)
            self.wait(lambda: self.hospital()["uiPatients"], "actual paid patient before ordinary rebind", 40)
            geometry = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
            assert geometry["TaskVisible"] and geometry["cells"]
            self.save(self.stamp("actual-random-patient-bind-and-task-geometry"), geometry)
            for cell in geometry["cells"]:
                for element in cell["texts"] + cell["images"]:
                    if not element["active"] or ("enabled" in element and not element["enabled"]):
                        continue
                    left, bottom, right, top = element["bounds"]
                    for mask in cell["masks"]:
                        xmin, ymin, xmax, ymax = mask["bounds"]
                        assert xmin - 1 <= left and right <= xmax + 1 and ymin - 1 <= bottom and top <= ymax + 1
                    for obstacle in geometry["taskObstacles"]:
                        xmin, ymin, xmax, ymax = obstacle["bounds"]
                        assert not (min(right, xmax) - max(left, xmin) > 1 and min(top, ymax) - max(bottom, ymin) > 1)
            observations.append(geometry)
            low_left = any(cell["normalizedFloorPosition"][0] <= .5 and cell["normalizedFloorPosition"][1] <= .5 for cell in geometry["cells"])
            if low_left:
                self.pointer_recipe("Hospital", 77106, False)
                self.capture("actual-natural-low-left-patient-task-inset1920")
                self.page("UIHospital", "actual-natural-low-left-patient-native")
                self.save("actual-natural-low-left-patient-with-task-no-overlap", {"passed": True,
                    "observations": observations, "positionsComeOnlyFromActualOrdinaryWidgetBindRandom": True,
                    "directPositionOrSeedOrClockWrites": False, "wholeSystemAccepted": False})
                return
            self.close_page("UIHospital")
            self.open_hospital()
        raise AssertionError("Natural Bind did not draw a low-left patient within16 ordinary closes/reopens; not covered, no forced position.")

    def header_patient(self):
        self.expect_task_visible = True
        self.safe_adaptation()

    def safe_adaptation(self):
        initial = self.begin_scope()
        hero = 139 if 139 in initial["saved"]["recruit"]["heroes"] else initial["saved"]["heroId"]
        self.open_hospital()
        self.craft(77106, 4)
        self.close_page("UIHospital")
        rows = []
        for index, height in enumerate([1920, 2400, 1920]):
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.hospital()["height"] == height, "real safe-case Screen height", 20)
            self.open_hospital()
            state = self.hospital()
            health = state["saved"]["healthPercent"] if hero == state["saved"]["heroId"] else state["saved"]["recruit"]["health"].get(str(hero), 100)
            if health > 80:
                self.injury([hero], 50)
            patient = self.wait(lambda: value if (value := self.hospital())["uiPatients"] else None,
                "nonempty actual patient before live inset application", 40)
            full_detail = self.pointer_recipe("Hospital", 77106, False)
            full_products = json.loads(self.call("HospitalPointerReview", "ProductGeometry"))
            self.save(self.stamp("actual-full-screen-complete-products-" + str(height)), full_products)
            self.capture(self.stamp("actual-full-screen-highest-product-" + str(height)))
            self.page("UIHospital", self.stamp("actual-full-screen-highest-product-native"))
            full_patients = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
            self.save(self.stamp("actual-full-patient-and-mask-bounds"), full_patients)
            before = json.loads(self.call("HospitalReviewObserver", "SafeAreaGeometry"))
            inset = index < 2
            applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", inset))
            after = json.loads(self.call("HospitalReviewObserver", "SafeAreaGeometry"))
            assert after["height"] == height and abs(applied[1] * height - (64 if inset else 0)) < .01
            assert abs((1 - applied[1] - applied[3]) * height - (96 if inset else 0)) < .01
            first = next(layout for layout in before["layouts"] if layout["name"] == "UIHospital")
            second = next(layout for layout in after["layouts"] if layout["name"] == "UIHospital")
            assert (first["regions"] != second["regions"]) == inset
            patient_geometry = json.loads(self.call("HospitalPointerReview", "PatientClipGeometry"))
            self.save(self.stamp("actual-inset-patient-and-mask-bounds"), patient_geometry)
            if getattr(self, "expect_task_visible", False):
                assert patient_geometry["TaskVisible"]
            for cell in patient_geometry["cells"]:
                assert any(mask["name"] == "RoomSection" for mask in cell["masks"])
                for mask in cell["masks"]:
                    xmin, ymin, xmax, ymax = mask["bounds"]
                    for element in cell["texts"] + cell["images"]:
                        if not element["active"] or ("enabled" in element and not element["enabled"]):
                            continue
                        lowx, lowy, highx, highy = element["bounds"]
                        assert lowx >= xmin - 1 and highx <= xmax + 1 and lowy >= ymin - 1 and highy <= ymax + 1, element

            if patient_geometry["TaskVisible"]:
                for cell in patient_geometry["cells"]:
                    for element in cell["texts"] + cell["images"]:
                        if not element["active"] or ("enabled" in element and not element["enabled"]):
                            continue
                        lowx, lowy, highx, highy = element["bounds"]
                        for obstacle in patient_geometry["taskObstacles"]:
                            left, bottom, right, top = obstacle["bounds"]
                            overlap = min(highx, right) - max(lowx, left) > 1 and min(highy, top) - max(lowy, bottom) > 1
                            assert not overlap, {"patient": element, "taskObstacle": obstacle}
            detail = self.pointer_recipe("Hospital", 77106, False)
            product_geometry = json.loads(self.call("HospitalPointerReview", "ProductGeometry"))
            self.save(self.stamp("actual-inset-complete-product-price-stock-image-bounds"), product_geometry)
            viewport = product_geometry["viewport"]
            complete = next(cell for cell in product_geometry["cells"] if cell["productId"] == 77106)
            assert viewport[0] - 1 <= complete["cellBounds"][0] and complete["cellBounds"][2] <= viewport[2] + 1
            assert all(viewport[1] - 1 <= text["bounds"][1] and text["bounds"][3] <= viewport[3] + 1
                for text in complete["texts"] if text["active"])
            assert all(viewport[1] - 1 <= image["bounds"][1] and image["bounds"][3] <= viewport[3] + 1
                for image in complete["images"] if image["active"] and image["enabled"]
                and not (getattr(self, "known_arrow_clipping_diagnostic_only", False) and image["name"] == "Arrow"))
            material = self.pointer_recipe("Hospital", 77101)
            self.pointer_page("UIHospital", "AutoClick")
            self.pointer_page("UIHospital", "AutoClick")
            self.capture(self.stamp("actual-inset-hospital-" + str(height)))
            self.page("UIHospital", self.stamp("actual-inset-hospital-native"))
            lasting = json.loads(self.call("HospitalReviewObserver", "SafeAreaGeometry"))
            final = next(layout for layout in lasting["layouts"] if layout["name"] == "UIHospital")
            assert final["regions"] == second["regions"]
            rows.append({"height": height, "inset": inset, "fullProductGeometryBeforeInset": full_products,
                "fullDetailPointer": full_detail, "fullPatients": full_patients, "insetPatients": patient_geometry,
                "appliedNormalizedInsetAfterPageOnEnable": applied,
                "before": before, "after": after, "lastingAfterActualControls": lasting,
                "nonemptyPatientBeforeInset": patient, "actualDetailPointer": detail,
                "actualMaterialPointer": material})
            self.close_page("UIHospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))
        self.save("actual-live-open-page-inset-1920-and2400", {"passed": True, "cases": rows,
            "simulatedInsetsOnly": True, "ScreenSafeAreaOverrideClaimed": False,
            "selectionArrowClippingDeferredToIndependentReviewDiagnosticOnly": getattr(self, "known_arrow_clipping_diagnostic_only", False),
            "wholeSystemAccepted": False})

    def safe_bubbles(self):
        self.begin_scope()
        rows = []
        for height in [1920, 2400]:
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.hospital()["height"] == height, "actual bubble inset Screen height", 20)
            self.open_hospital()
            self.call("EquipmentReviewObserver", "ApplySafeArea", True)
            self.pointer_recipe("Hospital", 77106)
            self.wait_page("UIHospitalMaterialBubble")
            before = json.loads(self.call("HospitalReviewObserver", "MaterialBubble"))
            applied = json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", True))
            self.stable(.25, "actual popup follows live safe viewport before measuring clamp")
            after = json.loads(self.call("HospitalReviewObserver", "MaterialBubble"))
            assert before["safeRect"] != after["safeRect"]
            rect = after["safeRect"]
            assert abs((rect[3] - rect[1]) - (height - 160)) < 1
            assert all(rect[0] - 1 <= x <= rect[2] + 1 and rect[1] - 1 <= y <= rect[3] + 1
                for x, y in after["panelCornersInSafe"])
            source = json.loads(self.call("HospitalReviewObserver", "ClickMaterialBubbleSource"))
            assert not source["pointer"]["accepted"]
            self.capture(self.stamp("actual-inset-right-edge-original-bubble-" + str(height)))
            self.page("UIHospitalMaterialBubble", self.stamp("actual-inset-bubble-native"))
            rows.append({"height": height, "appliedAfterActualBubbleOnEnable": applied,
                "before": before, "after": after, "actualDisabledSourcePointer": source,
                "geometry": json.loads(self.call("HospitalReviewObserver", "SafeAreaGeometry"))})
            outside = json.loads(self.call("GrowthReviewObserver", "Click", "UIHospitalMaterialBubble", "CloseClick", .02, .95))
            self.save(self.stamp("actual-inset-bubble-outside-panel-close-pointer"), outside)
            assert outside["accepted"]
            self.wait(lambda: not any(page["active"] for page in self.page("UIHospitalMaterialBubble")["pages"]),
                "real bubble mask corner pointer closes after inset panel covers its center", 20)
            self.close_page("UIHospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))
        self.save("actual-live-open-bubble-inset-1920-and2400", {"passed": True, "cases": rows,
            "simulatedInsetsOnly": True, "wholeSystemAccepted": False})

    def adaptation(self):
        self.begin_scope()
        self.open_hospital()
        self.craft(77106, 9)
        self.close_page("UIHospital")
        results = []
        for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False),
                (2400, False), (2400, True), (1920, False)]:
            self.save(self.stamp("actual-gameview-resolution-" + str(height)), self.cli("call",
                "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height])))
            self.wait(lambda: self.hospital()["height"] == height,
                "actual responsive GameView height" + str(height), 20)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            self.open_hospital()
            patient_state = self.hospital()
            active = [visit for visit in patient_state["visits"] if visit["heroId"] == 139
                and visit["phase"] in ["GoingToWait", "Waiting", "GoingToHealing", "Healing", "Leaving"]]
            if not active and patient_state["saved"]["recruit"]["health"].get("139", 100) > 80:
                self.injury([139], 50)
            patient_state = self.wait(lambda: value if (value := self.hospital())["uiPatients"] else None,
                "actual nonempty patient at each viewport and representative inset", 60)
            self.pointer_recipe("Hospital", 77106, False)
            material = self.pointer_recipe("Hospital", 77101)
            assert material["after"]["saved"]["items"].get("77101", 0) == material["before"]["saved"]["items"].get("77101", 0) + 1
            selected = self.hospital("actual-selected-highest-medicine-at-" + str(height) + "-" + str(safe))
            self.pointer_page("UIHospital", "AutoClick")
            self.pointer_page("UIHospital", "AutoClick")
            geometry = json.loads(self.call("MiniwowHospitalSystemSetup", "InspectLists"))
            recipes = json.loads(self.call("HospitalReviewObserver", "Recipes"))
            self.capture(self.stamp("actual-hospital-responsive-" + str(height) + "-safe-" + str(safe)))
            self.page("UIHospital", self.stamp("actual-responsive-native-ui-" + str(height)))
            results.append({"height": height, "safe": safe, "actual": selected,
                "nonemptyPatientBeforeControls": patient_state,
                "geometry": geometry, "recipes": recipes})
            self.close_page("UIHospital")
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.save("actual-hospital-resolution-roundtrip", {"operationsPassed": True, "cases": results,
            "independentMediaAndGeometryReviewRequired": True, "wholeSystemAccepted": False})

    def chain(self):
        getattr(self, self.arguments.case)()
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console(self.arguments.case + "-current-console")
        self.checkpoint(self.arguments.case + "-actual-complete")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", required=True, choices=["capacity", "effects", "automatic", "rules", "quotes", "levels",
        "poor_income", "shortage", "paid_unload", "legacy", "retired", "presentation", "eligibility", "adaptation",
        "purchase_competition", "source_bubbles", "locked_source", "header_patient", "entry_guards", "multi_patient_ui", "live_resize_patient", "waiting_status", "low_left_patient", "safe_adaptation", "safe_bubbles", "sprites", "tail_effects", "upgrade", "zero_world", "layering", "inn_layering"])
    parser.add_argument("--expectations", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.mode = "boundary"
    args.hero = 139
    args.medicine_batches = 0
    args.food_batches = 0
    args.input_kind = "explicit-declared-mechanism-input-with-preserved-personal-wallets-and-ownership"
    origin = args.input.with_suffix(".origin.json")
    args.declared_fields = [row["path"] for row in json.loads(origin.read_text(encoding="utf-8"))["changes"]] \
        if origin.exists() else []
    execute(args, HospitalBoundaryReview)


if __name__ == "__main__":
    main()
