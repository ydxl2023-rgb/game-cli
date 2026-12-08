"""Scoped actual page navigation and geometry, sharing the existing protected GrowthReview session."""
import json


def pages(review):
    results = []
    review.close_pages()
    review.walk_to(60002)
    try:
        for height, safe in [(1920, False), (1920, True), (2400, False), (2400, True),
                (2160, False), (2340, False)]:
            if review.growth()["height"] != height:
                review.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, height]))
                review.wait(lambda: review.growth()["height"] == height, "actual viewport becomes ready", 25)
            label = str(height) + ("-safe" if safe else "-full")
            review.save("actual-safe-area-" + label,
                json.loads(review.call("EquipmentReviewObserver", "ApplySafeArea", safe)))
            frame = review.growth()["frame"]
            review.wait(lambda: review.growth()["frame"] > frame + 2, "actual safe-area layout frames", 15)
            endpoint = height in [1920, 2400]
            if endpoint:
                review.begin_recording(review.stamp("actual-growth-pages-" + label))
            review.click("MapClick")
            review.growth_pointer("UIBattleEntry", "ExploreLevelClick")
            review.wait_page("UIExploreLevel")
            level = review.page("UIExploreLevel", "actual-level-geometry-" + label)
            assert all(row["match"] == 0 for row in level["scalers"] if row["active"])
            if endpoint:
                review.capture(review.stamp("actual-level-" + label))
            review.growth_pointer("UIExploreLevel", "CloseClick")
            review.growth_pointer("UIBattleEntry", "StrengthClick")
            review.wait_page("UIExploreHorn")
            review.page("UIExploreHorn", "actual-horn-geometry-" + label)
            if endpoint:
                review.capture(review.stamp("actual-horn-" + label))
            review.growth_pointer("UIExploreHorn", "CloseClick")
            review.close_pages()
            review.click("ForgeClick")
            review.wait_page("UIBlacksmith")
            review.page("UIBlacksmith", "actual-forge-geometry-" + label)
            for _ in range(8):
                entries = review.equipment_state()["entries"]
                if any(row.get("identity") == 110104 and any(button.get("hitOwnsCenter")
                        for button in row.get("buttons", [])) for row in entries):
                    break
                assert review.call("EquipmentReviewObserver", "ScrollCatalog").lower() == "true"
                review.wait(lambda: json.loads(review.call("EquipmentReviewObserver", "BuyerDragResult")),
                    "actual recipe geometry scroll completes", 15)
            review.pointer("ClickRecipe", 110104)
            review.wait_page("UIBlacksmithConfirm")
            review.page("UIBlacksmithConfirm", "actual-green-confirm-geometry-" + label)
            if height == 1920 and not safe:
                pointer = review.growth_pointer("UIBlacksmithConfirm", "ConfirmClick")
                for field in ["items", "blacksmith", "receipts", "buildings"]:
                    assert pointer["before"][field] == pointer["after"][field], field
                review.page("UIBlacksmithConfirm", "actual-legitimate-insufficient-materials-feedback")
                review.page("UIBlacksmith", "actual-legitimate-insufficient-materials-parent-feedback")
            if endpoint:
                review.capture(review.stamp("actual-green-confirm-and-feedback-" + label))
            review.growth_pointer("UIBlacksmithConfirm", "CancelClick")
            review.growth_pointer("UIBlacksmith", "CloseClick")
            review.save("actual-upgrade-effects-after-page-close-" + label,
                review.wait(lambda: value if not (value := json.loads(review.call("GrowthReviewObserver", "Effects")))
                    ["stages"] else None, "actual upgrade stages released after page closure", 15))
            if endpoint:
                review.end_recording()
            results.append({"height": height, "safe": safe, "actualNativePointers": True,
                "endpointRecorded": endpoint, "pages": ["map", "level", "horn", "forge", "greenConfirm"]})
    finally:
        review.call("EquipmentReviewObserver", "ApplySafeArea", False)
        if review.growth()["height"] != 1920:
            review.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps([1080, 1920]))
            review.wait(lambda: review.growth()["height"] == 1920, "original viewport restored", 25)
    review.save("actual-page-viewports-scoped-result", {"cases": results,
        "successResultOverlaysNotReplayedHere": True, "productAcceptancePassed": False})
