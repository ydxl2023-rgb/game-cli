"""Affected-only orientation review after the independently closed C05 functional and cleanup runs."""
import hashlib
import json
from run_presentation import PresentationReview
from run_growth import main, ROOT


class OrientationReview(PresentationReview):
    def load_observer(self):
        super().load_observer()
        self.call("System.Reflection.Assembly", "LoadFrom", str((ROOT /
            "client/Library/GameCLI/GrowthCapability/acceptance/graphics-candidate06-r01/GrowthGraphicsReview.dll").resolve()))

    def backdrop(self, page, label, borrowed=False):
        super().backdrop(page, label, borrowed)
        self.save(label + "-actual-graphics-api-and-uv", json.loads(self.call("GrowthGraphicsReview", "Capture")))

    def chain(self):
        prior_path = ROOT / "client/Library/GameCLI/GrowthCapability/candidate05/manifest.json"
        assert hashlib.sha256(prior_path.read_bytes()).hexdigest() == "1dd534c064a9a129a0e14bb23ee5b8bdffa12b60babe15c0bce799d515b355dc"
        prior = {row["path"]: row["sha256"] for row in json.loads(prior_path.read_text(encoding="utf-8"))["files"]}
        current = {row["path"]: row["sha256"] for row in json.loads(self.arguments.manifest.read_text(encoding="utf-8"))["files"]}
        changed_assets = [path for path in set(prior) | set(current)
            if path.startswith("client/Assets/") and prior.get(path) != current.get(path)]
        assert changed_assets == ["client/Assets/Scripts/Common/GrowthPopupBackdrop.cs"], changed_assets
        self.save("exact-C05-unchanged-UI-assets-and-functional-mechanisms", {
            "previousManifestSha256": "1dd534c064a9a129a0e14bb23ee5b8bdffa12b60babe15c0bce799d515b355dc",
            "currentManifestSha256": self.arguments.manifest_sha,
            "changedAssets": changed_assets,
            "reuse": "C05 six-view geometry, resource Tips, native CustomEditor42cases and five pending/Return cleanup;economic and legacy exact reuse remains separately indexed",
            "noNewEconomicSuccessClaimed": True, "computerUse": False})
        self.swap(self.arguments.input, "actual-C03-retained-result-presentation-only",
            "Retained actual success; historical declared wound only; no economy method called by projection")
        proof_root = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
        proofs = {"level": proof_root / "20261207-173959-party-growth-first-weapon-hero139/006-actual-pointer-UIExploreLevel-UpgradeClick.json",
            "horn": proof_root / "20261207-190742-party-growth-hospital-level2-service-hero139/014-actual-pointer-UIExploreHorn-BuyClick.json",
            "forge": proof_root / "20261207-175625-party-growth-first-weapon-hero139/004-actual-pointer-UIBlacksmith-UpgradeClick.json"}
        for height, safe in [(1920, False), (2400, True)]:
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, height]))
            self.wait(lambda: self.growth()["height"] == height, "orientation endpoint viewport", 25)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            label = str(height) + ("-safe" if safe else "-full")
            self.begin_recording(self.stamp("actual-five-popup-orientation-" + label))
            self.click("MapClick")
            self.capture(self.stamp("actual-upright-underlying-map-" + label))
            for kind, parent, control, result in [("level", "UIExploreLevel", "ExploreLevelClick", "UIExploreLevelTips"),
                    ("horn", "UIExploreHorn", "StrengthClick", "UIExploreHornReward")]:
                self.growth_pointer("UIBattleEntry", control)
                self.backdrop(parent, "actual-orientation-" + parent + "-" + label)
                economy = self.growth()
                self.call("GrowthPresentationReview", "OpenRecordedResult", kind, str(proofs[kind]))
                self.backdrop(result, "actual-orientation-" + result + "-" + label, borrowed=True)
                self.growth_pointer(result, "CloseClick", .02, .85)
                self.wait_page(parent)
                self.growth_pointer(parent, "CloseClick")
                after = self.growth()
                for field in ["items", "blacksmith", "receipts", "buildings"]:
                    assert economy[field] == after[field], field
            self.growth_pointer("UIBattleEntry", "CloseClick")
            self.walk_to(60002)
            self.click("ForgeClick")
            self.wait_page("UIBlacksmith")
            before = json.loads(self.call("GrowthGraphicsReview", "Layers", "UIBlacksmith"))
            self.call("GrowthPresentationReview", "OpenRecordedResult", "forge", str(proofs["forge"]))
            self.backdrop("UIBlacksmithUpgrade", "actual-orientation-UIBlacksmithUpgrade-" + label)
            after = json.loads(self.call("GrowthGraphicsReview", "Layers", "UIBlacksmith"))
            self.save("actual-Top-parent-layers-" + label, {"before": before, "after": after})
            assert before == after
            self.growth_pointer("UIBlacksmithUpgrade", "CloseClick", .02, .85)
            self.growth_pointer("UIBlacksmith", "CloseClick")
            self.clean("actual-orientation-popup-release-" + label)
            self.end_recording()
        self.begin_recording(self.stamp("actual-Return-during-ready-oriented-result"))
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.backdrop("UIExploreLevel", "actual-oriented-parent-before-Return")
        self.call("GrowthPresentationReview", "OpenRecordedResult", "level", str(proofs["level"]))
        self.backdrop("UIExploreLevelTips", "actual-oriented-borrowed-result-before-Return", borrowed=True)
        self.return_login("normal Return while repaired snapshot and borrowed parent are active")
        self.clean("actual-oriented-Return-cleanup")
        self.end_recording()
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
            "normal reopen after oriented result Return", 60)
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.console("actual-current-oriented-popup-console")
        self.save("orientation-runtime-scoped-result", {"runtimeChecksPassed": True,
            "viewports": ["1080x1920-full", "1080x2400-safe"], "fivePopupTypes": True,
            "mediaOrientationVerdictPending": True, "computerUse": False, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(OrientationReview, "orientation")
