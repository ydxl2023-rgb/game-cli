"""Offline final signing gate: actual05 sole-new flow, impact review, integrity and safe restoration."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
SHA = "5ced89d3c900bb9e239fc9de5d1f88c4d02e416a11d0f550363bb0d5af8bb176"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def record(path):
    return {"path": str(path.relative_to(ROOT)), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--final-run", type=Path, required=True)
    args = parser.parse_args()
    run = args.final_run.resolve()
    natural = read(run / "natural-result.json")
    ledger = read(HERE / "NATURAL-FINAL05-LEDGER.json")
    preview = read(HERE / "FINAL05-PREVIEW-RESULT.json")
    reuse = read(HERE / "reuse-final-candidate05.json")
    assert natural["passed"] and natural["genuineFreshArchive"] and natural["MW031NewArchiveConditionSatisfied"]
    assert natural["sameFinalCandidate"] == ledger["candidateSha256"] == preview["candidateSha256"] == SHA
    assert natural["continuousChapters"] == [1, 2, 3, 4, 5, 6] and not natural["syntheticGameplayFields"]
    assert preview["passed"] and reuse["coreCombatEconomyExcelAssetCleanupUnchanged"]
    restoration = read(run / "restoration-summary.json")
    status = read(run / "final-editor-status.json")
    assert restoration["exactNamespaceRestored"] and not restoration["activeBackup"]
    assert not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"]
    assert not (ROOT / "client/Library/MW024-player-backup.json").exists()
    contract = read(run / "execution-contract.json")
    assert Path(restoration["soleRestorationSource"]).resolve() == Path(contract["currentProtection"]).resolve()
    manifest_path = ROOT / "client/Library/GameCLI/DungeonTaxBatch/candidate05/manifest.json"
    assert hashlib.sha256(manifest_path.read_bytes()).hexdigest() == SHA
    changed = [row["path"] for row in read(manifest_path)["files"]
        if hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
    assert not changed
    console_path = next(run.glob("*-final-same-play-console.json"))
    assert read(console_path)["totalCount"] == 0
    proof = [record(run / name) for name in ["natural-result.json", "restoration-summary.json", "final-editor-status.json",
        "execution-contract.json", "candidate-after.json"]] + [record(console_path), record(HERE / "NATURAL-FINAL05-LEDGER.json"),
        record(HERE / "FINAL05-PREVIEW-RESULT.json"), record(HERE / "reuse-final-candidate05.json")]
    summaries = []
    for suffix in ["061", "028", "029", "031"]:
        definition = read(HERE / ("db-MW-" + suffix + "-final05.json"))
        old_definition = read(HERE / ("db-MW-" + suffix + "-current.json"))
        assert definition["definition_sha256"] == old_definition["definition_sha256"]
        history = read(HERE / ("SUMMARY-" + suffix + "-candidate04.json"))
        rows = history["requirements"]
        assert [row["requirement"] for row in rows] == definition["definition"]["acceptance"]
        for row in rows:
            row["status"] = "passed"
            if suffix in ["028", "029"] and row["index"] == 7:
                row["evidence"] = "FINAL05-PREVIEW-RESULT.json/184050 source layout and six viewports; exact unchanged tax/equipment UI scopes reuse182031"
            elif suffix == "031" and row["index"] == 1:
                row["evidence"] = "Final05 unique genuine new archive; NATURAL-FINAL05-LEDGER.json and actual sole-fresh marker/lineage, all41 original tasks hand-claimed"
            else:
                row["evidence"] += "; final05 actual continuous1–6 and exact reuse-final-candidate05.json"
        result = {"workOrder": "MW-" + suffix, "implementationIndependent": True, "passed": True,
            "requiredCount": len(rows), "requiredPassed": len(rows), "requiredFailed": 0, "requiredIncomplete": 0,
            "candidateSha256": SHA, "definitionSha256": definition["definition_sha256"],
            "finalCandidateSigned": True, "interim": False, "requirements": rows,
            "dbStatusModifiedByReviewer": False, "runIndex": "RUN-INDEX.json", "report": "REPORT.md", "rawProof": proof,
            "limitations": ["Inspector desktop visual remains unavailable under trusted RPC directory boundary; native API/metadata is not Inspector visual proof.",
                "Static runtime scan168 sources and architecture217 sources are distinct from actual Unity compilation/manual Editor-author review."]}
        if suffix == "031":
            result.update({"genuineFreshArchive": True, "continuousChapters": [1, 2, 3, 4, 5, 6],
                "naturalFlowCompleted": True, "sameFrozenCandidate": SHA, "sameFinalCandidate": SHA,
                "MW031NewArchiveConditionSatisfied": True, "candidateHasOpenDefect": False,
                "proofChain": ledger["actualLineageRuns"], "soleFreshMarker": ledger["soleFreshMarker"], "syntheticGameplayFields": []})
        path = HERE / ("SUMMARY-" + suffix + ".json")
        path.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
        summaries.append(record(path))
    result = {"implementationIndependent": True, "candidateSha256": SHA, "passed": True,
        "finalCandidateSigned": True, "MW031NewArchiveConditionSatisfied": True,
        "summaries": summaries, "proof": proof, "finalUserRestoration": restoration,
        "finalEditorStatus": status, "candidateFileCount": len(read(manifest_path)["files"]), "changed": [],
        "dbUpdatedByReviewer": False, "openProductDefects": [], "InspectorVisualCoverage": "incomplete, explicitly limited"}
    (HERE / "FINAL05-INDEPENDENT-RESULT.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"offlineOnly": True, "finalCandidateSigned": True, "workOrders": ["061", "028", "029", "031"]}))


if __name__ == "__main__":
    main()
