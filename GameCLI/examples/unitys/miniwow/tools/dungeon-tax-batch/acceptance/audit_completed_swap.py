"""Audit a retained real swap terminal against its actual post-swap log row, never fabricate a baseline."""
import argparse
import hashlib
import json
from pathlib import Path
from audit_random import audit

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--run", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=False)
terminal_path = next(args.run.glob("*actual-runtime-terminal.json"))
terminal = json.loads(terminal_path.read_text(encoding="utf-8"))
report = terminal["save"]["lastFight"]
attempt = report["attemptId"]
paid_path = next(path for path in args.run.glob("*paid-assembly.json")
    if json.loads(path.read_text(encoding="utf-8"))["attempt"] == attempt)
paid = json.loads(paid_path.read_text(encoding="utf-8"))
observations = args.run / "party-observations.jsonl"
lines = observations.read_text(encoding="utf-8").splitlines()
matches = []
for index, raw in enumerate(lines):
    value = json.loads(raw)
    if value.get("attempt") != attempt or not value.get("runtime") or value["runtime"]["finished"]:
        continue
    if value["save"]["deployment"] != terminal["save"]["deployment"]:
        continue
    if any(row["attemptId"] == attempt for row in value["save"]["tax"]["entries"].values()):
        continue
    if value["save"]["lastFight"] and value["save"]["lastFight"]["attemptId"] == attempt:
        continue
    matches.append((index, raw, value))
assert matches, "Preserve the terminal; no actual post-swap pre-income snapshot was found."
index, raw, before = matches[0]
assert paid["save"]["deployment"] != before["save"]["deployment"]
for key in ["items", "tax", "heroGold", "heroGoldById", "fightReceipts", "lastFight", "assemblies", "recruit"]:
    assert paid["save"].get(key) == before["save"].get(key), key
initial_assembly = paid["save"]["explore"]["randomEvents"][report["eventId"]]["assembly"]
after_assembly = before["save"]["explore"]["randomEvents"][report["eventId"]]["assembly"]
def waves(value):
    return [[lane["id"], [[room["waveId"], room["enemies"]] for room in lane["encounters"]]]
        for lane in value["formation"]]
assert waves(initial_assembly) == waves(after_assembly) == waves(report)
assert initial_assembly["taxRate"] == after_assembly["taxRate"] == report["taxRate"]
result = audit(report, before["save"], terminal["save"])
baseline_path = args.output / "actual-post-swap-pre-income-observation.json"
baseline_path.write_text(raw + "\n", encoding="utf-8")
report_path = args.output / "actual-committed-random-report.json"
report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
result.update({"implementationIndependent": True, "scope": "Actual swap, frozen waves/tax and real terminal economic transaction only; tax navigation/claim continues separately.",
    "baselineIsActualCapturedRow": True, "baselineWasNotSynthesized": True,
    "actualObservationLineOneBased": index + 1, "deploymentBeforeAndAfterActuallyDiffer": True,
    "sourceObservationSha256": hashlib.sha256(observations.read_bytes()).hexdigest(),
    "sources": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
        for path in [paid_path, terminal_path, baseline_path, report_path]],
    "frozenEnemyInstancesAndGoldUnchanged": True, "feeAndWalletUnchangedBySwap": True,
    "naturalChapterEvidence": False})
(args.output / "RESULT.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({key: result[key] for key in ["attemptId", "taxRate", "gross", "net", "tax", "passed",
    "actualObservationLineOneBased", "baselineWasNotSynthesized"]}))
