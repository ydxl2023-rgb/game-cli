"""Current-candidate natural green encounter, using actual discovery, horn supply and existing combat.

Input must be the unmodified checkpoint of this candidate's legitimate first-weapon run.
Ordinary outcomes are retained and played normally. This never chooses seeds, deletes an
unhandled event, grants supplies, changes time, or fabricates an encounter or victory.
"""
import json
import time
from run_growth import GrowthReview, main, purchase_module


class GreenReview(GrowthReview):
    def finish_retained_battle(self, current, completed):
        """Finish only actual retained tax and hand reward; never assemble or replay this battle."""
        definition = purchase_module.module.configuration("ExploreRandomEvent")[str(current["defId"])]
        self.begin_recording(self.stamp("retained-real-battle-tax-and-event-hand-claim"))
        entries = self.state()["save"]["tax"]["entries"]
        receipts = [key for key, row in entries.items() if row["attemptId"] == completed["attemptId"]]
        assert receipts and completed["won"] and current["status"] in [2, "Reward"]
        self.wait(lambda: all(self.dungeon()["saved"]["tax"]["entries"][key]["submitted"] for key in receipts),
            "retained actual winning heroes finish native tax routes", 180)
        self.walk_to(60020)
        self.click("TaxClick")
        self.wait_page("UIHomeTax")
        self.native_click("UIHomeTax", "ReportClick")
        self.wait_page("UIHomeTaxReport")
        self.dungeon(self.stamp("retained-actual-tax-report"))
        self.capture(self.stamp("retained-actual-tax-report"))
        self.native_click("UIHomeTaxReport", "CloseClick")
        pointer = self.native_click("UIHomeTax", "ReceiveButton")
        self.save(self.stamp("retained-actual-tax-conservation"), purchase_module.module.tax_collection(
            pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
        self.close_pages()
        self.claim_current_event(current, definition)
        self.checkpoint(self.stamp("retained-battle-finished-without-reassembly"))
        self.end_recording()

    def verify_continuous_loop(self):
        self.close_pages()
        current = self.growth("actual-continuous-loop-initial")
        if current["energyPercent"] == 0:
            self.restore_primary_energy()
        self.begin_recording(self.stamp("actual-continuous-map-actions-energy-yields-and-return"))
        self.click("MapClick")
        primary = str(self.growth()["heroId"])
        trace = self.output / "continuous-exploration-observations.jsonl"
        before = self.growth("actual-loop-before-natural-depletion")

        def observed():
            value = self.growth()
            with trace.open("a", encoding="utf-8") as stream:
                stream.write(json.dumps(value, ensure_ascii=False) + "\n")
            return value

        def returning():
            value = observed()
            dispatch = value["explore"].get("dispatches", {}).get(primary)
            return value if dispatch and dispatch["stamina"] == 0 and dispatch["phase"] in [0, 5, "Home", "Returning"] else None

        self.save(self.stamp("actual-loop-map-leaving-or-world-return"), self.wait(returning,
            "actual configured event execution exhausts stamina and returns from map", 240))
        self.close_pages()

        def home():
            value = observed()
            dispatch = value["explore"].get("dispatches", {}).get(primary)
            return value if dispatch and dispatch["phase"] in [0, "Home"] and value["energyPercent"] == 0 else None

        after = self.wait(home, "actual world navigation completes the original return", 120)
        self.save(self.stamp("actual-loop-after-natural-world-return"), after)
        assert sum(after["explore"]["counts"].values()) > sum(before["explore"]["counts"].values())
        self.end_recording()
        self.restore_primary_energy()
        self.begin_recording(self.stamp("actual-next-exploration-cycle-after-paid-meal"))
        self.click("MapClick")
        trace = self.output / "continuous-exploration-repeat-observations.jsonl"
        repeat_before = self.growth("actual-second-cycle-before-event-commit")
        repeat = self.wait(lambda: value if sum((value := observed())["explore"]["counts"].values())
            > sum(repeat_before["explore"]["counts"].values()) else None,
            "next actual exploration cycle commits its first configured output", 120)
        self.save(self.stamp("actual-second-cycle-first-real-commit"), repeat)
        self.close_pages()
        self.end_recording()
        self.checkpoint(self.stamp("two-actual-exploration-cycles-and-real-rest"))

    def buy_one_horn(self):
        self.close_pages()
        self.begin_recording(self.stamp("original-horn-supply-buy-and-feedback"))
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "StrengthClick")
        self.wait_page("UIExploreHorn")
        self.page("UIExploreHorn", "actual-horn-cost-limit-capacity-and-recovery")
        pointer = self.growth_pointer("UIExploreHorn", "BuyClick")
        before, after = pointer["before"], pointer["after"]
        assert after["items"].get("83008", 0) == before["items"].get("83008", 0) + 1
        assert after["items"].get("70008", 0) == before["items"].get("70008", 0) - 100
        assert after["explore"]["horn"]["purchased"] == before["explore"]["horn"]["purchased"] + 1
        self.wait_page("UIExploreHornReward")
        self.page("UIExploreHornReward", "actual-newly-committed-horn-reward")
        self.capture(self.stamp("actual-horn-reward-feedback"))
        self.growth_pointer("UIExploreHornReward", "CloseClick", .02, .85)
        self.growth_pointer("UIExploreHorn", "CloseClick")
        self.close_pages()
        self.checkpoint(self.stamp("actual-original-price-horn-purchase"))
        self.end_recording()

    def actual_battle(self, current):
        self.close_pages()
        definition = purchase_module.module.configuration("ExploreRandomEvent")[str(current["defId"])]
        stage = definition["BattleID"]
        self.arguments.mode = "random-natural"
        self.arguments.stage = stage
        self.begin_recording(self.stamp("actual-event" + str(current["defId"]) + "-entry-five-waves-and-return"))
        self.click("MapClick")
        self.native_click("BattleRandomMapCellView")
        self.wait_page("BattleRandomEntranceView")
        time.sleep(2.25)
        self.page("BattleRandomEntranceView", "actual-stable-preview-model-and-quality")
        self.capture(self.stamp("actual-stage" + str(stage) + "-preview"))
        preview = self.dungeon(self.stamp("actual-stage" + str(stage) + "-unpaid-preview"))
        page = next(row for row in preview["pages"] if row["type"] == "BattleRandomEntranceView")
        button = next(row for row in page["buttons"] if "Gather" in row["name"] or row["name"] == "BattleBtn")
        self.native_click("BattleRandomEntranceView", button["name"])
        ready = self.wait(lambda: value if (value := self.parsed("Gathering")) and value["ready"]
            and value["depart"]["hitOwnsCenter"] else None, "actual paid frozen random gathering", 80)
        report = ready["report"]
        assert report["eventId"] == current["eventId"] and report["stageId"] == stage
        paid = self.state(self.stamp("actual-stage" + str(stage) + "-paid-and-frozen"))
        assert paid["save"]["items"].get("83008", 0) == preview["saved"]["items"].get("83008", 0) - 1
        self.save(self.stamp("actual-frozen-inputs"), self.parsed("FrozenInputs"))
        self.save(self.stamp("original-wave-groups-and-identity-audit"), purchase_module.module.audit(report))
        self.save(self.stamp("actual-random-departure-pointer"), self.parsed("ClickDeparture"))
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["ready"], "real random rooms", 80)
        self.click("ContinueClick")
        self.wait(lambda: (value := self.state())["runtime"] and value["runtime"]["finished"],
            "real five-wave random terminal", 600)
        terminal = self.state(self.stamp("actual-random-terminal"))
        completed = terminal["save"]["lastFight"]
        assert completed["attemptId"] == report["attemptId"]
        audit = purchase_module.module.audit(completed, paid["save"], terminal["save"])
        self.save(self.stamp("actual-random-income-and-pending-tax-audit"), audit)
        time.sleep(3.5)
        self.capture(self.stamp("actual-random-final-result"))
        self.click("ContinueClick")
        self.wait(lambda: self.state()["runtime"] is None and self.state()["input"], "actual random return Home", 45)
        self.end_recording()
        self.begin_recording(self.stamp("actual-stage" + str(stage) + "-return-tax-and-event-hand-claim"))
        receipts = set(audit["expectedEntries"])
        if receipts:
            self.wait(lambda: all(self.dungeon()["saved"]["tax"]["entries"][key]["submitted"] for key in receipts),
                "actual winning heroes reach native tax point", 180)
            self.walk_to(60020)
            self.click("TaxClick")
            self.wait_page("UIHomeTax")
            self.native_click("UIHomeTax", "ReportClick")
            self.wait_page("UIHomeTaxReport")
            self.dungeon(self.stamp("actual-stage" + str(stage) + "-tax-report"))
            self.capture(self.stamp("actual-native-tax-report"))
            self.native_click("UIHomeTaxReport", "CloseClick")
            pointer = self.native_click("UIHomeTax", "ReceiveButton")
            self.save(self.stamp("actual-conserved-tax-hand-collection"), purchase_module.module.tax_collection(
                pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
            self.close_pages()
        if completed["won"]:
            self.claim_current_event(current, definition)
        self.console(self.stamp("actual-stage" + str(stage) + "-original-play-console"))
        self.checkpoint(self.stamp("actual-stage" + str(stage) + "-after-return-tax-and-reward"))
        self.end_recording()
        return completed

    def claim_current_event(self, current, definition):
        self.close_pages()
        self.click("MapClick")
        view = self.wait_page("BattleRandomMapCellView")
        buttons = [button for row in view["pages"] if row["active"] for button in row["buttons"]
            if button["active"] and button["interactable"] and button["ownsTopRaycast"]]
        assert len(buttons) == 1
        baseline = json.loads(self.call("TaskRewardFlowReviewObserver", "Snapshot"))
        pointer = self.growth_pointer("BattleRandomMapCellView", buttons[0]["name"])
        before, after = pointer["before"], pointer["after"]
        assert before["explore"]["randomEvents"][current["eventId"]]["status"] in [2, "Reward"]
        assert after["explore"]["randomEvents"][current["eventId"]]["status"] in [3, "Claimed"]
        rewards = dict(zip(map(str, definition["RewardItemIDs"]), definition["RewardAmounts"]))
        for item in set(before["items"]) | set(after["items"]):
            assert after["items"].get(item, 0) == before["items"].get(item, 0) + rewards.get(item, 0), item
        self.close_pages()
        self.reward_idle(self.stamp("actual-event-reward"), set(map(int, rewards)), baseline["rootPermanentChildren"])

    def chain(self):
        source = self.arguments.input.resolve()
        original_candidate = json.loads((source.parent / "candidate-before.json").read_text(encoding="utf-8"))
        assert original_candidate["sha256"] == self.arguments.manifest_sha
        prefix = "failure-real-operations-preserved" if self.arguments.resume_after_battle else (
            "growth-legitimate-first-weapon-complete")
        origin = json.loads((source.parent / (prefix + "-checkpoint-origin.json"))
            .read_text(encoding="utf-8"))
        assert origin["sha256"] == self.arguments.input_sha
        assert not origin["syntheticGameplayFields"]
        assert source.name == prefix + "-natural-preferences.json"
        self.install_exact_input()
        initial = self.growth("same-candidate-real-growth-continuation")
        assert initial["explore"]["areaLevels"]["1"] == 2 and 60862 in initial["receipts"]
        outcomes = []
        if self.arguments.resume_after_battle:
            completed = self.state()["save"]["lastFight"]
            current = initial["explore"]["randomEvents"][completed["eventId"]]
            self.finish_retained_battle(current, completed)
            outcomes.append({"eventId": completed["eventId"], "stageId": completed["stageId"],
                "attemptId": completed["attemptId"], "won": completed["won"], "retainedSourceBattle": True})
        for _ in range(10):
            current = self.ensure_discovery()
            # The actual encountered ordinary result remains in this same route;
            # no source reset, random choice or current-event deletion is allowed.
            if not self.growth()["items"].get("83008", 0):
                self.buy_one_horn()
            completed = self.actual_battle(current)
            outcomes.append({"eventId": completed["eventId"], "stageId": completed["stageId"],
                "attemptId": completed["attemptId"], "won": completed["won"]})
            if completed["stageId"] == 201002 and completed["won"]:
                break
        else:
            raise RuntimeError("Retain real results: ten legal paid attempts did not reach a green victory; do not reset inputs.")
        # Original60758 observes assembly without a quality parameter; green proof stays in realOutcomesInOrder.
        assert self.task(60758)["status"] == "Completed"
        self.claim(60758)
        self.verify_continuous_loop()
        before = self.growth("actual-green-settled-before-full-restart")
        self.full_restart()
        self.load_observer()
        after = self.growth("actual-green-settled-after-full-restart")
        assert before["blacksmith"] == after["blacksmith"]
        assert before["items"].get("70008", 0) == after["items"].get("70008", 0)
        assert set(before["explore"]["horn"]["purchases"]) == set(after["explore"]["horn"]["purchases"])
        if before["explore"]["horn"]["dayKey"] == after["explore"]["horn"]["dayKey"]:
            assert before["explore"]["horn"]["purchased"] == after["explore"]["horn"]["purchased"]
        for outcome in outcomes:
            if outcome["won"]:
                assert after["explore"]["randomEvents"][outcome["eventId"]]["status"] in [3, "Claimed"]
        assert 201002 not in after["passedStages"]
        self.save("green-natural-scoped-result", {"realOutcomesInOrder": outcomes,
            "naturalOrdinaryOutcomesSkipped": False, "seedChosenOrRerolled": False,
            "hornsGrantedOrEventsDeleted": False, "greenVictoryAndActualTaxAndHandRewardReached": True,
            "productAcceptancePassed": False})
        self.checkpoint("actual-current-candidate-green-dungeon-chain-complete")


if __name__ == "__main__":
    main(GreenReview, "green-dungeon")
