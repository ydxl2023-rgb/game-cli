"""Remaining final-candidate inn scopes under one protected, exclusive serial session.

Read-only planning is the default. Execution retains per-scope raw failures and
always restores the sole current-user native7/typed protection in finally.
"""
import argparse
import hashlib
import json
from pathlib import Path
import traceback

# Load the inn-local helper before legacy runner imports extend sys.path with
# other systems that also contain a prepare_boundary_inputs.py file.
from prepare_boundary_inputs import differences
from run_early_chain import purchase_module
from run_extended_boundaries import ExtendedReview
from run_final_batch import MatrixBatchReview
from run_final_supported_natural import SupportedNaturalReview
from run_unpaid_purchase_handoff import HandoffReview


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


class FinalReview(ExtendedReview, SupportedNaturalReview):
    def __init__(self, arguments):
        assert not purchase_module.module.check_manifest(arguments.manifest)["changed"]
        MatrixBatchReview.__init__(self, arguments)

    def chain(self):
        if self.arguments.case == "natural":
            SupportedNaturalReview.chain(self)
        elif self.arguments.case == "handoff":
            HandoffReview.chain(self)
        elif self.arguments.case in ["retired-owner", "paid-unload"]:
            MatrixBatchReview.chain(self)
        else:
            ExtendedReview.chain(self)


def definitions():
    inputs = ROOT / "client/Library/GameCLI/InnSystem/acceptance/inputs"
    boundaries = inputs / "boundaries-v3"
    natural = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json"
    old_paid = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-142114-party-inn-final-independent-matrix-batch/01-first-guide/actual-paid-unchanged-deadline-old-schema-preferences.json"
    clean_paid = inputs / "three-supported-paid-reservations-preferences.json"
    partial = boundaries / "partial-home-manual-unpaid-wait-preferences.json"
    cases = [
        ("natural", natural, "unmodified-natural-checkpoint", 1920),
        ("handoff", natural, "natural-source-then-declared-unpaid-route-with-real-forged-item", 1920),
        ("cancel-exit", partial, "declared-native1of5-unpaid-wait-real-exit-check", 1920),
        ("formal-capacity", inputs / "formal138-v1/formal138-four-consumers-actual-food3-preferences.json", "declared-formal138-capacity-actual-earned-food-wallets", 1920),
        ("formal-poor-income", inputs / "formal138-v1/formal138-wallet18-price22-preferences.json", "declared-formal138-poor-state-actual-food-wallets-real-subsequent-income", 1920),
        ("auto-target", boundaries / "level-51-all-recipes-preferences.json", "declared-future-recipes-boundary", 1920),
        ("auto-lifecycle", boundaries / "level-11-all-recipes-preferences.json", "declared-future-recipes-boundary", 1920),
        ("three-diners", inputs / "three-supported-future-food-unpaid-preferences.json", "declared-future-food-real-unpaid-three-consumers", 2400),
        ("legacy-startup", old_paid, "actual-paid-original-deadline-serialized-old-schema", 1920),
        ("retired-owner", clean_paid, "declared-future-tier6-three-real-unpaid-reservations", 1920),
        ("paid-unload", clean_paid, "declared-future-tier6-three-real-unpaid-reservations", 1920),
        ("competition", natural, "natural-source-real-merchant-forge-then-declared-paid-priority", 1920),
        ("gather-refill", partial, "declared-unpaid-wait-real-gathering-real-fish-production", 1920),
        ("recipes200", boundaries / "level-200-all-recipes-preferences.json", "declared-future-level200-recipes", 1920)
    ]
    return [{"id": name, "case": name, "input": path, "kind": kind, "height": height,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for name, path, kind, height in cases]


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
    args.mode = "ix-b3"
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    args.supply_batches = 0
    args.hero = 125
    review = FinalReview(args)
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
