"""Affected-only Horn fill review; boundary values change UI presentation only and are restored immediately."""
import hashlib
import json
from run_presentation import PresentationReview
from run_growth import main, ROOT


class HornFillReview(PresentationReview):
    def load_observer(self):
        super().load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str((ROOT /
            "client/Library/GameCLI/GrowthCapability/acceptance/slider-candidate07-r01/GrowthSliderReview.dll").resolve()))

    def assert_fill(self, value):
        sliders = [row for row in value["sliders"] if row["name"] == "CapacityProgress"]
        assert len(sliders) == 1
        slider = sliders[0]
        track = slider["track"]
        fill = slider["fill"]
        normalized = (slider["value"] - slider["minValue"]) / (slider["maxValue"] - slider["minValue"])
        assert 0 <= normalized <= 1
        assert abs(fill["rect"][0] - track["rect"][0] * normalized) < .1
        assert abs(fill["rect"][1] - track["rect"][1]) < .1
        assert all(abs(number) < .01 for number in fill["sizeDelta"])
        assert abs(fill["minimum"][0] - track["minimum"][0]) < .1
        assert abs(fill["minimum"][1] - track["minimum"][1]) < .1
        assert abs(fill["maximum"][1] - track["maximum"][1]) < .1
        assert fill["maximum"][0] <= track["maximum"][0] + .1
        return slider

    def chain(self):
        prior_path = ROOT / "client/Library/GameCLI/GrowthCapability/candidate06/manifest.json"
        assert hashlib.sha256(prior_path.read_bytes()).hexdigest() == "0b1f0476eaa620dea7a7cc655f2082ec4410b2b76f5487dc1b7731a39adbd04f"
        prior = {row["path"]: row["sha256"] for row in json.loads(prior_path.read_text(encoding="utf-8"))["files"]}
        current = {row["path"]: row["sha256"] for row in json.loads(self.arguments.manifest.read_text(encoding="utf-8"))["files"]}
        changed = sorted(path for path in set(prior) | set(current)
            if path.startswith("client/Assets/") and prior.get(path) != current.get(path))
        assert changed == ["client/Assets/Data/Widgets/Explore/UIExploreHorn.prefab",
            "client/Assets/Editor/MiniwowExploreSupplySetup.cs"], changed
        self.save("exact-C06-unchanged-other-assets-and-mechanisms", {
            "previousManifestSha256": "0b1f0476eaa620dea7a7cc655f2082ec4410b2b76f5487dc1b7731a39adbd04f",
            "currentManifestSha256": self.arguments.manifest_sha, "changedAssets": changed,
            "economicRulesOtherUiMetadataScriptsAndAnimationsUnchanged": True,
            "noNewEconomicSuccessClaimed": True, "computerUse": False})
        self.swap(self.arguments.input, "actual-C03-retained-natural-horn-inventory",
            "Actual retained state; no horn/resource grant; normal timer recovery remains actual product behavior")
        for height, safe in [(1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.growth()["height"] == height, "Horn fill viewport", 25)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            label = str(height) + ("-safe" if safe else "-full")
            if height in [1920, 2400]:
                self.begin_recording(self.stamp("actual-natural-Horn-fill-" + label))
            self.click("MapClick")
            self.growth_pointer("UIBattleEntry", "StrengthClick")
            self.backdrop("UIExploreHorn", "actual-Horn-fill-" + label)
            normal = json.loads(self.call("GrowthSliderReview", "Capture"))
            self.save("actual-natural-Horn-slider-" + label, normal)
            slider = self.assert_fill(normal)
            page = self.page("UIExploreHorn", "actual-natural-capacity-" + label)
            capacity = next(text["text"] for owner in page["pages"] for text in owner["texts"]
                if text["name"] == "Capacity" and text["active"])
            amount, limit = [int(number) for number in capacity.split("/")]
            assert abs(slider["value"] - amount / limit) < .0001
            self.save("actual-capacity-ratio-source-" + label, {"display": capacity,
                "actualSlider": slider["value"], "inventoryFieldsWritten": False})
            if height == 1920 and not safe:
                before = self.growth()
                boundary = json.loads(self.call("GrowthSliderReview", "Boundaries"))
                self.save("declared-UI-only-zero-partial-full-restored", boundary)
                assert boundary["declaredUiOnly"] and not boundary["inventoryFieldsWritten"]
                for value in boundary["cases"]:
                    self.assert_fill(value)
                assert boundary["before"]["sliders"] == boundary["after"]["sliders"]
                after = self.growth()
                for field in ["items", "blacksmith", "receipts", "buildings", "tasks", "heroGold"]:
                    if field in before:
                        assert before[field] == after[field], field
                self.save("declared-UI-boundary-economic-before-after", {"before": before, "after": after})
            self.growth_pointer("UIExploreHorn", "CloseClick")
            self.growth_pointer("UIBattleEntry", "CloseClick")
            self.clean("actual-Horn-fill-release-" + label)
            if height in [1920, 2400]:
                self.end_recording()
        path = "Assets/Data/Widgets/Explore/UIExploreHorn.prefab"
        formal = json.loads(self.call("GrowthPresentationReview", "FormalPrefab", path))
        self.save("actual-formal-Horn-refs-Metadata", formal)
        assert formal["missingScripts"] == 0 and not any(row["missing"] for row in formal["references"])
        assert formal["metadata"] and all(all(row is not None for row in field.get("targets") or [])
            and all(row is not None for row in field.get("components") or [])
            for metadata in formal["metadata"] for field in metadata["fields"])
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.console("actual-current-Horn-fill-console")
        self.save("Horn-fill-runtime-scoped-result", {"runtimeChecksPassed": True,
            "sixViewportStates": True, "normalInventoryUntouched": True,
            "declaredUiOnlyBoundaries": [0, .2, 1], "boundaryRestored": True,
            "mediaVerdictPending": True, "computerUse": False, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(HornFillReview, "horn-fill")
