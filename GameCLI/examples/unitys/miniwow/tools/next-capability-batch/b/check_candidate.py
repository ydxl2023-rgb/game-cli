"""Run the current repository Roslyn checker on isolated candidate files and retain raw evidence."""
import json
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
REPO = ROOT.parents[2]
files = [{"path": row["path"].removeprefix("client/"),
          "content": (HERE / "candidate" / row["path"]).read_text(encoding="utf-8")}
         for row in json.loads((HERE / "patch-manifest.json").read_text())]
for name, target in [("UIHeroReward.cs", "Assets/Scripts/Systems/Recruit/UI/UIHeroReward.cs"),
                     ("VMHeroReward.cs", "Assets/Scripts/Systems/Recruit/VM/VMHeroReward.cs"),
                     ("MiniwowHeroRewardSetup.cs", "Assets/Editor/MiniwowHeroRewardSetup.cs"),
                     ("geometry/NativeGeometry.cs", "Tools/NativeGeometry.cs")]:
    files.append({"path": target, "content": (HERE / name).read_text(encoding="utf-8")})
data = json.dumps({"files": files}, ensure_ascii=False)
(HERE / "roslyn-input.json").write_text(data, encoding="utf-8")
tool = REPO / "clis/code-verify/bin/Release/net8.0/CodeVerify.dll"
result = subprocess.run(["dotnet", "--roll-forward", "Major", str(tool)],
                        input=data, capture_output=True, encoding="utf-8", check=True)
(HERE / "roslyn-output.json").write_text(result.stdout, encoding="utf-8")
report = json.loads(result.stdout)
issues = report.get("issues", [])
print(json.dumps({"files": len(files), "issues": len(issues), "detail": issues}, ensure_ascii=False))
