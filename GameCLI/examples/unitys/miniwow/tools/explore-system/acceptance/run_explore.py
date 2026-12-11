"""Thin MW-066 replay over the existing protected hospital/growth runner.

Default is offline. Execution requires a frozen candidate, exact lawful input,
fresh complete protection and the current explicit Unity lease. No gameplay
fields, random seeds, arrival events, currency or inventory are manufactured.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools/hospital-system/acceptance"))
from run_hospital import HospitalReview, purchase_module
from run_battle import Review as ExistingRecordingReview


class CurrentConsoleError(RuntimeError):
    """Actual current business Console errors require immediate evidence and restoration."""


class StopRequested(RuntimeError):
    """An explicit Library stop request ends this run through its normal restoration path."""


def execution_sources(review):
    paths = set()
    for module in list(sys.modules.values()):
        source = getattr(module, "__file__", None)
        if source:
            paths.add(Path(source).resolve())
    # Some established importlib runners execute a module without registering it in sys.modules.
    for owner in type(review).__mro__:
        for member in vars(owner).values():
            source = getattr(member, "__globals__", {}).get("__file__")
            if source:
                paths.add(Path(source).resolve())
    for relative in ["tools/chapter-one-closeout/acceptance/run_battle.py",
            "tools/editor-background/window_recording.py", "tools/editor-background/video_startup.py"]:
        paths.add((ROOT / relative).resolve())
    return sorted((path for path in paths if path.suffix == ".py" and path.is_file()
        and path.is_relative_to((ROOT / "tools").resolve())), key=str)


def archive_execution_sources(review):
    rows = []
    archive = review.output / "execution-source-at-start"
    archive.mkdir()
    for path in execution_sources(review):
        relative = path.relative_to(ROOT)
        raw = path.read_bytes()
        target = archive / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(raw)
        rows.append({"path": str(path), "relativePath": relative.as_posix(), "bytes": len(raw),
            "sha256": hashlib.sha256(raw).hexdigest(), "archive": str(target)})
    review.execution_sources = rows
    review.save("execution-sources-before", {"sources": rows, "recordingBackend": review.arguments.recording_backend})


def execution_source_changes(review):
    return [row["relativePath"] for row in getattr(review, "execution_sources", [])
        if not Path(row["path"]).is_file()
        or hashlib.sha256(Path(row["path"]).read_bytes()).hexdigest() != row["sha256"]]


class ExploreReview(HospitalReview):
    def begin_recording(self, label, resolution_changes=False):
        if os.environ.get("MINIWOW_RECORDING_BACKEND", "window") == "window":
            before = json.loads(self.cli("call", "--invoke-type", "MiniwowHomeProbe",
                "--invoke-member", "GameViewGeometry", "--args-json", "[]")["returnSummary"])
            size = [round(value) for value in before["renderSize"]]
            # Use the existing real size callback/Repaint/Focus, bypassing the startup-only Login guard.
            self.cli("call", "--invoke-type", "MiniwowHomeProbe", "--invoke-member", "SetResolution",
                "--args-json", json.dumps(size))
            destination = self.output / (label + "-actual-window-before-recording.png")
            native = self.cli("screenshot", "--dst", str(destination.resolve()))
            after = json.loads(self.cli("call", "--invoke-type", "MiniwowHomeProbe",
                "--invoke-member", "GameViewGeometry", "--args-json", "[]")["returnSummary"])
            assert after["renderSize"] == before["renderSize"]
            self.save(label + "-actual-GameView-presentation", {"before": before, "after": after,
                "existingSizeSelectionRepaintFocusCalled": True, "nativeScreenshot": native,
                "videoContentStillRequiresVisualReview": True})
        return ExistingRecordingReview.begin_recording(self, label, resolution_changes=resolution_changes)

    def preserve_window_geometry_gap(self, recorder, problem):
        observed = {"problem": problem, "observedUnix": time.time(), "failedFolder": str(recorder.folder),
            "initialNativeWindow": recorder.initial, "initialGameView": recorder.game_view,
            "originalSelection": recorder.selection, "uiWithinGapAccepted": False,
            "failedVideoOrManifestReclassifiedAsPassed": False, "wholeSystemAccepted": False}
        try:
            module = sys.modules[type(recorder).__module__]
            observed["currentNativeWindow"] = module.window_state(recorder.pid)
            observed["currentNativeGameView"] = module.game_view_state(recorder.pid)
            observed["currentUnityGameView"] = json.loads(self.call("MiniwowHomeProbe", "GameViewGeometry"))
        except Exception as error:
            observed["readOnlyGeometryObservationError"] = repr(error)
        self.save(self.stamp("failed-window-segment-unaccepted-gap"), observed)
        gaps = getattr(self, "recording_gaps", [])
        gaps.append(observed)
        self.recording_gaps = gaps
        self.save("recording-gaps-not-ui-acceptance", {"gaps": gaps, "wholeSystemAccepted": False})

    def end_recording(self):
        recorder = getattr(self, "window_recording", None)
        try:
            return ExistingRecordingReview.end_recording(self)
        except RuntimeError as error:
            if recorder is None or not any(text in str(error) for text in
                    ["Editor window geometry changed", "Game View geometry changed"]):
                raise
            self.preserve_window_geometry_gap(recorder, str(error))
            assert not getattr(self, "recording", None), "The failed recorder must close before a new segment."

    def check_live_guards(self):
        if getattr(self, "restoring", False):
            return
        request = getattr(self, "stop_request_path", None)
        if request and request.is_file():
            raw = request.read_text(encoding="utf-8-sig")
            value = json.loads(raw)
            if value.get("stop") is True:
                self.save("explicit-stop-request-preserved", {"path": str(request), "request": value})
                raise StopRequested("Explicit stop request; preserve current evidence and restore the user archive.")
        if not getattr(self, "business_guards_started", False):
            return
        recorder = getattr(self, "window_recording", None)
        if recorder is not None and recorder.problem:
            if not any(text in recorder.problem for text in
                    ["Editor window geometry changed", "Game View geometry changed"]):
                raise RuntimeError(recorder.problem)
            changes = recorder.selection.get("resolutionChanges", False)
            self.end_recording()
            self.begin_recording(self.stamp("window-relocated-after-observed-geometry-change"), resolution_changes=changes)
        recorder = getattr(self, "window_recording", None)
        if recorder is not None and not recorder.selection.get("resolutionChanges", False):
            maximum = recorder.metadata.get("maximumSeconds", 240)
            if time.time() - recorder.started >= maximum - 60:
                boundary = {"previousFolder": str(recorder.folder), "previousStartUnix": recorder.started,
                    "observedUnix": time.time(), "captureMaximumSeconds": maximum,
                    "reason": "Close the ordinary long observation before its existing FFmpeg duration cap.",
                    "continuousResizeRecordingSplit": False, "uiDuringRestartGapAccepted": False}
                self.save(self.stamp("planned-window-duration-boundary"), boundary)
                self.end_recording()
                self.begin_recording(self.stamp("continued-window-before-duration-cap"))
                boundary["newFolder"] = str(self.window_recording.folder)
                boundary["newStartUnix"] = self.window_recording.started
                self.save(self.stamp("planned-window-duration-boundary-closed"), boundary)
        now = time.monotonic()
        if now < getattr(self, "next_console_check", 0):
            return
        self.next_console_check = now + 5
        console = self.cli("console", "--type", "error", "--count", "100")
        self.save(self.stamp("periodic-current-business-console"), console)
        if console["totalCount"]:
            raise CurrentConsoleError("Current business Console contains errors; see the original periodic capture.")

    def wait(self, predicate, description, timeout=60):
        def checked():
            self.check_live_guards()
            return predicate()
        return super().wait(checked, description, timeout)

    def observe(self, label=None):
        value = json.loads(self.call("ExploreReviewObserver", "Snapshot"))
        with (self.output / "explore-poll-observations.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(self.stamp(label), value)
        return value

    def pointer_page(self, type_name, button_name):
        self.wait(lambda: any(button["name"] == button_name and button["active"]
            and button["interactable"] and button["ownsTopRaycast"]
            for page in self.page(type_name)["pages"] if page["active"]
            for button in page["buttons"]), "actual top-raycast " + type_name + "/" + button_name, 30)
        value = json.loads(self.call("ExploreReviewObserver", "ClickPage", type_name, button_name))
        self.save(self.stamp("actual-explore-pointer-" + type_name + "-" + button_name), value)
        assert value["pointer"]["accepted"], "Rejected actual pointer; inspect without repeating business."
        assert value["before"]["frame"] == value["after"]["frame"]
        return value

    def checkpoint(self, label):
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save(label + "-preferences", preferences)
        self.save(label + "-checkpoint-origin", {"sourceInput": str(self.arguments.input),
            "sourceInputSha256": self.arguments.input_sha, "origin": self.arguments.input_origin,
            "sourceRun": str(self.output), "syntheticGameplayFields": self.arguments.declared_fields,
            "kind": self.arguments.input_kind, "inputLineage": self.arguments.input_lineage,
            "wholeSystemAccepted": False})
        self.observe(label + "-actual-state")

    def select_area(self, identity):
        before = self.observe("before-actual-area-selection")
        assert identity in before["saved"]["explore"]["unlockedAreas"], \
            "Area prerequisite must already be legitimately met or explicitly declared in the input."
        previous = before["saved"]["explore"]["currentAreaId"]
        self.growth_pointer("UIBattleEntry", "RegionLabel")
        self.wait_page("UIExploreBigMap")

        def ready():
            value = json.loads(self.call("ExploreReviewObserver", "BoundControl", "area", identity, False))
            self.save(self.stamp("actual-area-control-readiness-probe"), value)
            return value if value["accepted"] else None

        self.save(self.stamp("actual-area-native-top-raycast-ready"),
            self.wait(ready, "actual area control top raycast " + str(identity), 30))
        pointer = json.loads(self.call("ExploreReviewObserver", "BoundControl", "area", identity, True))
        self.save(self.stamp("actual-single-area-pointer-" + str(identity)), pointer)
        assert pointer["accepted"] and pointer["delivered"], "Rejected actual area pointer; do not repeat business."
        assert pointer["before"]["frame"] == pointer["after"]["frame"]
        cloud_samples = []
        cloud_native_captured = False

        def resources():
            nonlocal cloud_native_captured
            value = json.loads(self.call("ExploreReviewObserver", "MapResources"))
            self.save(self.stamp("actual-cloud-and-area-resource-observation"), value)
            if any(cloud["active"] for cloud in value["clouds"]):
                cloud_samples.append(value)
                if not cloud_native_captured and any(cloud["active"] and cloud["elapsed"] >= 1
                        for cloud in value["clouds"]):
                    cloud_native_captured = True
                    label = self.stamp("cloud-covered-existing-native-gpu-cross-check")
                    self.capture(label)
                    self.save(label + "-observation-window", {"before": value,
                        "after": json.loads(self.call("ExploreReviewObserver", "MapResources")),
                        "nativePng": str((self.output / (label + ".png")).resolve()),
                        "captureMechanism": "existing MiniwowBattleSessionProbe.Capture / WaitForEndOfFrame",
                        "exactScreenshotUnityFrameClaimed": False, "wholeSystemAccepted": False})
            return value if cloud_samples and not any(cloud["active"] for cloud in value["clouds"]) \
                and any(page["active"] and page["displayedArea"] == identity and page["ready"]
                    and page["pendingViewAcknowledgement"] == 0 for page in value["pages"]) else None

        native = self.wait(resources, "actual cloud covered handoff, uncover and selected native resources", 60)

        def selected():
            value = self.observe()
            state = value["saved"]["explore"]
            return value if state["currentAreaId"] == identity and identity in state["viewedAreas"] else None

        after = self.wait(selected, "actual selected area and resource-ready view receipt", 30)
        self.save("actual-area-selection-and-resources-not-final-signoff", {"beforeArea": previous,
            "requestedArea": identity, "afterArea": after["saved"]["explore"]["currentAreaId"],
            "sourceInputDeclaredFields": self.arguments.declared_fields, "actualPointer": pointer,
            "cloudSamples": cloud_samples, "nativeResourcesAfterCloud": native, "actualAfter": after,
            "regionHealthOrSeedFieldsWrittenByObserver": False, "wholeSystemAccepted": False})

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        initial = self.observe("lawful-input-actually-loaded-after-migration")
        initial_receipts = set(initial["saved"]["explore"]["eventReceipts"])
        initial_hospital_receipts = set(initial["saved"]["hospital"]["treatmentReceipts"])
        initial_hospital_visits = {visit["visitId"] for visit in initial["saved"]["hospital"]["visits"].values()}
        assert self.call("HospitalReviewObserver", "BeginTrace", str((self.output /
            "actual-exploration-world-and-ledgers.jsonl").resolve())).lower() == "true"
        if self.arguments.medicine_batches:
            self.craft_primary_medicine()
        if self.arguments.food_batches:
            self.supply_actual_inn()
        self.begin_recording(self.stamp("lawful-continuous-map-events-real-return-recovery-redeparture"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        if self.arguments.select_area is not None:
            self.select_area(self.arguments.select_area)
        histories = {}
        settled_hunts = {}
        observed_hunts = {}
        hospital_payments = {}
        hospital_completed = {}
        previous_observation = initial

        def actual_loop():
            nonlocal previous_observation
            current = self.observe()
            saved = current["saved"]
            previous = previous_observation["saved"]
            receipts = set(saved["explore"]["eventReceipts"]) - initial_receipts
            new_paid = []
            for identity, visit in saved["hospital"]["visits"].items():
                old = previous["hospital"]["visits"].get(identity)
                if visit.get("paidGold", 0) > 0 and visit["visitId"] not in initial_hospital_visits \
                    and (not old or old["visitId"] != visit["visitId"] or old.get("paidGold", 0) == 0):
                    new_paid.append((identity, visit))
            medicine_costs = {}
            for _, visit in new_paid:
                medicine_costs[str(visit["productId"])] = medicine_costs.get(str(visit["productId"]), 0) + 1
            stock_evidence = {}
            for product, doses in medicine_costs.items():
                produced = saved["hospital"]["crafts"].get(product, 0) \
                    - previous["hospital"]["crafts"].get(product, 0)
                before_stock = previous["items"].get(product, 0)
                after_stock = saved["items"].get(product, 0)
                stock_evidence[product] = {"before": before_stock, "after": after_stock,
                    "produced": produced, "dosesForObservedNewPayments": doses,
                    "exact": after_stock == before_stock + produced - doses}
            collected = sum(amount for receipt, amount in saved["hospital"]["collectionReceipts"].items()
                if receipt not in previous["hospital"]["collectionReceipts"])
            revenue_exact = saved["hospitalRevenue"] - previous["hospitalRevenue"] + collected \
                == sum(visit["paidGold"] for _, visit in new_paid)
            for identity, visit in new_paid:
                before_wallet = previous["heroGold"] if int(identity) == saved["heroId"] \
                    else previous["heroGoldById"][identity]
                after_wallet = saved["heroGold"] if int(identity) == saved["heroId"] \
                    else saved["heroGoldById"][identity]
                hospital_payments.setdefault(visit["visitId"], {"heroId": int(identity),
                    "visitId": visit["visitId"], "paidGold": visit["paidGold"],
                    "startTicks": visit["startTicks"], "endTicks": visit["endTicks"],
                    "productId": visit["productId"], "observedTicks": current["utcTicks"],
                    "beforeFrame": previous_observation["frame"], "afterFrame": current["frame"],
                    "beforeWallet": before_wallet, "afterWallet": after_wallet,
                    "walletDebitedExactly": before_wallet - after_wallet == visit["paidGold"],
                    "medicineStockEvidence": stock_evidence.get(str(visit["productId"])),
                    "allNewPayments": [row for _, row in new_paid],
                    "hospitalRevenueConserved": revenue_exact, "collectedRevenueBetweenSamples": collected})
            treatment_receipts = set(saved["hospital"]["treatmentReceipts"]) - initial_hospital_receipts
            for visit in current.get("observedVisitHistory", []) + current.get("visits", []):
                if visit["visitId"] in treatment_receipts and visit["visitId"] not in initial_hospital_visits:
                    hospital_completed[visit["visitId"]] = visit
            for identity, dispatch in (saved["explore"].get("dispatches") or {}).items():
                entry = histories.setdefault(identity, {"heroId": dispatch["heroId"], "settled": [],
                    "returns": [], "paidMeals": [], "completedMeals": [], "departures": []})
                paid = saved.get("inn", {}).get("visits", {}).get(identity)
                if paid and paid.get("paidGold", 0) > 0:
                    visit = {"visitId": paid["visitId"], "phase": paid["phase"],
                        "startTicks": paid["startTicks"], "endTicks": paid["endTicks"],
                        "paidGold": paid["paidGold"], "observedTicks": current["utcTicks"]}
                    if not any(row["visitId"] == visit["visitId"] for row in entry["paidMeals"]):
                        entry["paidMeals"].append(visit)
                    if paid["visitId"] in saved["inn"].get("mealReceipts", []):
                        if not any(row["visitId"] == visit["visitId"] for row in entry["completedMeals"]):
                            entry["completedMeals"].append(visit)
                matching = sorted(receipt for receipt in receipts if receipt.startswith(dispatch["dispatchId"] + ":"))
                for receipt in matching:
                    if not any(row["receipt"] == receipt for row in entry["settled"]):
                        entry["settled"].append({"receipt": receipt, "observedTicks": current["utcTicks"],
                            "dispatchId": dispatch["dispatchId"], "stamina": dispatch["stamina"],
                            "actualHealth": saved["healthPoints"][identity]})
                hunting = dispatch.get("hunting")
                if hunting:
                    observed_hunts.setdefault(hunting["receiptId"], {"heroId": dispatch["heroId"],
                        "dispatchId": dispatch["dispatchId"],
                        "eventId": hunting["eventId"], "monsterId": hunting["monsterId"],
                        "before": hunting["healthBefore"], "after": hunting["healthAfter"],
                        "won": hunting["report"]["won"], "receiptId": hunting["receiptId"]})
                if dispatch["phase"] in [5, 7] and entry["settled"]:
                    if not any(row["dispatchId"] == dispatch["dispatchId"] for row in entry["returns"]):
                        entry["returns"].append({"dispatchId": dispatch["dispatchId"],
                            "observedTicks": current["utcTicks"]})
                if dispatch["phase"] in [1, 2, 3]:
                    if not any(row["dispatchId"] == dispatch["dispatchId"] for row in entry["departures"]):
                        entry["departures"].append({"dispatchId": dispatch["dispatchId"],
                            "phase": dispatch["phase"], "observedTicks": current["utcTicks"]})
            for receipt, hunting in observed_hunts.items():
                if receipt in receipts:
                    settled_hunts.setdefault(receipt, {**hunting, "settledObservedTicks": current["utcTicks"],
                        "settledObservedFrame": current["frame"],
                        "settledActualHealth": saved["healthPoints"][str(hunting["heroId"])],
                        "settlementMatchedFrozenAfter": saved["healthPoints"][str(hunting["heroId"])]
                            == hunting["after"]})
            complete = []
            for entry in histories.values():
                for returned in entry["returns"]:
                    for meal in entry["completedMeals"]:
                        if meal["startTicks"] < returned["observedTicks"]:
                            continue
                        departed = next((row for row in entry["departures"] if row["dispatchId"]
                            != returned["dispatchId"] and row["observedTicks"] >= meal["endTicks"]), None)
                        if departed:
                            complete.append({"heroId": entry["heroId"], "return": returned,
                                "meal": meal, "nextDeparture": departed})
            enough = bool(complete) and bool(settled_hunts)
            if self.arguments.require_main_and_secondary or self.arguments.require_hospital_loop:
                enough = enough and any(row["heroId"] == saved["heroId"] for row in complete) \
                    and any(row["heroId"] != saved["heroId"] for row in complete)
            hospital_loops = []
            for injury in settled_hunts.values():
                if injury["after"] >= injury["before"] or not injury["settlementMatchedFrozenAfter"]:
                    continue
                for visit_id, visit in hospital_completed.items():
                    payment = hospital_payments.get(visit_id)
                    if visit["heroId"] != injury["heroId"] or not payment \
                        or payment["startTicks"] < injury["settledObservedTicks"] \
                        or visit.get("recoveredHealthUnit") not in [1, "ActualHealth"] \
                        or visit.get("recoveredHealth", 0) <= 0 \
                        or not payment["walletDebitedExactly"] or not payment["hospitalRevenueConserved"] \
                        or not (payment["medicineStockEvidence"] or {}).get("exact"):
                        continue
                    entry = histories.get(str(injury["heroId"]))
                    departed = next((row for row in entry["departures"] if row["dispatchId"]
                        != injury["dispatchId"] and row["observedTicks"] >= visit["endTicks"]), None) if entry else None
                    if departed:
                        hospital_loops.append({"heroId": injury["heroId"], "acceptedActualInjury": injury,
                            "actualPersonalPaymentAndMedicine": payment, "completedActualHealthTreatment": visit,
                            "nextDeparture": departed})
            if self.arguments.require_hospital_loop:
                enough = enough and bool(hospital_loops)
            progress = {"initialActualHealth": initial["saved"]["healthPoints"],
                "snapshot": current, "observedLoops": complete, "settledHunting": settled_hunts,
                "hospitalLoops": hospital_loops, "hospitalPayments": hospital_payments,
                "completedHospitalVisits": hospital_completed, "histories": histories,
                "strictHospitalLoopRequested": self.arguments.require_hospital_loop,
                "wholeSystemAccepted": False}
            previous_observation = current
            self.save("current-observed-loop-progress-not-signoff", progress)
            return progress if enough else None

        proof = self.wait(actual_loop, "actual accepted hunt and real post-event meal/redeparture", self.arguments.seconds)
        self.save("actual-early-loop-observations-not-final-signoff", proof)
        self.checkpoint("actual-lawful-core-loop-complete")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("current-exploration-chain-console")
        for group in self.arguments.rules:
            self.save("detached-" + group + "-summary", json.loads(self.call("ExploreRulesReview", "Verify", group,
                str((self.output / ("detached-" + group + ".json")).resolve()))))


def execute(args):
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    assert args.observer.is_file() and args.observer.suffix.lower() == ".dll", "Observer must be the compiled DLL, not compile.json."
    assert args.observer.read_bytes()[:2] == b"MZ", "Observer must be an actual managed PE image."
    observer_compile_path = args.observer.parent / "compile.json"
    observer_compile = json.loads(observer_compile_path.read_text(encoding="utf-8-sig"))
    assert observer_compile["exit"] == 0 and observer_compile["dllSha256"] \
        == hashlib.sha256(args.observer.read_bytes()).hexdigest(), "Observer DLL does not match its successful compile record."
    compiled_candidate = observer_compile.get("candidateBefore")
    assert compiled_candidate and compiled_candidate["sha256"] == args.manifest_sha         and not compiled_candidate["changed"], "Observer must be compiled against this exact frozen candidate."
    assert all(Path(row["path"]).is_file() and hashlib.sha256(Path(row["path"]).read_bytes()).hexdigest()
        == row["sha256"] for row in observer_compile["references"]), "An observer reference changed; compile a fresh DLL."
    args.input_lineage = None
    lineage_path = args.input.parent / "origin.json"
    if lineage_path.is_file():
        lineage = json.loads(lineage_path.read_text(encoding="utf-8-sig"))
        if lineage.get("inputSha256") == args.input_sha:
            args.input_lineage = {"path": str(lineage_path),
                "sha256": hashlib.sha256(lineage_path.read_bytes()).hexdigest(), "record": lineage}
            args.declared_fields = list(dict.fromkeys(args.declared_fields + lineage.get("syntheticGameplayFields", [])))
    candidate = purchase_module.module.check_manifest(args.manifest)
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": candidate, "wholeSystemAccepted": False}))
        return
    expected = "M-exclusive-explore-development" if args.purpose == "development-observation" \
        else "R-exclusive-explore-acceptance"
    assert args.unity_lease == expected
    args.recording_backend = getattr(args, "recording_backend", None) \
        or os.environ.get("MINIWOW_RECORDING_BACKEND", "jpg")
    assert args.recording_backend in ["jpg", "window"]
    os.environ["MINIWOW_RECORDING_BACKEND"] = args.recording_backend
    protected = json.loads(Path(json.loads(args.protection.read_text(encoding="utf-8-sig"))
        ["completeNamespace"]).read_text(encoding="utf-8-sig"))
    assert purchase_module.module.namespace() == protected, "Protect any newer user progress before replay."
    args.purchase_observer = args.observer
    args.growth_observer = args.observer
    args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "explore-early"
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = "declared-prerequisite-input-continued-by-real-pointers" if args.declared_fields \
        else "byte-preserved-lawful-checkpoint-continued-by-real-operations"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    args.implementation_independent = args.purpose == "independent-acceptance"
    review = ExploreReview(args)
    review.staging_started = False
    review.injury_installed = False
    review.observed_visits = {}
    review.business_guards_started = False
    review.restoring = False
    review.stop_request_path = args.stop_request.resolve() if args.stop_request else review.output / "stop-request.json"
    assert review.stop_request_path.resolve().is_relative_to((ROOT / "client/Library").resolve())
    print(review.output, flush=True)
    review.save("candidate-before", candidate)
    review.save("observer-before-play-contract", {"path": str(args.observer.resolve()),
        "sha256": observer_compile["dllSha256"], "compileRecord": str(observer_compile_path.resolve()),
        "compileRecordSha256": hashlib.sha256(observer_compile_path.read_bytes()).hexdigest()})
    archive_execution_sources(review)
    for source in HERE.iterdir():
        if source.is_file() and source.suffix in [".py", ".cs", ".md"]:
            (review.output / ("explore-tool-source-" + source.name)).write_bytes(source.read_bytes())
    review.save("explore-execution-contract", {"candidate": candidate, "input": str(args.input),
        "inputSha256": args.input_sha, "inputOrigin": args.input_origin, "purpose": args.purpose,
        "implementationIndependent": args.implementation_independent,
        "syntheticGameplayFields": args.declared_fields, "inputLineage": args.input_lineage,
        "actualAreaPointerRequested": args.select_area,
        "stopRequestPath": str(review.stop_request_path), "businessConsolePollSeconds": 5,
        "recordingBackend": args.recording_backend,
        "protection": str(args.protection), "wholeSystemAccepted": False})
    try:
        review.start()
        review.load_observer()
        review.chain()
    except BaseException as error:
        review.save("original-explore-run-failure", {"traceback": traceback.format_exc(),
            "classification": "requested-stop" if isinstance(error, StopRequested) else
                "current-business-console-errors" if isinstance(error, CurrentConsoleError) else "preserved-run-failure"})
        try:
            review.save("original-console-before-restoration", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("failure-state-preserved")
        except BaseException:
            review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        review.restoring = True
        review.business_guards_started = False
        try:
            if review.staging_started:
                try:
                    review.load_observer()
                    review.call("HospitalReviewObserver", "EndTrace")
                    review.purchase("Stop")
                finally:
                    try:
                        review.end_recording()
                    finally:
                        review.restore_latest()
        finally:
            # Recorder failure remains an error and must not skip the final restoration audit.
            review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
            review.save("full-native-after", purchase_module.module.namespace())
            review.save("final-editor-status", review.cli("run", "status"))
            drift = execution_source_changes(review)
            review.save("execution-sources-after", {"changed": drift,
                "loadedVersionReviewRequired": bool(drift),
                "validity": "source-drift-review-required" if drift else "no-source-drift",
                "sharedSourcesRewrittenByReviewer": False, "recordingBackend": args.recording_backend})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"],
        default="independent-acceptance")
    parser.add_argument("--hero", type=int, default=129)
    parser.add_argument("--medicine-batches", type=int, default=3)
    parser.add_argument("--food-batches", type=int, default=24)
    parser.add_argument("--seconds", type=int, default=300)
    parser.add_argument("--require-main-and-secondary", action="store_true")
    parser.add_argument("--require-hospital-loop", action="store_true",
        help="Also require accepted real hunting damage, exact personal medicine payment, ActualHealth completion and redeparture.")
    parser.add_argument("--select-area", type=int, choices=range(1, 21),
        help="Use real RegionLabelClick and the actual native area button, then require cloud/resource-ready handoff.")
    parser.add_argument("--declared-fields", nargs="*", default=[],
        help="Explicit inherited prerequisite fields; matching adjacent origin.json declarations are also retained.")
    parser.add_argument("--stop-request", type=Path,
        help='Optional new Library path; writing {"stop":true} ends the run through mandatory restoration.')
    parser.add_argument("--recording-backend", choices=["jpg", "window"],
        help="Explicit existing backend; otherwise use the process selection or explicitly select jpg.")
    parser.add_argument("--rules", nargs="*", choices=["health", "fight-inputs", "hospital-compat", "areas-levels", "building-mapid",
        "events", "hunting", "graveyard"],
        default=[])
    parser.add_argument("--execute", action="store_true")
    execute(parser.parse_args())
