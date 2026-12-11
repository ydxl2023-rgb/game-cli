"""Declared final inn boundary scopes, independently operated with real UI pointers.

Offline by default. The final exclusive Unity lease and current-user guard are
mandatory. Synthetic input differences and lifecycle isolation stay explicit.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import time

from audit_configuration import audit
from run_final_natural import FinalNaturalReview, execute


class InnBoundaryReview(FinalNaturalReview):
    def reach_recipe(self, product, material):
        for attempt in range(4):
            probe = json.loads(self.call("InnPointerReview", "Recipe", product, material))
            self.save(self.stamp("read-only-recipe-pointer-probe-" + str(product)), probe)
            if probe["active"] and probe["visible"]:
                self.wait(lambda: (value := json.loads(self.call("InnPointerReview", "Recipe", product, material)))["interactable"]
                    and value["ownsTopRaycast"], "actual visible recipe owns its pointer", 15)
                return
            accepted = self.call("InnPointerReview", "Scroll", "Materials" if material else "Products", probe["direction"] > 0)
            assert accepted.lower() == "true", "Native list did not own the real drag; do not move content directly."
            gesture = self.wait(lambda: json.loads(self.call("InnPointerReview", "ScrollResult")), "actual finite list drag", 15)
            self.save(self.stamp("actual-native-recipe-list-drag"), gesture)
        raise AssertionError("Actual recipe remains clipped after bounded real scroll gestures.")

    def recipe_pointer(self, product, material):
        self.reach_recipe(product, material)
        pointer = json.loads(self.call("InnReviewObserver", "ClickRecipe", product, material))
        self.save(self.stamp("actual-native-recipe-" + str(product) + ("-material" if material else "-product")), pointer)
        assert pointer["accepted"]
        return pointer

    def reach_hero(self, hero_id):
        for attempt in range(4):
            probe = json.loads(self.call("InnPointerReview", "Hero", hero_id))
            if probe["active"] and probe["visible"]:
                return
            assert self.call("InnPointerReview", "Scroll", "Heroes", probe["direction"] > 0).lower() == "true"
            self.save(self.stamp("actual-native-hero-list-drag"), self.wait(
                lambda: json.loads(self.call("InnPointerReview", "ScrollResult")), "actual finite hero-list drag", 15))
        raise AssertionError("Actual owned hero row remains clipped after real scrolling.")

    def call(self, owner, member, *values):
        if owner == "MiniwowHomeProbe" and member == "SetResolution":
            values = (1080, self.arguments.height)
        return super().call(owner, member, *values)

    def lifecycle(self, identity, active):
        self.call("InnReviewObserver", "RequestLifecycle", identity, active)
        field = "inn" if identity == 10007 else "explore"
        observed = self.wait(lambda: current if (current := json.loads(
            self.call("InnReviewObserver", "Lifecycle")))[field] == active else None,
            "actual lifecycle " + field + "=" + str(active), 20)
        self.save(self.stamp("normal-lifecycle-" + field + "-" + str(active)), observed)

    def open_inn(self):
        if not any(row["active"] for row in self.page("UIInn")["pages"]):
            self.walk_to(60017)
            self.growth_pointer("UIHomeHospitalEntry", "HotelClick")
            self.wait_page("UIInn")

    def stable(self, seconds, name):
        deadline = time.monotonic() + seconds
        return self.wait(lambda: (self.inn() if time.monotonic() >= deadline else None), name, seconds + 15)

    def chain(self):
        self.install_exact_input()
        self.observed_visits = {}
        initial = self.inn("declared-boundary-actually-loaded")
        trace = self.output / "actual-boundary-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("actual-" + self.arguments.case))
        if self.arguments.case == "capacity":
            self.capacity(initial)
        elif self.arguments.case == "low-recovery":
            self.low_recovery(initial)
        elif self.arguments.case == "recipes":
            self.recipes(initial)
        elif self.arguments.case == "auto-target":
            self.auto_target(initial)
        elif self.arguments.case == "auto-refill":
            self.auto_refill(initial)
        elif self.arguments.case == "auto-lifecycle":
            self.auto_lifecycle(initial)
        elif self.arguments.case == "ui":
            self.ui(initial)
        elif self.arguments.case == "first-guide":
            self.first_guide(initial)
        elif self.arguments.case == "retired-owner":
            self.retired_owner(initial)
        elif self.arguments.case == "paid-unload":
            self.paid_unload(initial)
        elif self.arguments.case == "competition":
            self.competition(initial)
        elif self.arguments.case == "partial-wait":
            self.partial_wait(initial)
        elif self.arguments.case == "rules":
            self.rules(initial)
        elif self.arguments.case == "cancel-going":
            self.cancel_going(initial)
        elif self.arguments.case == "income-repeat":
            self.income_repeat(initial)
        elif self.arguments.case == "refill-arrival-race":
            self.refill_arrival_race(initial)
        elif self.arguments.case == "poor-owner":
            self.poor_owner(initial)
        else:
            raise ValueError(self.arguments.case)
        final = self.inn("actual-boundary-final-state")
        self.save("scoped-boundary-result", {"case": self.arguments.case, "passedScope": True,
            "completeSystemAccepted": False, "candidate": self.arguments.manifest_sha,
            "inputKind": self.arguments.input_kind, "input": str(self.arguments.input.resolve()),
            "sourceSha256": self.arguments.input_sha, "initial": initial, "final": final,
            "rawWorldTrace": str(trace.resolve()), "mediaIndependentReviewPending": True})
        self.call("InnReviewObserver", "EndTrace")
        self.end_recording()
        self.console(self.stamp("boundary-business-console"))

    def capacity(self, initial):
        assert initial["buildings"]["60017"] == 51
        identities = {125, 129, 133, 139}
        saw_full = False
        observed = []
        deadline = time.monotonic() + 110
        while time.monotonic() < deadline:
            current = self.inn()
            used = [visit for visit in current["visits"] if visit["phase"] in ["GoingToRest", "Dining"]]
            assert len(used) <= 3
            fourth = next(visit for visit in current["visits"] if visit["heroId"] == 139)
            if fourth["waitReason"] == "Full" and fourth["phase"] in ["GoingToWait", "Waiting"]:
                saw_full = True
            observed.append({"frame": current["frame"], "used": [visit["heroId"] for visit in used],
                "fourth": fourth})
            completed = {visit["heroId"] for visit in self.observed_visits.values()
                if visit["visitId"] in current["inn"]["mealReceipts"]}
            if identities <= completed:
                assert saw_full
                self.save("actual-fourth-waited-full-then-released-and-consumed", observed)
                return
            time.sleep(.15)
        raise AssertionError("Four actual owned consumers did not complete the declared capacity boundary.")

    def partial_wait(self, initial):
        waiting = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] == 129
            and visit["phase"] == "Waiting" and visit["waitReason"] == "NoFood" for visit in value["visits"])
            else None, "actual partial-power hero reaches unpaid food wait", 40)
        held = self.stable(3, "manual unpaid wait is not stolen by passive exploration")
        assert held["explore"]["dispatches"]["129"]["phase"] == 0
        assert held["explore"]["dispatches"]["129"]["stamina"] == 1
        assert held["heroGoldById"]["129"] == initial["heroGoldById"]["129"]
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        pointer = json.loads(self.call("InnReviewObserver", "ClickHero", 129, "HeroCancelClick"))
        self.save("actual-partial-home-hero-unpaid-cancel-pointer", pointer)
        assert pointer["accepted"]
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")
        departed = self.wait(lambda: value if (value := self.inn())["explore"]["dispatches"]["129"]["phase"] in [2, 3]
            else None, "cancelled waiter actually finishes world departure and reaches map", 40)
        assert departed["heroGoldById"]["129"] == initial["heroGoldById"]["129"]
        self.save("actual-manual-wait-priority-and-cancel-release", {"waiting": waiting, "held": held, "departed": departed})

    def cancel_going(self, initial):
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        before = self.inn("actual-hero-still-walking-before-cancel")
        visit = next(value for value in before["visits"] if value["heroId"] == 129)
        assert visit["phase"] == "GoingToWait", "This specific handoff needs a still-owned actual route, not an arrived waiter."
        self.save("actual-cancellable-owned-route", json.loads(self.call("InnReviewObserver", "CaptureRouteNotification", 129)))
        pointer = json.loads(self.call("InnReviewObserver", "ClickHero", 129, "HeroCancelClick"))
        self.save("actual-going-to-wait-cancel-native-pointer", pointer)
        assert pointer["accepted"]
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")
        departed = self.wait(lambda: value if (value := self.inn())["explore"]["dispatches"]["129"]["phase"] in [2, 3]
            else None, "new exploration route actually progresses after old inn route cancellation", 40)
        assert departed["heroGoldById"]["129"] == before["heroGoldById"]["129"]
        self.save("actual-going-route-cancel-handoff-result", {"before": before, "departed": departed})

    def income_repeat(self, initial):
        self.lifecycle(10009, False)
        assert initial["innRevenue"] > 0
        self.walk_to(60002)
        before = self.inn("actual-before-first-income-range-entry")
        self.walk_to(60017)
        collected = self.wait(lambda: value if (value := self.inn())["innRevenue"] == 0 else None,
            "original physical range and income presentation really credit revenue", 20)
        assert collected["items"]["70001"] == before["items"]["70001"] + before["innRevenue"]
        assert collected["heroGold"] == before["heroGold"] and collected["heroGoldById"] == before["heroGoldById"]
        assert len(collected["inn"]["collectionReceipts"]) == len(before["inn"]["collectionReceipts"]) + 1
        self.stable(2, "original real collection feedback advances")
        self.walk_to(60002)
        self.walk_to(60017)
        repeated = self.stable(2, "second real range entry has no already-collected income")
        assert repeated["items"]["70001"] == collected["items"]["70001"]
        assert repeated["inn"]["collectionReceipts"] == collected["inn"]["collectionReceipts"]
        self.save("actual-revenue-real-entry-repeat-ledger", {"before": before, "collected": collected, "repeated": repeated})

    def refill_arrival_race(self, initial):
        self.lifecycle(10009, False)
        hungry = self.wait(lambda: value if (value := self.inn()) and all(any(visit["heroId"] == identity
            and visit["phase"] == "Waiting" and visit["waitReason"] == "NoFood" for visit in value["visits"])
            for identity in [129, 133]) else None, "two actual owners physically wait for missing food", 45)
        self.open_inn()
        before = self.inn("two-real-unpaid-waiters-before-one-real-craft")
        assert before["items"].get("77111", 0) == 0
        pointer = self.pointer_page("UIInn", "CraftClick")
        assert pointer["after"]["items"]["77111"] == pointer["before"]["items"].get("77111", 0) + 1
        paid = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] in [129, 133]
            and visit["startTicks"] > 0 for visit in value["visits"]) else None,
            "real refill wakes actual waiters and one arrival pays", 20)
        owner = next(visit for visit in paid["visits"] if visit["heroId"] in [129, 133] and visit["startTicks"] > 0)
        loser = 133 if owner["heroId"] == 129 else 129
        final = self.wait(lambda: value if (value := self.inn()) and owner["visitId"] in value["inn"]["mealReceipts"]
            and any(visit["heroId"] == loser and visit["phase"] == "Waiting" and visit["waitReason"] == "NoFood"
                and visit["startTicks"] == 0 for visit in value["visits"]) else None,
            "second actual arrival rechecks missing stock without charging and waits again", 25)
        assert final["heroGoldById"][str(owner["heroId"])] == before["heroGoldById"][str(owner["heroId"])] - 17
        assert final["heroGoldById"][str(loser)] == before["heroGoldById"][str(loser)]
        assert final["innMeals"] == before["innMeals"] + 1 and final["items"]["77111"] == 0
        self.save("actual-single-food-wake-and-arrival-recheck", {"hungry": hungry, "before": before,
            "pointer": pointer, "paid": paid, "final": final, "payer": owner["heroId"], "stillWaiting": loser,
            "strictFifoClaimed": False})

    def poor_owner(self, initial):
        self.lifecycle(10009, False)
        assert initial["heroGoldById"]["138"] == 18 and initial["buildings"]["60017"] == 11
        waiting = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] == 138
            and visit["phase"] == "Waiting" and visit["waitReason"] == "NoGold" for visit in value["visits"])
            else None, "actual owned wallet18 cannot pay final price22 and really waits", 35)
        self.walk_to(60017)
        self.capture(self.stamp("actual-owned138-insufficient-personal-wallet-world-feedback"))
        self.open_inn()
        self.pointer_page("UIInn", "RestClick")
        self.reach_hero(138)
        cells = json.loads(self.call("InnReviewObserver", "Cells"))
        self.save("actual-personal-wallet18-selector-cells", cells)
        self.capture(self.stamp("actual-owned138-wallet18-selector"))
        checked = self.stable(3, "sufficient player and other hero wallets cannot subsidize this diner")
        assert checked["heroGold"] == initial["heroGold"] and checked["heroGoldById"] == initial["heroGoldById"]
        assert checked["items"]["77111"] == initial["items"]["77111"] and checked["innMeals"] == initial["innMeals"]
        self.save("actual-poor-owner-personal-payment-rejection", {"initial": initial, "waiting": waiting,
            "checked": checked, "price": 22, "funds": 18, "noWalletOrFoodGranted": True})
        self.pointer_page("UIInn", "HeroesCloseClick")
        self.pointer_page("UIInn", "CloseClick")

    def rules(self, initial):
        self.return_login("declared detached rules only")
        before = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        result = self.call("MiniwowInnProbe", "VerifyRules")
        expectations = self.output / "original-table-quote-expectations.json"
        expectations.write_text(json.dumps(audit(), ensure_ascii=False, indent=2), encoding="utf-8")
        quote_result = json.loads(self.call("InnQuoteMatrixReview", "Verify", str(expectations.resolve()),
            str((self.output / "actual-all200-level-runtime-quotes.json").resolve())))
        assert quote_result["passed"] and quote_result["quotes"] == 1050
        after = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save("independently-invoked-declared-rules-output", {"output": result, "before": before, "after": after,
            "quotes": quote_result, "worldArrivalOrNaturalSourceClaimed": False, "completeSystemAccepted": False})
        assert before == after, "Rule fixture must not alter the current typed persistence."
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home after isolated rules", 45)

    def first_guide(self, initial):
        assert self.task(60107)["status"] == "Active" and initial["buildings"].get("60017", 0) == 0
        assert not initial["visits"], "First old energy0 must not manufacture a new exhausted dispatch."
        self.growth_pointer("UIHome", "TaskClick")
        self.wait_page("UIInn")
        repair = self.pointer_page("UIInn", "RepairClick")
        assert repair["after"]["buildings"]["60017"] == 1
        assert repair["before"]["items"]["70001"] - repair["after"]["items"]["70001"] == 280
        self.wait(lambda: self.task(60107)["status"] == "Completed", "actual inn construction observation", 15)
        self.claim(60107)
        self.wait(lambda: self.plain()["tracked"] == 60108, "natural four-task order60108", 15)
        self.growth_pointer("UIHome", "TaskClick")
        self.wait_page("UIShop")
        self.stable(.5, "actual shop rows bind")
        assert self.call("MiniwowShopProbe", "ClickOffer", 6006).lower() == "true"
        self.growth_pointer("UIShopPurchase", "ConfirmClick")
        self.wait(lambda: self.task(60108)["status"] == "Completed", "actual fish purchase observation", 15)
        self.claim(60108)
        self.wait(lambda: self.plain()["tracked"] == 60109, "natural four-task order60109", 15)
        self.growth_pointer("UIHome", "TaskClick")
        self.wait_page("UIInn")
        self.pointer_page("UIInn", "CraftClick")
        self.stable(3.2, "real first production presentation")
        self.wait(lambda: self.task(60109)["status"] == "Completed", "actual per-product craft observation", 15)
        self.claim(60109)
        self.wait(lambda: self.plain()["tracked"] == 60110, "natural four-task order60110", 15)
        self.growth_pointer("UIHome", "TaskClick")
        self.wait_page("UIInn")
        self.pointer_page("UIInn", "RestClick")
        selector = json.loads(self.call("InnReviewObserver", "ClickHero", 125, "HeroRestClick"))
        self.save("actual-first-guide-selects-primary-native-pointer", selector)
        assert selector["accepted"] and selector["before"]["heroGold"] == selector["after"]["heroGold"]
        assert selector["before"]["items"]["77111"] == selector["after"]["items"]["77111"]
        self.pointer_page("UIInn", "HeroesCloseClick")
        paid = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] == 125
            and visit["phase"] == "Dining" for visit in value["visits"]) else None,
            "first guide primary really arrives and pays", 40)
        legacy_path = self.output / "actual-paid-unchanged-deadline-old-schema-preferences.json"
        provenance = json.loads(self.call("InnReviewObserver", "CapturePaidLegacyArchive", str(legacy_path.resolve())))
        self.save("actual-paid-old-schema-provenance-no-economic-edits", provenance)
        self.return_login("first guide actual paid meal to old schema migration boundary")
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(legacy_path.resolve()))
        self.end_recording()
        self.full_restart()
        self.load_observer()
        self.begin_recording(self.stamp("actual-old-schema-paid-restart-and-guide-completion"))
        trace = self.output / "actual-old-schema-restart-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        completed = self.wait(lambda: value if (value := self.inn())["innMeals"] == paid["innMeals"] + 1
            else None, "legacy deadline completion without reopening inn", 30)
        assert completed["heroGold"] == paid["heroGold"] and completed["items"]["77111"] == paid["items"]["77111"]
        visit = next(visit for visit in completed["visits"] if visit["heroId"] == 125)
        assert visit["endTicks"] == provenance["endTicks"] and completed["energyPercent"] == 100
        assert visit["visitId"] == "legacy-125-" + str(provenance["endTicks"])
        self.wait(lambda: self.task(60110)["status"] == "Completed", "UseCostItem60017 at actual completion", 20)
        self.claim(60110)
        assert self.plain()["tracked"] == 60111
        self.save("current-four-task-and-legacy-scope-result", {"tasks": [60107, 60108, 60109, 60110],
            "allClaimed": all(self.task(identity)["status"] == "Claimed" for identity in [60107, 60108, 60109, 60110]),
            "initialCheckpointReconstructedFromActualNaturalEvidence": True, "preceding18FreshlyReplayed": False,
            "legacy": provenance, "completed": completed, "completeSystemAccepted": False})

    def retired_owner(self, initial):
        self.wait(lambda: any(visit["heroId"] == 129 and visit["phase"] == "GoingToRest"
            for visit in self.inn()["visits"]), "actual unpaid route before old Home retires", 15)
        captured = json.loads(self.call("InnReviewObserver", "CaptureRouteNotification", 129))
        self.save("actual-retired-world-route-notification", captured)
        self.return_login("actual old-world route retirement")
        before = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.call("InnReviewObserver", "ReplayClosedHomeIncomeNotification")
        until = time.monotonic() + .5
        self.wait(lambda: time.monotonic() >= until, "late closed Home income dispatch completes", 10)
        after = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        assert before == after
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "new Home actual readiness", 45)
        self.end_recording()
        self.begin_recording(self.stamp("actual-new-home-retired-arrival-rejection"))
        current = self.inn("new-world-before-retired-route-event")
        visit = next(visit for visit in current["visits"] if visit["heroId"] == 129)
        assert visit["startTicks"] == 0 and visit["visitId"] == captured["visitId"]
        self.call("InnReviewObserver", "ReplayRetiredRouteNotification")
        checked = self.stable(.4, "retired route event cannot charge new world")
        visit = next(visit for visit in checked["visits"] if visit["heroId"] == 129)
        assert visit["startTicks"] == 0 and checked["heroGoldById"]["129"] == current["heroGoldById"]["129"]
        self.save("actual-old-owner-rejected-before-new-arrival", {"before": current, "after": checked})
        self.wait(lambda: any(visit["heroId"] == 129 and visit["startTicks"] > 0 for visit in self.inn()["visits"]),
            "actual new owned route still charges at real arrival", 35)

    def paid_unload(self, initial):
        paid = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] == 125
            and visit["phase"] == "Dining" for visit in value["visits"]) else None,
            "actual primary paid10s service before independent unload", 30)
        visit = next(visit for visit in paid["visits"] if visit["heroId"] == 125)
        self.lifecycle(10007, False)
        idle = self.stable(11, "real paid deadline passes while inn scheduling is unloaded")
        assert idle["heroGold"] == paid["heroGold"] and idle["innMeals"] == paid["innMeals"]
        self.lifecycle(10007, True)
        completed = self.wait(lambda: value if visit["visitId"] in (value := self.inn())["inn"]["mealReceipts"]
            else None, "paid deadline completed by independent inn reattachment", 15)
        assert completed["heroGold"] == paid["heroGold"] and completed["energyPercent"] == 100
        settled = next(value for value in completed["visits"] if value["heroId"] == 125)
        assert settled["endTicks"] == visit["endTicks"]
        self.save("actual-paid-independent-unload-result", {"paid": paid, "unloaded": idle, "completed": completed})

    def competition(self, initial):
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        equipment_id = self.ensure_shelf_instance(110001)
        self.close_pages()
        label = "genuine-forged-equipment-before-declared-inn-competition"
        self.checkpoint(label)
        source = self.output / (label + "-natural-preferences.json")
        preferences = json.loads(source.read_text(encoding="utf-8"))
        original = json.loads(preferences["home.homeentity.village"])
        saved = copy.deepcopy(original)
        saved["buildings"]["60017"] = 51
        saved["energyPercent"] = 0
        saved["explore"]["dispatches"]["125"].update(phase=0, stamina=0, endTicks=0)
        for definition in audit()["expectations"]:
            if definition["Level"] == 51:
                saved["items"][str(definition["ProductID"])] = 10 if definition["ProductID"] == 77116 else 0
        preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
        fixture = self.output / "declared-paid-inn-competition-preferences.json"
        fixture.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        from prepare_boundary_inputs import differences
        self.save("declared-paid-competition-input-origin", {"source": str(source),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "fixture": str(fixture), "fixtureSha256": hashlib.sha256(fixture.read_bytes()).hexdigest(),
            "diffs": differences(original, saved), "personalWalletsAndFishUnmodified": True,
            "equipmentActuallyForgedThroughNativeUI": equipment_id, "naturalRestSourceClaimed": False})
        self.return_login("genuine forge before declared inn/tax/purchase boundary")
        self.end_recording()
        self.arguments.input = fixture
        self.arguments.input_sha = hashlib.sha256(fixture.read_bytes()).hexdigest()
        self.arguments.input_kind = "declared-high-level-paid-inn-tax-purchase-priority"
        self.arguments.input_origin = "Genuine forged item retained; only listed future food/building and initial deficient Home boundary differ."
        self.install_exact_input()
        self.begin_recording(self.stamp("actual-paid-inn-then-tax-and-counter-sale"))
        trace = self.output / "actual-paid-inn-tax-purchase-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        purchase_trace = self.output / "actual-paid-inn-tax-purchase-counter-frames.jsonl"
        self.purchase("Start", str(purchase_trace.resolve()))
        paid = self.wait(lambda: value if (value := self.inn()) and any(visit["heroId"] == 125
            and visit["phase"] == "Dining" for visit in value["visits"]) else None,
            "actual primary10s meal before lower priority work", 40)
        pending_tax = json.loads(self.call("InnReviewObserver", "InstallPaidTaxBoundary", 125))
        self.save("declared-pending-tax-only-during-actual-paid-service", pending_tax)
        order = json.loads(self.call("EquipmentPurchaseBoundaryFixture", "ReserveDeclaredConcurrency", 125, equipment_id))
        self.save("actual-normal-purchase-reservation-during-paid-service", order)
        assert order["result"] == 0
        price = order["orders"][0]["price"]
        receipt = pending_tax["receipt"]["receiptId"]
        protected = self.stable(2, "paid dining owns hero before lower priority tax and purchase")
        assert protected["heroGold"] == paid["heroGold"]
        assert not protected["tax"]["entries"][receipt]["submitted"]
        assert protected["blacksmith"]["equipped"]["125"]["id"] != equipment_id
        sold = self.wait(lambda: value if (value := self.inn())["blacksmith"]["equipped"]["125"]["id"] == equipment_id
            else None, "recovery then actual tax route and original0.5s counter sale", 100)
        assert sold["tax"]["entries"][receipt]["submitted"]
        assert sold["heroGold"] == paid["heroGold"] - price
        assert sold["energyPercent"] > 0
        self.save("actual-paid-service-released-lower-priority-work-once", {"paid": paid,
            "protected": protected, "sold": sold, "order": order, "pendingTax": pending_tax})
        self.stable(8, "original purchase action wait and independent feedback finish naturally")
        self.purchase("Stop")

    def low_recovery(self, initial):
        level = initial["buildings"]["60017"]
        expected = 2 if level == 31 else 4
        current = self.wait(lambda: value if (value := self.inn())["energyPercent"] >= 20
            and value["explore"]["dispatches"]["125"]["phase"] in [1, 2, 3] else None,
            "real repeated low-percent primary payments then original unit departure", 120)
        meals = [visit for visit in self.observed_visits.values() if visit["heroId"] == 125
            and visit["visitId"] in current["inn"]["mealReceipts"]]
        assert current["innMeals"] >= initial["innMeals"] + expected and current["energyPercent"] < 100
        assert current["heroGold"] == initial["heroGold"] - expected * (32 if level == 31 else 42)
        self.save("actual-primary-low-percent-repeated-paid-meals", {"expectedPrimaryPayments": expected,
            "observedVisitSamples": meals, "initial": initial, "current": current,
            "zeroSecondSamplingLimit": "A visit may complete between editor samples; exact personal cost and committed meal receipts remain authoritative."})

    def recipes(self, initial):
        self.open_inn()
        level = initial["buildings"]["60017"]
        definitions = [row for row in audit()["expectations"] if row["Level"] == level]
        cells = json.loads(self.call("InnReviewObserver", "Cells"))
        self.save("actual-native-list-cells-before", cells)
        products = {row["productId"] for row in cells["recipes"] if not row["material"] and row["active"]}
        materials = {row["productId"] for row in cells["recipes"] if row["material"] and row["active"]}
        assert products == materials == {row["ProductID"] for row in definitions}
        for definition in definitions:
            product = definition["ProductID"]
            pointer = self.recipe_pointer(product, False)
            self.save(self.stamp("actual-product-" + str(product) + "-pointer"), pointer)
            assert pointer["accepted"]
            self.save(self.stamp("actual-selected-" + str(product) + "-cells"),
                json.loads(self.call("InnReviewObserver", "Cells")))
            pointer = self.recipe_pointer(product, True)
            self.save(self.stamp("actual-material-" + str(product) + "-pointer"), pointer)
            assert pointer["accepted"]
            before, after = pointer["before"], pointer["after"]
            assert after["items"].get(str(product), 0) == before["items"].get(str(product), 0) + 1
            material = str(definition["MaterialID"])
            assert after["items"][material] == before["items"][material] - 1
            assert after["inn"]["crafts"].get(str(product), 0) == before["inn"]["crafts"].get(str(product), 0) + 1
            self.stable(3.2, "actual per-product production completes")
        self.save("actual-native-list-cells-after", json.loads(self.call("InnReviewObserver", "Cells")))

    def auto_target(self, initial):
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")
        self.wait(lambda: self.inn()["inn"]["workId"], "actual automatic ownership", 15)
        self.pointer_page("UIInn", "CloseClick")
        closed = self.inn("actual-closed-page-online-work")
        self.wait(lambda: self.inn()["innCrafts"] > closed["innCrafts"], "production continues after ordinary close", 15)
        self.open_inn()
        pending = self.wait(lambda: value if (value := self.inn())["items"].get("77111", 0) == 9
            and value["inn"]["workProductId"] == 77111 else None,
            "actual first product9 with pending automatic work", 70)
        pointer = self.pointer_page("UIInn", "CraftClick")
        assert pointer["after"]["items"]["77111"] == pointer["before"]["items"]["77111"] + 1
        self.save("actual-manual-fills-pending-auto-target", {"pending": pending, "pointer": pointer})
        level = initial["buildings"]["60017"]
        products = [str(row["ProductID"]) for row in audit()["expectations"] if row["Level"] == level]
        def at_target():
            value = self.inn()
            return value if all(value["items"].get(product, 0) == 10 for product in products) \
                and not value["inn"]["workId"] else None

        target = self.wait(at_target, "all actual unlocked products reach approved target10", 240)
        stable = self.stable(4, "no more work at all targets")
        assert stable["innCrafts"] == target["innCrafts"]
        assert all(stable["items"][product] == 10 for product in products)
        self.pointer_page("UIInn", "AutoClick")
        assert not self.inn()["inn"]["automatic"]

    def auto_refill(self, initial):
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")
        current = self.wait(lambda: value if (value := self.inn())["items"].get("77111", 0) == 10
            and not value["inn"]["workId"] and all(visit["phase"] == "Complete" for visit in value["visits"])
            else None, "actual missing future raw material pause after the initial consumers finish", 45)
        paused = self.stable(4, "shortage does not empty-charge")
        assert paused["innCrafts"] == current["innCrafts"]
        definition = next(row for row in audit()["expectations"] if row["Level"] == 11 and row["Order"] == 1)
        refill = json.loads(self.call("InnReviewObserver", "RestockDeclaredFutureMaterial", definition["MaterialID"], 3))
        self.save("explicit-future-material-fixture-refill-not-natural", refill)
        self.wait(lambda: self.inn()["inn"]["workProductId"] == definition["ProductID"],
            "actual production wakes after fixture future-material restock", 15)
        pointer = json.loads(self.call("InnReviewObserver", "ClickRecipe", definition["ProductID"], True))
        self.save("actual-manual-during-automatic-second-product", pointer)
        assert pointer["accepted"]
        finished = self.wait(lambda: value if (value := self.inn())["items"].get(str(definition["MaterialID"]), 0) == 0
            and not value["inn"]["workId"] else None, "three actual batches then shortage pause", 30)
        assert finished["items"].get(str(definition["ProductID"]), 0) == 3
        assert finished["innCrafts"] - paused["innCrafts"] == 3
        self.pointer_page("UIInn", "AutoClick")

    def auto_lifecycle(self, initial):
        self.lifecycle(10009, False)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")
        pending = self.wait(lambda: value if (value := self.inn())["inn"]["workId"] else None,
            "online batch before normal exit", 15)
        self.return_login("inn actual automatic online work exit")
        persisted = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        saved = json.loads(persisted["home.homeentity.village"])
        self.save("actual-online-work-exit-persisted", persisted)
        assert saved["inn"]["automatic"] and not saved["inn"]["workId"]
        self.end_recording()
        self.full_restart()
        self.load_observer()
        self.begin_recording(self.stamp("actual-auto-after-full-restart"))
        restart_trace = self.output / "actual-automatic-restart-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(restart_trace.resolve())).lower() == "true"
        self.lifecycle(10009, False)
        restored = self.inn("actual-automatic-restart-before-first-new-batch")
        assert restored["utcTicks"] > pending["inn"]["workEndTicks"]
        assert restored["innCrafts"] == saved["innCrafts"]
        assert restored["inn"]["automatic"] and restored["inn"]["workEndTicks"] > restored["utcTicks"]
        produced = self.wait(lambda: value if (value := self.inn())["innCrafts"] > restored["innCrafts"] else None,
            "new online batch after restart", 15)
        self.lifecycle(10007, False)
        released = self.inn("actual-independent-inn-unloaded")
        assert released["inn"]["automatic"] and not released["inn"]["workId"]
        idle = self.stable(4, "independently unloaded inn does not produce")
        assert idle["innCrafts"] == released["innCrafts"]
        self.lifecycle(10007, True)
        reattached = self.inn("actual-independent-inn-reattached")
        assert reattached["innCrafts"] == released["innCrafts"]
        assert reattached["inn"]["workEndTicks"] > reattached["utcTicks"]
        self.wait(lambda: self.inn()["innCrafts"] > reattached["innCrafts"], "new online work after standalone reload", 15)
        self.open_inn()
        self.pointer_page("UIInn", "AutoClick")

    def ui(self, initial):
        for height, inset in [(1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
            label = str(height) + ("-safe" if inset else "-full")
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.inn()["height"] == height, "actual viewport " + str(height), 20)
            self.open_inn()
            self.save(self.stamp("actual-safe-area-" + label), json.loads(
                self.call("EquipmentReviewObserver", "ApplySafeArea", inset)))
            self.save(self.stamp("actual-geometry-" + label), json.loads(self.call("InnReviewObserver", "Geometry")))
            self.save(self.stamp("actual-ui-cells-" + label), json.loads(self.call("InnReviewObserver", "Cells")))
            if height in [1920, 2400]:
                self.capture(self.stamp("actual-inn-" + label))
                self.pointer_page("UIInn", "RestClick")
                self.reach_hero(138)
                self.save(self.stamp("actual-selector-cells-" + label), json.loads(self.call("InnReviewObserver", "Cells")))
                self.capture(self.stamp("actual-hero-selector-" + label))
                self.pointer_page("UIInn", "HeroesCloseClick")
                self.pointer_page("UIInn", "AutoClick")
                self.pointer_page("UIInn", "AutoClick")
            self.pointer_page("UIInn", "CloseClick")
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
            "--args-json", json.dumps([1080, 1920]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", choices=["capacity", "low-recovery", "recipes", "auto-target", "auto-refill", "auto-lifecycle", "ui", "first-guide", "retired-owner", "paid-unload", "competition", "partial-wait", "rules", "cancel-going", "income-repeat", "refill-arrival-race", "poor-owner"], required=True)
    parser.add_argument("--height", type=int, default=1920)
    parser.add_argument("--safe-area", action="store_true")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.mode = "inn-final-boundary-" + args.case
    args.input_kind = "reconstructed-actual-natural-first-chapter-checkpoint" if args.case == "first-guide" \
        else "declared-boundary-fixture-with-field-diff-ledger"
    args.supply_batches = 0
    execute(args, InnBoundaryReview)


if __name__ == "__main__":
    main()
