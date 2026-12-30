"""Read-only checks for trial guide source nodes, exported expressions and authored targets."""
import json
import re
from pathlib import Path

if not __debug__:
    raise RuntimeError("Use Python without -O")

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "client/Assets"


def source(table):
    return json.loads((ROOT / f"research/config-study/tables/tb{table}.json").read_bytes())


def exported(table):
    return json.loads((ASSETS / f"Data/Jsons/Excels/{table}Config.bytes").read_bytes())["data"]


def buttons(page):
    text = (ASSETS / f"Data/Widgets/{page}.prefab").read_text(encoding="utf-8")
    objects = dict(re.findall(r"^--- !u!\d+ &(-?\d+)(.*?)(?=^---|\Z)", text, re.S | re.M))
    for key, obj in objects.items():
        if "targetKey:" not in obj:
            continue
        token = re.search(r"targetKey: *(.*)", obj)[1]
        button = objects[re.search(r"m_GameObject: \{fileID: (-?\d+)", obj)[1]]
        name = re.search(r"m_Name: (.*)", button)[1]
        marker = re.search(r"finger: \{fileID: (-?\d+)", obj)[1]
        assert marker in objects and f"component: {{fileID: {key}}}" in button, (page, name)
        if page == "Manor/UIManorWorker":
            assert f"guideTarget: {{fileID: {key}}}" in text and not token and "m_Enabled: 0" in obj
            token = "Manor/ManorWorkerBagPage/list/0"
            code = (ASSETS / "Scripts/Systems/Manor/UI/UIManorWorker.cs").read_text(encoding="utf-8")
            assert f'vm.firstInRoster ? "{token}"' in code
        elif "m_Enabled: 1" not in obj:
            continue
        yield token, name


tasks = {r["TaskID"]: r for r in source("task")}
nodes = {r["ID"]: r for r in source("guidetask")}
local_tasks, guides = exported("Task"), exported("TaskGuide")
bindings = [item for page in ("Home/UIHome", "Statue/UIStatue", "Hero/UIHero", "Manor/UIManor",
                              "Manor/UIManorWorker") for item in buttons(page)]
assert tasks[80011]["JumpType"] == local_tasks["80011"]["GuideID"] == 0
assert exported("TaskChapter")["113"]["NextChapterID"] == 0
assert [row["ID"]["name"] for row in source("manorfunction") if row["Position"]] == ["Hunt", "Worker"]
for task, root, expected in [
    (90050, 9010001, ["OpenClick", "Enter", "Upgrade", "Promote"]),
    (90065, 9002001, ["OpenClick", "TabIcon"]),
    (90081, 9015001, ["OpenClick", "Wait(1.2)", "bagBtn", "ChooseClick", "upgradeBtn"]),
]:
    assert tasks[task]["JumpType"] == local_tasks[str(task)]["GuideID"] == root
    for index, name in enumerate(["ShowMain()", *expected]):
        n = root + index
        src, dst = nodes[n], guides[str(n)]
        assert src["GuideType"]["name"] == "Weak" and dst["TaskGuideType"] == 2, n
        assert not src["NeedSave"] and not dst["NeedSave"]
        assert src["FNextID"] == dst["FailureNextID"] == 0
        assert src["NextID"] == dst["NextID"] == (n + 1 if index < len(expected) else -1)
        args = src["ActionParam"]
        if src["Action"] == "GuideFinger":
            assert [button for token, button in bindings if token == args[0]] == [name], (n, args)
            expr = f'GuideFinger("{args[0]}")'
        else:
            expr = src["Action"] + "(" + ",".join(args) + ")"
            assert expr == name
        assert dst["ActionExpression"] == expr, n
        print(task, n, expr, name)
