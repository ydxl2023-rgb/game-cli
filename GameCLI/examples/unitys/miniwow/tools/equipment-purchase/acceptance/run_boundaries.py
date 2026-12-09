"""Scoped final purchase boundaries; default offline, never a natural chapter verdict."""
import argparse
import copy
import datetime
import hashlib
import json
from pathlib import Path
import time
import traceback
from run_current_chain import PurchaseReview, ROOT, HERE, module
from audit_trace import economic_projection


class BoundaryReview(PurchaseReview):
    def prepare(self, hero=133, recipe=110003):
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "actual original forge page", 30)
        identity = self.ensure_shelf_instance(recipe)
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        for attempt in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")), "native buyer drag", 15)
        self.pointer("ClickHero", hero)
        self.pointer("ClickEquipment", identity)
        return identity

    def reserve(self):
        pointers = json.loads(self.purchase("ConfirmAndClose"))
        self.save(self.stamp("actual-confirm-and-close"), pointers)
        assert pointers["confirm"]["accepted"] and pointers["close"]["accepted"]
        orders = pointers["confirm"]["after"]["purchases"]
        assert len(orders) == 1 and not orders[0]["committed"]
        return orders[0]

    def wait_clean(self, hero, identity):
        def clean():
            value = self.purchase_state()
            equipped = value["economy"]["blacksmith"]["equipped"].get(str(hero))
            if not equipped or equipped["id"] != identity or value["purchases"]:
                return None
            return value if all(str(hero) not in view["fields"]["visuals"]
                and str(hero) not in view["fields"]["results"] for view in value["purchaseViews"]) else None
        return self.wait(clean, "actual transaction and complete original visual cleanup", 90)

    def install_boundary(self):
        if self.arguments.case in ("returning-tax", "recalling-tax", "tax-force", "insufficient", "rest-tax"):
            preferences = json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))
            village = json.loads(preferences["home.homeentity.village"])
            original = copy.deepcopy(village)
            if self.arguments.case == "insufficient":
                village["heroGoldById"]["139"] = 112
            elif self.arguments.case == "rest-tax":
                pending = copy.deepcopy(next(entry for entry in village["tax"]["entries"].values() if entry["heroId"] == 133))
                pending.update(receiptId="declared-rest-attempt:125", eventId="declared-rest-event",
                    attemptId="declared-rest-attempt", heroId=125, lane=20100103, slot=1, submitted=False)
                village["tax"]["entries"][pending["receiptId"]] = pending
                dispatch = village["explore"]["dispatches"]["125"]
                now_ticks = 621355968000000000 + int(time.time() * 10000000)
                dispatch.update(phase=4, startedTicks=now_ticks, endTicks=now_ticks + 100 * 10000000)
            else:
                # Reconstruct a declared pre-tax boundary from the current exact completed income receipts.
                # Net incomes are unchanged; no resources or hero money are introduced.
                for entry in village["tax"]["entries"].values():
                    entry["submitted"] = False
                village["tax"]["balance"] = 0
                village["tax"]["collections"] = 0
                village["tax"]["collectionReceipts"] = {}
                dispatch = village["explore"]["dispatches"]["133"]
                now_ticks = 621355968000000000 + int(time.time() * 10000000)
                natural_return = self.arguments.case in ("returning-tax", "tax-force")
                dispatch["phase"] = 4 if natural_return else 3
                dispatch["startedTicks"] = now_ticks
                dispatch["endTicks"] = now_ticks + (100 if natural_return else 600) * 10000000
            preferences["home.homeentity.village"] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
            fixture = self.output / (self.arguments.case + "-declared-input.json")
            fixture.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
            self.save("declared-boundary-input-origin", {"source": str(self.arguments.input),
                "sourceSha256": self.arguments.input_sha, "fixture": str(fixture),
                "fixtureSha256": hashlib.sha256(fixture.read_bytes()).hexdigest(),
                "differences": {key: {"before": original[key], "after": village[key]}
                    for key in original if original[key] != village[key]},
                "naturalSourceOrChapterClaimed": False, "addedHeroMoneyOrResources": False})
            self.arguments.input = fixture
            self.arguments.input_kind = "declared-boundary-fixture"
            self.arguments.input_origin = "Explicit current-source derived boundary; inspect recorded field differences; never natural chapter evidence."
        self.install_exact_input()

    def walking_cancel(self):
        identity = self.prepare()
        baseline = self.purchase_state("walking-cancel-before")
        trace = self.output / "walking-cancel-real-frames.jsonl"
        self.begin_recording("walking-cancel-actual-deployment-and-newB")
        self.purchase("Start", str(trace.resolve()))
        reservation = self.reserve()
        self.open_deployment()
        module.CaseSession.choose_real_card(self, 133)
        self.click("CloseClick")
        cancelled = self.wait(lambda: value if not (value := self.purchase_state())["purchases"]
            and "133" not in value["actualOwnerFields"]["routes"] else None,
            "actual deployment cancels exact purchase route", 20)
        assert economic_projection(baseline) == economic_projection(cancelled)
        self.save("walking-cancel-actual-result", {"before": baseline, "after": cancelled,
            "cancelledPurchase": reservation, "economicFieldsEqual": True})
        self.purchase("Stop")
        # Exact same instance and hero, new native reservation; no UI field or route is injected.
        self.click("ForgeClick")
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        self.pointer("ClickHero", 133)
        self.pointer("ClickEquipment", identity)
        new_trace = self.output / "newB-real-frames.jsonl"
        self.purchase("Start", str(new_trace.resolve()))
        newer = self.reserve()
        assert newer["purchaseId"] != reservation["purchaseId"]
        completed = self.wait_clean(133, identity)
        self.purchase("Stop")
        assert not self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CloseFeedbackClick").lower() == "true", (
            "Original world success must not introduce a mandatory Home feedback modal.")
        self.save("newB-after-cancelledA", {"old": reservation, "new": newer, "completed": completed})
        self.console("newB-original-play-immediately-after-natural-cleanup")
        self.end_recording()
        before_restart = self.state("postcommit-before-real-restart")
        self.return_login("postcommit original session exit")
        self.full_restart()
        self.load_observer()
        after_restart = self.state("postcommit-after-full-stop-play")
        assert before_restart["save"]["blacksmith"] == after_restart["save"]["blacksmith"]
        assert before_restart["save"]["heroGoldById"] == after_restart["save"]["heroGoldById"]
        assert not self.purchase_state()["purchases"]
        self.console("postcommit-restart-original-play-console")
        self.checkpoint("walking-cancel-newB-postcommit-restart")

    def arrival_cancel(self):
        self.prepare()
        before = self.purchase_state("arrival-cancel-before")
        self.begin_recording("real-arrival-window-cancel")
        self.purchase("Start", str((self.output / "arrival-cancel-real-frames.jsonl").resolve()))
        self.purchase("ArmArrivalPause", 133, "purchase", .1)
        reservation = self.reserve()
        paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
            "one-shot diagnostic pause in actual purchase arrival window", 30)
        actual = paused["actualOwnerFields"]["routes"]["133"]
        assert actual["arrived"] and .1 <= actual["arrivedSeconds"] < .5
        self.save("actual-arrival-window-before-normal-return", paused)
        assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
        self.save("actual-owner-immediately-after-session-cancellation", self.purchase_state())
        self.purchase("ResumeEditor")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
            "normal Login after cancellation", 60)
        self.purchase("Stop")
        self.end_recording()
        self.full_restart()
        self.load_observer()
        after = self.purchase_state("arrival-cancel-after-full-restart")
        assert economic_projection(before) == economic_projection(after)
        assert not after["purchases"] and not after["actualOwnerFields"]["routes"]
        self.save("arrival-cancel-and-restart-result", {"cancelled": reservation,
            "actualSecondsAtCancellation": actual["arrivedSeconds"], "economicFieldsEqual": True,
            "noOldOrderAfterRestart": True})
        self.console("arrival-cancel-restart-same-play-console")

    def tax_queue(self):
        identity = self.prepare()
        self.begin_recording(self.arguments.case + "-real-queue")
        trace = self.output / (self.arguments.case + "-real-frames.jsonl")
        self.purchase("Start", str(trace.resolve()))
        if self.arguments.case == "returning-tax":
            self.purchase("ArmWorldReturnPause", 133)
            paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
                "actual moving Returning route before purchase acceptance", 180)
            self.save("returning-actual-moving-route-before-purchase", paused)
            reservation = self.reserve()
            self.purchase("ResumeEditor")
        elif self.arguments.case == "tax-force":
            self.purchase("ArmArrivalPause", 133, "tax", .3)
            paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
                "actual original return, tax walking and pre-submit window", 180)
            old = paused["actualOwnerFields"]["tax"]["routes"]["133"]
            assert old["arrived"] and .3 <= old["arrivedSeconds"] < .5 and not old.get("purchaseId")
            self.save("tax-actual-old-route-before-new-purchase", paused)
            reservation = self.reserve()
            self.purchase("ResumeEditor")
        else:
            before = self.purchase_state("recalling-map-before-reservation")
            assert before["dispatches"]["133"]["phase"] == 3
            reservation = self.reserve()
        if self.arguments.case == "tax-force":
            self.save("declared-renderer-only-hide", json.loads(self.call("EquipmentPurchaseBoundaryFixture",
                "ShowActorRenderer", 7, False)))
        completed = self.wait_clean(133, identity)
        if self.arguments.case == "tax-force":
            self.save("declared-renderer-only-restore", json.loads(self.call("EquipmentPurchaseBoundaryFixture",
                "ShowActorRenderer", 7, True)))
        self.save("tax-queue-actual-completed", {"reservation": reservation, "completed": completed})
        self.purchase("Stop")
        self.console("tax-queue-original-play-immediately-after-natural-cleanup")
        self.end_recording()
        self.checkpoint(self.arguments.case + "-actual-complete")

    def insufficient(self):
        self.prepare(139, 110004)
        before = self.purchase_state("insufficient-before-real-confirm")
        self.pointer("Click", "UIBlacksmithConfirm", "ConfirmClick")
        after = self.purchase_state("insufficient-after-real-confirm")
        assert economic_projection(before) == economic_projection(after) and not after["purchases"]
        self.capture("actual-insufficient113-versus112-feedback")
        self.close_pages()
        self.console("insufficient-same-play-console")

    def postcommit_restart(self):
        # install_exact_input already performs a full real Stop/Play and UI entry.
        original = json.loads(json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))["home.homeentity.village"])
        actual = self.state("postcommit-exact-checkpoint-after-full-restart")
        assert original["blacksmith"]["equipped"]["133"] == {"id": 2, "recipeId": 110003}
        assert original["blacksmith"] == actual["save"]["blacksmith"]
        assert original["heroGoldById"] == actual["save"]["heroGoldById"]
        assert not self.purchase_state()["purchases"]
        self.console("postcommit-exact-checkpoint-restart-console")

    def rest_tax(self):
        # Genuine existing-price/material production precedes the declared overlapping request.
        self.walk_to(60002)
        self.click("ForgeClick")
        equipment_id = self.ensure_shelf_instance(110001)
        self.close_pages()
        self.walk_to(60017)
        self.click("HotelClick")
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "RestClick").lower() == "true",
            "actual original Inn rest control", 30)
        self.begin_recording("actual-rest-priority-over-tax")
        self.purchase("Start", str((self.output / "rest-tax-real-frames.jsonl").resolve()))
        self.purchase("ArmArrivalPause", 125, "tax", .1)
        paused = self.wait(lambda: value if (value := self.purchase_state())["editorPaused"] else None,
            "actual primary return and tax pre-submit window", 180)
        self.save("rest-tax-before-actual-rest-pointer", paused)
        assert not paused["economy"]["tax"]["entries"]["declared-rest-attempt:125"]["submitted"]
        self.pointer("Click", "UIInn", "RestClick")
        overlap = json.loads(self.call("EquipmentPurchaseBoundaryFixture", "ReserveDeclaredConcurrency", 125, equipment_id))
        self.save("declared-aggregate-overlap-after-real-paid-rest", overlap)
        assert overlap["result"] == 0 and len(overlap["orders"]) == 1 and not overlap["orders"][0]["committed"]
        paid = self.purchase_state("rest-tax-real-paid-service-before-resume")
        assert paid["services"]["innRestEndTicks"] > 0
        self.purchase("ResumeEditor")
        time.sleep(1)
        current = self.purchase_state("rest-tax-one-real-second-after-resume")
        self.purchase("Stop")
        self.end_recording()
        self.console("rest-tax-original-play-console-before-verdict")
        submitted_during_rest = current["services"]["innRestEndTicks"] > 0 and current["economy"]["tax"]["entries"]["declared-rest-attempt:125"]["submitted"]
        self.save("rest-tax-priority-verdict", {"actualRestPaid": True,
            "stillResting": current["services"]["innRestEndTicks"] > 0,
            "taxSubmittedDuringRest": submitted_during_rest,
            "declaredPendingReceiptFixture": True, "naturalIncomeClaimed": False,
            "before": paused, "paid": paid, "after": current})
        assert not submitted_during_rest, "Actual paid Rest was active, but lower-priority Tax continued and submitted."
        assert not current["actualOwnerFields"]["routes"], "Counter work must also wait for actual Rest."
        self.begin_recording("actual-rest-completion-tax-and-counter-resumption")
        self.purchase("Start", str((self.output / "rest-tax-resumed-real-frames.jsonl").resolve()))
        finished = self.wait_clean(125, equipment_id)
        self.purchase("Stop")
        self.save("actual-paid-rest-finished-tax-and-counter-resumed", finished)
        assert finished["services"]["innRestEndTicks"] == 0
        assert finished["economy"]["tax"]["entries"]["declared-rest-attempt:125"]["submitted"]
        assert finished["economy"]["heroGold"] == paid["economy"]["heroGold"] - overlap["orders"][0]["price"]
        self.console("rest-tax-resumption-original-play-console")
        self.end_recording()

    def unavailable(self):
        self.prepare()
        before = self.purchase_state("unavailable-before-declared-live-component-removal")
        self.begin_recording("declared-unavailable-counter-and-normal-scene-reload")
        self.save("declared-live-view-destruction", json.loads(self.call("EquipmentPurchaseBoundaryFixture", "RemoveLivePurchaseView")))
        self.wait(lambda: not self.purchase_state()["purchaseViews"], "normal end-of-frame resource removal", 15)
        reservation = self.reserve()
        failed = self.wait(lambda: value if not (value := self.purchase_state())["purchases"] else None,
            "actual unavailable counter rejects accepted order without economy", 15)
        assert economic_projection(before) == economic_projection(failed)
        assert not failed["actualOwnerFields"]["routes"]
        self.save("unavailable-resource-actual-rejection", {"reservation": reservation, "after": failed,
            "economicFieldsEqual": True, "declaredLiveComponentBoundary": True})
        self.capture("original-counter-unavailable-explicit-feedback")
        self.dismiss_completion()
        self.console("unavailable-original-play-console")
        self.end_recording()
        self.return_login("normal scene teardown after declared missing component")
        self.full_restart()
        self.load_observer()
        reloaded = self.purchase_state("original-native-view-restored-by-normal-scene-reload")
        assert len(reloaded["purchaseViews"]) == 1 and not reloaded["purchases"]
        assert economic_projection(before) == economic_projection(reloaded)
        self.console("unavailable-normal-scene-recovery-console")

    def viewports(self):
        self.walk_to(60002)
        prior = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-110928-party-equipment-purchase-boundary-walking-cancel/newB-real-frames.jsonl"
        caption = None
        for line in prior.read_text(encoding="utf-8").splitlines():
            row = json.loads(line)
            if row.get("homePresent"):
                result = row["purchaseViews"][0]["fields"]["results"].get("133")
                if result:
                    caption = result["attributes"]["texts"][0]["text"]
                    break
        assert caption and caption.count("\n") == 2
        baseline = self.purchase_state("geometry-only-fixture-economic-baseline")
        self.save("geometry-fixture-original-real-caption-source", {"trace": str(prior), "text": caption,
            "sha256": hashlib.sha256(prior.read_bytes()).hexdigest(), "saleOrChapterClaimed": False})
        self.call("EquipmentPurchaseBoundaryFixture", "BeginAttributeGeometry", caption)
        results = []
        try:
            for height, safe in ((1920, False), (1920, True), (2400, False), (2400, True), (2160, False), (2340, False)):
                current = self.purchase_state()
                if current["height"] != height:
                    self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                        "--args-json", json.dumps([1080, height]))
                    self.wait(lambda: self.purchase_state()["height"] == height, "one actual viewport update", 20)
                label = str(height) + ("-safe" if safe else "-full")
                if height in (1920, 2400):
                    self.begin_recording("native-pointers-and-declared-caption-" + label)
                self.save("native-safe-area-" + label, json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea", safe)))
                frame = self.purchase_state()["frame"]
                self.wait(lambda: self.purchase_state()["frame"] > frame + 1, "real UI frames after safe-area update", 15)
                geometry = json.loads(self.call("EquipmentPurchaseBoundaryFixture", "RefreshAttributeGeometry"))
                assert geometry["minimum"][0] >= -1 and geometry["maximum"][0] <= 1081
                assert geometry["minimum"][1] >= -1 and geometry["maximum"][1] <= height + 1
                assert geometry["preferredHeight"] <= geometry["rectHeight"] + 2
                self.save("actual-native-attribute-geometry-" + label, geometry)
                self.capture("actual-original-caption-" + label)
                if height in (1920, 2400):
                    self.click("ForgeClick")
                    self.wait(lambda: self.equipment_state()["pages"] == 1, "actual sized original forge page", 20)
                    self.pointer("Click", "UIBlacksmith", "CloseClick")
                    self.wait(lambda: self.state()["input"], "actual sized page closure", 20)
                    self.end_recording()
                assert economic_projection(self.purchase_state()) == economic_projection(baseline)
                results.append({"height": height, "safe": safe, "originalCaptionComplete": True,
                    "actualNativeForgeAndClosePointers": height in (1920, 2400), "declaredDisplayFixture": True})
                self.console("viewport-original-play-console-" + label)
        finally:
            self.call("EquipmentPurchaseBoundaryFixture", "EndAttributeGeometry")
            self.call("EquipmentReviewObserver", "ApplySafeArea", False)
            if self.purchase_state()["height"] != 1920:
                self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                    "--args-json", json.dumps([1080, 1920]))
                self.wait(lambda: self.purchase_state()["height"] == 1920, "original viewport restored once", 20)
        self.save("viewports-scoped-result", {"cases": results, "geometryFixtureOnly": True,
            "actualPurchaseAt1080ReusedFromCandidate02": True, "businessFieldsUnchanged": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "purchase-observer", "input"):
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ("manifest-sha", "input-sha", "input-origin"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", choices=("walking-cancel", "arrival-cancel", "returning-tax", "recalling-tax", "tax-force", "insufficient", "postcommit-restart", "rest-tax", "unavailable", "viewports"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False, "case": args.case}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert module.namespace() == target, "User changed; fresh protection required before test."
    args.fresh = False
    args.resume_run = None
    args.mode = "equipment-purchase-boundary-" + args.case
    args.stage = 201001
    args.input_kind = "current-user-protected-copy"
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = BoundaryReview(args)
    review.staging_started = False
    print(review.output, flush=True)
    source_archive = review.output / "purchase-runner-source-at-start"
    source_archive.mkdir()
    source_rows = []
    for pattern in ("*.py", "*.cs"):
        for source in HERE.glob(pattern):
            raw = source.read_bytes()
            (source_archive / source.name).write_bytes(raw)
            source_rows.append({"path": str(source), "sha256": hashlib.sha256(raw).hexdigest()})
    review.save("purchase-runner-source-hashes-at-start", source_rows)
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.install_boundary()
        getattr(review, "tax_queue" if args.case in ("returning-tax", "recalling-tax", "tax-force") else args.case.replace("-", "_"))()
        review.save("scoped-result", {"case": args.case, "assertionsPassed": True,
            "productAcceptancePassed": False, "scope": "declared scoped boundary only; independent trace/media review remains required"})
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-play-console-before-cleanup", review.cli("console", "--type", "error", "--count", "100"))
            review.purchase_state("failure-actual-owner")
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
