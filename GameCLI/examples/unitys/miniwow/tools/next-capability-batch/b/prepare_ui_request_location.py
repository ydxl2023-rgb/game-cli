"""Prepare a declaration-only patch without modifying the shared Unity project."""
import difflib
import hashlib
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[5]
CLIENT = REPO / "examples/unitys/miniwow/client"
OUT = HERE / "ui-request-location"
OUT.mkdir(exist_ok=True)

drift = subprocess.run(
    ["python", str(REPO / "skills/oathx/references/development/index_sources.py")],
    cwd=REPO, capture_output=True, encoding="utf-8")
(OUT / "development-drift.txt").write_text(drift.stdout + drift.stderr, encoding="utf-8")

paths = ["Assets/Scripts/Systems/Recruit/UI/UIRecruit.cs",
         "Assets/Scripts/Systems/Recruit/UI/UIHeroReward.cs"]
original = [(CLIENT / path).read_text(encoding="utf-8") for path in paths]
declaration = original[1].split("/// <summary>Acknowledges only the displayed committed activation reward.</summary>", 1)
assert len(declaration) == 2
block, suffix = declaration[1].split("/// <summary>Displays the source obtained-hero page", 1)
block = "/// <summary>Acknowledges only the displayed committed activation reward.</summary>" + block
assert block.count("public sealed class ReqHeroRewardClose") == 1
anchor = "/// <summary>Projects dialogue and plays the recovered recruitment video.</summary>"
assert original[0].count(anchor) == 1
candidate = [original[0].replace(anchor, block + anchor),
             declaration[0] + "/// <summary>Displays the source obtained-hero page" + suffix]

def sha(data):
    return hashlib.sha256(data).hexdigest()

patch = ""
files = []
manifest = []
for path, old, new in zip(paths, original, candidate):
    target = OUT / Path(path).name
    with target.open("w", encoding="utf-8", newline="") as stream:
        stream.write(new)
    relative = "examples/unitys/miniwow/client/" + path
    patch += "".join(difflib.unified_diff(old.splitlines(keepends=True), new.splitlines(keepends=True),
                                         fromfile="a/" + relative, tofile="b/" + relative))
    files.append({"path": path, "content": new})
    manifest.append({"path": relative, "baseSha256": sha((CLIENT / path).read_bytes()),
                     "candidateSha256": sha(target.read_bytes())})

patch_path = HERE / "ui-request-location.patch"
patch_path.write_text(patch, encoding="utf-8", newline="")
checker = REPO / "clis/code-verify/bin/Release/net8.0/CodeVerify.dll"
for mode in [None, "architecture"]:
    data = {"files": files}
    if mode:
        data["mode"] = mode
    name = mode or "roslyn"
    raw = json.dumps(data)
    (OUT / (name + "-input.json")).write_text(raw, encoding="utf-8")
    result = subprocess.run(["dotnet", "--roll-forward", "Major", str(checker)],
                            input=raw, capture_output=True, encoding="utf-8", check=True)
    (OUT / (name + "-output.json")).write_text(result.stdout, encoding="utf-8")
    report = json.loads(result.stdout)
    print(name, "issues", len(report.get("issues", [])))
    assert not report.get("issues", [])

tree = ET.parse(HERE / "compile-check/OfflineUnity.skeleton.csproj")
root = tree.getroot()
for group in root.findall("ItemGroup"):
    for node in list(group):
        if node.tag == "Compile":
            group.remove(node)
group = ET.SubElement(root, "ItemGroup")
count = 0
for directory in [CLIENT / "Assets/Scripts", CLIENT / "Assets/Editor"]:
    for source in sorted(directory.rglob("*.cs")):
        relative = source.relative_to(CLIENT).as_posix()
        replacement = OUT / source.name if relative in paths else source
        ET.SubElement(group, "Compile", {"Include": replacement.as_posix()})
        count += 1
project = OUT / "OfflineUnity.csproj"
tree.write(project, encoding="utf-8", xml_declaration=True)
build_env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en-US")
build = subprocess.run(["dotnet", "build", str(project), "--nologo", "-v:q"],
                       cwd=REPO, env=build_env, capture_output=True, encoding="utf-8")
(OUT / "build.log").write_text(build.stdout + build.stderr, encoding="utf-8")
print("compile", count, "files", "exit", build.returncode)
print((build.stdout + build.stderr)[-3000:])
report = {"files": manifest, "patchSha256": sha(patch_path.read_bytes()),
          "compileFiles": count, "compileExitCode": build.returncode,
          "developmentDriftExitCode": drift.returncode,
          "scope": "Declaration-only move; no shared project writes or Unity operations."}
(OUT / "manifest.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
assert build.returncode == 0
