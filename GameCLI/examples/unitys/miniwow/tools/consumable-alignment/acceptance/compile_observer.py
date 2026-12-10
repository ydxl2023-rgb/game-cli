"""Build the new reviewer with previously reviewed tools, entirely outside Assets."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

PRODUCT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--prior", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    output = args.output.resolve()
    assert output.is_relative_to((PRODUCT / "client/Library").resolve())
    output.mkdir(parents=True, exist_ok=False)
    prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))
    sources = [Path(value) for value in prior["command"] if value.lower().endswith(".cs")]
    sources.append(HERE / "AlignmentReviewObserver.cs")
    archive = output / "source-at-compile"
    archive.mkdir()
    compiled = []
    for source in sources:
        target = archive / source.name
        assert not target.exists(), source
        target.write_bytes(source.read_bytes())
        compiled.append(target)
    dll = output / "ConsumableAlignmentReview.dll"
    command = [value for value in prior["command"]
               if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    command += ["/out:" + str(dll), *map(str, compiled)]
    references = [{"path": value[len("/reference:"):],
                   "sha256": digest(PRODUCT / value[len("/reference:"):])}
                  for value in command if value.startswith("/reference:")]
    process = subprocess.run(command, cwd=PRODUCT, capture_output=True, encoding="utf-8", errors="replace")
    result = {"command": command, "exit": process.returncode, "stdout": process.stdout,
              "stderr": process.stderr, "unityOperated": False, "productWrites": False,
              "references": references,
              "sources": [{"path": str(path), "sha256": digest(path)} for path in compiled]}
    if dll.exists():
        result["observerSha256"] = digest(dll)
    (output / "compile.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps({key: result[key] for key in ["exit", "stdout", "stderr"]}))
    raise SystemExit(process.returncode)


if __name__ == "__main__":
    main()
