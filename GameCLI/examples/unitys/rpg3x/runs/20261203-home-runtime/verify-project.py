"""Record complete handwritten product checks without changing unrelated code."""
import json
import pathlib
import subprocess

root = pathlib.Path(__file__).resolve().parents[6]
out = pathlib.Path(__file__).resolve().parent
scripts = root / "GameCLI/examples/unitys/rpg3x/client/Assets/Scripts"
files = [p for p in scripts.rglob("*.cs") if "Config" not in p.relative_to(scripts).parts]
payload = [{"path": str(p), "content": p.read_text(encoding="utf-8-sig")} for p in files]
for mode in ["code", "architecture"]:
    result = subprocess.run(
        ["dotnet", str(root / "GameCLI/clis/code-verify/bin/Release/net8.0/CodeVerify.dll")],
        input=json.dumps({"files": payload, "mode": mode}),
        encoding="utf-8", capture_output=True, check=True, cwd=root,
    )
    (out / f"project-{mode}-report.json").write_text(result.stdout, encoding="utf-8")
    report = json.loads(result.stdout)
    issues = report.get("issues", [])
    print(mode, len(files), "files", len(issues), "issues")
    counts = {}
    for issue in issues:
        severity = issue.get("severity", "unknown")
        counts[severity] = counts.get(severity, 0) + 1
    print(counts)
