"""Prepare an isolated authoring repair for cloned skill icons with different frame anchors."""
import difflib
import hashlib
import json
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
REPO = HERE.parents[5]
CLIENT = ROOT / "client"
OUT = HERE / "skill-anchor"
OUT.mkdir(exist_ok=True)
SOURCE = CLIENT / "Assets/Editor/MiniwowHeroRewardSetup.cs"
original = SOURCE.read_text(encoding="utf-8-sig")
anchor = '                var target = (RectTransform)icon.transform;\n'
assert original.count(anchor) == 1
candidate = original.replace(anchor, anchor
    + '                target.anchorMin = frame.anchorMin;\n'
    + '                target.anchorMax = frame.anchorMax;\n')
method = '''    /// <summary>Repairs only cloned skill-icon anchors in the existing native reward prefab.</summary>
    /// <param name="dryRun">Whether to report the exact rectangle changes without saving.</param>
    /// <returns>The original GUID and native rectangle changes for the two cloned skill icons.</returns>
    public static object RepairSkillLayout(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string guid = AssetDatabase.AssetPathToGUID(targetPath);
        var root = PrefabUtility.LoadPrefabContents(targetPath);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true);
            var firstIcon = nodes.Single(node => node.name == "SkillIcon0");
            var firstFrame = nodes.Single(node => node.name == "SkillFrame0");
            Vector2 iconOffset = firstIcon.anchoredPosition - firstFrame.anchoredPosition;
            var changes = new JArray();
            for (int index = 1; index < 3; index++)
            {
                var icon = nodes.Single(node => node.name == "SkillIcon" + index);
                var frame = nodes.Single(node => node.name == "SkillFrame" + index);
                var shade = nodes.Single(node => node.name == "SkillShade" + index);
                if (icon.parent != frame.parent || icon.parent != shade.parent
                    || icon.GetSiblingIndex() >= shade.GetSiblingIndex())
                    throw new InvalidOperationException("Original skill icon/shade hierarchy changed: " + index);

                Vector2 position = frame.anchoredPosition + iconOffset;
                if (icon.anchorMin == frame.anchorMin && icon.anchorMax == frame.anchorMax
                    && (icon.anchoredPosition - position).sqrMagnitude < .0001f)
                    continue;

                changes.Add(new JObject
                {
                    ["name"] = icon.name,
                    ["anchorMinBefore"] = new JArray(icon.anchorMin.x, icon.anchorMin.y),
                    ["anchorMaxBefore"] = new JArray(icon.anchorMax.x, icon.anchorMax.y),
                    ["positionBefore"] = new JArray(icon.anchoredPosition.x, icon.anchoredPosition.y),
                    ["anchorMinAfter"] = new JArray(frame.anchorMin.x, frame.anchorMin.y),
                    ["anchorMaxAfter"] = new JArray(frame.anchorMax.x, frame.anchorMax.y),
                    ["positionAfter"] = new JArray(position.x, position.y)
                });

                if (!dryRun)
                {
                    icon.anchorMin = frame.anchorMin;
                    icon.anchorMax = frame.anchorMax;
                    icon.anchoredPosition = position;
                }
            }

            if (!dryRun && changes.Count > 0)
                PrefabUtility.SaveAsPrefabAsset(root, targetPath);

            return new { targetPath, guid, dryRun, changes };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

'''
insertion = '    /// <summary>Appends the source-identified hero to existing deployment, gathering and battle bindings.</summary>'
assert candidate.count(insertion) == 1
candidate = candidate.replace(insertion, method + insertion)
operation = '            else if (operation == "assets-dry-run")\n'
assert candidate.count(operation) == 1
candidate = candidate.replace(operation,
    '            else if (operation == "skill-layout-dry-run")\n'
    '                result = RepairSkillLayout(true);\n'
    '            else if (operation == "skill-layout-install")\n'
    '                result = RepairSkillLayout(false);\n' + operation)
target = OUT / "MiniwowHeroRewardSetup.cs"
target.write_text(candidate, encoding="utf-8")
relative = "examples/unitys/miniwow/client/Assets/Editor/MiniwowHeroRewardSetup.cs"
patch = "".join(difflib.unified_diff(original.splitlines(keepends=True),candidate.splitlines(keepends=True),
    fromfile="a/"+relative,tofile="b/"+relative))
(HERE / "skill-anchor.patch").write_text(patch,encoding="utf-8")

def read_rectangles(path):
    text = path.read_text(encoding="utf-8-sig")
    records = {match[2]: {"type":int(match[1]), "text":match[3]}
               for match in re.finditer(r"^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)",text,re.M|re.S)}
    objects = {key:re.search(r"^  m_Name: (.*)$",value["text"],re.M)[1]
               for key,value in records.items() if value["type"] == 1}
    rects = {}
    for key,value in records.items():
        if value["type"] != 224:
            continue
        body=value["text"]
        go=re.search(r"m_GameObject: \{fileID: (\d+)\}",body)[1]
        name=objects[go]
        if not name.startswith("Skill"):
            continue
        data={"fileId":key,"parent":re.search(r"m_Father: \{fileID: (\d+)\}",body)[1]}
        for field in ["m_AnchorMin","m_AnchorMax","m_AnchoredPosition","m_SizeDelta","m_Pivot"]:
            pair=re.search(r"^  "+field+r": \{x: ([^,]+), y: ([^}]+)\}",body,re.M)
            data[field]=[float(pair[1]),float(pair[2])]
        parent_body=records[data["parent"]]["text"]
        children=re.search(r"m_Children:\n(.*?)  m_Father:",parent_body,re.S)[1]
        ids=re.findall(r"fileID: (\d+)",children)
        data["sibling"]=ids.index(key)
        assert name not in rects
        rects[name]=data
    return rects

home=CLIENT / "Assets/Data/Widgets/Opening/UIHomeOpening.prefab"
reward=CLIENT / "Assets/Data/Widgets/Recruit/UIHeroReward.prefab"
source=read_rectangles(home)
current=read_rectangles(reward)
offset=[current["SkillIcon0"]["m_AnchoredPosition"][i]-current["SkillFrame0"]["m_AnchoredPosition"][i]
        for i in [0,1]]
geometry=[]
assert sorted(key for key in current if re.fullmatch("SkillIcon[0-9]+",key)) == ["SkillIcon0","SkillIcon1","SkillIcon2"]
for width in [1080,1200]:
    for index in [0,1,2]:
        icon=current["SkillIcon"+str(index)]
        frame=current["SkillFrame"+str(index)]
        before_x=width*icon["m_AnchorMin"][0]+icon["m_AnchoredPosition"][0]
        frame_x=width*frame["m_AnchorMin"][0]+frame["m_AnchoredPosition"][0]
        after_x=width*frame["m_AnchorMin"][0]+frame["m_AnchoredPosition"][0]+offset[0]
        assert abs(after_x-frame_x-offset[0]) < .0001
        if index:
            shade=current["SkillShade"+str(index)]
            assert icon["parent"]==frame["parent"]==shade["parent"]
            assert icon["sibling"]<shade["sibling"]
        geometry.append({"logicalWidth":width,"icon":"SkillIcon"+str(index),
                         "beforeCenterX":before_x,"expectedFrameCenterX":frame_x,
                         "afterCenterX":after_x,"sourceIconOffset":offset})
proof={"sourceRectangles":source,"actualRewardRectangles":current,"geometry":geometry,
       "scope":"Read-only serialized geometry; no YAML mutation, native import or Play operation",
       "finding":"Exactly three icons; cloned icons keep left anchor while frames use center/right anchors"}
(OUT/"diagnosis.json").write_text(json.dumps(proof,indent=2),encoding="utf-8")

files=[{"path":"Assets/Editor/MiniwowHeroRewardSetup.cs","content":candidate}]
checker=REPO/"clis/code-verify/bin/Release/net8.0/CodeVerify.dll"
for mode in [None,"architecture"]:
    request={"files":files}
    if mode:
        request["mode"]=mode
    name=mode or "roslyn"
    raw=json.dumps(request)
    (OUT/(name+"-input.json")).write_text(raw,encoding="utf-8")
    result=subprocess.run(["dotnet","--roll-forward","Major",str(checker)],
                          input=raw,capture_output=True,encoding="utf-8",check=True)
    (OUT/(name+"-output.json")).write_text(result.stdout,encoding="utf-8")
    issues=json.loads(result.stdout).get("issues",[])
    print(name,len(issues),json.dumps(issues))
    assert not issues

tree=ET.parse(HERE/"ui-request-location/OfflineUnity.csproj")
root=tree.getroot()
for group in root.findall("ItemGroup"):
    for node in list(group):
        if node.tag=="Compile":
            group.remove(node)
group=ET.SubElement(root,"ItemGroup")
count=0
for directory in [CLIENT/"Assets/Scripts",CLIENT/"Assets/Editor"]:
    for path in sorted(directory.rglob("*.cs")):
        replacement=target if path==SOURCE else path
        ET.SubElement(group,"Compile",{"Include":str(replacement.resolve())})
        count+=1
project=OUT/"OfflineUnity.csproj"
tree.write(project,encoding="utf-8",xml_declaration=True)
build=subprocess.run(["dotnet","build",str(project),"--nologo","-v:q"],
                     capture_output=True,encoding="utf-8")
(OUT/"build.log").write_text(build.stdout+build.stderr,encoding="utf-8")
print("compile",count,"exit",build.returncode)
drift=subprocess.run(["python",str(REPO/"skills/oathx/references/development/index_sources.py")],
                     capture_output=True,encoding="utf-8")
(OUT/"development-drift.txt").write_text(drift.stdout+drift.stderr,encoding="utf-8")
inputs=[SOURCE,home,reward,ROOT/"extracted-resources/fairygui/Hero/NewHeroPage.json",
        ROOT/"tools/prebattle-fidelity/build-details.py",
        CLIENT/"Library/GameCLI/MultiPartyBattle/acceptance/20261206-102555-party-activation-ui/activation138-actual-model-and-initial-star-skills.png"]
manifest={"inputs":[{"path":str(p.resolve()),"sha256":hashlib.sha256(p.read_bytes()).hexdigest()} for p in inputs],
          "patchSha256":hashlib.sha256((HERE/"skill-anchor.patch").read_bytes()).hexdigest(),
          "candidateSha256":hashlib.sha256(target.read_bytes()).hexdigest(),
          "compileFiles":count,"compileExitCode":build.returncode,"driftExitCode":drift.returncode,
          "scope":"Isolated authoring source patch and read-only geometry; no shared writes or Unity operations"}
(OUT/"manifest.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
assert build.returncode==0
