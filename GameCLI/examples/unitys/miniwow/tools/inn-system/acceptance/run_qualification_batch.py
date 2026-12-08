"""Necessary final03 qualification and actual hospital differences, under the existing full protection contract."""
import argparse
import hashlib
import json
from pathlib import Path
import traceback
from prepare_boundary_inputs import differences
from run_final03_batch import FinalReview, purchase_module

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent

class QualificationReview(FinalReview):
    def chain(self):
        self.install_exact_input()
        self.observed_visits = {}
        initial = self.inn("declared-qualification-input-actual")
        trace = self.output / "actual-qualification-world-frames.jsonl"
        assert self.call("InnReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("actual-" + self.arguments.case))
        self.lifecycle(10009, False)
        if self.arguments.case == "locked": self.locked(initial)
        elif self.arguments.case == "arrival-health": self.arrival_health(initial)
        elif self.arguments.case == "hospital": self.hospital(initial, trace)
        else: raise ValueError(self.arguments.case)
        self.save("qualified-scope-result", {"case":self.arguments.case,"passed":True,
            "candidate":self.arguments.manifest_sha,"completeSystemAccepted":False,
            "input":str(self.arguments.input),"inputSha":self.arguments.input_sha,
            "trace":str(trace),"independentMediaReviewPending":True})
        self.call("InnReviewObserver","EndTrace")
        self.end_recording()
        self.console("actual-qualification-console")

    def locked(self, initial):
        self.walk_to(60017)
        before = self.inn("actual-locked-before-native-entrance")
        tasks = self.plain()
        pointer = self.growth_pointer("UIHomeHospitalEntry","HotelClick")
        after = self.stable(1,"actual locked entrance feedback holds without opening")
        page = self.page("UIInn")
        assert not any(item["active"] for item in page["pages"])
        for key in ["items","heroGold","heroGoldById","innRevenue","innCrafts","innMeals","receipts","energyPercent"]:
            assert before[key] == after[key], key
        self.save("actual-locked-entrance-rejection",{"pointer":pointer,"before":before,"after":after,
            "homePage":self.page("UIHome"),"innPage":page,"tasksBefore":tasks,"tasksAfter":self.plain()})
        self.capture(self.stamp("actual-locked-localized-feedback"))
        self.call("InnReviewObserver","EndTrace")
        self.end_recording()
        self.return_login("remaining declared detached qualification guards")
        typed_before = json.loads(self.call("MiniwowChapterProbe","CapturePreferences"))
        result = json.loads(self.call("InnQualificationReview","VerifyDetached"))
        typed_after = json.loads(self.call("MiniwowChapterProbe","CapturePreferences"))
        assert typed_before == typed_after
        assert len(result["results"]) == 12
        self.save("independent-detached-qualification-guards",{"result":result,"typedBefore":typed_before,
            "typedAfter":typed_after,"typedExactlyRestored":True,"navigationClaimedForFixtures":False})

    def arrival_health(self, initial):
        hungry = self.wait(lambda:self.owned_waiter(129,"NoFood"),"actual living owner waits without food",45)
        self.open_inn()
        pointer = self.pointer_page("UIInn","CraftClick")
        reserved = self.wait(lambda:value if (value:=self.inn()) and any(v["heroId"]==129 and v["phase"]=="GoingToRest"
            for v in value["visits"]) else None,"actual unpaid reservation before health change",20)
        boundary = json.loads(self.call("InnQualificationReview","SetHealth",129,0))
        assert any(v["heroId"]==129 and v["phase"]=="GoingToRest" for v in boundary["before"]["visits"])
        refused = self.wait(lambda:value if (value:=self.inn()) and any(v["heroId"]==129 and v["phase"]=="Waiting"
            and v["waitReason"]=="Busy" and v["startTicks"]==0 for v in value["visits"]) else None,
            "actual rest-point arrival rechecks revoked qualification and returns to unpaid wait",35)
        assert refused["heroGoldById"]["129"] == hungry["heroGoldById"]["129"]
        assert refused["items"].get("77111",0) == 1
        assert refused["explore"]["dispatches"]["129"]["stamina"] == 1
        assert not any(v["heroId"]==129 and v["visitId"] in refused["inn"]["mealReceipts"] for v in refused["visits"])
        reset = json.loads(self.call("InnQualificationReview","SetHealth",129,100))
        completed = self.wait(lambda:self.completed_owner(129),"same real owner wakes after declared qualifier restored and self-pays once",40)
        assert completed["heroGoldById"]["129"] == hungry["heroGoldById"]["129"] - 17
        assert completed["items"]["77011"] == hungry["items"]["77011"] - 1
        assert completed["items"].get("77111",0) == 0
        assert completed["innMeals"] == hungry["innMeals"] + 1
        self.save("actual-prearrival-health-recheck-and-wake",{"hungry":hungry,"actualCraft":pointer,
            "reserved":reserved,"declaredHealthRevocation":boundary,"refused":refused,
            "declaredOriginalHealthReset":reset,"completed":completed,"naturalDeathOrHealingClaimed":False})
        self.pointer_page("UIInn","CloseClick")

    def hospital(self, initial, trace):
        self.wait(lambda:self.owned_waiter(125,"NoFood"),"actual unpaid primary meal wait before hospital",45)
        accepted = self.call("MiniwowHospitalProbe","ClickHospitalScene").lower()=="true"
        self.save("actual-hospital-world-pointer",{"accepted":accepted,
            "existingHelper":"MiniwowHospitalProbe.ClickHospitalScene / actual collider ray / BeginPointer EndPointer"})
        assert accepted
        self.wait_page("UIHomeHospital")
        medicines = []
        for index in range(2):
            medicine = self.pointer_page("UIHomeHospital","CraftClick")
            assert medicine["after"]["items"]["77001"] == medicine["before"]["items"]["77001"] - 1
            assert medicine["after"]["items"]["77101"] == medicine["before"]["items"].get("77101",0) + 1
            medicines.append(medicine)
            self.stable(3.1,"existing medicine production presentation completes before next actual pointer")
        self.save("actual-two-real-medicine-production-pointers",medicines)
        self.pointer_page("UIHomeHospital","CloseClick")
        self.open_inn()
        request = json.loads(self.call("InnQualificationReview","RequestTreatment"))
        self.save("actual-normal-hospital-treatment-request",request)
        assert request["accepted"] and request["after"]["recovery"] == 1
        food = self.pointer_page("UIInn","CraftClick")
        dining = self.wait(lambda:value if (value:=self.inn()) and any(v["heroId"]==125 and v["phase"]=="Dining"
            for v in value["visits"]) else None,
            "actual hospital treatment completes before real inn arrival and personal payment",65)
        health_boundary = json.loads(self.call("InnQualificationReview","SetHealth",125,50))
        idle_boundary = json.loads(self.call("InnQualificationReview","SetIdleDuringPaidInn"))
        rejected = json.loads(self.call("InnQualificationReview","RequestTreatment"))
        guard = rejected["guardInputs"]
        assert guard["innServing"] and guard["recovery"]==0 and guard["medicine"]>=1
        assert guard["gold"]>=guard["price"] and guard["heroId"]==125 and not guard["away"]
        assert guard["hospitalBuilt"] and guard["recruitmentAcknowledged"]
        assert 0 < guard["healthPercent"] < 100
        assert not rejected["accepted"]
        for key in ["items","heroGold","heroGoldById","innRevenue","innCrafts","innMeals","visits","recovery","energyPercent"]:
            assert rejected["before"][key] == rejected["after"][key], key
        completed = self.wait(lambda:self.completed_owner(125),"actual paid inn deadline completes after hospital competition",20)
        rows = [row for row in self.trace_rows(trace) if row.get("present")]
        window = [row for row in rows if request["after"]["frame"]<=row["frame"]<=dining["frame"]]
        assert any(row["recovery"]==1 for row in window) and any(row["recovery"]==2 for row in window)
        for row in window:
            visit = next(v for v in row["visits"] if v["heroId"]==125)
            if row["recovery"] in [1,2]:
                assert visit["phase"] not in ["GoingToRest","Dining"] and visit["startTicks"]==0
        healing = next(row for row in window if row["recovery"]==2)
        assert healing["items"]["77101"] == request["before"]["items"]["77101"] - 1
        assert healing["heroGold"] == request["before"]["heroGold"] - request["service"]["price"]
        assert dining["heroGold"] == healing["heroGold"] - 17
        assert completed["items"]["77111"]==0
        assert completed["innMeals"]==initial["innMeals"]+1
        self.save("actual-hospital-travel-healing-and-paid-inn-arbitration",{"initial":initial,"actualMedicineCraft":medicines,
            "normalHospitalRequest":request,"actualFoodCraftWhileHospitalOwns":food,"healing":healing,"dining":dining,
            "declaredNonfullHealthToIsolatePaidInnGuard":health_boundary,
            "declaredIdleFlagToIsolatePaidInnGuard":idle_boundary,"normalHospitalRejectedDuringPaidInn":rejected,
            "completed":completed,"samplesDuringHospitalAndHandoff":len(window),"forcedArrivalsOrPayment":False})
        if any(page["active"] for page in self.page("UIHomeHospital")["pages"]):
            self.pointer_page("UIHomeHospital","CloseClick")
        self.pointer_page("UIInn","CloseClick")
        assert not any(page["active"] for page in self.page("UIHomeHospital")["pages"])
        assert not any(page["active"] for page in self.page("UIInn")["pages"])
        self.save("actual-normal-hospital-then-inn-stack-closed",self.inn())


def definitions():
    folder=ROOT/"client/Library/GameCLI/InnSystem/acceptance/inputs/qualification-v1"
    return [{"id":name,"case":name,"input":folder/(name+"-preferences.json"),
        "kind":"declared qualification flags; resources wallets stamina and seeds unchanged", "height":1920,
        "sha256":hashlib.sha256((folder/(name+"-preferences.json")).read_bytes()).hexdigest()}
        for name in ["locked","arrival-health","hospital"]]

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--unity-lease", required=True)
    parser.add_argument("--only", help="Comma-separated exact remaining scope IDs.")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert args.unity_lease == "R-exclusive-final-inn-acceptance"
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    frozen = purchase_module.module.check_manifest(args.manifest)
    assert not frozen["changed"]
    cases = definitions()
    if args.only:
        wanted = set(args.only.split(","))
        assert wanted <= {case["id"] for case in cases}
        cases = [case for case in cases if case["id"] in wanted]
    if any(case["id"] in ["formal-capacity", "formal-poor-income", "natural"] for case in cases):
        path = ROOT / "client/Assets/Data/Jsons/Excels/ExploreDispatchHeroConfig.bytes"
        formal = json.loads(path.read_text(encoding="utf-8-sig"))["data"]
        assert "138" in formal and formal["138"]["ActorID"] == 12
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": frozen,
            "scopes": [{**case, "input": str(case["input"])} for case in cases], "completeSystemAccepted": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect any newer human progress before testing."
    args.purchase_observer = args.growth_observer = args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "ix-q2"
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    args.supply_batches = 0
    args.hero = 125
    review = QualificationReview(args)
    review.staging_started = False
    review.observed_visits = {}
    output = review.output
    print(output, flush=True)
    archive = output / "sources"
    archive.mkdir()
    sources = []
    for path in HERE.iterdir():
        if path.suffix in [".py", ".cs"]:
            (archive / path.name).write_bytes(path.read_bytes())
            sources.append({"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    review.save("final-remaining-batch-contract", {"candidate": frozen, "sources": sources,
        "scopes": [{**case, "input": str(case["input"])} for case in cases],
        "soleRestorationSource": str(args.protection), "everyInputFullRestart": True,
        "computerUse": False, "completeSystemAccepted": False})
    results = []
    try:
        review.start()
        review.load_observer()
        for index, case in enumerate(cases, 1):
            review.output = output / (str(index).zfill(2) + "-" + case["id"])
            review.output.mkdir()
            args.case = case["case"]
            args.input = case["input"]
            args.input_sha = case["sha256"]
            assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
            args.input_kind = case["kind"]
            args.input_origin = "Exact retained actual checkpoint or explicit field-diff boundary; no natural-source claim for declared differences."
            args.height = case["height"]
            args.supply_batches = 8 if args.case == "natural" else 0
            args.hero = 129 if args.case == "handoff" else 125
            review.restart_trace_pending = None
            review.legacy_startup_pending = False
            current = {"id": case["id"], "output": str(review.output), "passed": False}
            print(json.dumps({"startingIndependentScope": case["id"], "output": str(review.output)}), flush=True)
            try:
                review.chain()
                current["passed"] = True
            except Exception:
                current["failure"] = traceback.format_exc()
                review.save("original-scope-failure", current)
                try:
                    review.save("original-error-console-before-cleanup", review.cli("console", "--type", "error", "--count", "100"))
                    review.inn("original-failure-actual-village")
                    review.save("original-failure-purchase-owner-route", review.purchase_state())
                except Exception:
                    review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
            finally:
                review.call("InnReviewObserver", "EndTrace")
                review.call("InnFinalReadReview", "EndStartup")
                review.call("InnFinalReadReview", "EndDiners")
                review.purchase("Stop")
                review.end_recording()
                if review.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
                    review.return_login("independent final scope " + case["id"] + " normal cleanup")
                current["candidateAfter"] = purchase_module.module.check_manifest(args.manifest)
                assert not current["candidateAfter"]["changed"]
                results.append(current)
                (output / "scope-progress.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
                print(json.dumps({"finishedIndependentScope": case["id"], "passed": current["passed"]}), flush=True)
                if not current["passed"]:
                    review.call("MiniwowUiAdaptationProbe", "ClearConsole")
    finally:
        review.output = output
        if review.staging_started:
            try:
                review.load_observer()
                review.call("InnReviewObserver", "EndTrace")
                review.call("InnFinalReadReview", "EndStartup")
                review.call("InnFinalReadReview", "EndDiners")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        after = purchase_module.module.check_manifest(args.manifest)
        review.save("candidate-after", after)
        assert not after["changed"]
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))
        review.save("batch-scope-result", {"results": results, "completeSystemAccepted": False,
            "independentMediaCodeAndFinalRestorationSignoffRequired": True})


if __name__ == "__main__":
    main()
