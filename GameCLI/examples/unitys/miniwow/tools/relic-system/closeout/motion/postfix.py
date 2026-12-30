"""Recheck the fixed linked map directly from the recorded event targets and isolated ledger."""
from motion import root, read, here, project
from itertools import groupby
import json
import re

if not __debug__:
    raise RuntimeError("Run with assertions")
entry, = root.glob("window-20261230-152550-*")
exit_run, = root.glob("window-20261230-152637-*")
groups = [list(rows) for _,rows in groupby(read(entry/"guide.json"), key=lambda s:s["mask"])]
assert [g[0]["target"] for g in groups] == ["OpenClick","Relic","Tab0","Map0","OneExploreBtn"]
clicks = [read(f) for f in entry.glob("click-*.json")]
for samples in groups:
    first = samples[0]
    last = samples[-1]
    expected = first["target"]
    assert all(row["active"] and row["x"] == row["fx"] and row["y"] == row["fy"] for row in samples)
    assert all(row["blocked"] == (row["time"] < row["ready"]) or abs(row["time"]-row["ready"]) < .0001 for row in samples)
    assert abs(first["ready"] - first["time"] - .2) < .03
    assert first["hit"] == "TaskGuideMask"
    clicked, = [c for c in clicks if c["masks"] == 1 and c["button"] == expected]
    assert clicked["handler"] == expected and clicked["accepted"] and clicked["dispatched"]
    assert last["hit"] == clicked["hit"] == ("Icon" if expected == "Map0" else expected)
    print(expected, len(samples), sum(row["blocked"] for row in samples), last["hit"], clicked["handler"])
locked, = [r for r in map(read, exit_run.glob("click-*.json")) if r["name"] == "Map1"]
assert locked["accepted"] and locked["dispatched"] and locked["handler"] == locked["hit"] == "Map1"
a,b = [json.loads(read(exit_run / f"ledger-{n}.json")["home.homeentity.village"]) for n in (2,5)]
for key in ("items", "relicDraw", "receipts", "growthTrial", "daily"):
    assert a[key] == b[key], key
print("Map1 click left inventory, draw state, receipts, trial and daily unchanged")
mat = project/"client/Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat.meta"
guid = re.search(r"guid: (\w+)",mat.read_text())[1]
prefab = (project/"client/Assets/Data/Widgets/Relic/UIRelicDraw.prefab").read_text(encoding="utf-8")
block = prefab.split("  mapArtwork:\n")[1].split("  lockedMapMaterial:")[0]
refs = re.findall(r"fileID: (-?\d+)", block)
assert len(set(refs)) == len(refs) == 8 and "0" not in refs
assert re.search("  lockedMapMaterial: .*guid: "+guid, prefab)
print("Map bindings",refs, guid)
objects = {}
for doc in prefab.split("\n--- !u!")[1:]:
    key = doc.split("\n",1)[0].split("&")[1]
    objects[key] = doc


def owner(node):
    return re.search(r"m_GameObject: \{fileID: (-?\d+)\}", objects[node])[1]


def label(node):
    return re.search(r"  m_Name: (.*)", objects[node])[1]


hierarchy = []
for value in refs:
    obj = owner(value)
    rectangle = re.search(r"- component: \{fileID: (-?\d+)\}", objects[obj])[1]
    parent = re.search(r"m_Father: \{fileID: (-?\d+)\}", objects[rectangle])[1]
    hierarchy.append((label(owner(parent)), label(obj)))
assert hierarchy == [(area,part) for area in ("Map0","Map1") for part in ("Icon","n10","n12","Name")]
print("Map artwork", hierarchy)
