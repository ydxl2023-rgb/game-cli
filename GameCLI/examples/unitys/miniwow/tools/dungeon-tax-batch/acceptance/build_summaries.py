"""Definition-counted independent interim summaries; no DB changes or final candidate claim."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
if (HERE / "FINAL05-INDEPENDENT-RESULT.json").exists():
    raise SystemExit("Final05 is independently signed; this historical interim generator must not overwrite final summaries.")
SHA = "c3ca415164ada893abeb9a4538016ad5fc9151eebb058d01be4ecc5d9d86aaad"
SCOPES = {
    "061": [("passed", "MECHANISMS.md; STATIC-REVIEW.md; ../CONTRACTS.md"),
        ("passed", "Natural5/7 and declared6 parameters; actual insufficient/cancel/restart/loss,182031 detached5 cases and actual tax/report/map null/late-A cleanup passed"),
        ("passed", "../CONTRACTS.md and frozen candidate04; M sole integration")],
    "028": [("passed", "Natural separate assembly/victory/tax collection counts"),
        ("passed", "Natural110004→139 and110003→133"),
        ("passed", "Natural typed equipment/inventory/individual wallets and actual Return/restart recovery; precise prior transaction reuse"),
        ("passed", "MECHANISMS.md and actual source/target overload review"),
        ("passed", "Natural chapter4 actual successes/hand receipts; declared shortage/cancel/restart"),
        ("passed", "Actual5/7 and6 members,21/22%, original weighted waves; no task-ID branch"),
        ("failed", "D-PREVIEW-LAYOUT still open; sizes/loading remainder not signed")],
    "029": [("passed", "Natural60437,60540,60543,60651,60644,60753,60754,60755,60756 original array order"),
        ("passed", "60754 actual7 deployment; acquired138 did not auto deploy"),
        ("passed", "Owned6/7, equipped6/7, actual fixed passedStages separately observed"),
        ("passed", "MECHANISMS.md plus precise previous101003/4 and138 mechanism reuse"),
        ("passed", "Natural legal127/138, own-wallet gear, paid upgrade, exits and full restart"),
        ("passed", "Actual6/7 equipment/deployment,101003/4 and5/7 random participants"),
        ("failed", "Candidate04 open entrance layout defect; final UI/signature withheld"),
        ("passed", "Config-driven101003/4 actual clear/original first rewards and actual equipment/power")],
    "031": [("incomplete", "Candidate04 sole genuine fresh completed all41 tasks but has open product defect; final05 must have its own sole genuine new archive"),
        ("passed", "Same natural archive actual before/after rewards Return/reentry and138 full restart; declared paid cancellation restart"),
        ("passed", "DEFECTS.md preserves product/tool failures, steps and final-candidate gate; no DB done")],
}

for suffix, scopes in SCOPES.items():
    definition = json.loads((HERE / ("db-MW-" + suffix + "-current.json")).read_text(encoding="utf-8-sig"))
    requirements = definition["definition"]["acceptance"]
    assert len(requirements) == len(scopes)
    rows = [{"index": index + 1, "requirement": requirement, "status": status, "evidence": evidence}
        for index, (requirement, (status, evidence)) in enumerate(zip(requirements, scopes))]
    result = {"workOrder": "MW-" + suffix, "implementationIndependent": True,
        "passed": all(row["status"] == "passed" for row in rows), "requiredCount": len(rows),
        "requiredPassed": sum(row["status"] == "passed" for row in rows),
        "requiredFailed": sum(row["status"] == "failed" for row in rows),
        "requiredIncomplete": sum(row["status"] == "incomplete" for row in rows),
        "candidateSha256": SHA, "definitionSha256": definition["definition_sha256"],
        "finalCandidateSigned": False, "interim": True, "requirements": rows,
        "dbStatusModifiedByReviewer": False, "runIndex": "RUN-INDEX.json", "report": "REPORT.md"}
    if suffix == "031":
        result.update({"genuineFreshArchive": True, "continuousChapters": [1, 2, 3, 4, 5, 6],
            "naturalFlowCompleted": True, "sameFrozenCandidate": SHA, "sameFinalCandidate": None,
            "MW031NewArchiveConditionSatisfied": False,
            "proofChain": ["155423", "160243", "161407", "162109", "162929", "164305", "165142"],
            "syntheticGameplayFields": [], "candidateHasOpenDefect": True})
    (HERE / ("SUMMARY-" + suffix + ".json")).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"offlineOnly": True, "summaries": list(SCOPES), "finalCandidateSigned": False}))
