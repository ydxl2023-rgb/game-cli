"""Original model-child hiding, duplicate reservation rejection, and real Return cleanup; no sale is replayed."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import time
import traceback
from run_boundaries import BoundaryReview, ROOT, HERE, module
from audit_trace import economic_projection


class DisplayReview(BoundaryReview):
    def exercise(self):
        self.install_exact_input()
        self.save("actual-current-native-canvas-configuration", json.loads(self.call("MiniwowUiAdaptationProbe", "Snapshot")))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.pointer("Click", "UIBlacksmith", "RecipesClick")
        self.pointer("ClickRecipe", 110004)
        craft_before = self.equipment_state("contention-second-instance-before-real-forge")
        self.pointer("Click", "UIBlacksmithConfirm", "ConfirmClick")
        craft_after = self.equipment_state("contention-second-instance-after-real-forge")
        module.verify(craft_before["save"], craft_after["save"], "forge", 110004, 139, 1)
        created = {row["id"] for row in craft_after["save"]["blacksmith"]["shelf"]} - {
            row["id"] for row in craft_before["save"]["blacksmith"]["shelf"]}
        assert len(created) == 1
        secondary = next(iter(created))
        self.close_pages()
        identity = self.prepare(139, 110004)
        assert identity != secondary
        before = self.purchase_state("model-boundary-before-reservation")
        self.begin_recording("declared-original-model-child-hide-and-native-order-cancellation")
        self.purchase("Start", str((self.output / "model-hide-real-frames.jsonl").resolve()))
        reservation = self.reserve()
        hidden_call = json.loads(self.call("EquipmentPurchaseDisplayFixture", "ShowVisualSubtree", 10, False))
        self.save("declared-original-show-model-false", hidden_call)
        assert hidden_call["shapeEnabled"] and hidden_call["shapeRootActive"]
        assert hidden_call["actorPositionUnchangedByDisplayCall"] and hidden_call["actorPhaseUnchangedByDisplayCall"]
        time.sleep(.7)
        hidden = self.purchase_state("actual-model-hidden-logic-and-projection-still-advance")
        actor = next(row for row in hidden["actors"] if row["actorId"] == 10)
        original_actor = next(row for row in before["actors"] if row["actorId"] == 10)
        shape = next(row for row in hidden["shapes"] if row["boundActor"] == 10)
        assert not shape["modelActive"] and shape["shapeEnabled"] and shape["active"]
        assert actor["position"] == shape["position"] and math.dist(actor["position"], original_actor["position"]) > .2
        assert economic_projection(before) == economic_projection(hidden)
        busy = int(self.call("EquipmentPurchaseDisplayFixture", "BusyRejection"))
        rejections = []
        for hero, instance in ((139, identity), (133, identity), (139, secondary)):
            result = json.loads(self.call("EquipmentPurchaseBoundaryFixture", "ReserveDeclaredConcurrency", hero, instance))
            assert result["result"] == busy and len(result["orders"]) == 1
            assert result["orders"][0]["purchaseId"] == reservation["purchaseId"]
            assert result["orders"][0]["heroId"] == 139 and result["orders"][0]["equipmentId"] == identity
            rejections.append(result)
        self.save("declared-same-hero-and-same-instance-contention-rejections", rejections)
        self.save("declared-original-show-model-true", json.loads(self.call("EquipmentPurchaseDisplayFixture", "ShowVisualSubtree", 10, True)))
        frame = self.purchase_state()["frame"]
        restored = self.wait(lambda: value if (value := self.purchase_state())["frame"] > frame else None,
            "real projection frame after showing original model child", 10)
        actor_after = next(row for row in restored["actors"] if row["actorId"] == 10)
        shape_after = next(row for row in restored["shapes"] if row["boundActor"] == 10)
        assert shape_after["modelActive"] and actor_after["position"] == shape_after["position"]
        assert not any(order["committed"] for order in restored["purchases"])
        self.save("actual-model-restored-with-current-authoritative-position", restored)
        old_boundary = json.loads(self.call("EquipmentPurchaseOrderBoundary", "CancelRebookAndRejectOld", reservation["purchaseId"]))
        self.save("declared-retired-A-new-B-and-invalid-arrival-candidates", old_boundary)
        assert old_boundary["cancelled"] and old_boundary["accepted"] == 0
        assert old_boundary["newer"]["purchaseId"] != reservation["purchaseId"]
        assert old_boundary["oldCompletion"] == old_boundary["expectedOldCompletion"]
        assert not old_boundary["oldMark"] and not old_boundary["oldCancel"]
        assert old_boundary["insufficient"] == old_boundary["expectedInsufficient"] and old_boundary["noGoldCandidateEqual"]
        assert old_boundary["unavailable"] == old_boundary["expectedUnavailable"] and old_boundary["noShelfCandidateEqual"]
        assert old_boundary["liveDurableEqual"] and len(old_boundary["currentOrders"]) == 1
        newer_id = old_boundary["newer"]["purchaseId"]
        self.wait(lambda: value if (value := self.purchase_state())["actualOwnerFields"]["routes"].get("139", {}).get("purchaseId") == newer_id else None,
            "actual new B route replaces cancelled A", 10)
        stale = json.loads(self.call("EquipmentPurchaseOrderBoundary", "RejectOldAfterNewRoute", reservation["purchaseId"]))
        self.save("retired-A-rejected-after-actual-new-B-route", stale)
        assert stale["result"] == stale["expected"] and stale["durableEqual"] and stale["currentOrdersEqual"]
        self.return_login("real precommit Return after original model boundary")
        self.purchase("Stop")
        self.end_recording()
        typed = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        village = json.loads(typed["home.homeentity.village"])
        assert village["blacksmith"] == before["economy"]["blacksmith"]
        assert village["heroGold"] == before["economy"]["heroGold"]
        assert village["heroGoldById"] == before["economy"]["heroGoldById"]
        self.console("original-model-boundary-login-console")
        self.save("display-and-contention-scoped-result", {"assertionsPassed": True,
            "originalShowHeroModelChildSemantics": True, "logicAndProjectionAdvancedWhileModelHidden": True,
            "sameActorCurrentPositionAfterDisplayReturn": True, "duplicateAndOtherHeroSameInstanceRejected": True,
            "sameHeroDifferentRealInstanceRejected": True, "retiredAUnableToAffectNewB": True,
            "detachedInsufficientAndNoShelfRevalidationRejectedWithoutMutation": True,
            "actualSaleRepeated": False, "wholeShapeProjectionDisabledClaimed": False,
            "productAcceptancePassed": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "purchase-observer", "input"):
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ("manifest-sha", "input-sha", "input-origin"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert module.namespace() == target
    args.fresh = False
    args.resume_run = None
    args.mode = "equipment-purchase-display-contention"
    args.stage = 201001
    args.input_kind = "protected-current-user-copy"
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = DisplayReview(args)
    review.staging_started = False
    print(review.output, flush=True)
    archive = review.output / "purchase-runner-source-at-start"
    archive.mkdir()
    for pattern in ("*.py", "*.cs"):
        for source in HERE.glob(pattern):
            (archive / source.name).write_bytes(source.read_bytes())
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.exercise()
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.purchase("ResumeEditor")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
