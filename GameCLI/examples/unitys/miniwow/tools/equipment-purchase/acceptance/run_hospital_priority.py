"""One declared hospital-priority boundary after genuine original-price gear/potion production."""
import argparse
import copy
import hashlib
import json
import math
from pathlib import Path
import traceback
from run_boundaries import BoundaryReview, ROOT, HERE, module


class HospitalReview(BoundaryReview):
    def exercise(self):
        self.install_exact_input()
        self.walk_to(60002)
        self.click("ForgeClick")
        identity = self.ensure_shelf_instance(110001)
        self.close_pages()
        self.save("declared-original-player-navigation", json.loads(self.call("EquipmentPurchaseHospitalFixture", "NavigatePlayerThroughExistingOwner")))
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CraftClick").lower() == "true",
            "real hospital arrival opens the original production page", 60)
        service = json.loads(self.call("EquipmentPurchaseHospitalFixture", "Service"))
        before = self.state("genuine-potion-before-original-craft")
        self.pointer("Click", "UIHomeHospital", "CraftClick")
        produced = self.state("genuine-potion-after-original-craft")
        assert produced["save"]["items"][str(service["productId"])] == before["save"]["items"].get(str(service["productId"]), 0) + 1
        assert produced["save"]["items"][str(service["materialId"])] == before["save"]["items"][str(service["materialId"])] - 1
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CraftClick").lower() == "true",
            "original potion production naturally finishes", 15)
        self.close_pages()
        self.checkpoint("real-axe-and-potion-before-declared-service-state")
        source = self.output / "real-axe-and-potion-before-declared-service-state-natural-preferences.json"
        self.return_login("before declared unpaid hospital and pending-tax boundary")
        preferences = json.loads(source.read_text(encoding="utf-8"))
        village = json.loads(preferences["home.homeentity.village"])
        original = copy.deepcopy(village)
        village["healthPercent"] = 20
        village["recovery"] = 1
        village["healingEndTicks"] = 0
        village["explore"]["dispatches"]["125"].update(phase=0, endTicks=0)
        receipt = copy.deepcopy(next(value for value in village["tax"]["entries"].values() if value["heroId"] == 133))
        receipt.update(receiptId="declared-hospital-attempt:125", eventId="declared-hospital-event",
            attemptId="declared-hospital-attempt", heroId=125, lane=20100103, slot=1, submitted=False)
        village["tax"]["entries"][receipt["receiptId"]] = receipt
        preferences["home.homeentity.village"] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
        fixture = self.output / "declared-unpaid-hospital-and-tax-input.json"
        fixture.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        self.save("declared-hospital-boundary-origin", {"source": str(source),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "fixtureSha256": hashlib.sha256(fixture.read_bytes()).hexdigest(),
            "differences": {name: {"before": original[name], "after": village[name]}
                for name in original if original[name] != village[name]},
            "resourcesActuallyProducedThroughUI": True, "addedMoneyOrResourcesInFixture": False,
            "naturalIncomeOrChapterClaimed": False})
        self.arguments.input = fixture
        self.arguments.input_kind = "declared-unpaid-hospital-boundary"
        self.arguments.input_origin = "Recorded changed health/Traveling and pending receipt only; axe and potion are original-UI production from this run."
        self.install_exact_input()
        self.begin_recording("actual-tax-buy-priority-and-hospital-resumption")
        trace = self.output / "hospital-priority-real-frames.jsonl"
        self.purchase("Start", str(trace.resolve()))
        self.purchase("ArmArrivalPause", 125, "tax", .1)
        paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
            "actual tax point pre-submit window with unpaid hospital intent retained", 45)
        self.save("actual-tax-point-unpaid-hospital-before-purchase", paused)
        assert paused["services"]["recovery"] == 1
        assert paused["economy"]["items"][str(service["productId"])] == produced["save"]["items"][str(service["productId"])]
        overlap = json.loads(self.call("EquipmentPurchaseBoundaryFixture", "ReserveDeclaredConcurrency", 125, identity))
        self.save("declared-aggregate-buy-before-unpaid-hospital", overlap)
        assert overlap["result"] == 0
        self.purchase("ResumeEditor")
        # Keep the source trace through the actual first medicine/price charge at the real hospital endpoint.
        def medicine_paid():
            value = self.purchase_state()
            return value if value["services"]["recovery"] == 2 else None
        paid = self.wait(medicine_paid, "tax then purchase then real hospital endpoint and original fee", 90)
        self.save("actual-hospital-first-paid-state", paid)
        actor = next(row for row in paid["actors"] if row["actorId"] == 1)
        assert actor["phase"] == "Waiting" and math.dist(actor["position"], service["destination"]) <= .2
        assert paid["economy"]["blacksmith"]["equipped"]["125"]["id"] == identity
        assert paid["economy"]["tax"]["entries"][receipt["receiptId"]]["submitted"]
        assert paid["economy"]["items"][str(service["productId"])] == paused["economy"]["items"][str(service["productId"])] - 1
        assert paid["economy"]["heroGold"] == paused["economy"]["heroGold"] - overlap["orders"][0]["price"] - service["price"]
        complete = self.wait(lambda: value if (value := self.purchase_state())["services"]["recovery"] == 3 else None,
            "original actual treatment deadline completes once", service["seconds"] + 20)
        assert complete["services"]["healthPercent"] == 100
        self.save("actual-hospital-complete-once", complete)
        self.purchase("Stop")
        self.console("hospital-priority-original-play-console-after-natural-cleanup")
        self.end_recording()
        self.checkpoint("tax-buy-and-real-hospital-complete")
        self.save("hospital-priority-scoped-result", {"assertionsPassed": True,
            "actualHospitalDestination": actor["position"], "actualMedicinePrice": service["price"],
            "exactMedicineId": service["productId"], "unpaidTravelWasDeferred": True,
            "declaredQueueBoundary": True, "naturalIncomeOrChapterClaimed": False,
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
    args.mode = "equipment-purchase-hospital-priority"
    args.stage = 201001
    args.input_kind = "protected-current-user-copy"
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = HospitalReview(args)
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
        try:
            review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("failure-real-operations-preserved")
        except BaseException:
            review.save("failure-observation-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.purchase("ResumeEditor")
                review.purchase("Stop")
            except BaseException:
                review.save("sampler-cleanup-tool-error", {"traceback": traceback.format_exc()})
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
