"""Serial independent inn scopes under one protected session and exclusive lease.

Each input is installed from Login and followed by a complete Stop/Play before
checking actual HomeEntity fields and doing business. The complete current native
and typed user namespace is restored once in mandatory finally.
"""
import argparse
import datetime
import hashlib
import json
import os
from pathlib import Path
import subprocess
import time
import traceback

from run_early_chain import purchase_module
from run_final_boundaries import InnBoundaryReview


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


class MatrixBatchReview(InnBoundaryReview):
    def endpoint_epoch(self):
        try:
            endpoint = json.loads((ROOT / "client/Library/UnityCLI/endpoint.json").read_text(encoding="utf-8-sig"))
            return {"pid": endpoint["pid"], "startedAtUtc": endpoint["startedAtUtc"]}
        except (FileNotFoundError, json.JSONDecodeError, KeyError):
            return None

    def cli(self, *args):
        if args[:2] == ("run", "status"):
            environment = dict(os.environ)
            environment["UNITYCLI_REQUEST_TIMEOUT_SECONDS"] = "30"
            process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project",
                str(ROOT / "client"), "--format", "json", *args], capture_output=True,
                text=True, encoding="utf-8", timeout=45, env=environment)
            with (self.output / "unity.jsonl").open("a", encoding="utf-8") as stream:
                stream.write(json.dumps({"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                    "args": args, "stdout": process.stdout, "stderr": process.stderr,
                    "requestTimeoutSeconds": 30}, ensure_ascii=False) + "\n")
            value = json.loads(process.stdout) if process.stdout.strip() else None
            if not value or not value.get("ok"):
                raise RuntimeError(value or process.stderr)
            return value["data"]
        before = self.endpoint_epoch() if args[:2] == ("run", "play") else None
        result = super().cli(*args)
        if args[:2] == ("run", "play") and not result["isPlaying"]:
            # Read only the published endpoint epoch; never read/print/copy a token or bypass auth.
            # The old file intentionally survives beforeAssemblyReload, so wait for the new domain.
            after = self.wait(lambda: current if (current := self.endpoint_epoch()) and current != before
                else None, "new-domain CLI endpoint timestamp publication", 150)
            self.save("actual-domain-endpoint-epoch-" + str(time.monotonic_ns()), {"before": before, "after": after})
        return result

    def install_exact_input(self):
        super().install_exact_input()
        expected_preferences = json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))
        expected = json.loads(expected_preferences["home.homeentity.village"])
        actual = self.inn("actual-full-restart-input-guard")
        assert actual["heroId"] == expected["heroId"] and actual["buildings"] == expected["buildings"], \
            "Reject stale HomeEntity cache before any scoped business operation."
        expected_dispatches = expected["explore"].get("dispatches") or {}
        assert set(expected_dispatches) <= set(actual["explore"].get("dispatches") or {}), \
            "Every preexisting native dispatch must survive the actual input restart."
        self.save("actual-input-cache-guard-passed", {"heroId": actual["heroId"], "buildings": actual["buildings"],
            "sourceSha256": hashlib.sha256(self.arguments.input.read_bytes()).hexdigest(), "fullStopPlayPerformed": True})


def definitions(folder):
    def fixture(name):
        return folder / (name + "-preferences.json")

    natural = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json"
    first = ROOT / "client/Library/GameCLI/InnSystem/acceptance/inputs/natural-60107-reconstructed-preferences.json"
    followups = ROOT / "client/Library/GameCLI/InnSystem/acceptance/inputs/final01-actual-followups-v1"
    cases = [("first-guide", "first-guide", first),
        ("capacity", "capacity", fixture("capacity-three-reserved-fourth-owned")),
        ("cancel-going", "cancel-going", fixture("partial-home-manual-unpaid-wait")),
        ("partial-wait", "partial-wait", fixture("partial-home-manual-unpaid-wait")),
        ("refill-arrival-race", "refill-arrival-race", fixture("partial-home-manual-unpaid-wait")),
        ("poor-owner", "poor-owner", followups / "actual-owned138-wallet18-price22-preferences.json"),
        ("low31", "low-recovery", fixture("level-31-primary-low-recovery")),
        ("low51", "low-recovery", fixture("level-51-primary-low-recovery"))]
    cases += [("recipes" + str(level), "recipes", fixture("level-" + str(level) + "-all-recipes"))
        for level in [11, 21, 31, 41, 51, 200]]
    cases += [("auto-refill", "auto-refill", fixture("auto-missing-future-material")),
        ("auto-target", "auto-target", fixture("level-51-all-recipes")),
        ("auto-lifecycle", "auto-lifecycle", fixture("level-11-all-recipes")),
        ("retired-owner", "retired-owner", fixture("capacity-three-reserved-fourth-owned")),
        ("paid-unload", "paid-unload", fixture("capacity-three-reserved-fourth-owned")),
        ("competition", "competition", natural),
        ("income-repeat", "income-repeat", followups / "actual-income-repeat-isolated-clock-preferences.json"),
        ("ui", "ui", fixture("level-51-all-recipes")),
        ("rules", "rules", natural)]
    return [{"id": identity, "case": case, "input": path, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
        for identity, case, path in cases]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "inputs"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--only", help="Comma-separated exact scope IDs; completed evidence is never implicitly rerun.")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert args.unity_lease == "R-exclusive-final-inn-acceptance"
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    frozen = purchase_module.module.check_manifest(args.manifest)
    assert not frozen["changed"]
    cases = definitions(args.inputs)
    if args.only:
        wanted = set(args.only.split(","))
        assert wanted <= {case["id"] for case in cases}
        cases = [case for case in cases if case["id"] in wanted]
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": frozen,
            "scopes": [{**case, "input": str(case["input"])} for case in cases], "completeSystemAccepted": False}))
        return
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect newer human progress before any test."
    args.purchase_observer = args.observer
    args.growth_observer = args.observer
    args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "inn-final-independent-matrix-batch"
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    args.supply_batches = 0
    review = MatrixBatchReview(args)
    review.staging_started = False
    review.observed_visits = {}
    output = review.output
    print(output, flush=True)
    source_archive = output / "acceptance-source-at-start"
    source_archive.mkdir()
    sources = []
    for path in HERE.iterdir():
        if path.suffix in [".py", ".cs"]:
            (source_archive / path.name).write_bytes(path.read_bytes())
            sources.append({"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    review.save("batch-execution-contract", {"candidate": frozen, "restorationSource": str(args.protection),
        "scopes": [{**case, "input": str(case["input"])} for case in cases], "sources": sources,
        "everyInputFullRestart": True, "computerUse": False, "completeSystemAccepted": False})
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
            args.input_kind = "reconstructed-actual-natural-first-chapter-checkpoint" if args.case == "first-guide" \
                else "declared-boundary-fixture-with-field-diff-ledger"
            args.input_origin = "Exact supplied checkpoint or independently labelled field-diff boundary; no natural-source claim for synthetic differences."
            current = {"id": case["id"], "case": args.case, "output": str(review.output), "passed": False}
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
                except Exception:
                    review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
            finally:
                review.call("InnReviewObserver", "EndTrace")
                review.purchase("Stop")
                review.end_recording()
                if review.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
                    review.return_login("independent scope " + case["id"] + " completed cleanup")
                current["candidateAfter"] = purchase_module.module.check_manifest(args.manifest)
                assert not current["candidateAfter"]["changed"]
                results.append(current)
                (output / "scope-progress.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
                print(json.dumps({"finishedIndependentScope": case["id"], "passed": current["passed"]}), flush=True)
                if not current["passed"]:
                    # Preserve the original failed scope's Console before starting another isolated input.
                    review.call("MiniwowUiAdaptationProbe", "ClearConsole")
    finally:
        review.output = output
        if review.staging_started:
            try:
                review.load_observer()
                review.call("InnReviewObserver", "EndTrace")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))
        review.save("batch-scope-result", {"results": results, "completeSystemAccepted": False,
            "mediaAndHumanCodeReviewPending": True})


if __name__ == "__main__":
    main()
