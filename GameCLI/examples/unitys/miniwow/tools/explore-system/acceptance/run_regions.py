"""Thin real-pointer region, manual-level, preview and selected-fishing checks.

Uses the existing protected session and capture machinery. Configuration is read
from the frozen candidate's formal exports; this runner never changes prerequisites.
"""
import argparse
import collections
import json
from pathlib import Path

import run_explore as existing
from run_recovery import RecoveryReview


class RegionReview(RecoveryReview):
    def configuration(self, name):
        path = existing.ROOT / "client/Assets/Data/Jsons/Excels" / (name + "Config.bytes")
        return json.loads(path.read_text(encoding="utf-8-sig"))["data"]

    def backdrop_ready(self, page):
        def ready():
            value = json.loads(self.call("GrowthReviewObserver", "Backdrops"))
            return next((row for row in value["owners"] if row["name"] == page and row["ready"]
                and not row["pending"] and row["assigned"] and row["surfaceCreated"]), None)
        return self.wait(ready, "actual retained backdrop " + page, 30)

    def dimension_roundtrip(self, page):
        original = self.backdrop_ready(page)
        self.begin_recording(self.stamp("actual-" + page + "-continuous-resolution-roundtrip"), resolution_changes=True)
        for height, safe in [(1920, False), (2400, False), (2400, True), (2160, False),
                (2340, False), (1920, True), (1920, False)]:
            self.viewport(height)
            self.geometry(page, page + "-" + str(height) + "-" + str(safe), safe)
            current = self.backdrop_ready(page)
            self.save(self.stamp("actual-same-surface-full-coverage"), {"original": original, "current": current})
            assert current["surface"] == original["surface"]
            assert [current["width"], current["height"]] == [original["width"], original["height"]]
            for field in ["snapshotBounds", "shadeBounds"]:
                assert all(value <= 1 for value in current[field]["minimum"])
                assert current[field]["maximum"][0] >= 1079 and current[field]["maximum"][1] >= height - 1
        self.end_recording()

    def level(self):
        before = self.observe("actual-level-input")
        area = before["saved"]["explore"]["currentAreaId"]
        level_id = before["saved"]["explore"].get("areaLevels", {}).get(str(area))
        rows = self.configuration("ExploreLevel")
        current = rows[str(level_id)] if level_id else next(row for row in rows.values()
            if row["AreaID"] == area and row["Level"] == 1)
        assert current["AllowUpgrade"] and current["NextID"] > 0
        target = rows[str(current["NextID"])]
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.wait_page("UIExploreLevel")
        self.page("UIExploreLevel", "actual-current-next-cost-and-qualities")
        pointer = self.growth_pointer("UIExploreLevel", "UpgradeClick")
        a, b = pointer["before"], pointer["after"]
        expected = collections.Counter({str(current["CostItemID"]): -current["CostAmount"]})
        for item, amount in zip(target["RewardItemIDs"], target["RewardAmounts"]):
            expected[str(item)] += amount
        for item in set(a["items"]) | set(b["items"]) | set(expected):
            assert b["items"].get(item, 0) - a["items"].get(item, 0) == expected[item], item
        assert b["explore"]["areaLevels"][str(area)] == target["ID"]
        assert all(b["explore"]["areaLevels"].get(key) == value
            for key, value in a["explore"].get("areaLevels", {}).items() if key != str(area))
        self.save("actual-single-level-current-cost-next-reward", {"current": current, "target": target,
            "pointer": pointer, "declaredFields": self.arguments.declared_fields,
            "naturalContinuousOneToThreeClaimed": False, "wholeSystemAccepted": False})
        self.wait_page("UIExploreLevelTips")
        self.capture(self.stamp("actual-level-success-original-quality-flags"))
        self.end_recording()
        if self.arguments.dimensions:
            self.dimension_roundtrip("UIExploreLevelTips")
        self.begin_recording(self.stamp("actual-level-success-close-and-reopen"))
        self.growth_pointer("UIExploreLevelTips", "CloseClick", .02, .85)
        self.page("UIExploreLevel", "actual-parent-returned-current-next")
        self.growth_pointer("UIExploreLevel", "CloseClick", .02, .85)
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.wait_page("UIExploreLevel")
        self.page("UIExploreLevel", "actual-persisted-level-reopened")
        self.growth_pointer("UIExploreLevel", "CloseClick", .02, .85)

    def preview(self):
        saved = self.observe()["saved"]
        area = saved["explore"]["currentAreaId"]
        expected_ids = self.configuration("ExploreArea")[str(area)]["RewardItemIDs"]
        self.growth_pointer("UIBattleEntry", "FirstDrop")
        self.wait_page("UIExploreRewardPreview")
        preview_backdrop = self.backdrop_ready("UIExploreRewardPreview")
        self.save("actual-preview-screen-background-not-popup-parent", preview_backdrop)
        assert not preview_backdrop["borrowed"], "The original map is Screen; Preview must not borrow its Canvas."
        native = json.loads(self.call("ExploreReviewObserver", "PreviewCells"))
        self.save("actual-preview-child-ref-and-metadata", native)
        rows = [row for row in native["rows"] if row["active"]]
        assert {row["itemId"] for row in rows} == set(expected_ids)
        for row in rows:
            assert row["vmPresent"] and row["actualRefPropertyCount"] == 4 and row["selectDelegateBound"]
            assert len(row["metadata"]) == 4 and all(field["components"]
                and all(component["present"] for component in field["components"]) for field in row["metadata"])
            assert row["icon"] and row["frame"] and row["tier"]
        for item in expected_ids:
            pointer = self.bound("preview", item, 10)
            state = json.loads(self.call("ExploreReviewObserver", "PreviewCells"))
            self.save(self.stamp("actual-preview-item-tooltip-" + str(item)), {"pointer": pointer, "native": state})
            assert any(page["active"] and page["tipVisible"]
                and str(pointer["after"]["saved"]["items"].get(str(item), 0)) in page["tipOwned"] for page in state["pages"])
            # Original UIArrowsBubbleView's full background consumes the next
            # pointer until it is dismissed. Click that actual outer layer;
            # do not attempt the next material through the still-open bubble.
            close = self.growth_pointer("UIExploreRewardPreview", "ItemTipClose", .02, .85)
            def closed():
                value = json.loads(self.call("ExploreReviewObserver", "PreviewCells"))
                self.save(self.stamp("actual-preview-item-bubble-dismissal-" + str(item)), value)
                return value if any(page["active"] and not page["tipVisible"]
                    for page in value["pages"]) else None
            self.save(self.stamp("actual-preview-bubble-closed-before-next-item"), {
                "itemId": item, "actualClosePointer": close,
                "nativeAfterClose": self.wait(closed, "original material bubble background dismissal", 10)})
        self.end_recording()
        if self.arguments.dimensions:
            self.dimension_roundtrip("UIExploreRewardPreview")
        self.begin_recording(self.stamp("actual-preview-close-restores-map"))
        self.growth_pointer("UIExploreRewardPreview", "CloseClick", .02, .85)
        self.wait_page("UIBattleEntry")

    def horn(self):
        setting = self.configuration("ExploreHornSetting")["1"]
        self.growth_pointer("UIBattleEntry", "StrengthClick")
        self.wait_page("UIExploreHorn")
        self.page("UIExploreHorn", "actual-original-horn-current-daily-stock-price")
        parent = self.backdrop_ready("UIExploreHorn")
        pointer = self.growth_pointer("UIExploreHorn", "BuyClick")
        a, b = pointer["before"], pointer["after"]
        assert b["items"].get(str(setting["CostItemID"]), 0) == a["items"].get(str(setting["CostItemID"]), 0) - setting["CostAmount"]
        assert b["items"].get(str(setting["ItemID"]), 0) == a["items"].get(str(setting["ItemID"]), 0) + setting["OnceBuyNum"]
        assert b["explore"]["horn"]["purchased"] == a["explore"]["horn"]["purchased"] + 1
        self.save("actual-horn-original-purchase-current-cost-next-stock", {"setting": setting, "pointer": pointer})
        self.wait_page("UIExploreHornReward")
        reward = self.backdrop_ready("UIExploreHornReward")
        assert reward["borrowed"] and not reward["parentCanvasEnabled"] and not reward["parentRaycasterEnabled"]
        self.capture(self.stamp("actual-original-horn-single-reward"))
        self.end_recording()
        if self.arguments.dimensions:
            self.dimension_roundtrip("UIExploreHornReward")
        self.begin_recording(self.stamp("actual-horn-reward-close-and-parent-restored"))
        self.growth_pointer("UIExploreHornReward", "CloseClick", .02, .85)
        self.wait_page("UIExploreHorn")
        retained = self.backdrop_ready("UIExploreHorn")
        assert retained["surface"] == parent["surface"]
        self.page("UIExploreHorn", "actual-horn-parent-restored-after-reward")
        self.growth_pointer("UIExploreHorn", "CloseClick", .02, .85)

    def fishing(self):
        def available():
            state = self.observe()
            return next((hero for hero in state["explorationReview"]["map"]
                if hero["state"] == "Fishing" and hero["phase"] in ["Moving", "Executing"]
                    and hero["remainingSeconds"] >= 3), None)
        hero = self.wait(available, "a genuinely selected natural Fishing event", self.arguments.seconds)
        self.bound("hero", hero["heroId"], 10)
        def executing():
            state = self.observe()
            return next((detail["current"] for detail in state["explorationReview"]["detailViews"] if detail["active"]
                and detail["current"] and detail["current"]["heroId"] == hero["heroId"]
                and detail["current"]["state"] == "Fishing" and detail["current"]["phase"] == "Executing"), None)
        selected = self.wait(executing, "selected original Fishing detail actually executes", 30)
        self.save("actual-selected-fishing-executing", selected)
        self.save("actual-selected-fishing-native-geometry", json.loads(self.call("ExploreReviewObserver", "DetailGeometry")))
        def finished():
            state = self.observe()
            current = next((row for row in state["explorationReview"]["map"] if row["heroId"] == hero["heroId"]), None)
            return state if not current or current["startedTicks"] != selected["startedTicks"] \
                or current["phase"] != "Executing" else None
        self.save("actual-selected-fishing-finished", self.wait(finished, "natural selected Fishing completion", 20))

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.call("HospitalReviewObserver", "BeginTrace", str((self.output / "actual-region-world-trace.jsonl").resolve()))
        self.begin_recording(self.stamp("actual-region-page-actions"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        if self.arguments.select_area:
            self.select_area(self.arguments.select_area)
        if self.arguments.case == "level":
            self.level()
        elif self.arguments.case == "horn":
            self.horn()
        else:
            self.preview()
            self.fishing()
        self.save("actual-stable-map-caption-at-region-scope-end",
            json.loads(self.call("ExploreReviewObserver", "MapCaptionVisuals")))
        self.close_page("UIBattleEntry")
        self.checkpoint("actual-region-specialist-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("actual-region-specialist-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--case", choices=["level", "horn", "preview-fishing"], required=True)
    parser.add_argument("--dimensions", action="store_true")
    parser.add_argument("--select-area", type=int)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--seconds", type=int, default=420)
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if args.dimensions and args.recording_backend != "window":
        parser.error("Dynamic resolution uses one window recording with resolution_changes=True; native PNG measurements remain included.")
    args.hero = 143
    args.medicine_batches = 0
    args.food_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    args.rules = []
    existing.ExploreReview = RegionReview
    existing.execute(args)


if __name__ == "__main__":
    main()
