"""Independently check only the native authors changed by recipe alignment."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys

PRODUCT = Path(__file__).resolve().parents[3]
REPO = PRODUCT.parents[2]
AUTHORS = ["MiniwowConsumableListLayout.cs", "MiniwowInnSystemSetup.cs", "MiniwowHospitalSystemSetup.cs"]


def main():
    output = Path(sys.argv[1]).resolve()
    output.mkdir(parents=True, exist_ok=False)
    files = []
    sources = []
    for name in AUTHORS:
        path = PRODUCT / "client/Assets/Editor" / name
        relative = path.relative_to(PRODUCT / "client").as_posix()
        files.append({"path": relative, "content": path.read_text(encoding="utf-8-sig")})
        sources.append({"path": relative, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
        (output / name).write_bytes(path.read_bytes())
    result = subprocess.run([
        "dotnet", "--roll-forward", "Major",
        str(REPO / "clis/code-verify/bin/Release/net8.0/CodeVerify.dll")
    ], input=json.dumps({"files": files}), capture_output=True, encoding="utf-8")
    (output / "stdout.json").write_text(result.stdout, encoding="utf-8")
    (output / "stderr.txt").write_text(result.stderr, encoding="utf-8")
    report = json.loads(result.stdout)
    errors = [issue for issue in report["issues"] if issue["severity"] == "error"]
    record = {"reviewer": "/root/hospital_acceptance_r", "exitCode": result.returncode,
              "unityOperations": False, "productWrites": False, "sources": sources,
              "errorCount": len(errors), "issues": report["issues"]}
    (output / "review.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(record, ensure_ascii=False))
    return bool(result.returncode or errors)


if __name__ == "__main__":
    raise SystemExit(main())
