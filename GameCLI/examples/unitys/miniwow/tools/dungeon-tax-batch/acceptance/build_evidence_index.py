"""Offline hashes of this batch's independent runs; run count never means passed count."""
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
BASE = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
CANDIDATE = ROOT / "client/Library/GameCLI/DungeonTaxBatch/candidate04/manifest.json"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def record(path):
    return {"path": str(path.relative_to(ROOT)), "sha256": digest(path), "bytes": path.stat().st_size}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def main():
    final_path = HERE / "FINAL05-INDEPENDENT-RESULT.json"
    signed = final_path.exists() and read(final_path).get("finalCandidateSigned") is True
    candidate = ROOT / "client/Library/GameCLI/DungeonTaxBatch/candidate05/manifest.json" if signed else CANDIDATE
    runs = []
    for directory in sorted(BASE.glob("20261206-*-party-dungeon-*")):
        names = ["execution-contract.json", "candidate-before.json", "candidate-after.json", "failure.json",
            "runtime-scoped-result.json", "natural-result.json", "page-boundary-result.json",
            "actual-viewport-controls-scoped-result.json", "detached-scoped-result.json",
            "actual-detached-boundary-results.json", "restoration-summary.json", "final-editor-status.json",
            "full-native-namespace-restored.json", "protection.json", "typed-backup.json", "typed-restored.json",
            "input-provenance.json", "exact-input-actually-loaded.json", "unity.jsonl",
            "party-observations.jsonl", "dungeon-observations.jsonl"]
        outcomes = {name[:-5]: read(directory / name) for name in names if name.endswith("result.json")
            and (directory / name).is_file()}
        failure = read(directory / "failure.json") if (directory / "failure.json").exists() else None
        restoration = read(directory / "restoration-summary.json") if (directory / "restoration-summary.json").exists() else None
        recoveries = [{"directory": str(path.relative_to(ROOT)),
            "restoration": read(path / "restoration-summary.json") if (path / "restoration-summary.json").exists() else None,
            "artifacts": [record(item) for item in sorted(path.glob("*.json"))]}
            for path in sorted(directory.glob("interrupted-recovery-*")) if path.is_dir()]
        files = [record(directory / name) for name in names if (directory / name).is_file()]
        raw = [record(path) for path in sorted(directory.glob("*-raw-manifest.json"))]
        ledgers = [record(path) for path in sorted(directory.glob("*.json"))
            if any(part in path.name for part in ["conserved", "tax-collection", "archive-roundtrip", "frozen-independent",
                "outcome-parameter", "runtime-terminal", "committed-random-report", "checkpoint-origin"])]
        runs.append({"run": directory.name, "artifacts": files, "rawRecordingManifests": raw,
            "businessEvidence": ledgers, "scopedOutcomes": outcomes,
            "allStructuredEvidence": [record(path) for path in sorted(directory.glob("*.json"))],
            "detachedStructuredEvidence": [record(path) for path in sorted((directory / "detached").glob("*.json"))],
            "hasRetainedFailure": failure is not None,
            "failureExcerpt": failure.get("traceback", "")[-1200:] if failure else None,
            "restoration": restoration, "interruptedRunRecoveries": recoveries, "runCountIsNotPassCount": True})
    derived = [record(HERE / name) for name in ["NATURAL-C04-LEDGER.json", "ACTUAL-NO-HORN-RESULT.json",
        "ACTUAL-CANCEL-MODEL-RESULT.json", "FINAL05-INDEPENDENT-RESULT.json", "FINAL05-PREVIEW-RESULT.json",
        "NATURAL-FINAL05-LEDGER.json", "reuse-final-candidate05.json", "REUSE-SCOPES-C04.md",
        "NATURAL-C05-LEDGER.json", "FINAL05-SOURCE-ASSET-HASHES.json",
        "SUMMARY-061.json", "SUMMARY-028.json", "SUMMARY-029.json", "SUMMARY-031.json",
        "DEFECTS.md", "MEDIA-REVIEW.md", "STATIC-REVIEW.md", "MECHANISMS.md", "PLAN.md", "REPORT.md"] if (HERE / name).exists()]
    swap = ROOT / "client/Library/GameCLI/DungeonTaxBatch/acceptance/actual-swap172825-independent-audit/RESULT.json"
    if swap.exists():
        derived.append(record(swap))
    external = ROOT / "client/Library/GameCLI/DungeonTaxBatch/acceptance"
    observer_compiles = [record(path) for path in sorted(external.glob("observer-candidate0*-*/compile.json"))]
    media = [{"evidence": record(path), "sourceAndViewer": read(path)}
        for path in sorted(external.glob("media-candidate0*-*/*/video.json"))]
    result = {"generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "implementationIndependent": True, "candidate": record(candidate),
        "historicalCandidate04": record(CANDIDATE),
        "knownProductDefect": None if signed else "D-PREVIEW-LAYOUT (fixed05 preview, awaiting final natural gate)", "finalCandidateSigned": signed,
        "candidate04NaturalCompletedButMW031FinalNewArchiveSatisfied": False,
        "runs": runs, "derivedEvidence": derived, "externalObserverCompiles": observer_compiles,
        "recordingDerivatives": media, "visualReviewScopes": "MEDIA-REVIEW.md; derivative presence alone is not visual acceptance",
        "historicalReuse": "tools/next-capability-batch/acceptance/REPORT.md; use precise passed scopes, never all33",
        "toolFailurePolicy": "Raw failures retained; exact completed effects may be audited without replay; no failed run counts as whole product pass."}
    (HERE / "RUN-INDEX.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"offlineOnly": True, "runCount": len(runs), "finalCandidateSigned": signed}))


if __name__ == "__main__":
    main()
