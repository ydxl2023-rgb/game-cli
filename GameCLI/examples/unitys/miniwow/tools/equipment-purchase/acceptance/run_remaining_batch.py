"""Serial remaining declared cases under R's existing exclusive lease; stops at first incomplete case."""
import datetime
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
output = ROOT / "client/Library/GameCLI/EquipmentPurchase/acceptance" / (
    datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-remaining-batch")
output.mkdir(parents=True, exist_ok=False)
(output / Path(__file__).name).write_bytes(Path(__file__).read_bytes())
manifest = ROOT / "client/Library/GameCLI/EquipmentPurchase/candidate04/manifest.json"
protection = ROOT / "client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/protection.json"
ordinary = protection.with_name("typed-after-normal-return.json")
completed = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-110928-party-equipment-purchase-boundary-walking-cancel/fixture-preferences.json"
candidate = "bc8b2ebaa92f93acd8c2ca9764b6892fb23bd4a928d7924449dda7a7ae458d9c"
assert hashlib.sha256(manifest.read_bytes()).hexdigest() == candidate
results = []
for case in ("insufficient", "unavailable", "postcommit-restart", "viewports"):
    source = completed if case == "postcommit-restart" else ordinary
    command = [sys.executable, str(HERE / "run_boundaries.py"), "--manifest", str(manifest),
        "--manifest-sha", candidate, "--protection", str(protection),
        "--observer", str(ROOT / "client/Library/GameCLI/EquipmentPurchase/acceptance/base-observer-candidate04-r01/DungeonIndependentReview.dll"),
        "--purchase-observer", str(ROOT / "client/Library/GameCLI/EquipmentPurchase/acceptance/observer-candidate04-r02/EquipmentPurchaseIndependentReview.dll"),
        "--input", str(source), "--input-sha", hashlib.sha256(source.read_bytes()).hexdigest(),
        "--input-origin", "Exact recorded current-user source or exact retained actual postcommit bytes; declared scoped boundary, never natural chapter evidence.",
        "--case", case, "--execute"]
    print(json.dumps({"startingScopedCase": case, "batch": str(output)}), flush=True)
    process = subprocess.run(command, cwd=ROOT)
    results.append({"case": case, "command": command, "exit": process.returncode})
    (output / "progress.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
    if process.returncode:
        raise SystemExit(process.returncode)
print(json.dumps({"completedScopedCases": len(results), "productAcceptancePassed": False,
    "batch": str(output)}), flush=True)
