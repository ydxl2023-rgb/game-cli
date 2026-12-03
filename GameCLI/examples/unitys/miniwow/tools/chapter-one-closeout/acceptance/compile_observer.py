"""Compile the acceptance-only opening observer against current saved Unity assemblies, without operating Unity."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--suite", choices=("opening", "battle"), default="opening")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    previous = ROOT / "tools/first-battle/fidelity/acceptance/independent-final16-entrance/compile-observer.json"
    record = json.loads(previous.read_text(encoding="utf-8"))
    command = [entry for entry in record["command"]
               if not entry.startswith("/out:") and not entry.lower().endswith(".cs")]
    sources = [HERE / "OpeningBoundaryObserver.cs", HERE / "OpeningLifecycleObserver.cs"] if args.suite == "opening" else sorted((HERE / "observers").glob("*.cs"))
    assert sources and all(path.exists() for path in sources), "Prepare battle observer sources first."
    engine = Path("D:/Program Files/Unity 2022.3.61f1/Editor/Data/Managed/UnityEngine")
    references = set()
    for item in command:
        if item.startswith("/reference:"):
            reference = Path(item.split(":", 1)[1])
            references.add((reference if reference.is_absolute() else ROOT / reference).resolve())
    for dependency in sorted([*engine.glob("*.dll"), *(ROOT / "client/Assets").rglob("DOTween*.dll")]):
        if dependency.resolve() not in references:
            command.append("/reference:" + str(dependency.resolve()))
            references.add(dependency.resolve())
    target = args.output.resolve() / ("OpeningBoundaryObserver.dll" if args.suite == "opening" else "BattleAcceptanceObservers.dll")
    command += ["/out:" + str(target), *map(str, sources)]
    result = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
    evidence = {"command": command, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr,
                "sources": [{"path": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest()} for source in sources],
                "references": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(references)],
                "currentAssemblySha256": hashlib.sha256((ROOT / "client/Library/ScriptAssemblies/Assembly-CSharp.dll").read_bytes()).hexdigest()}
    if target.exists():
        evidence["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
    (args.output / "compile.json").write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr,
                      "observer": str(target), "observerSha256": evidence.get("observerSha256")}))
    if result.returncode:
        raise SystemExit(result.returncode)


if __name__ == "__main__":
    main()
