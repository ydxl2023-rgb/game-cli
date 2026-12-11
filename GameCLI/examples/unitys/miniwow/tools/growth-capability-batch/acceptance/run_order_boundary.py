"""Scoped green-order cancellation and retired callback boundaries using existing reviewer tools."""
import importlib.util
import json
from run_growth import GrowthReview, main, ROOT

spec = importlib.util.spec_from_file_location("growth_existing_order_boundaries",
    ROOT / "tools/equipment-purchase/acceptance/run_boundaries.py")
existing = importlib.util.module_from_spec(spec)
spec.loader.exec_module(existing)


class OrderReview(GrowthReview):
    def prepare_green(self):
        return existing.BoundaryReview.prepare(self, hero=139, recipe=110104)

    def chain(self):
        self.install_exact_input()
        self.begin_recording(self.stamp("actual-green-profession-rejection"))
        existing.BoundaryReview.prepare(self, hero=125, recipe=110104)
        incompatible = self.growth_pointer("UIBlacksmithConfirm", "ConfirmClick")
        for field in ["items", "blacksmith", "receipts", "buildings"]:
            assert incompatible["before"][field] == incompatible["after"][field], field
        assert not self.purchase_state()["purchases"]
        self.page("UIBlacksmithConfirm", "actual-green-wand-to-tank-profession-feedback")
        self.capture(self.stamp("actual-green-wand-to-tank-profession-rejected"))
        self.growth_pointer("UIBlacksmithConfirm", "CancelClick")
        self.growth_pointer("UIBlacksmith", "CloseClick")
        self.end_recording()
        identity = self.prepare_green()
        baseline = self.purchase_state("actual-green-before-arrival-cancel")
        assert any(item["id"] == identity for item in baseline["economy"]["blacksmith"]["shelf"])
        self.begin_recording(self.stamp("actual-green-arrival-before-half-second-cancel"))
        self.purchase("Start", str((self.output / "green-arrival-cancel-real-frames.jsonl").resolve()))
        self.purchase("ArmArrivalPause", 139, "purchase", .1)
        order = existing.BoundaryReview.reserve(self)
        paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
            "actual green counter precommit diagnostic pause", 60)
        route = paused["actualOwnerFields"]["routes"]["139"]
        assert route["arrived"] and .1 <= route["arrivedSeconds"] < .5
        self.save("actual-green-precommit-window", paused)
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.purchase("ResumeEditor")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "normal Login after actual green purchase cancellation", 60)
        self.purchase("Stop")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        cancelled = self.purchase_state("actual-green-cancel-after-complete-restart")
        assert existing.economic_projection(baseline) == existing.economic_projection(cancelled)
        assert not cancelled["purchases"] and not cancelled["actualOwnerFields"]["routes"]
        self.save("actual-green-cancel-verdict", {"cancelledOrder": order,
            "seconds": route["arrivedSeconds"], "economicFieldsUnchanged": True,
            "completeRestartKeptCancellation": True})

        identity = self.prepare_green()
        self.begin_recording(self.stamp("declared-green-retired-A-new-B-real-world-completion"))
        self.purchase("Start", str((self.output / "green-retired-A-new-B-real-frames.jsonl").resolve()))
        old = existing.BoundaryReview.reserve(self)
        facts = json.loads(self.call("EquipmentPurchaseOrderBoundary", "CancelRebookAndRejectOld", old["purchaseId"]))
        self.save("declared-green-order-and-detached-negative-boundaries", facts)
        assert facts["cancelled"] and facts["accepted"] == 0
        assert facts["oldCompletion"] == facts["expectedOldCompletion"]
        assert not facts["oldMark"] and not facts["oldCancel"]
        assert facts["insufficient"] == facts["expectedInsufficient"] and facts["noGoldCandidateEqual"]
        assert facts["unavailable"] == facts["expectedUnavailable"] and facts["noShelfCandidateEqual"]
        assert facts["liveDurableEqual"]
        newer = facts["newer"]
        self.wait(lambda: any(route["purchaseId"] == newer["purchaseId"] for route in
            self.purchase_state()["actualOwnerFields"]["routes"].values()),
            "actual new green order owns the world route", 30)
        replay = json.loads(self.call("EquipmentPurchaseOrderBoundary", "RejectOldAfterNewRoute", old["purchaseId"]))
        self.save("actual-green-retired-A-after-new-route-rejected", replay)
        assert replay["result"] == replay["expected"] and replay["durableEqual"] and replay["currentOrdersEqual"]
        existing.BoundaryReview.wait_clean(self, 139, identity)
        self.purchase("Stop")
        self.end_recording()
        self.console("green-order-boundary-original-play-console")
        self.save("green-order-boundary-scoped-result", {"actualHalfSecondPrecommitCancellation": True,
            "declaredCancelRebookAndDetachedRejections": True, "oldCallbackCannotAffectNewRoute": True,
            "newOrderCompletedThroughActualWorldOwner": True, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(OrderReview, "green-order-boundary")
