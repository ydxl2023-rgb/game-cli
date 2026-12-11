"""Actual existing blacksmith level1->2 result, held resize and ordinary release.

No direct result-page opening or recorded model replay. Requires the preserved
legal pre-upgrade input and the same protected session/restoration machinery.
"""
import argparse
import copy
import json
from pathlib import Path

import run_explore as existing
from run_regions import RegionReview


class GrowthResizeReview(RegionReview):
    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.begin_recording(self.stamp("actual-existing-blacksmith-upgrade-result"))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        before = self.observe("actual-existing-forge-before-upgrade")
        assert before["saved"]["buildings"]["60002"] == 1
        whole = json.loads(self.call("ExploreReviewObserver", "ClickPageWhole", "UIBlacksmith", "UpgradeClick"))
        self.save("actual-existing-forge-upgrade-whole-pointer", whole)
        assert whole["frameBefore"] == whole["frameAfter"] and whole["pointer"]["pointer"]["accepted"]
        a, b = whole["fullSavedBefore"], whole["fullSavedAfter"]
        costs = [row for row in self.configuration("HomeBuildingCost").values() if row["LevelID"] == 60002002]
        assert costs
        expected = copy.deepcopy(a)
        expected["buildings"]["60002"] = 2
        for row in costs:
            expected["items"][str(row["ItemID"])] -= row["Amount"]
        assert a["buildings"]["60002"] == 1 and expected == b
        self.wait_page("UIBlacksmithUpgrade")
        self.page("UIBlacksmithUpgrade", "actual-existing-growth-result-native")
        self.end_recording()
        self.dimension_roundtrip("UIBlacksmithUpgrade")
        self.begin_recording(self.stamp("actual-existing-growth-result-close-and-release"))
        self.growth_pointer("UIBlacksmithUpgrade", "CloseClick", .02, .85)
        self.wait_page("UIBlacksmith")
        def released():
            value = json.loads(self.call("GrowthReviewObserver", "Backdrops"))
            owners = [row for row in value["owners"] if row["name"] == "UIBlacksmithUpgrade"]
            self.save(self.stamp("actual-existing-growth-backdrop-release"), value)
            return value if not any(row["pending"] or row["assigned"] or row["surfaceCreated"]
                for row in owners) else None
        after = self.wait(released, "ordinary existing growth result releases its one held surface", 20)
        self.save("actual-existing-growth-native-pages-after-close", json.loads(self.call(
            "GrowthPresentationReview", "NativePages")))
        self.capture(self.stamp("actual-existing-growth-parent-restored"))
        self.close_page("UIBlacksmith")
        self.checkpoint("actual-existing-growth-resize-end")
        self.end_recording()
        self.console("actual-existing-growth-resize-console")
        self.save("actual-existing-growth-resize-scoped-result", {"actualLevelBefore": 1,
            "actualLevelAfter": 2, "sourceCosts": costs, "released": after,
            "heldSevenProfileProtocol": True, "dynamicVisualAccepted": False, "wholeSystemAccepted": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.case, args.hero, args.select_area, args.rules, args.seconds = "existing-growth-resize", 125, None, [], 120
    args.food_batches = args.medicine_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    args.recording_backend = "window"
    existing.ExploreReview = GrowthResizeReview
    existing.execute(args)


if __name__ == "__main__":
    main()
