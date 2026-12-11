"""Actual four-continent drag/focus and limits using declared prerequisite bytes.

No selection, camera assignment, task action or authored map manipulation.
Only the existing finite top-raycast native drag observer is used.
"""
import argparse
import json
from pathlib import Path

import run_explore as existing
from run_recovery import RecoveryReview


class ContinentDragReview(RecoveryReview):
    def native(self, label=None):
        value = json.loads(self.call("ExploreReviewObserver", "BigMapNative"))
        if label:
            self.save(self.stamp(label), value)
        return value

    def drag(self, direction):
        assert self.call("ExploreReviewObserver", "BeginBigMapDrag", direction).lower() == "true"
        value = self.wait(lambda: json.loads(self.call("ExploreReviewObserver", "BigMapDragResult")),
            "ten actual drag frames and native release", 20)
        self.save(self.stamp("actual-four-continent-ordinary-drag"), value)
        assert value["frameAfter"] >= value["frameBefore"] + 10
        assert not value["directCameraOrSaveAssignments"]
        after = value["after"]
        assert after["minimumY"] <= after["destination"][1] <= after["maximumY"]
        return value

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        initial = self.observe("actual-declared-continent-prerequisites-loaded")
        assert set(range(1, 21)) <= set(initial["saved"]["explore"]["unlockedAreas"])
        assert initial["saved"]["explore"]["currentAreaId"] == 1
        trace = self.output / "actual-continent-drag-world-ledgers.jsonl"
        self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve()))
        self.begin_recording(self.stamp("actual-four-continent-focus-and-native-drag-limits"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        self.growth_pointer("UIBattleEntry", "RegionLabel")
        self.wait_page("UIExploreBigMap")
        original = self.native("actual-four-stage-initial")
        assert original["present"] and len(original["stages"]) == 4
        assert all(stage["visible"] and stage["unlocked"] for stage in original["stages"])
        reached = {original["focusedStage"]}
        gestures = []
        for direction, destination in [(1, 4), (-1, 1)]:
            for _ in range(self.arguments.max_drags_per_direction):
                self.check_live_guards()
                gesture = self.drag(direction)
                gestures.append(gesture)
                current = self.native("actual-four-stage-focus-after-release")
                reached.add(current["focusedStage"])
                self.page("UIExploreBigMap", "actual-continent-caption-after-native-release")
                saved = self.observe()["saved"]["explore"]
                assert saved["currentAreaId"] == 1
                assert saved.get("areaSelections") == initial["saved"]["explore"].get("areaSelections")
                limit = current["maximumY"] if direction > 0 else current["minimumY"]
                if current["focusedStage"] == destination and current["destination"][1] == limit:
                    break
            else:
                raise RuntimeError("UNVERIFIED: requested continent and hard release limit not reached with bounded gestures.")
            for _ in range(2):
                gesture = self.drag(direction)
                gestures.append(gesture)
                assert gesture["after"]["destination"][1] == limit
            self.save(self.stamp("actual-map-limit-after-native-overscroll"), self.native())
            self.capture(self.stamp("actual-continent-limit-native-pixels"))
        assert reached == {1, 2, 3, 4}, "A continent focus was not observed; do not infer it from crossing."
        whole = json.loads(self.call("ExploreReviewObserver", "ClickPageWhole", "UIExploreBigMap", "CloseClick"))
        self.save("actual-continent-map-close-whole", whole)
        assert whole["pointer"]["pointer"]["accepted"] and whole["frameBefore"] == whole["frameAfter"]
        assert whole["fullSavedBefore"] == whole["fullSavedAfter"]
        assert whole["typedBefore"] == whole["typedAfter"]
        self.wait_page("UIBattleEntry")
        self.close_page("UIBattleEntry")
        self.checkpoint("actual-continent-drag-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.save("actual-four-continent-drag-scoped-result", {"focusedStagesObserved": sorted(reached),
            "gestures": gestures, "sourceDeclaredFields": self.arguments.declared_fields,
            "naturalTwentyAreaProgressionClaimed": False, "dynamicVisualAccepted": False,
            "wholeSystemAccepted": False})
        self.console("actual-continent-drag-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["independent-acceptance", "development-observation"],
        default="independent-acceptance")
    parser.add_argument("--max-drags-per-direction", type=int, default=48)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.case, args.hero, args.select_area, args.rules, args.seconds = "continent-drag", 125, None, [], 120
    args.food_batches = args.medicine_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    existing.ExploreReview = ContinentDragReview
    existing.execute(args)


if __name__ == "__main__":
    main()
