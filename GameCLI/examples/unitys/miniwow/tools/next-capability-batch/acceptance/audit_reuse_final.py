"""Prove evidence reuse against frozen manifests and reconstruct retained tracked source patches offline."""
import hashlib
import json
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[3]
FREEZE = ROOT / "client/Library/GameCLI/MultiPartyBattle"


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def manifest(name):
    path = FREEZE / name / "manifest.json"
    return path, json.loads(path.read_text(encoding="utf-8"))


def reconstruct(folder, relative):
    path, record = manifest(folder)
    git_path = "GameCLI/examples/unitys/miniwow/" + relative
    raw = subprocess.run(["git", "show", record["head"] + ":" + git_path], capture_output=True, check=True).stdout
    lines = raw.decode("utf-8-sig").splitlines(keepends=True)
    sections = (path.parent / "tracked.patch").read_text(encoding="utf-8-sig").split("diff --git ")
    part = next((section for section in sections if section.startswith("a/" + git_path + " b/")), None)
    if part:
        output = []
        position = 0
        for block in re.split(r"(?m)^@@ ", part)[1:]:
            header, body = block.split("\n", 1)
            offset = int(re.match(r"-(\d+)", header).group(1)) - 1
            output.extend(lines[position:offset])
            position = offset
            for line in body.splitlines(keepends=True):
                if not line or line.startswith("\\"):
                    continue
                if line[0] in " -":
                    assert lines[position].rstrip("\r\n") == line[1:].rstrip("\r\n")
                    position += 1
                if line[0] in " +":
                    output.append(line[1:])
        output.extend(lines[position:])
        raw = "".join(output).replace("\r\n", "\n").encode("utf-8")
    expected = next(row["sha256"] for row in record["files"] if row["path"] == relative)
    for version in [raw, raw.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")]:
        if sha(version) == expected:
            return version
    raise AssertionError("Historical reconstruction hash does not match: " + relative)


def method(raw, name):
    text = raw.decode("utf-8-sig")
    match = re.search(r"(?m)^    (?:public|private|protected|internal) [^\r\n]+\b" + re.escape(name) + r"\(", text)
    assert match, name
    start = text.index("{", match.start())
    depth = 0
    for index in range(start, len(text)):
        depth += text[index] == "{"
        depth -= text[index] == "}"
        if depth == 0:
            return text[match.start():index + 1].encode("utf-8")
    raise AssertionError(name)


final_path, final = manifest("next-capability-candidate-05")
result = {"finalManifestSha256": sha(final_path.read_bytes()), "manifestDifferences": [], "methodReuse": [],
    "limits": "Only exact files or recorded exact reconstructed method bodies are reusable. This inventory does not substitute for source review, current dynamic title/lifecycle checks or natural chapter requirements."}
last = {row["path"]: row["sha256"] for row in final["files"]}
for name in ["next-capability-early-d-01", "next-capability-candidate-02", "next-capability-candidate-03", "next-capability-candidate-04"]:
    path, data = manifest(name)
    previous = {row["path"]: row["sha256"] for row in data["files"]}
    result["manifestDifferences"].append({"from": name, "manifestSha256": sha(path.read_bytes()),
        "changed": [key for key in previous if key in last and previous[key] != last[key]],
        "added": [key for key in last if key not in previous], "removed": [key for key in previous if key not in last]})
for relative, names in {
    "client/Assets/Scripts/Systems/Recruit/RecruitSystem.cs": ["OnPresentation", "RefreshRecruit", "OnContinue", "CloseRecruit", "OnMovieFinished"],
    "client/Assets/Scripts/Systems/Recruit/RecruitEntity.cs": ["FindStep", "NextDialogue", "GetDialogue", "Execute"],
}.items():
    old = reconstruct("next-capability-early-d-01", relative)
    current = (ROOT / relative).read_bytes()
    for name in names:
        before = method(old, name)
        after = method(current, name)
        result["methodReuse"].append({"path": relative, "method": name, "historicalSourceVerifiedAgainstManifest": True,
            "beforeSha256": sha(before), "afterSha256": sha(after), "exactBodyUnchanged": before == after})
target = Path(__file__).with_name("reuse-final-candidate05.json")
target.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"path": str(target), "methods": result["methodReuse"]}, ensure_ascii=False))
