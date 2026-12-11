"""Current popup-only continuation; prior valid economy and refusal evidence is reused explicitly."""
import json
from run_presentation import PresentationReview
from run_growth import main, ROOT


class PopupTailReview(PresentationReview):
    def load_observer(self):
        super().load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str((ROOT / "client/Library/GameCLI/GrowthCapability/acceptance/graphics-candidate05-r02/GrowthGraphicsReview.dll").resolve()))

    def backdrop(self, page, label, borrowed=False):
        super().backdrop(page, label, borrowed)
        self.save(label + "-actual-graphics-api-and-uv", json.loads(self.call("GrowthGraphicsReview", "Capture")))

    def chain(self):
        retained = self.arguments.input
        self.swap(retained, "actual-C03-retained-interruption-result-no-economy-granted", "Actual candidate03 interruption run fixture-preferences; declared prior wound remains historical")
        for building in [60002, 60018]:
            stale = json.loads(self.call("GrowthPresentationReview", "RejectActualBuilding", building, 1))
            self.save("actual-building-old-level-repeat-rejected-" + str(building), stale)
            assert stale["currentLevel"] == 2 and not stale["accepted"]
            assert stale["liveUnchanged"] and stale["preferencesUnchanged"]
        proof_root = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
        proofs = {"level": proof_root / "20261207-173959-party-growth-first-weapon-hero139/006-actual-pointer-UIExploreLevel-UpgradeClick.json",
            "horn": proof_root / "20261207-190742-party-growth-hospital-level2-service-hero139/014-actual-pointer-UIExploreHorn-BuyClick.json",
            "forge": proof_root / "20261207-175625-party-growth-first-weapon-hero139/004-actual-pointer-UIBlacksmith-UpgradeClick.json"}
        for height, safe in [(1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution", "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.growth()["height"] == height, "current target viewport", 25)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            label = str(height) + ("-safe" if safe else "-full")
            if height in [1920, 2400]:
                self.begin_recording(self.stamp("declared-retained-results-presentation-only-" + label))
            self.click("MapClick")
            for kind, parent, control, result in [("level", "UIExploreLevel", "ExploreLevelClick", "UIExploreLevelTips"),
                    ("horn", "UIExploreHorn", "StrengthClick", "UIExploreHornReward")]:
                self.growth_pointer("UIBattleEntry", control)
                self.backdrop(parent, "actual-" + parent + "-" + label)
                if kind == "level" and height == 1920 and not safe:
                    self.negative(parent, "UpgradeClick", "actual-level2-current-batch-limit", transient=True)
                native_before = json.loads(self.call("GrowthPresentationReview", "NativePages"))
                economy = self.growth()
                replay = json.loads(self.call("GrowthPresentationReview", "OpenRecordedResult", kind, str(proofs[kind])))
                self.save("declared-" + kind + "-result-replay-" + label, replay)
                self.backdrop(result, "actual-" + result + "-" + label, borrowed=True)
                self.growth_pointer(result, "CloseClick", .02, .85)
                self.wait_page(parent)
                native_after = json.loads(self.call("GrowthPresentationReview", "NativePages"))
                original_parent = next(row for row in native_before["pages"] if row["type"] == parent)
                restored_parent = next(row for row in native_after["pages"] if row["type"] == parent)
                self.save("actual-parent-exact-restore-" + kind + "-" + label,
                    {"before": native_before, "after": native_after})
                for field in ["canvas", "raycaster", "active"]:
                    assert original_parent[field] == restored_parent[field], field
                self.growth_pointer(parent, "CloseClick")
                current = self.growth()
                for field in ["items", "blacksmith", "receipts", "buildings"]:
                    assert economy[field] == current[field], field
            self.growth_pointer("UIBattleEntry", "CloseClick")
            self.walk_to(60002)
            self.click("ForgeClick")
            self.wait_page("UIBlacksmith")
            forge_layers_before = json.loads(self.call("GrowthGraphicsReview", "Layers", "UIBlacksmith"))
            self.save("declared-forge-result-replay-" + label, json.loads(self.call("GrowthPresentationReview", "OpenRecordedResult", "forge", str(proofs["forge"]))))
            self.backdrop("UIBlacksmithUpgrade", "actual-forge-result-" + label)
            forge_native = json.loads(self.call("GrowthPresentationReview", "NativePages"))
            self.save("actual-forge-Top-parent-remains-enabled-" + label, forge_native)
            forge_parent = next(row for row in forge_native["pages"] if row["type"] == "UIBlacksmith")
            forge_layers_after = json.loads(self.call("GrowthGraphicsReview", "Layers", "UIBlacksmith"))
            self.save("actual-forge-inherited-render-input-unchanged-" + label,
                {"before": forge_layers_before, "after": forge_layers_after})
            assert forge_layers_before == forge_layers_after and forge_parent["active"]
            for layer in ["canvases", "raycasters"]:
                assert forge_layers_after[layer] and all(row["active"] and row["enabled"] for row in forge_layers_after[layer])
            self.growth_pointer("UIBlacksmithUpgrade", "CloseClick", .02, .85)
            for _ in range(8):
                entries = self.equipment_state()["entries"]
                if any(row.get("identity") == 110104 and any(button.get("hitOwnsCenter")
                        for button in row.get("buttons", [])) for row in entries):
                    break
                assert self.call("EquipmentReviewObserver", "ScrollCatalog").lower() == "true"
                self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                    "actual recipe scroll completes", 15)
            self.pointer("ClickRecipe", 110104)
            self.wait_page("UIBlacksmithConfirm")
            self.page("UIBlacksmithConfirm", "actual-green-confirm-geometry-" + label)
            if height == 1920 and not safe:
                self.negative("UIBlacksmithConfirm", "ConfirmClick", "actual-real-six-claw-insufficient", transient=True)
                self.page("UIBlacksmith", "actual-green-insufficient-parent-feedback")
            self.capture(self.stamp("actual-green-confirm-" + label))
            self.growth_pointer("UIBlacksmithConfirm", "CancelClick")
            self.growth_pointer("UIBlacksmith", "CloseClick")
            self.clean("actual-all-result-resources-released-" + label)
            if height in [1920, 2400]:
                self.end_recording()
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution", "--args-json", json.dumps([1080, 1920]))
        self.pending_boundaries(proofs)
        self.formal_prefabs()
        self.clean("actual-final-after-CLI-native-review-cleanup")
        self.console("current-final-original-play-console")
        self.save("current-presentation-scoped-result", {"currentNamedCondition": True,
            "actualNegativeResourcePointers": True, "retainedEconomicSuccessPresentationOnly": True,
            "viewports": [1920, 2160, 2340, 2400], "safeAreaEndpoints": True, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(PopupTailReview, "popup-tail")
