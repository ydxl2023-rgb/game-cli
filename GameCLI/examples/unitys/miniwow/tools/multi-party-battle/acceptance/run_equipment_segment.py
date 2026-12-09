"""Small protected current-candidate equipment UI segment; close and hand off each recording immediately."""
import argparse
import json
from pathlib import Path
import time
import traceback
import hashlib
from run_construction_cases import ConstructionSession
from run_natural_i01 import NaturalSession
from s2_runner import check_manifest
from check_s2_transactions import verify


parser = argparse.ArgumentParser(description=__doc__)
for key in ["manifest", "observer", "protection", "input"]:
    parser.add_argument("--" + key, type=Path, required=True)
parser.add_argument("--mode", choices=["recipe", "recipe-layout", "trade", "adaptation", "funds-one"], required=True)
parser.add_argument("--input-origin", required=True)
args = parser.parse_args()
args.input_kind = "natural-checkpoint"
candidate = check_manifest(args.manifest)
s = NaturalSession(args)
print(s.output, flush=True)
try:
    s.save("candidate-before", candidate)
    s.start()
    s.install_exact_input()
    s.begin_recording("equipment-" + args.mode + "-ui")
    s.save("actual-feature-entry", json.loads(s.call("EquipmentReviewObserver", "OpenAtBoundary")))
    s.wait(lambda: s.equipment_state()["pages"] == 1, "actual legal repaired forge", 20)
    if args.mode in ["adaptation", "funds-one"]:
        s.end_recording()
        saved = s.state()["save"]
        identity = next(row["id"] for row in saved["blacksmith"]["shelf"] if row["recipeId"] == 110001)
        for height, inset in ([(1920, False)] if args.mode == "funds-one" else [(1920, False), (1920, True), (2400, False), (2400, True), (1920, False)]):
            s.call("MiniwowHomeProbe", "SetResolution", 1080, height)
            s.wait(lambda: s.state()["height"] == height, "actual equipment dimensions", 15)
            s.call("EquipmentReviewObserver", "ApplySafeArea", inset)
            label = "equipment-modal-" + str(height) + ("-safe" if inset else "-full") + "-" + str(time.monotonic_ns())
            s.begin_recording(label)
            s.click("HeroClick")
            assert s.call("MiniwowEquipmentProbe", "ClickHeroEntry", 125).lower() == "true"
            assert s.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
            s.wait(lambda: s.equipment_state()["confirmations"] == 1, "actual modal after endpoint resize", 20)
            s.call("EquipmentReviewObserver", "ApplySafeArea", inset)
            s.save(label + "-geometry", json.loads(s.call("EquipmentReviewObserver", "Confirmation")))
            s.capture(label)
            before = s.state(label + "-before")
            s.click("ConfirmClick")
            after = s.state(label + "-insufficient-buyer-after")
            assert s.equipment_state()["confirmations"] == 1
            for field in ["items", "blacksmith", "heroGold", "heroGoldById", "receipts"]:
                assert before["save"].get(field) == after["save"].get(field), field
            s.capture(label + "-feedback")
            s.click("CancelClick")
            s.end_recording()
        s.click("CloseClick")
        s.wait(lambda: s.state()["input"], "actual resized modal return", 20)
        s.save("equipment-adaptation-result", {"passedBusiness": True,
            "sizes": (["1920full"] if args.mode == "funds-one" else ["1920full", "1920safe", "2400full", "2400safe", "return1920full"]),
            "scope": "actual endpoint+safe/resize return Sell modal, real insufficient personal funds/Cancel, no ledger mutation; visual defects recorded separately"})
        s.end_recording()
        s.finish()
        s.save("candidate-after", check_manifest(args.manifest))
        s.save("s0-user-restored", __import__("protect").verify(s.original_protection))
        raise SystemExit(0)
    s.click("RecipesClick")
    s.save("actual-recipes-layout-before-selection", s.equipment_state())
    s.capture("actual-recipes-layout-before-selection")
    if args.mode == "recipe-layout":
        s.click("CloseClick")
        s.end_recording()
        s.save("recipe-layout-result", {"readOnlyGeometryAndRealClose": True,
            "scope": "Current1920 actual recipe list initial content/viewport/entry/button physical bounds; no transaction repeated"})
        raise SystemExit(0)
    assert s.call("MiniwowBlacksmithProbe", "ClickEntry", 110001, False).lower() == "true"
    s.wait(lambda: s.equipment_state()["confirmations"] == 1, "actual material confirmation", 20)
    s.save("actual-material-confirmation", json.loads(s.call("MiniwowBlacksmithProbe", "Snapshot")))
    s.save("actual-material-modal-geometry", json.loads(s.call("EquipmentReviewObserver", "Confirmation")))
    s.capture("actual-recipe-material-confirmation")
    before = s.state("before-real-insufficient-material-confirm")
    if args.mode == "trade":
        s.click("CancelClick")
        assert s.equipment_state()["confirmations"] == 0
        assert s.call("MiniwowBlacksmithProbe", "ClickEntry", 110001, False).lower() == "true"
        s.wait(lambda: s.equipment_state()["confirmations"] == 1, "real legal forge confirmation", 20)
        before = s.state("before-real-legal-forge")
    s.click("ConfirmClick")
    after = s.state("after-real-insufficient-material-confirm")
    if args.mode == "recipe":
        for field in ["items", "blacksmith", "heroGold", "heroGoldById", "receipts"]:
            assert before["save"].get(field) == after["save"].get(field), field
        s.capture("actual-material-insufficient-feedback")
        time.sleep(.5)
        s.click("CancelClick")
        assert s.equipment_state()["confirmations"] == 0
    else:
        verify(before["save"], after["save"], "forge", 110001, 125, 1)
        identities = {row["id"] for row in after["save"]["blacksmith"]["shelf"]} - {row["id"] for row in before["save"]["blacksmith"]["shelf"]}
        assert len(identities) == 1
        identity = next(iter(identities))
        time.sleep(1.2)
        s.click("ShelfClick")
        s.capture("actual-new-stock-shelf")
        s.click("HeroClick")
        s.save("actual-buyer-list-before-trade", s.equipment_state())
        assert s.call("MiniwowEquipmentProbe", "ClickHeroEntry", 125).lower() == "true"
        assert s.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
        s.wait(lambda: s.equipment_state()["confirmations"] == 1, "actual selected buyer sell modal", 20)
        s.save("actual-sell-modal-geometry", json.loads(s.call("EquipmentReviewObserver", "Confirmation")))
        s.capture("actual-sell-and-equip-confirmation")
        covered = s.call("MiniwowChapterProbe", "ClickButton", "HeroClick")
        s.save("actual-modal-underlying-pointer-rejected", {"underlyingHeroClickAccepted": covered.lower() == "true"})
        assert covered.lower() == "false"
        s.click("CancelClick")
        assert s.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
        s.wait(lambda: s.equipment_state()["confirmations"] == 1, "actual reopened sell modal", 20)
        before_trade = s.state("actual-trade-before")
        s.click("ConfirmClick")
        traded = s.state("actual-trade-after")
        verify(before_trade["save"], traded["save"], "trade", 110001, 125, 1)
        s.click("HeroClick")
        s.save("actual-buyer-refreshed-owned-weapon", s.equipment_state())
        s.capture("actual-buyer-transaction-refreshed")
        s.checkpoint("actual-current-equipment-trade")
    s.click("CloseClick")
    s.wait(lambda: s.state()["input"], "actual equipment cancel and town return", 20)
    s.end_recording()
    errors = s.cli("console", "--type", "error", "--count", "80")
    s.save("business-console", errors)
    assert errors["totalCount"] == 0
    s.save("equipment-segment-result", {"passedBusiness": True, "currentCandidate": candidate,
        "resolution": [1080, 1920], "safeArea": False,
        "scope": "actual equipment " + args.mode + " segment with native modal/raycast/economy assertions; visual video review pending"})
except Exception:
    s.save("failure", {"traceback": traceback.format_exc()})
    raise
finally:
    s.end_recording()
    if s.cli("run", "status")["isPlaying"]:
        s.finish()
    s.save("console-after-stop", s.cli("console", "--type", "error", "--count", "80"))
    s.save("candidate-after", check_manifest(args.manifest))
    s.save("s0-user-restored", __import__("protect").verify(s.original_protection))
