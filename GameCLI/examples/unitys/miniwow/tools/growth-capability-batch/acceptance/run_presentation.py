"""Independent current UI/negative-resource review; retained successes are presentation-only replays."""
import hashlib
import json
import time
from run_growth import GrowthReview, main, ROOT


class PresentationReview(GrowthReview):
    def call(self, owner, member, *values):
        if owner == "MiniwowChapterProbe" and member == "ObserveMovies":
            # User explicitly excludes desktop control. Never invoke the legacy native focus guard.
            return self.cli("call", "--invoke-type", owner, "--invoke-member", member,
                "--args-json", json.dumps(values, ensure_ascii=False))["returnSummary"]
        return super().call(owner, member, *values)

    def backdrop(self, page, label, borrowed=False):
        def ready():
            value = json.loads(self.call("GrowthReviewObserver", "Backdrops"))
            return value if any(row["name"] == page and row["ready"] for row in value["owners"]) else None
        value = self.wait(ready, "actual static capture ready " + page, 30)
        owner = next(row for row in value["owners"] if row["name"] == page)
        self.save(label + "-backdrop", value)
        assert not owner["pending"] and owner["assigned"] and owner["surfaceCreated"]
        assert owner["width"] == 720 and owner["height"] == int(720 * self.growth()["height"] / 1080)
        screen = self.growth()
        for field in ["snapshotBounds", "shadeBounds"]:
            bounds = owner[field]
            assert bounds["minimum"][0] <= 1 and bounds["minimum"][1] <= 1, (field, bounds)
            assert bounds["maximum"][0] >= screen["width"] - 1, (field, bounds)
            assert bounds["maximum"][1] >= screen["height"] - 1, (field, bounds)
        assert owner["borrowed"] == borrowed and owner["alpha"] == 1 and owner["interactable"]
        if borrowed:
            assert owner["originalCanvasEnabled"] and owner["originalRaycasterEnabled"]
            assert not owner["parentCanvasEnabled"] and not owner["parentRaycasterEnabled"]
        native = json.loads(self.call("GrowthPresentationReview", "NativePages"))
        current = next(row for row in native["pages"] if row["type"] == page)
        shade_name = "CloseClick" if page in ["UIExploreLevelTips", "UIExploreHornReward", "UIBlacksmithUpgrade"] else "BlurBG"
        shade = next(row for row in current["images"] if row["name"] == shade_name)
        assert abs(shade["color"][3] - .8) < .0001
        self.save(label + "-actual-shade-parent-and-animation", native)
        before = json.loads(self.call("GrowthReviewObserver", "BackdropPixels", page))
        duplicate = self.call("GrowthPresentationReview", "DuplicatePrepare", page).lower() == "true"
        self.wait(lambda: self.growth()["frame"] > before["frame"] + 3,
            "real frames while retained static pixels stay unchanged", 15)
        after = json.loads(self.call("GrowthReviewObserver", "BackdropPixels", page))
        self.save(label + "-static-pixels-and-duplicate", {"before": before, "after": after,
            "duplicateAccepted": duplicate})
        assert not duplicate and before["sha256"] == after["sha256"] and before["surface"] == after["surface"]
        self.page(page, label + "-geometry")
        self.capture(self.stamp(label))

    def clean(self, label):
        value = self.wait(lambda: value if not (value := json.loads(self.call(
            "GrowthReviewObserver", "Backdrops")))["owners"] and not value["surfaces"] else None,
            "actual popup owners and render textures released", 20)
        self.save(label, value)
        effects = json.loads(self.call("GrowthReviewObserver", "Effects"))
        self.save(label + "-effects", effects)
        assert not effects["stages"]
        feedback = json.loads(self.call("GrowthPresentationReview", "Feedback"))
        self.save(label + "-feedback", feedback)
        assert not any(row["active"] or row["animatorEnabled"] for row in feedback["owners"])

    def negative(self, page, control, label, transient=False):
        pointer = self.growth_pointer(page, control)
        for field in ["items", "blacksmith", "receipts", "buildings", "tasks", "heroGold", "explore"]:
            assert pointer["before"][field] == pointer["after"][field], field
        trace = [json.loads(self.call("GrowthPresentationReview", "Feedback"))]
        def finished():
            value = json.loads(self.call("GrowthPresentationReview", "Feedback"))
            trace.append(value)
            if transient:
                own = [row for row in value["owners"] if row["page"] == page]
                return value if own and not any(row["active"] or row["animatorEnabled"] for row in own) else None
            return value if value["frame"] > pointer["after"]["frame"] + 180 else None
        self.page(page, label + "-after-actual-refusal")
        self.capture(self.stamp(label))
        self.wait(finished, "actual feedback entry, dwell and finish frames", 20)
        self.save(label + "-real-feedback-lifecycle", trace)
        if transient:
            actual = [row for value in trace for row in value["owners"] if row["page"] == page]
            assert any(row["active"] and row["animatorEnabled"] for row in actual)
            assert not any(row["active"] or row["animatorEnabled"] for row in trace[-1]["owners"] if row["page"] == page)
            assert all(not graphic["raycastTarget"] for row in actual for graphic in row["graphics"])
            assert any(graphic["text"] for row in actual for graphic in row["graphics"])
            assert all(canvas["overrideSorting"] and canvas["sortingOrder"] == trace[0]["expectedSortOrder"]
                for row in actual if row["active"] for canvas in row["canvases"])
            assert any(abs(row["length"] - 2) < .001 for row in actual if row["active"])
            assert all(graphic["rect"][0] > 1 for row in actual if row["active"] for graphic in row["graphics"])
            backing = [graphic for row in actual if row["active"] for graphic in row["graphics"]
                if graphic["name"] == "Backing"]
            assert backing and all(graphic["bounds"]["minimum"][0] <= 1
                and graphic["bounds"]["maximum"][0] >= pointer["after"]["width"] - 1 for graphic in backing)
            assert any(graphic["text"] and graphic["generatedLines"] == 1
                for row in actual if row["active"] for graphic in row["graphics"])
        self.page(page, label + "-feedback-after-original-duration")

    def swap(self, path, kind, origin):
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("declared isolated review input swap")
        self.arguments.input = path
        self.arguments.input_sha = hashlib.sha256(path.read_bytes()).hexdigest()
        self.arguments.input_kind = kind
        self.arguments.input_origin = origin
        self.install_exact_input()

    def chain(self):
        retained = self.arguments.input
        if self.arguments.resume_ui_after_level_horn:
            self.resume_resource_boundary()
            if self.arguments.manifest_sha != "bce0e99bbfaf1ef2f77c0e61ce88645231da32aaabf091b80a6905e017ebd0af":
                self.level_horn_refusals()
        else:
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "protected user Home", 60)
            self.begin_recording(self.stamp("actual-current-user-original-named-boss-condition"))
            self.walk_to(60002)
            self.click("ForgeClick")
            self.wait_page("UIBlacksmith")
            actual = self.page("UIBlacksmith", "current-original-named-condition")
            labels = [row["text"] for page in actual["pages"] for row in page["texts"]
                if row["active"] and row["name"] == "UpgradeRequirement"]
            assert any(all(name in text for name in ["霍尔山", "4.林间岔路", "通关"]) for text in labels), labels
            assert not any("101004" in text for text in labels)
            rejection = json.loads(self.call("GrowthPresentationReview", "RejectActualBuilding", 60002, 1))
            self.save("actual-authoritative-unmet-boss-rejection", rejection)
            assert not rejection["accepted"] and rejection["liveUnchanged"] and rejection["preferencesUnchanged"]
            self.capture(self.stamp("current-original-named-condition"))
            for height, safe in [(1920, True), (2400, False), (2400, True), (2160, False), (2340, False)]:
                self.growth_pointer("UIBlacksmith", "CloseClick")
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, height]))
                self.wait(lambda: self.growth()["height"] == height, "original condition viewport ready", 25)
                self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
                self.click("ForgeClick")
                self.wait_page("UIBlacksmith")
                label = str(height) + ("-safe" if safe else "-full")
                self.page("UIBlacksmith", "actual-original-condition-geometry-" + label)
                self.capture(self.stamp("actual-original-condition-" + label))
            self.growth_pointer("UIBlacksmith", "CloseClick")
            self.end_recording()
            self.call("EquipmentReviewObserver", "ApplySafeArea", False)
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, 1920]))

            original = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json"
            source = json.loads(original.read_text(encoding="utf-8"))
            village = json.loads(source["home.homeentity.village"])
            previous = {item: village["items"].get(item, 0) for item in ["70001", "70008", "83003"]}
            for item in previous:
                village["items"][item] = 0
            source["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
            target = self.output / "declared-resource-zero-boundary-input.json"
            target.write_text(json.dumps(source, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            self.save("declared-resource-boundary-origin", {"source": str(original), "sha256": hashlib.sha256(original.read_bytes()).hexdigest(),
                "before": previous, "after": {item: 0 for item in previous}, "onlyReducedResources": True,
                "naturalAcquisitionClaimed": False})
            self.swap(target, "declared-resource-reduction-only", "See declared-resource-boundary-origin.json")
            self.begin_recording(self.stamp("actual-insufficient-level-horn-forge-hospital-feedback"))
            self.level_horn_refusals()
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        self.negative("UIBlacksmith", "UpgradeClick", "actual-forge-insufficient1100", transient=True)
        self.growth_pointer("UIBlacksmith", "CloseClick")
        guild = json.loads(self.call("GrowthPresentationReview", "DeclaredGuildOneRequirement"))
        self.save("declared-guild-one-real-requirement-without-state-change", guild)
        assert guild["liveUnchanged"] and guild["preferencesUnchanged"] and guild["requirement"]
        self.call("EquipmentPurchaseHospitalFixture", "NavigatePlayerThroughExistingOwner")
        self.wait_page("UIHomeHospital")
        self.negative("UIHomeHospital", "UpgradeClick", "actual-hospital-insufficient280", transient=True)
        self.growth_pointer("UIHomeHospital", "CloseClick")
        self.clean("negative-page-cleanup")
        self.end_recording()

        self.begin_recording(self.stamp("actual-transient-tip-normal-Return-cleanup"))
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "StrengthClick")
        refused = self.growth_pointer("UIExploreHorn", "BuyClick")
        assert refused["before"]["items"] == refused["after"]["items"]
        self.save("actual-transient-tip-before-normal-Return", json.loads(self.call("GrowthPresentationReview", "Feedback")))
        self.return_login("actual normal Return during the original transient tip")
        returned_tip = json.loads(self.call("GrowthPresentationReview", "Feedback"))
        self.save("actual-transient-tip-after-normal-Return", returned_tip)
        assert not returned_tip["owners"]
        self.end_recording()
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "resource boundary reopens normally", 60)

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
            self.save("declared-forge-result-replay-" + label, json.loads(self.call("GrowthPresentationReview", "OpenRecordedResult", "forge", str(proofs["forge"]))))
            self.backdrop("UIBlacksmithUpgrade", "actual-forge-result-" + label)
            forge_native = json.loads(self.call("GrowthPresentationReview", "NativePages"))
            self.save("actual-forge-Top-parent-remains-enabled-" + label, forge_native)
            forge_parent = next(row for row in forge_native["pages"] if row["type"] == "UIBlacksmith")
            assert forge_parent["canvas"] and forge_parent["raycaster"] and forge_parent["active"]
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

    def level_horn_refusals(self):
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.backdrop("UIExploreLevel", "actual-level-resource-zero")
        self.negative("UIExploreLevel", "UpgradeClick", "actual-level-insufficient", transient=True)
        repeated = self.growth_pointer("UIExploreLevel", "UpgradeClick")
        for field in ["items", "blacksmith", "receipts", "buildings", "tasks"]:
            assert repeated["before"][field] == repeated["after"][field], field
        self.save("actual-transient-tip-before-owner-close", json.loads(self.call("GrowthPresentationReview", "Feedback")))
        self.growth_pointer("UIExploreLevel", "CloseClick")
        closed_tip = json.loads(self.call("GrowthPresentationReview", "Feedback"))
        self.save("actual-transient-tip-after-owner-close", closed_tip)
        assert not any(row["active"] or row["animatorEnabled"] for row in closed_tip["owners"])
        self.growth_pointer("UIBattleEntry", "StrengthClick")
        self.backdrop("UIExploreHorn", "actual-horn-resource-zero")
        self.negative("UIExploreHorn", "BuyClick", "actual-horn-insufficient", transient=True)
        self.growth_pointer("UIExploreHorn", "CloseClick")
        self.growth_pointer("UIBattleEntry", "CloseClick")

    def resume_resource_boundary(self):
        prior = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-205126-party-growth-presentation-hero139"
        candidate = json.loads((prior / "candidate-after.json").read_text(encoding="utf-8"))
        assert candidate["sha256"] == "bce0e99bbfaf1ef2f77c0e61ce88645231da32aaabf091b80a6905e017ebd0af" and not candidate["changed"]
        previous_manifest = ROOT / "client/Library/GameCLI/GrowthCapability/candidate04/manifest.json"
        previous = {row["path"]: row["sha256"] for row in json.loads(previous_manifest.read_text(encoding="utf-8"))["files"]}
        current = {row["path"]: row["sha256"] for row in json.loads(self.arguments.manifest.read_text(encoding="utf-8"))["files"]}
        dependencies = [path for path in previous if path.startswith("client/Assets/Data/Jsons/Excels/")
            or path.startswith("client/Assets/Scripts/Systems/") and "/UI/" not in path and "/VM/" not in path]
        assert all(previous[path] == current.get(path) for path in dependencies), "Re-review actual changed rules before reusing the old declared resource source."
        self.save("retained-resource-C04-current-rule-dependencies", {"previousCandidate": candidate["sha256"],
            "currentCandidate": self.arguments.manifest_sha, "exactDependencies": len(dependencies),
            "unchanged": True, "ComputerUse": False})
        assert json.loads((prior / "restoration-summary.json").read_text(encoding="utf-8"))["exactNamespaceRestored"]
        source = prior / "failure-real-operations-preserved-natural-preferences.json"
        assert hashlib.sha256(source.read_bytes()).hexdigest() == "6569cbeb90d9f7feece339a7803756311ac56a4a1f6ba4e254894bf7b408c745"
        saved = json.loads(json.loads(source.read_text(encoding="utf-8"))["home.homeentity.village"])
        assert all(saved["items"].get(item, 0) == 0 for item in ["70001", "70008", "83003"])
        self.save("same-C04-UI-continuation-provenance", {"sourceRun": str(prior),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "history": "Declared resource reduction-only fixture; prior actual refusal operations, not natural resources",
            "conditionSixViewportsAndPriorBusinessRefusalsRetained": True,
            "changedTipVisualsReverifiedOnNewCandidate": self.arguments.manifest_sha != candidate["sha256"],
            "priorToolFailure": "90-frame assertion observed Animator finished immediately before next Update deactivated owner",
            "naturalEconomicSuccessOrMaterialGrantClaimed": False})
        self.swap(source, "declared-resource-zero-retained-actual-refusals", "See same-C04-UI-continuation-provenance.json")
        self.begin_recording(self.stamp("actual-forge-hospital-refusal-completion"))

    def pending_boundaries(self, proofs):
        self.click("MapClick")
        for kind, parent, control, result in [("level", "UIExploreLevel", "ExploreLevelClick", "UIExploreLevelTips"),
                ("horn", "UIExploreHorn", "StrengthClick", "UIExploreHornReward")]:
            target = self.output / ("pending-close-" + parent + ".json")
            self.call("GrowthPresentationReview", "OpenAndClosePendingRoot", kind, str(target))
            self.wait(lambda: target.exists(), "actual framework pending root callback closes", 30)
            self.assert_pending_close(target, parent)
            self.clean("pending-root-resource-cleanup-" + kind)
            self.growth_pointer("UIBattleEntry", control)
            self.backdrop(parent, "actual-reopen-after-pending-close-" + kind)
            target = self.output / ("pending-close-" + result + ".json")
            self.call("GrowthPresentationReview", "OpenAndClosePendingResult", kind, str(proofs[kind]), str(target))
            self.wait(lambda: target.exists(), "actual framework pending result callback closes", 30)
            self.assert_pending_close(target, result)
            self.growth_pointer(parent, "CloseClick")
            self.clean("pending-result-resource-cleanup-" + kind)
        self.growth_pointer("UIBattleEntry", "CloseClick")
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        target = self.output / "pending-close-UIBlacksmithUpgrade.json"
        self.call("GrowthPresentationReview", "OpenAndClosePendingResult", "forge", str(proofs["forge"]), str(target))
        self.wait(lambda: target.exists(), "actual pending forge result callback closes", 30)
        self.assert_pending_close(target, "UIBlacksmithUpgrade")
        self.growth_pointer("UIBlacksmith", "CloseClick")
        self.clean("actual-all-five-pending-capture-cleanup")
        self.click("MapClick")
        self.growth_pointer("UIBattleEntry", "ExploreLevelClick")
        self.backdrop("UIExploreLevel", "actual-before-normal-Return-with-ready-popup")
        self.call("GrowthPresentationReview", "OpenRecordedResult", "level", str(proofs["level"]))
        self.backdrop("UIExploreLevelTips", "actual-before-normal-Return-with-borrowed-parent", borrowed=True)
        self.return_login("actual normal Return while current result owns a native surface and borrows its parent")
        self.wait(lambda: not json.loads(self.call("GrowthReviewObserver", "Backdrops"))["surfaces"],
            "normal Return releases all native popup surfaces", 25)
        self.save("actual-normal-Return-popup-surfaces-released", json.loads(self.call("GrowthReviewObserver", "Backdrops")))
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
            "current archive reopens normally after popup Return", 60)

    def assert_pending_close(self, path, page):
        value = json.loads(path.read_text(encoding="utf-8-sig"))
        owner = next(row for row in value["before"]["owners"] if row["name"] == page)
        assert owner["pending"] and not owner["ready"] and not owner["borrowed"] and owner["surface"] == 0
        assert owner["alpha"] == 0 and not owner["interactable"] and owner["blocksRaycasts"]
        assert not any(row["name"] == page and (row["pending"] or row["borrowed"] or row["surface"])
            for row in value["after"]["owners"])

    def formal_prefabs(self):
        paths = ["Explore/UIExploreLevel", "Explore/UIExploreLevelTips", "Explore/UIExploreHorn",
            "Explore/UIExploreHornReward", "Blacksmith/UIBlacksmith", "Blacksmith/UIBlacksmithConfirm",
            "Blacksmith/UIBlacksmithUpgrade", "Common/Micros/UIBlacksmithUpgradeEntry", "Hospital/UIHomeHospital"]
        for relative in paths:
            path = "Assets/Data/Widgets/" + relative + ".prefab"
            value = json.loads(self.call("GrowthPresentationReview", "FormalPrefab", path))
            self.save("formal-native-prefab-" + relative.rsplit("/", 1)[-1], value)
            assert value["missingScripts"] == 0 and not any(row["missing"] for row in value["references"])
            assert value["metadata"] and all(all(row is not None for row in field.get("targets") or [])
                and all(row is not None for row in field.get("components") or [])
                for metadata in value["metadata"] for field in metadata["fields"])
        self.save("formal-prefab-review-method-and-limit", {"ComputerUse": False,
            "nativeInspectorViewed": False, "actualAssetComponentsSerializedReferencesMetadataAndClipsRead": True,
            "runtimeScreenshotsPointersConsoleRequiredSeparately": True})


if __name__ == "__main__":
    main(PresentationReview, "presentation")
