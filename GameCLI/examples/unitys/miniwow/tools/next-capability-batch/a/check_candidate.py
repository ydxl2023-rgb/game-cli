"""Run the current repository Roslyn policy on isolated battle/UI candidates."""
from pathlib import Path
import json
import subprocess
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
REPO=ROOT.parents[2]
files=[]
for name,rel in [("UIBattleEntry.cs","UI/UIBattleEntry.cs"),("VMBattleEntry.cs","VM/VMBattleEntry.cs"),("BattleEntrySystem.cs","BattleEntrySystem.cs"),("UIBattleStage.cs","UI/UIBattleStage.cs"),("VMBattleStage.cs","VM/VMBattleStage.cs")]:
 source=HERE/"progress-replay"/name if name=="BattleEntrySystem.cs" and (HERE/"progress-replay"/name).exists() else HERE/"settlement"/name if name=="BattleEntrySystem.cs" and (HERE/"settlement"/name).exists() else HERE/"ui"/name
 files.append(dict(path="Assets/Scripts/Systems/BattleEntry/"+rel,content=source.read_text(encoding="utf8")))
for name in ["FightResolver.cs","BattleDeploymentEntity.cs"]:
 files.append(dict(path="Assets/Scripts/Systems/BattleEntry/"+name,content=(HERE/name).read_text(encoding="utf8")))
for p in [HERE/"MiniwowFixedBattleSetup.cs",HERE/"ui/MiniwowBattleStageListSetup.cs"]:
 files.append(dict(path="Assets/Editor/"+p.name,content=p.read_text(encoding="utf8")))
data=json.dumps(dict(files=files),ensure_ascii=False)
(HERE/"roslyn-input.json").write_text(data,encoding="utf8")
run=subprocess.run(["dotnet","--roll-forward","Major",str(REPO/"clis/code-verify/bin/Release/net8.0/CodeVerify.dll")],input=data,capture_output=True,encoding="utf8",check=True)
(HERE/"roslyn-output.json").write_text(run.stdout,encoding="utf8")
report=json.loads(run.stdout)
print(json.dumps(dict(files=len(files),issues=report.get("issues",[])),ensure_ascii=False))
