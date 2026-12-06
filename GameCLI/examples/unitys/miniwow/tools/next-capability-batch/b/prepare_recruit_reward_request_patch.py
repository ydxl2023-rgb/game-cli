"""Move and rename only the new Recruit reward acknowledgement request in isolated candidates."""
import difflib
import hashlib
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

HERE=Path(__file__).resolve().parent
REPO=HERE.parents[5]
CLIENT=REPO/"examples/unitys/miniwow/client"
OUT=HERE/"recruit-reward-request"
OUT.mkdir(exist_ok=True)
paths=["Assets/Scripts/Systems/Recruit/UI/UIRecruit.cs",
       "Assets/Scripts/Systems/Recruit/UI/UIHeroReward.cs",
       "Assets/Scripts/Systems/Recruit/RecruitSystem.cs"]
original=[(CLIENT/path).read_text(encoding="utf-8-sig") for path in paths]
old_name="ReqHeroRewardClose"
new_name="ReqRecruitCloseHeroReward"
start="/// <summary>Acknowledges only the displayed committed activation reward.</summary>"
end="/// <summary>Displays the source obtained-hero page independently of the initial rescue story.</summary>"
prefix,tail=original[1].split(start,1)
declaration,suffix=tail.split(end,1)
old_block=start+declaration
new_block=old_block.replace(old_name,new_name)
anchor="/// <summary>Projects dialogue and plays the recovered recruitment video.</summary>"
assert original[0].count(anchor)==1
candidate=[original[0].replace(anchor,new_block+anchor),
           (prefix+end+suffix).replace(old_name,new_name),
           original[2].replace(old_name,new_name)]
assert candidate[0].replace(new_block,"")==original[0]
assert candidate[1].replace(new_name,old_name).replace(end,old_block+end)==original[1]
assert candidate[2].replace(new_name,old_name)==original[2]
assert sum(text.count(old_name) for text in original)==4
assert sum(text.count(new_name) for text in candidate)==4
assert not any(old_name in text for text in candidate)
manifest={"oldType":old_name,"newType":new_name,"files":[],
          "equivalenceProof":{"declaration":"Only name changes; exact original comments/properties/base class retained",
              "send":"Same Acknowledge method, fresh request, taskId/itemId payload and source widget",
              "subscribe":"Same OnHeroRewardClose method and same synchronous event path",
              "handlerBody":"Byte-for-byte text unchanged after reversing the type-name replacement",
              "save":"No event instance/type persisted; pending reward receipt schema unchanged",
              "legacyCall":"All historical Call requests untouched"},
          "supersedes":"ui-request-location.patch; use this combined move+rename patch on the recorded current base"}
patch=""
files=[]
for path,old,new in zip(paths,original,candidate):
    target=OUT/Path(path).name
    target.write_text(new,encoding="utf-8")
    relative="examples/unitys/miniwow/client/"+path
    patch+="".join(difflib.unified_diff(old.splitlines(keepends=True),new.splitlines(keepends=True),
                                       fromfile="a/"+relative,tofile="b/"+relative))
    files.append({"path":path,"content":new})
    manifest["files"].append({"path":relative,"baseSha256":hashlib.sha256((CLIENT/path).read_bytes()).hexdigest(),
                              "candidateSha256":hashlib.sha256(target.read_bytes()).hexdigest()})
patch_path=HERE/"recruit-reward-request.patch"
patch_path.write_text(patch,encoding="utf-8")
manifest["patchSha256"]=hashlib.sha256(patch_path.read_bytes()).hexdigest()

checker=REPO/"clis/code-verify/bin/Release/net8.0/CodeVerify.dll"
for mode in [None,"architecture"]:
    request={"files":files}
    if mode:
        request["mode"]=mode
    name=mode or "roslyn"
    raw=json.dumps(request)
    (OUT/(name+"-input.json")).write_text(raw,encoding="utf-8")
    result=subprocess.run(["dotnet","--roll-forward","Major",str(checker)],input=raw,
                          capture_output=True,encoding="utf-8",check=True)
    (OUT/(name+"-output.json")).write_text(result.stdout,encoding="utf-8")
    issues=json.loads(result.stdout).get("issues",[])
    print(name,len(issues),json.dumps(issues))
    assert not issues
tree=ET.parse(HERE/"skill-anchor/OfflineUnity.csproj")
root=tree.getroot()
for group in root.findall("ItemGroup"):
    for node in list(group):
        if node.tag=="Compile":
            group.remove(node)
group=ET.SubElement(root,"ItemGroup")
count=0
for directory in [CLIENT/"Assets/Scripts",CLIENT/"Assets/Editor"]:
    for source in sorted(directory.rglob("*.cs")):
        relative=source.relative_to(CLIENT).as_posix()
        replacement=OUT/source.name if relative in paths else source
        ET.SubElement(group,"Compile",{"Include":str(replacement.resolve())})
        count+=1
project=OUT/"OfflineUnity.csproj"
tree.write(project,encoding="utf-8",xml_declaration=True)
build=subprocess.run(["dotnet","build",str(project),"--nologo","-v:q"],
                     env=dict(os.environ,DOTNET_CLI_UI_LANGUAGE="en-US"),
                     capture_output=True,encoding="utf-8")
(OUT/"build.log").write_text(build.stdout+build.stderr,encoding="utf-8")
manifest["compileFiles"]=count
manifest["compileExitCode"]=build.returncode
(OUT/"manifest.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
print("compile",count,"exit",build.returncode,"patch",manifest["patchSha256"])
assert build.returncode==0
