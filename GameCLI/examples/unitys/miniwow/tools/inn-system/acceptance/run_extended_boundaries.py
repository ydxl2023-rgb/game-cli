"""Additional independent inn boundaries; no product or synthetic time writes.

The main matrix runner remains immutable while it executes. These are separate
future scopes, using the same frozen-candidate/current-user protection contract.
"""
import argparse
import hashlib
import json
import math
import time
from pathlib import Path

from run_final_batch import MatrixBatchReview
from run_final_natural import execute
from run_early_chain import purchase_module


class ExtendedReview(MatrixBatchReview):
    def call(self, owner, member, *values):
        if owner == "MiniwowSessionProbe" and member == "ClickStart" \
                and getattr(self, "restart_trace_pending", None):
            path = self.restart_trace_pending
            self.restart_trace_pending = None
            self.load_observer()
            assert super().call("InnReviewObserver", "BeginTrace", str(path.resolve())).lower() == "true"
            self.save("automatic-read-only-trace-armed-at-login", {"path": str(path.resolve()),
                "beforeClickStart": True, "noClockOrBusinessMutation": True})
        if owner == "MiniwowSessionProbe" and member == "ClickStart" \
                and getattr(self, "legacy_startup_pending", False):
            self.legacy_startup_pending = False
            self.load_observer()
            assert super().call("InnReviewObserver", "BeginTrace",
                str((self.output / "actual-extended-world-frames.jsonl").resolve())).lower() == "true"
            assert super().call("InnFinalReadReview", "BeginStartup",
                str((self.output / "actual-synchronous-town-ready-actors.jsonl").resolve())).lower() == "true"
            self.begin_recording(self.stamp("actual-legacy-paid-startup-recording-before-clickstart"))
            self.save("legacy-startup-observers-armed-at-login", {"beforeClickStart": True,
                "existingProductLogHookOnly": "MINIWOW_TOWN_READY", "noDeadlineOrEconomicMutation": True})
        return super().call(owner, member, *values)

    @staticmethod
    def trace_rows(path):
        return [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines(keepends=True)
            if line.endswith("\n") and line.strip()]

    def growth_pointer(self, type_name, name, x=.5, y=.5):
        current = self.inn()
        if current.get("present") and [current["width"], current["height"]] != [1080, self.arguments.height]:
            self.save(self.stamp("actual-environment-viewport-drift-before-intent"), current)
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, self.arguments.height]))
            self.wait(lambda: [self.inn()["width"], self.inn()["height"]] == [1080, self.arguments.height],
                "official viewport corrected before the single business pointer", 20)
        return super().growth_pointer(type_name, name, x, y)

    def hungry_waiters(self, identities):
        value = self.inn()
        return value if all(any(visit["heroId"] == identity and visit["phase"] == "Waiting"
            and visit["waitReason"] == "NoFood" for visit in value["visits"])
            for identity in identities) else None

    def dining_three(self):
        value = self.inn()
        return value if len([visit for visit in value["visits"] if visit["phase"] == "Dining"]) == 3 else None

    def owned_waiter(self, hero_id, reason):
        value = self.inn()
        return value if any(visit["heroId"] == hero_id and visit["phase"] == "Waiting"
            and visit["waitReason"] == reason for visit in value["visits"]) else None

    def completed_owner(self, hero_id):
        value = self.inn()
        return value if any(visit["heroId"] == hero_id and visit["visitId"] in value["inn"]["mealReceipts"]
            for visit in value["visits"]) else None

    def chain(self):
        assert not purchase_module.module.check_manifest(self.arguments.manifest)["changed"]
        self.legacy_startup_pending = self.arguments.case == "legacy-startup"
        self.install_exact_input()
        self.observed_visits = {}
        initial = self.inn("extended-actual-input")
        trace = self.output / "actual-extended-world-frames.jsonl"
        if self.arguments.case != "legacy-startup":
            assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
            self.begin_recording(self.stamp("actual-" + self.arguments.case))
        if self.arguments.case == "three-diners":
            self.three_diners(initial)
        elif self.arguments.case == "gather-refill":
            self.gather_refill(initial)
        elif self.arguments.case == "auto-target":
            self.auto_target_window(initial)
        elif self.arguments.case == "auto-lifecycle":
            self.auto_lifecycle_early_trace(initial)
        elif self.arguments.case == "formal-capacity":
            self.formal_capacity(initial, trace)
        elif self.arguments.case == "formal-poor-income":
            self.formal_poor_income(initial)
        elif self.arguments.case == "legacy-startup":
            self.legacy_startup(initial)
        elif self.arguments.case == "recipes200":
            self.recipes(initial)
        elif self.arguments.case == "competition":
            self.buy_missing_copper(12)
            self.competition(initial)
        elif self.arguments.case == "cancel-exit":
            self.cancel_actual_exit(initial)
        else:
            raise ValueError(self.arguments.case)
        final = self.inn("extended-actual-final")
        assert not purchase_module.module.check_manifest(self.arguments.manifest)["changed"]
        self.save("extended-scope-result", {"case": self.arguments.case, "passedScope": True,
            "completeSystemAccepted": False, "candidate": self.arguments.manifest_sha,
            "initial": initial, "final": final, "trace": str(trace.resolve()),
            "mediaIndependentReviewPending": True})
        self.call("InnReviewObserver", "EndTrace")
        if self.arguments.case == "legacy-startup":
            self.call("InnFinalReadReview", "EndStartup")
        self.end_recording()
        self.console("extended-business-console")

    def three_diners(self, initial):
        self.lifecycle(10009, False)
        self.wait(lambda: self.hungry_waiters([125, 129, 133]),
            "three actual supported heroes physically wait for missing food", 50)
        self.open_inn()
        before = self.inn("before-three-actual-future-food-productions")
        native_trace = self.output / "actual-native-diners-per-frame.jsonl"
        assert self.call("InnFinalReadReview", "BeginDiners", str(native_trace.resolve())).lower() == "true"
        for index in range(3):
            pointer = self.recipe_pointer(77116, True)
            assert pointer["after"]["items"]["77016"] == pointer["before"]["items"]["77016"] - 1
            assert pointer["after"]["items"]["77116"] == pointer["before"]["items"].get("77116", 0) + 1
            if index < 2:
                self.stable(3.05, "actual independent manual production presentation")
        together = self.wait(self.dining_three,
            "three actual own-paid ten-second diners overlap", 10)
        assert {visit["heroId"] for visit in together["visits"] if visit["phase"] == "Dining"} == {125, 129, 133}
        # Preserve the finite overlap before slow geometry/PNG/Cells calls. The
        # before/after native bindings and business identities share one main-thread call.
        clear_pointer = json.loads(self.call("InnFinalReadReview", "ClickPageDiners", "UIInn", "CloseClick"))
        self.save("actual-nonempty-native-close-same-frame", clear_pointer)
        assert clear_pointer["pointer"]["accepted"] and self.native_bound(clear_pointer["before"])
        cleared = self.native_diners("actual-clear-after-real-nonempty-close")
        assert not self.native_bound(cleared), "Closed native page must release former bindings."
        self.open_inn()
        reopened = self.native_diners("actual-real-current-deadline-diners-rebound-after-reopen")
        self.save("actual-reopened-current-diner-cells", json.loads(self.call("InnReviewObserver", "Cells")))
        self.capture(self.stamp("actual-current-paid-diners-reopened"))
        self.wait(lambda: value if not self.native_bound(value := self.native_diners()) else None,
            "all real paid diners release native resources on their original deadlines", 20)
        self.call("InnFinalReadReview", "EndDiners")
        native_samples = self.trace_rows(native_trace)
        assert not any(row.get("observerFailure") for row in native_samples)
        observed_counts = set()
        for sample in native_samples:
            if any(page["active"] for page in sample["pages"]):
                bound = self.native_bound(sample)
                expected = {visit["heroId"] for visit in sample["state"]["visits"] if visit["phase"] == "Dining"}
                assert {diner["heroId"] for diner in bound} == expected
                observed_counts.add(len(bound))
        self.save("actual-three-two-one-zero-native-bindings", {"path": str(native_trace.resolve()),
            "samples": len(native_samples), "actualActiveCounts": sorted(observed_counts),
            "nonemptyClearPointer": clear_pointer, "reopened": reopened})
        assert {0, 1, 2, 3} <= observed_counts, "Real active removal transitions must all be observed."
        completed = self.wait(lambda: value if (value := self.inn())["innMeals"] == before["innMeals"] + 3
            and all(visit["phase"] == "Complete" for visit in value["visits"]) else None,
            "three actual identities complete and leave independently", 30)
        assert completed["heroGold"] == before["heroGold"] - 1238
        for identity in ["129", "133"]:
            assert completed["heroGoldById"][identity] == before["heroGoldById"][identity] - 1238
        assert completed["items"]["77016"] == before["items"]["77016"] - 3
        assert completed["items"]["77116"] == 0
        self.save("actual-three-diner-zero-cells", json.loads(self.call("InnReviewObserver", "Cells")))
        self.recipe_pointer(77116, True)
        self.stable(3.1, "fourth genuine production remains visible inventory")
        self.recipe_pointer(77116, False)
        self.save("actual-sixth-product-leftover-cells", json.loads(self.call("InnReviewObserver", "Cells")))
        self.pointer_page("UIInn", "CloseClick")
        self.open_inn()
        self.save("actual-three-diner-clear-reopen-cells", json.loads(self.call("InnReviewObserver", "Cells")))
        self.save("actual-three-diner-ledger", {"before": before, "together": together, "completed": completed})

    @staticmethod
    def native_bound(sample):
        return [diner for page in sample["pages"] for diner in page["diners"] if diner["bound"]]

    def native_diners(self, label=None):
        sample = json.loads(self.call("InnFinalReadReview", "Diners"))
        bound = self.native_bound(sample)
        state = sample["state"]
        if any(page["active"] for page in sample["pages"]):
            expected = {visit["heroId"] for visit in state["visits"] if visit["phase"] == "Dining"}
            assert {diner["heroId"] for diner in bound} == expected
        if bound:
            ordered = sorted(bound, key=lambda diner: diner["sibling"])
            assert [diner["position"][1] for diner in ordered] == sorted(
                [diner["position"][1] for diner in ordered], reverse=True)
            for diner in bound:
                assert abs(diner["pivot"][0] - .5) < .001 and abs(diner["pivot"][1] - .11) < .001
                assert 0 <= diner["position"][0] <= diner["area"]["width"]
                assert 0 <= diner["position"][1] <= diner["area"]["height"]
                assert all(abs(abs(value) - .6) < .001 for value in diner["body"]["scale"])
                assert all(abs(bar["width"] - 104 * 1.5) < .001
                    and abs(bar["height"] - 25 * 1.5) < .001 for bar in diner["bars"])
        if label:
            self.save(label, sample)
        return sample

    def gather_refill(self, initial):
        self.lifecycle(10009, False)
        hungry = self.wait(lambda: self.hungry_waiters([129, 133]),
            "actual hungry waiters before accepted gathering", 50)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")

        self.lifecycle(10007, False)
        released = self.inn("actual-auto-enabled-inn-unloaded-before-gather")
        assert released["inn"]["automatic"] and not released["inn"]["workId"]
        assert released["items"].get("77111", 0) == 0, "Batch completed before scope setup; no claimed overlap."
        self.click("MapClick")
        self.click("StageClick")
        self.select_stage(101002)
        self.click("GatherClick")
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
            and value["depart"]["hitOwnsCenter"] else None, "actual accepted gathering before refill", 70)
        members = {member["ownedHeroId"] for lane in ready["report"]["formation"] for member in lane["members"]}
        assert members & {129, 133}, "No actual waiter accepted into this gathering; cannot prove handoff."
        self.save("actual-accepted-gathering-before-refill", ready)
        accepted = self.inn("actual-accepted-gathering-window-start")
        gathering_runtime = self.state("actual-gathering-owning-runtime-before-refill")
        assert gathering_runtime["runtime"] is not None, \
            "Actual OnGather creates and prepares the existing FightRuntime before showing its gathering."
        self.lifecycle(10007, True)
        online = self.inn("actual-inn-reattached-during-real-gather")
        refill = self.wait(lambda: value if (value := self.inn())["innCrafts"] > online["innCrafts"] else None,
            "actual fish batch completes while gathering is really presented", 15)
        still = self.parsed("Gathering")
        assert still["ready"]
        current_members = {member["ownedHeroId"] for lane in still["report"]["formation"] for member in lane["members"]}
        assert current_members == members
        window = [row for row in self.trace_rows(self.output / "actual-extended-world-frames.jsonl")
            if row.get("present") and accepted["frame"] <= row["frame"] <= refill["frame"]]
        bad = [{"frame": row["frame"], "visit": visit} for row in window for visit in row["visits"]
            if visit["heroId"] in members and visit["phase"] in ["GoingToRest", "Dining"]]
        self.save("actual-gather-refill-arbitration", {"hungry": hungry, "ready": ready,
            "online": online, "refilled": refill, "stillGathering": still,
            "checkedEntireAcceptedGatheringWindowSamples": len(window), "conflictingVisits": bad})
        assert not bad, "Actual accepted gathering member was promoted/reserved by inn after real auto refill."
        back = self.parsed("ClickGatheringBack")
        self.save("actual-gather-refill-back-pointer", back)
        assert back["accepted"]
        self.wait(lambda: value if (value := self.state())["runtime"] is None and value["input"]
            else None, "normal actual gathering cancellation returns Home", 30)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")

    def formal_capacity(self, initial, trace):
        assert initial["buildings"]["60017"] == 1 and initial["heroGoldById"]["138"] == 18
        assert initial["items"]["77111"] == 3
        self.lifecycle(10009, False)
        def first_three_complete():
            value = self.inn()
            completed = {identity for identity in [125, 129, 133, 138]
                if "declared-formal138-capacity-" + str(identity) in value["inn"]["mealReceipts"]}
            return value if len(completed) == 3 else None
        first_three = self.wait(first_three_complete,
            "any three actual consumers arrive, self-pay and finish without a FIFO assumption", 65)
        assert first_three["items"]["77111"] == 0
        self.open_inn()
        pointer = self.pointer_page("UIInn", "CraftClick")
        assert pointer["after"]["items"]["77011"] == pointer["before"]["items"]["77011"] - 1
        remaining = {identity for identity in [125, 129, 133, 138]
            if "declared-formal138-capacity-" + str(identity) not in first_three["inn"]["mealReceipts"]}
        assert len(remaining) == 1
        final = self.wait(lambda: value if all("declared-formal138-capacity-" + str(identity)
            in (value := self.inn())["inn"]["mealReceipts"] for identity in remaining) else None,
            "actual remaining owner wakes on true fourth food craft and self-pays", 35)
        assert final["innMeals"] == initial["innMeals"] + 4
        assert final["heroGold"] == initial["heroGold"] - 17
        for identity in ["129", "133", "138"]:
            assert final["heroGoldById"][identity] == initial["heroGoldById"][identity] - 17
        assert final["heroGoldById"]["138"] == 1
        assert final["items"]["77011"] == initial["items"]["77011"] - 1
        assert final["items"]["77111"] == 0
        rows = self.trace_rows(trace)
        rows = [initial] + [row for row in rows if row.get("present")]
        occupancy = []
        full = False
        for row in rows:
            used = [visit["heroId"] for visit in row["visits"] if visit["phase"] in ["GoingToRest", "Dining"]]
            assert len(used) <= 3
            full |= any(visit["heroId"] == 138 and visit["waitReason"] == "Full"
                and visit["phase"] in ["GoingToWait", "Waiting"] for visit in row["visits"])
            occupancy.append({"frame": row["frame"], "used": used})
        self.save("actual-four-formal-consumer-capacity-ledger", {"initial": initial, "firstThree": first_three,
            "realFourthFoodCraftPointer": pointer, "actualRemainingIdentity": sorted(remaining),
            "final": final, "occupancy": occupancy,
            "actualFourthObservedFull": full, "strictFifoClaimed": False})
        assert full and max(len(row["used"]) for row in occupancy) == 3

    def cancel_actual_exit(self, initial):
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        before = self.inn("actual-going-to-wait-before-cancel-and-world-exit")
        visit = next(visit for visit in before["visits"] if visit["heroId"] == 129)
        assert visit["phase"] == "GoingToWait", "Still-owned moving route window was missed; do not infer it."
        self.save("actual-old-inn-owner-before-world-exit", json.loads(
            self.call("InnReviewObserver", "CaptureRouteNotification", 129)))
        pointer = json.loads(self.call("InnReviewObserver", "ClickHero", 129, "HeroCancelClick"))
        self.save("actual-world-exit-native-cancel-pointer", pointer)
        assert pointer["accepted"]
        cancelled_visit = next(visit for visit in pointer["before"]["visits"] if visit["heroId"] == 129)
        assert cancelled_visit["phase"] == "GoingToWait"
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")
        samples = []
        until = time.monotonic() + 45
        arrived = None
        while time.monotonic() < until:
            state = json.loads(self.purchase("Snapshot"))
            samples.append(state)
            dispatch = state["dispatches"]["129"]
            if dispatch["phase"] in [2, 3]:
                arrived = state
                break
            time.sleep(.12)
        self.save("actual-cancel-to-explore-private-world-path", samples)
        assert arrived, "Cancelled unpaid hero did not actually begin its map trip."
        setting_path = Path(__file__).resolve().parents[3] / "client/Assets/Data/Jsons/Excels/ExploreDispatchSettingConfig.bytes"
        setting = json.loads(setting_path.read_text(encoding="utf-8-sig"))["data"]["1"]
        expected = [setting["ExitX"], setting["ExitY"], setting["ExitZ"]]
        actor_id = next(actor["actorId"] for actor in before["actors"] if actor["heroId"] == 129)
        actor = next(actor for actor in arrived["actors"] if actor["actorId"] == actor_id)
        distance = math.hypot(actor["position"][0] - expected[0], actor["position"][2] - expected[2])
        assert distance < .2, "Moving state is insufficient: the real actor must first reach the formal world exit."
        paths = [next(actor for actor in row["actors"] if actor["actorId"] == actor_id)["route"]
            for row in samples if row["dispatches"]["129"]["phase"] == 1]
        assert any(path and len(path) > 1 and math.hypot(path[-1][0] - expected[0], path[-1][2] - expected[2]) < .2
            for path in paths), "The new physical path to the original world exit was never observed."
        current = self.inn("actual-cancel-to-explore-reached-real-world-exit")
        assert current["heroGoldById"]["129"] == before["heroGoldById"]["129"]
        assert current["explore"]["dispatches"]["129"]["stamina"] == 1
        self.save("actual-cancel-to-explore-world-exit-proof", {"before": before, "pointer": pointer,
            "formalSource": str(setting_path), "formalSourceSha256": hashlib.sha256(setting_path.read_bytes()).hexdigest(),
            "expectedWorldExit": expected, "actualArrival": arrived, "actualXZDistance": distance,
            "stateMovingAloneAccepted": False})
        self.click("MapClick")
        self.capture(self.stamp("actual-map-after-confirmed-world-exit"))

    def formal_poor_income(self, initial):
        assert initial["buildings"]["60017"] == 11 and initial["heroGoldById"]["138"] == 18
        self.lifecycle(10009, False)
        waiting = self.wait(lambda: self.owned_waiter(138, "NoGold"),
            "actual formal138 wallet18 cannot pay final22", 40)
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        self.reach_hero(138)
        self.capture(self.stamp("actual-formal138-personal-wallet18-rejected"))
        held = self.stable(3, "player and other wallets never subsidize poor138")
        assert held["heroGold"] == initial["heroGold"] and held["heroGoldById"] == initial["heroGoldById"]
        assert held["items"]["77111"] == initial["items"]["77111"]
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")
        self.lifecycle(10009, True)
        completed = self.random_battle()
        actual_members = {member["ownedHeroId"] for lane in completed["formation"] for member in lane["members"]}
        assert 138 in actual_members and completed["won"], "Income wake requires actual138 in the actual won report."
        self.begin_recording(self.stamp("actual-earned138-income-tax-and-inn-wake"))
        current = self.inn("actual138-return-after-genuine-random-battle")
        taxes = [entry for entry in current["tax"]["entries"].values()
            if entry["heroId"] == 138 and entry["attemptId"] == completed["attemptId"]]
        assert taxes and sum(entry["net"] for entry in taxes) > 0
        net = sum(entry["net"] for entry in taxes)
        settled = self.wait(lambda: self.completed_owner(138),
            "actual earned personal income wakes poor waiter and completes own paid meal", 70)
        assert settled["heroGoldById"]["138"] == 18 + net - 22
        self.save("actual-poor-personal-wallet-genuine-income-wake", {"initial": initial, "waiting": waiting,
            "heldWithoutSubsidy": held, "actualWonBattleReport": completed,
            "actual138Participants": sorted(actual_members), "actual138TaxEntries": taxes,
            "earnedNet": net, "settled": settled, "fishGoldSeedOrRewardInjection": False})

    def legacy_startup(self, initial):
        preferences = json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))
        saved = json.loads(preferences["home.homeentity.village"])
        assert saved["innRestEndTicks"] > 0 and not saved.get("inn")
        key = "legacy-" + str(saved["heroId"]) + "-" + str(saved["innRestEndTicks"])
        final = self.wait(lambda: value if key in (value := self.inn())["inn"]["mealReceipts"] else None,
            "old actually paid original deadline completes once without page", 20)
        assert final["heroGold"] == saved["heroGold"]
        assert final["items"]["77111"] == saved["items"]["77111"]
        assert final["innRevenue"] == saved["innRevenue"] and final["innMeals"] == saved["innMeals"] + 1
        assert final["energyPercent"] == 100
        marks = self.trace_rows(self.output / "actual-synchronous-town-ready-actors.jsonl")
        assert len(marks) == 1 and "observerFailure" not in marks[0]
        birth = marks[0]["state"]
        actor = next(actor for actor in birth["actors"] if actor["heroId"] == saved["heroId"])
        assert actor["present"] and abs(actor["position"][0] + 19.59) < .2 \
            and abs(actor["position"][2] + 5.33) < .2
        visit = next(visit for visit in birth["visits"] if visit["heroId"] == saved["heroId"])
        assert visit["endTicks"] == saved["innRestEndTicks"]
        self.stable(2, "actual old paid independent feedback naturally ends")
        self.save("actual-paid-old-format-birth-and-deadline-proof", {"source": str(self.arguments.input),
            "sourceActualDeadlineUnmodified": saved["innRestEndTicks"], "synchronousBirth": marks[0],
            "initialLateRead": initial, "completed": final, "noEconomicOrDeadlineMutation": True})

    def auto_target_window(self, initial):
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")
        self.wait(lambda: self.inn()["inn"]["workId"], "actual automatic ownership", 15)
        self.pointer_page("UIInn", "CloseClick")
        closed = self.inn("actual-auto-closed-page")
        self.wait(lambda: self.inn()["innCrafts"] > closed["innCrafts"], "real close-page continuation", 15)
        self.open_inn()
        pending = self.wait(lambda: value if (value := self.inn())["items"].get("77111", 0) == 8
            and value["inn"]["workProductId"] == 77111 else None,
            "real first product8 with automatic work pending", 70)
        pointer = self.pointer_page("UIInn", "CraftClick")
        self.save("actual-manual-with-observed-pending-auto", {"pending": pending, "pointer": pointer})
        assert pointer["before"]["items"]["77111"] in [8, 9], \
            "Native pointer missed the below-target window; preserve as tool-invalid, not product failure."
        assert pointer["after"]["items"]["77111"] == pointer["before"]["items"]["77111"] + 1
        from audit_configuration import audit
        products = [str(row["ProductID"]) for row in audit()["expectations"]
            if row["Level"] == initial["buildings"]["60017"]]
        def at_target():
            value = self.inn()
            return value if all(value["items"].get(product, 0) == 10 for product in products) \
                and not value["inn"]["workId"] else None
        target = self.wait(at_target, "all real unlocked products reach target10", 240)
        stable = self.stable(4, "no extra work after all real targets10")
        assert stable["innCrafts"] == target["innCrafts"]
        assert all(stable["items"][product] == 10 for product in products)
        self.pointer_page("UIInn", "AutoClick")
        assert not self.inn()["inn"]["automatic"]

    def auto_lifecycle_early_trace(self, initial):
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")
        pending = self.wait(lambda: value if (value := self.inn())["inn"]["workId"] else None,
            "actual online automatic work before exit", 15)
        self.return_login("actual automatic work exits through normal systems")
        persisted = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        saved = json.loads(persisted["home.homeentity.village"])
        self.save("actual-automatic-normal-exit-persisted", persisted)
        assert saved["inn"]["automatic"] and not saved["inn"]["workId"]
        self.end_recording()
        path = self.output / "actual-automatic-restart-from-login-frames.jsonl"
        self.restart_trace_pending = path
        self.full_restart()
        self.load_observer()
        self.begin_recording(self.stamp("actual-new-online-auto-after-full-restart"))
        self.lifecycle(10009, False)
        restored = self.inn("late-readable-auto-restart-observation")
        assert restored["utcTicks"] > pending["inn"]["workEndTicks"]
        def scheduled_sample():
            rows = self.trace_rows(path)
            return next((row for row in rows if row.get("present") and row.get("inn", {}).get("workId")), None)
        first = self.wait(scheduled_sample, "independent earliest actual newly scheduled online work", 15)
        assert first["innCrafts"] == saved["innCrafts"], "First online schedule must precede any new production."
        assert first["inn"]["workId"] != pending["inn"]["workId"]
        assert first["inn"]["workEndTicks"] > first["utcTicks"]
        assert first["inn"]["workEndTicks"] - first["utcTicks"] <= 3.1 * 10000000
        produced = self.wait(lambda: value if (value := self.inn())["innCrafts"] > saved["innCrafts"] else None,
            "actual first new online work produces after restart", 15)
        def output_sample():
            return next((row for row in self.trace_rows(path) if row.get("present")
                and row.get("innCrafts", saved["innCrafts"]) > saved["innCrafts"]), None)
        first_output = self.wait(output_sample, "independent trace really samples the first new output", 10)
        assert first_output["utcTicks"] >= first["inn"]["workEndTicks"]
        self.save("actual-no-offline-catchup-early-frame-proof", {"savedCrafts": saved["innCrafts"],
            "oldPending": pending, "firstNewSchedule": first, "firstNewOutput": first_output,
            "lateRead": restored, "produced": produced,
            "lateReadMayContainLegitimateNewOnlineBatch": True})
        self.lifecycle(10007, False)
        released = self.inn("actual-independent-auto-unloaded")
        assert released["inn"]["automatic"] and not released["inn"]["workId"]
        idle = self.stable(4, "independently unloaded automatic clock stays stopped")
        assert idle["innCrafts"] == released["innCrafts"]
        self.lifecycle(10007, True)
        self.wait(lambda: self.inn()["innCrafts"] > released["innCrafts"],
            "new actual online work resumes after independent reattachment", 15)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", choices=["three-diners", "gather-refill", "auto-target", "auto-lifecycle",
        "formal-capacity", "formal-poor-income", "legacy-startup", "recipes200", "competition", "cancel-exit"], required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--height", type=int, default=1920)
    args = parser.parse_args()
    args.mode = {"three-diners": "ix-ui3", "gather-refill": "ix-gr", "auto-target": "ix-at",
        "auto-lifecycle": "ix-al", "formal-capacity": "ix-cap", "formal-poor-income": "ix-gold",
        "legacy-startup": "ix-old", "recipes200": "ix-r200", "competition": "ix-comp", "cancel-exit": "ix-exit"}[args.case]
    args.supply_batches = 0
    args.hero = 125
    args.input_kind = {"three-diners": "declared-future-food-unpaid-boundary",
        "gather-refill": "declared-partial-home-unpaid-wait", "auto-target": "declared-future-recipes-boundary",
        "auto-lifecycle": "declared-future-recipes-boundary", "formal-capacity": "declared-formal138-capacity",
        "formal-poor-income": "declared-formal138-poor-state-with-actual-food-wallets",
        "legacy-startup": "actual-paid-service-serialized-to-old-format-unchanged-deadline",
        "recipes200": "declared-future-level200-recipes-boundary",
        "competition": "natural-original-source-then-declared-paid-priority-boundary",
        "cancel-exit": "declared-native1of5-home-unpaid-wait-real-world-exit-boundary"}[args.case]
    assert not purchase_module.module.check_manifest(args.manifest)["changed"]
    if args.case in ["formal-capacity", "formal-poor-income"]:
        formal_path = Path(__file__).resolve().parents[3] / "client/Assets/Data/Jsons/Excels/ExploreDispatchHeroConfig.bytes"
        formal = json.loads(formal_path.read_text(encoding="utf-8-sig"))["data"]
        assert "138" in formal and formal["138"]["ActorID"] == 12, \
            "A saved138 dispatch is not proof: this frozen formal candidate must really define the owned actor."
    execute(args, ExtendedReview)


if __name__ == "__main__":
    main()
