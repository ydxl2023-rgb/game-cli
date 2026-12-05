"""Run the shared GameCLI checks on the delivered behavior code."""
import hashlib
import json
import pathlib
import subprocess

root = pathlib.Path(__file__).resolve().parents[6]
product = root / "GameCLI/examples/unitys/rpg3x"
package = product / "client/LocalPackages/com.oathx.behavior"
out = pathlib.Path(__file__).resolve().parent
files = list((product / "client/Assets/Scripts/Systems/Home").glob("*.cs"))
files += list((product / "client/Assets/Scripts/Systems/Fight/Battle").glob("*.cs"))
files += list((product / "client/Assets/Scripts/Systems/Fight/Render").glob("*.cs"))
files += [product / ("client/Assets/Editor/" + name) for name in ["HomeJoystickSetup.cs", "HomeAnimationSetup.cs", "HomeAssetsSetup.cs"]]
files += list((product / "client/LocalPackages/com.oathx.pathfinder/Runtime").glob("*.cs"))
payload = [{"path": str(p), "content": p.read_text(encoding="utf-8-sig")} for p in files]
for mode in ["code", "architecture"]:
    result = subprocess.run(
        ["dotnet", str(root / "GameCLI/clis/code-verify/bin/Release/net8.0/CodeVerify.dll")],
        input=json.dumps({"files": payload, "mode": mode}),
        encoding="utf-8", capture_output=True, check=True, cwd=root,
    )
    (out / f"{mode}-report.json").write_text(result.stdout, encoding="utf-8")
    report = json.loads(result.stdout)
    issues = report.get("issues", [])
    print(mode, len(files), "files", len(issues), "issues")
    for issue in issues:
        print(json.dumps(issue, ensure_ascii=False))

rules = root / "GameCLI/clis/code-verify/rules.json"
(out / "rules-sha256.txt").write_text(hashlib.sha256(rules.read_bytes()).hexdigest(), encoding="utf-8")



