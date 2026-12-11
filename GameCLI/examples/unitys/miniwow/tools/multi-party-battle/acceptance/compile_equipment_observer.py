"""Compile only the independent observer into Library; no Unity or product asset operations."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
SOURCE = Path(__file__).resolve().with_name("EquipmentReviewObserver.cs")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    arguments = parser.parse_args()
    arguments.output.mkdir(parents=True, exist_ok=False)
    baseline = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/observer-059-01/compile.json"
    prior = json.loads(baseline.read_text(encoding="utf8"))
    command = [value for value in prior["command"]
               if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    target = arguments.output.resolve() / "EquipmentReviewObserver.dll"
    command += ["/out:" + str(target), str(SOURCE)]
    result = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf8", errors="replace")
    record = {"command": command, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr,
              "source": str(SOURCE), "sourceSha256": hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
              "productAssemblySha256": hashlib.sha256(
                  (ROOT / "client/Library/ScriptAssemblies/Assembly-CSharp.dll").read_bytes()).hexdigest(),
              "productModified": False, "unityOperated": False}
    if target.is_file():
        record["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
    (arguments.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps(record, ensure_ascii=False))
    if result.returncode:
        raise SystemExit(result.returncode)
