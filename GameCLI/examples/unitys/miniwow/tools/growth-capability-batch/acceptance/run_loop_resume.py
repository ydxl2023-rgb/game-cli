"""Continue an actual retained post-meal checkpoint; do not repeat its completed green battle or rewards."""
import json
from run_growth import GrowthReview, main


class LoopReview(GrowthReview):
    def chain(self):
        source = self.arguments.input.resolve()
        assert source.name == "failure-real-operations-preserved-natural-preferences.json"
        assert json.loads((source.parent / "candidate-before.json").read_text(encoding="utf-8"))["sha256"] \
            == self.arguments.manifest_sha
        self.install_exact_input()
        before = self.growth("retained-real-green-and-paid-next-meal-input")
        assert before["energyPercent"] > 0 and 60758 in before["receipts"]
        green = [event for event in before["explore"]["randomEvents"].values()
            if event["defId"] == 2 and event["status"] in [3, "Claimed"]]
        assert green
        self.begin_recording(self.stamp("actual-retained-paid-meal-next-exploration-cycle"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        trace = self.output / "continuous-exploration-repeat-observations.jsonl"
        first = self.growth("actual-retained-next-cycle-before-event")

        def observed():
            value = self.growth()
            with trace.open("a", encoding="utf-8") as stream:
                stream.write(json.dumps(value, ensure_ascii=False) + "\n")
            return value

        repeated = self.wait(lambda: value if sum((value := observed())["explore"]["counts"].values())
            > sum(first["explore"]["counts"].values()) else None,
            "actual next cycle after already-paid real meal commits one event", 120)
        self.save("actual-retained-next-cycle-first-commit", repeated)
        self.growth_pointer("UIBattleEntry", "CloseClick")
        self.end_recording()
        self.checkpoint("actual-retained-green-and-next-cycle-before-interruption")
        self.return_login("actual ongoing exploration session interruption")
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save("actual-interrupted-loop-persisted-preferences", preferences)
        self.full_restart()
        self.load_observer()
        after = self.growth("actual-green-and-next-cycle-after-full-restart")
        assert after["blacksmith"] == repeated["blacksmith"]
        assert after["receipts"] == repeated["receipts"]
        assert after["items"].get("70008", 0) == repeated["items"].get("70008", 0)
        assert after["explore"]["areaLevels"]["1"] == 2
        assert all(after["explore"]["randomEvents"][event["eventId"]]["status"] in [3, "Claimed"]
            for event in green)
        assert 201002 not in after["passedStages"]
        self.console("retained-green-loop-original-play-console")
        self.checkpoint("actual-current-candidate-green-dungeon-and-repeat-chain-complete")
        self.save("retained-loop-scoped-result", {"source": str(source),
            "completedBattleOrRewardRepeated": False, "additionalMealPurchased": False,
            "actualRepeatEventAfterRetainedPaidMeal": True, "fullRestartKeptGreenReceipts": True,
            "interruptionBeforeCommitNotClaimedWithoutItsSeparateTimingEvidence": True,
            "productAcceptancePassed": False})


if __name__ == "__main__":
    main(LoopReview, "retained-green-loop")
