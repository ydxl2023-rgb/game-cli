"""Prepare an independent read-only observer outside Assets; never operate Unity."""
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
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    origin = ROOT / "tools/first-battle/fidelity/acceptance/independent-final16-entrance/compile-observer.json"
    previous = json.loads(origin.read_text(encoding="utf-8"))
    command = [value for value in previous["command"]
               if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    target = args.output.resolve() / "ChapterTwoObserver.dll"
    sources = [HERE / "ChapterTwoObserver.cs", HERE / "ChapterTwoBoundaryDriver.cs", HERE / "ChapterTwoCallingObserver.cs"]
    command += ["/out:" + str(target), *map(str, sources)]
    result = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
    record = {"command": command, "exit": result.returncode, "stdout": result.stdout,
              "stderr": result.stderr, "sources": [{"path": str(source),
                  "sha256": hashlib.sha256(source.read_bytes()).hexdigest()} for source in sources],
              "assemblySha256": hashlib.sha256((ROOT / "client/Library/ScriptAssemblies/Assembly-CSharp.dll").read_bytes()).hexdigest(),
              "productModified": False, "unityOperated": False}
    if target.exists():
        record["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
    (args.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"exit": result.returncode, "observer": str(target), "stdout": result.stdout,
                      "stderr": result.stderr}, ensure_ascii=False))
    if result.returncode:
        raise SystemExit(result.returncode)


if __name__ == "__main__":
    main()
