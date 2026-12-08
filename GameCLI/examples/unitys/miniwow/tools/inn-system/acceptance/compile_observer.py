"""Compile the existing protected-run observers plus the independent inn reader.

No Unity command or Assets write occurs. All binaries and raw compiler evidence
are placed under Library; only a supplied current manifest can identify a candidate.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def sha(path):
    if not path.is_absolute():
        path = ROOT / path
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check_manifest(path):
    if path is None:
        return None
    manifest = json.loads(path.read_text(encoding="utf-8-sig"))
    changed = [row["path"] for row in manifest["files"]
        if not (ROOT / row["path"]).is_file() or sha(ROOT / row["path"]) != row["sha256"]]
    assert not changed, changed
    return {"path": str(path), "sha256": sha(path.resolve()), "fileCount": len(manifest["files"]), "changed": changed}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prior", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--manifest", type=Path)
    args = parser.parse_args()
    assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
    before = check_manifest(args.manifest)
    prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))["command"]
    command = [value for value in prior if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    own_sources = ["InnReviewObserver.cs", "InnPointerReview.cs", "InnQuoteMatrixReview.cs",
        "InnFinalReadReview.cs", "InnSameFrameBoundaryReview.cs", "InnQualificationReview.cs"]
    sources = [Path(value) for value in prior if value.lower().endswith(".cs")
        and Path(value).name not in own_sources]
    sources.extend(HERE / name for name in own_sources)
    args.output.mkdir(parents=True, exist_ok=False)
    archive = args.output / "source-at-compile"
    archive.mkdir()
    for source in sources:
        (archive / source.name).write_bytes(source.read_bytes())
    target = args.output.resolve() / "InnIndependentReview.dll"
    command.extend(["/out:" + str(target), *[str(source.resolve()) for source in sources]])
    process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
    after = check_manifest(args.manifest)
    result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "command": command,
        "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "candidateBefore": before, "candidateAfter": after, "previewOnly": before is None,
        "unityOperated": False, "runtimeAcceptancePassed": False,
        "sources": [{"path": str(source), "sha256": sha(source)} for source in sources],
        "references": [{"path": value[len("/reference:"):], "sha256": sha(Path(value[len("/reference:"):]))}
            for value in command if value.startswith("/reference:")]}
    if target.exists():
        result["observerSha256"] = sha(target)
    (args.output / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({name: result[name] for name in ["exit", "stdout", "stderr", "previewOnly", "unityOperated"]}))
    raise SystemExit(process.returncode)
