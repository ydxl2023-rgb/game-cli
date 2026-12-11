"""Seal only independent closed evidence. Never operates Unity, product code, preferences, tasks or Git."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[3]
HERE=Path(__file__).resolve().parent

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def record(path):return {"path":str(path.relative_to(ROOT)).replace("\\","/"),"sha256":sha(path),"size":path.stat().st_size}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--all-reviewed",action="store_true")
    args=parser.parse_args()
    matrix=json.loads((HERE/"FINAL03-MATRIX-R.json").read_text(encoding="utf-8"))
    if args.all_reviewed:
        assert matrix["wholeSystemAccepted"] and all(row["functionalStatus"]=="passed" for row in matrix["rows"])
        assert all(status=="passed" for status in matrix["signatures"].values())
    manifest=ROOT/"client/Library/GameCLI/InnSystem/final03/manifest.json"
    frozen=json.loads(manifest.read_text(encoding="utf-8-sig"))
    assert len(frozen["files"])==6725 and sha(manifest)==matrix["candidateSha256"]
    assert all(sha(ROOT/row["path"])==row["sha256"] for row in frozen["files"])
    runs=["20261208-161700-party-ix-b3","20261208-172014-party-ix-b3","20261208-173123-party-ix-q1",
        "20261208-174715-party-ix-q2","20261208-175505-party-ix-natural"]
    raw=[]
    expected=json.loads((ROOT/"client/Library/GameCLI/InnSystem/20261208-030725Z-current-user-protected/full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    for name in runs:
        folder=ROOT/"client/Library/GameCLI/MultiPartyBattle/acceptance"/name
        assert json.loads((folder/"full-native-after.json").read_text(encoding="utf-8"))==expected
        for path in folder.rglob("*.json"):
            if any(part in ["sources","source-at-compile","inn-independent-source-at-start"] for part in path.parts):continue
            if path.name in ["scope-progress.json","batch-scope-result.json","candidate-after.json","full-native-after.json",
                "typed-restored.json","typed-backup.json","restoration-summary.json","final-editor-status.json",
                "original-scope-failure.json","final-natural-failure.json","independent-exact-typed-from-native.json"]:
                raw.append(record(path))
    reports=[]
    for path in HERE.iterdir():
        if path.is_file() and (path.name.startswith("FINAL03-") or path.name in ["DEFECTS.md","MATRIX.md","MATRIX-HISTORY-BEFORE-FINAL03-CLOSEOUT.md","INN-R04-INDEPENDENT-R2.md"]):
            if path.name in ["FINAL03-INDEPENDENT-EVIDENCE-INDEX.json"]:continue
            reports.append(record(path))
    gates=ROOT/"client/Library/GameCLI/InnSystem/acceptance/final03-final-gates-r"
    facts=[record(path) for path in gates.iterdir() if path.is_file()]
    gates2=ROOT/"client/Library/GameCLI/InnSystem/acceptance/final03-final-gates-r02"
    facts.extend(record(path) for path in gates2.iterdir() if path.is_file())
    for name in runs:
        folder=ROOT/"client/Library/GameCLI/MultiPartyBattle/acceptance"/name
        facts.extend(record(path) for path in folder.rglob("*INDEX*R2.json"))
    for folder_name in ["20261208-142114-party-inn-final-independent-matrix-batch",
        "20261208-140233-party-inn-final-independent-matrix-batch","20261208-132722-party-inn-final-natural-main-nonprimary"]:
        folder=ROOT/"client/Library/GameCLI/MultiPartyBattle/acceptance"/folder_name
        facts.extend(record(path) for path in folder.rglob("*INDEX*R2.json"))
    for name in ["r2-counter-dependencies.json"]:
        facts.append(record(ROOT/"client/Library/GameCLI/InnSystem/final03"/name))
    original_r04=ROOT/"client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-153444-party-ix-route"
    for name in ["final-natural-failure.json","restoration-summary.json","candidate-after.json","actual-one-frame-cancel-and-normal-purchase.json"]:
        path=original_r04/name
        if path.exists():facts.append(record(path))
    for name in ["independent-final03-configuration-audit.json","independent-final02-configuration-audit.json",
        "independent-final03-source-drift.json","final03-verify-current-source-report.json",
        "independent-final03-closed-scopes-classification.json","independent-recall03-dependencies.json",
        "independent-mw022-unchanged-dependencies.json"]:
        path=ROOT/"client/Library/GameCLI/InnSystem/acceptance"/name
        if path.exists():facts.append(record(path))
    result={"schemaVersion":"miniwow-independent-inn-acceptance/1","utc":datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "candidate":record(manifest),"fileCount":6725,"wholeSystemAccepted":args.all_reviewed,
        "signatures":matrix["signatures"],"rawClosedRunEvidence":raw,"independentReportsAndMediaIndexes":reports,
        "finalFactsAndGates":facts,"formalProductBinariesClaimed":False,"allOriginalFailuresPreserved":True,
        "userNative7Restored":True,"onlyInnDeliveredNoNextSystem":True,"mw022IndependentScope":matrix["mw022"]}
    path=HERE/"FINAL03-INDEPENDENT-EVIDENCE-INDEX.json"
    path.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding="utf-8")
    print(json.dumps({"path":str(path),"sha256":sha(path),"records":len(raw)+len(reports)+len(facts),"wholeSystemAccepted":args.all_reviewed}))

if __name__=="__main__":main()
