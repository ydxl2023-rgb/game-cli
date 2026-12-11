"""Compile independent observers only after an explicit frozen Unity handoff."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
from s2_runner import ROOT, CLIENT, check_manifest, read_json


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    candidate = check_manifest(args.manifest)
    prior = read_json(CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance/observer-059-01/compile.json")
    command = [argument for argument in prior["command"]
        if not argument.startswith("/out:") and not argument.lower().endswith(".cs")]
    core_reference = next(argument[len("/reference:"):] for argument in command
        if argument.startswith("/reference:") and argument.endswith("UnityEngine.CoreModule.dll"))
    command.append("/reference:" + str(Path(core_reference).with_name("UnityEngine.AIModule.dll")))
    args.output.mkdir(parents=True, exist_ok=False)
    target = args.output.resolve() / "PartyIndependentReview.dll"
    sources = [Path(__file__).resolve().with_name(name)
        for name in ["PartyReviewObserver.cs", "EquipmentReviewObserver.cs"]]
    command += ["/out:" + str(target), *[str(path) for path in sources]]
    result = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf8", errors="replace")
    record = {"candidate": candidate, "command": command, "exit": result.returncode,
        "stdout": result.stdout, "stderr": result.stderr, "unityOperated": False,
        "sources": [{"path": str(path), "sha256": sha(path)} for path in sources],
        "productAssemblies": [{"path": str(path), "sha256": sha(path)} for path in [
            CLIENT / "Library/ScriptAssemblies/Assembly-CSharp.dll",
            CLIENT / "Library/ScriptAssemblies/Assembly-CSharp-Editor.dll"]]}
    if target.is_file():
        record["observerSha256"] = sha(target)
    record["candidateAfter"] = check_manifest(args.manifest)
    (args.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps({"exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr,
        "candidate": candidate, "observerSha256": record.get("observerSha256")}))
    if result.returncode:
        raise SystemExit(result.returncode)
