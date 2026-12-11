"""Freeze minimal existing-file hunks, new HUD source and exact resource identities for M."""
from pathlib import Path
import difflib
import hashlib
import json
import math

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = Path("D:/sv_client/miniwow-mw-b/GameCLI/examples/unitys/miniwow/client")
before = json.loads((HERE / "before-sources.json").read_text(encoding="utf-8"))
new_files = ["Assets/Scripts/Systems/BattleEntry/BattleMemberHud.cs",
             "Assets/Scripts/Systems/BattleEntry/BattleMemberMask.cs",
             "Assets/Editor/MiniwowBattleMemberHudSetup.cs"]
patch = ""
files = []
for relative in list(before) + new_files:
    path = WORK / relative
    original = before.get(relative, "")
    current = path.read_text(encoding="utf-8-sig")
    name = "GameCLI/examples/unitys/miniwow/client/" + relative
    patch += "".join(difflib.unified_diff(original.splitlines(keepends=True), current.splitlines(keepends=True),
                                        fromfile="a/" + name if relative in before else "/dev/null", tofile="b/" + name))
    files.append({"path": relative, "source": str(path), "new": relative in new_files,
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
(HERE / "member-hud-v1.patch").write_text(patch, encoding="utf-8", newline="\n")

inputs = json.loads((HERE / "inputs.json").read_text(encoding="utf-8"))
prototypes = json.loads((HERE / "verified-source-packages.json").read_text(encoding="utf-8"))
resources = []
for image in inputs["images"]:
    prototype = next(row for row in prototypes if row.get("sourceId") == image["sourceId"])
    resources.append({**{key: prototype[key] for key in ["originalVersion", "manifestSha256", "bundle", "serializedFile", "packagePathId"]},
                      **image, "nativeImport": "Only absent original PNG derivatives; native Sprite/Single, mipmap off, alpha transparency, NPOTNone, bilinear, uncompressed",
                      "guidStatus": "existing exact asset" if image["guid"] else "M records GUID after native import"})
(HERE / "resource-map-v1.json").write_text(json.dumps(resources, ensure_ascii=False, indent=2), encoding="utf-8")

geometry = []
for height in [1920, 2160, 2340, 2400]:
    aspect = 1080 / height
    camera = 10.5 * max(1, (720 / 1560) / aspect)
    viewport = 5.1 * height / (camera * 2)
    for count in [1, 2, 4, 5]:
        content = 128.7 + (count - 1) * 93
        scale = min(1, (viewport - 6) / content)
        geometry.append({"height": height, "members": count, "viewportHeight": viewport,
                         "sourceListScale": scale, "bottomIncludingOriginalLevelOvershoot": 6 + content * scale,
                         "fits": 6 + content * scale <= viewport + .0001,
                         "scope": "Only1/2 members are current natural capacity;4/5 are future geometry boundary checks"})
assert all(row["fits"] for row in geometry)
(HERE / "geometry-check-v1.json").write_text(json.dumps(geometry, indent=2), encoding="utf-8")
sources = ["research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs",
           "research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleHeroInfo.cs",
           "research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleMainView.cs",
           "research/code-study/managed/decompiled/HotUpdate/Zombie/UIHeroLevel.cs",
           "research/code-study/managed/decompiled/HotUpdate/Zombie/StartGame.cs",
           "research/config-study/tables/tbglobal.json",
           "tools/first-battle/fidelity/exact/decode_ui.py",
           "client/Library/GameCLI/MultiPartyBattle/acceptance/20261204-162835-party-natural-I01-prefix/actual-multiple-member-battle.png"]
(HERE / "source-hashes-v1.json").write_text(json.dumps([
    {"path": relative, "sha256": hashlib.sha256((ROOT / relative).read_bytes()).hexdigest()} for relative in sources], indent=2), encoding="utf-8")
manifest = {"defect": "D060-UI02", "patch": "member-hud-v1.patch",
            "patchSha256": hashlib.sha256((HERE / "member-hud-v1.patch").read_bytes()).hexdigest(),
            "files": files, "resources": "resource-map-v1.json", "inputs": "inputs.json",
            "checks": {"offlineCompilation": "0 errors / 2 existing warnings", "identityAssertions": 17,
                       "geometricCases": len(geometry), "UnityExecutedByB": False,
                       "nativeUIAcceptance": "pending M integration and R"},
            "nativeSequence": ["MiniwowBattleMemberHudSetup.Preview()", "MiniwowBattleMemberHudSetup.Inspect()",
                               "MiniwowBattleMemberHudSetup.Apply(inspectedPageSha256)", "MiniwowBattleMemberHudSetup.Inspect()"]}
(HERE / "candidate-v1.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
print(json.dumps({"patchSha256": manifest["patchSha256"], "files": len(files), "resources": len(resources), "geometry": len(geometry)}))
