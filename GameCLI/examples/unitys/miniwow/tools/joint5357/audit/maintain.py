"""Read-only MW-057 audit, based on MW-030. Requires Python 3.10+, Node and the project DB connector."""
import argparse
import csv
import hashlib
import json
import os
import runpy
import shutil
import subprocess
import tempfile
from collections import Counter, defaultdict
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path

if not __debug__:
    raise RuntimeError("Do not disable audit assertions")

here = Path(__file__).resolve().parent
root = here.parents[2]
os.chdir(root)
parser = argparse.ArgumentParser()
parser.add_argument("--snapshot", help="New directory name beneath audit/, default is disposable current/")
args = parser.parse_args()
if args.snapshot and (Path(args.snapshot).name != args.snapshot or args.snapshot in (".", "..")):
    parser.error("Expected a new directory name")
out = here / (args.snapshot or "current")
if args.snapshot and out.exists():
    parser.error("Snapshot already exists")
engine = Path("tools/mainline-dependency-audit")
# Keep both historical CSV and the legacy current/ output untouched. The old script
# locates its connector relative to __file__ and changes the working directory.
with tempfile.TemporaryDirectory(dir="tools", prefix=".mw030-") as folder:
    scratch = Path(folder).resolve()
    shutil.copyfile(engine / "snapshot.mjs", scratch / "snapshot.mjs")
    # Run the historical audit unchanged except for the chapter chain and
    # rollout annotations. Require a unique match for every migration.
    core = (engine / "audit.py").read_text(encoding="utf8")
    for before, after in [
        ("n+1 if n<113 else 0", "n+1 if n<114 else 0"),
        ("'未派发' if n==114", "'末章，实测见本批' if n==114"),
        ("'末章未派发' if main[i][0]==114", "'本批末章联验' if main[i][0]==114"),
        ("末章未实点", "末章另核本批实点"),
        ("64227 实点待验", "64227 另核本批实点"),
    ]:
        assert core.count(before) == 1, before
        core = core.replace(before, after)
    (scratch / "audit.py").write_text(core, encoding="utf8")
    with redirect_stdout(StringIO()):
        legacy = runpy.run_path(str(scratch / "audit.py"))
    generated = scratch / "current"
    tables = {p.stem: list(csv.DictReader(p.open(encoding="utf-8-sig", newline="")))
              for p in generated.glob("*.csv")}

db, main, daily, trial, side = (legacy[k] for k in ("db", "main", "daily", "trial", "side"))
local, source = legacy["local"], legacy["source"]
inputs = legacy["inputs"]
read, rows, tb, cfg = (legacy[k] for k in ("read", "rows", "tb", "cfg"))
closure, jobs, walk = (legacy[k] for k in ("closure", "jobs", "walk"))
join = legacy["cat"]
for p in (engine / "audit.py", engine / "snapshot.mjs", here / "maintain.py", here / "coverage057.py", Path("tools/mw080/check_business.py"), Path("tools/joint83030/audit/recheck.py")):
    read(Path(p).resolve().relative_to(root).as_posix())
assert not any(not x["exists"] for x in legacy["files"])
assert len(source) == len(tb("task")) == 1397
assert len(main) == 754 and len(side) == 6
assert len(set(main) | set(daily) | set(trial) | set(side)) == 856
assert len(legacy["conditions"]) == 43
from coverage057 import verify_chapters, build_matrix, proof_files
verify_chapters(legacy)
assert not ({x["task"] for x in legacy["refs"]} - source.keys())
proof = {
    "MW-079": "relic-system/closeout/ACCEPTANCE-C1.md",
    "MW-080": "mw080/ACCEPTANCE-R1.md",
    "MW-037": "joint3740/ACCEPTANCE-R1.md",
    "MW-040": "joint3740/ACCEPTANCE-R1.md",
    "MW-042": "joint4282/ACCEPTANCE-R1.md",
    "MW-082": "joint4282/ACCEPTANCE-R1.md",
}
proof.update(proof_files)
for ticket, path in proof.items():
    assert db[ticket]["status"] == "done" and db[ticket]["completion_evidence"], ticket
    read("tools/" + path)
for file, token in {
    "Home/HomeVillageEntity.Relic": "next.ObserveDaily(ETaskConditionType.RelicDrawTimes, amount: count)",
    "Home/HomeVillageEntity.GrowthTrial": "CountOwned(relicLevel, row.Param1)",
    "Home/HomeVillageEntity.Arena": "SettleArena(",
    "Home/HomeVillageEntity.ManorPlunder": "DeliverManor(",
    "Recruit/RecruitEntity.Dynamic": "RecordCallTaskProgress(",
}.items():
    assert token in read("client/Assets/Scripts/Systems/" + file + ".cs"), file

# Reuse MW-082's exact code, tables, artwork and historical receipts only after
# checking the frozen input fingerprints. Refuse to silently apply stale results.
matrix = "joint4282/matrix/"
for record in rows(matrix + "inputs"):
    path = record["path"]
    digest = hashlib.sha256(Path(path).read_bytes()).hexdigest()
    if digest != record["sha256"]:
        from coverage057 import verify_change
        verify_change(path, record["sha256"], digest, tables)
    inputs[path] = digest
receipts = {int(r["task"]): r for r in rows(matrix + "tasks")}
assert list(receipts) == list(main)
grants = defaultdict(list)
for r in rows(matrix + "grants"):
    grants[int(r["task"])].append(dict(Id=int(r["item"]), Num=int(r["amount"])))
assert sum(map(len, grants.values())) == 806
for i in main:
    assert grants[i] == local[i]["Rewards"], i
consumers = {int(r["item"]): r for r in rows(matrix + "consumers")}
assert len(consumers) == 39 and len({g["Id"] for values in grants.values() for g in values}) == 34
assert all(g["Id"] in consumers for values in grants.values() for g in values)
assert consumers[190004]["qty113"] == "21" and consumers[190003]["qty113"] == "50"
for row in tables["items"]:
    row["legacyIndirectInputs"] = row.pop("indirectInputs")
    c = consumers.get(int(row["id"]), {})
    if c:
        assert int(c["total"]) == int(row["mainSum"]), row["id"]
        row["outputs"], row["inputs"] = c["sources"], c["costs"]
    for k in ("source", "storage", "action", "client", "proof", "scope", "qty113", "qty114"):
        row[k] = c.get(k, "")
for k in consumers:
    assert any(int(row["id"]) == k for row in tables["items"]), k

# Preserve repeated membership across pools/days/activities as separate edges.
entries = []
def record(kind, key, ids):
    for pos, i in enumerate(ids, 1):
        assert i in source, (kind, key, i)
        entries.append(dict(kind=kind, key=key, position=pos, task=i, included=i in positions))

positions = {int(x["id"]): x for x in tables["tasks"]}
for x in tb("chaptertask"):
    record("tbchaptertask", x["ID"], x["TaskId"])
for x in tb("dailytask"):
    record("tbdailytask", x["ID"], x["TaskId"])
for x in tb("taskorientedactivity"):
    for day, field in x["TaskField"].items():
        record("tbtaskorientedactivity", f"{x['ID']}/{day}", field["List"])
for x in tb("taskunlock"):
    record("tbtaskunlock", x["ID"], [x["TaskId"]])
assert {x["task"] for x in entries if x["included"]} == positions.keys()
tables["entries"] = entries
cap = {int(x["task_id"]): x for x in rows("development-tasks/chapter-task-capabilities")}
assert list(cap) == list(main)
batches = ["MW-054", "MW-078", "MW-055", "MW-056", "MW-052", "MW-057"]
assert [i for t in batches for i in db[t]["original_task_ids"]] == list(main)
batch = {i: t for t in batches for i in db[t]["original_task_ids"]}
for i, (n, pos) in main.items():
    old = cap[i]
    assert (int(old["chapter"]), int(old["position"]), old["condition"]) == (n, pos, positions[i]["condition"])
    assert db[batch[i]]["definition"]["acceptance"]
    assert receipts[i]["condition"] == old["condition"]
assert {i for i in main if batch[i] == "MW-057"} == set(range(64221, 64228))

def summarize(field):
    groups = defaultdict(list)
    for i in main:
        groups[cap[i][field]].append(i)
    for name, ids in groups.items():
        i = ids[0]
        evidence = positions[i]["evidence"]
        if main[i][0] < 114:
            assert str(i) in read("tools/" + evidence.split("#")[0]), (i, evidence)
        yield dict(name=name, first=i, chapter=main[i][0], position=main[i][1], count=len(ids),
                   batches=list(dict.fromkeys(batch[j] for j in ids)),
                   systems=sorted({positions[j]["system"] for j in ids}),
                   evidence=evidence, history=receipts[i]["history"],
                   chapter114=[j for j in ids if main[j][0] == 114])

groups = list(summarize("capability_group"))
conditions = list(summarize("condition"))
assert len(groups) == 15 and len(conditions) == 43

ticketrefs = defaultdict(set)
for key, t in db.items():
    for i in t["original_task_ids"]:
        ticketrefs[i].add(key)
    assert t["depends_on"] == t["definition"]["dependsOn"]
    assert t["original_task_ids"] == t["definition"]["originalTaskIds"]
    closure(key)
order = {i: k for k, i in enumerate(positions)}
for t in tables["tickets"]:
    key = t["id"]
    record_db = db[key]
    ids = sorted(set(record_db["original_task_ids"]) & positions.keys(), key=order.get)
    t.update(kind=record_db["definition"].get("workKind", "early"), first=ids[0] if ids else "",
             originalTasks=join(record_db["original_task_ids"]), recursive=join(sorted(closure(key)-{key})),
             scope=record_db["definition"]["scope"], proof=proof.get(key, ""))
queue = dict(head=subprocess.check_output(["git","rev-parse","HEAD"], text=True).strip(),
             groups=groups, conditionFirstAppearances=conditions, batches=[
                 dict(ticket=t, count=len(db[t]["original_task_ids"]), status=db[t]["status"],
                      dependencies=db[t]["depends_on"], acceptance=db[t]["definition"]["acceptance"],
                      evidence=db[t]["completion_evidence"], scope=db[t]["definition"]["scope"])
                 for t in batches])

# System relationships describe potential branches. Keep these separate from
# PostgreSQL's mandatory predecessor graph and from actual in-game unlocks.
families = {
    "S01":[1009], "S02":[1010], "S03":[1011,1028], "S06":[1030],
    "S07":[1014,1029,1042], "S08":[1013], "S09":[1005,1006,1008,1015,1016,1017,1084],
    "S10":[1048], "S11":[1040], "S12":[1021], "S13":[1023],
    "S14":[1058,1022], "S15":[1058,1074], "S16":[1058], "S17":[1058],
    "S18":[1019], "S19":[1018], "S20":[1026], "S21":[1043], "S24":[1041],
    "S26":[1024], "S27":[1076], "S28":[1077], "S40":[1079]
}
for row in tables["unlocks"]:
    row["candidateSystems"] = join(s for s, ids in families.items() if int(row["id"]) in ids)
assert {k for ids in families.values() for k in ids} <= {int(v["id"]) for v in tables["unlocks"]}
verified = {
    "S13": ["MW-042"], "S18":["MW-037","MW-079","MW-080"], "S20":["MW-040","MW-079","MW-080"],
    "S25":["MW-082"], "S26":["MW-079"], "S53":["MW-080"]
}
for row in tables["systems"]:
    s = row["system"]
    row["features"] = join(families.get(s, []))
    row["latestProof"] = join(dict.fromkeys(proof[t] for t in verified.get(s, [])))
    if s == "S26":
        row["role"] = "每日与试炼的藏品生产方，支线只提供接口"
    elif s == "S53":
        row["role"] = "9004003 无目标退出，未要求据点战"
roles = {r["system"]:r["role"] for r in tables["systems"]}
# Alternative supply/consumption paths. A configured input may be a threshold
# or an activation definition, not necessarily an inventory debit.
catalog = {
    "S03":"ExploreArea ExploreDispatchEvent ExploreLevel",
    "S04":"HomeBuildingCost HomeBuildingGoods HomeSettlement",
    "S05":"FightRule", "S06":"HeroGrowth HeroLevel RecruitCallSetting RecruitResult RecruitStep",
    "S07":"ExploreHornSetting ExploreRandomEvent ExploreSearch",
    "S08":"ShopGoods ShopSetting",
    "S09":"BlacksmithCost BlacksmithEnhance BlacksmithRecipe", "S10":"IdleProduction",
    "S11":"TowerFloor TowerSetting", "S12":"StatuePart Totem TowerItem",
    "S13":"ArenaHistoryReward ArenaRankReward ArenaSetting ArenaShop",
    "S14":"ManorAura ManorGlobal ManorLevel ManorResource ManorWorker ManorWorkerQuality",
    "S15":"MysticRealmGlobal MysticRealmResource", "S16":"ManorCampaign",
    "S18":"DailyStage", "S20":"GrowthTrialProgress", "S22":"HomeOpening",
    "S26":"RelicCraft RelicLevel RelicPool RelicSetting"
}
resourceSystem = {name:s for s, names in catalog.items() for name in names.split()}
resourceEdges = []
for item in tables["items"]:
    for field in ("outputs", "inputs"):
        related = set()
        for sourceField in filter(None, item[field].split("|")):
            s = resourceSystem[sourceField.split(".")[0]]
            related.add(s)
            resourceEdges.append(dict(item=item["id"], direction=field, field=sourceField, system=s,
                                      tickets=join(t for t in jobs(s) if t not in {"MW-053","MW-057","MW-087"})))
        item[field + "Systems"] = join(sorted(related))
tables["resource-edges"] = resourceEdges
assert any(r["item"] == "190004" and r["field"] == "RelicPool.TicketID" for r in resourceEdges)
# Include the post-MW079 relic exchange and refund paths in upstream traversal.
# Returning an item never establishes a source of initial supply.
for table, outputs, costs in (("RelicPool","MaterialIDs","TicketID"), ("RelicLevel","RefundIDs","CostIDs")):
    for data in cfg(table).values():
        cost = data[costs]
        for product in data[outputs]:
            legacy["links"][product].update(k for k in (cost if isinstance(cost,list) else [cost]) if k > 0)
for row in tables["items"]:
    row["indirectInputs"] = legacy["upstream"](int(row["id"]))
assert "190004" in next(r for r in tables["items"] if r["id"] == "190003")["indirectInputs"].split("|")
for row in tables["systems"]:
    for relation in ("inputs", "outputs"):
        row[relation] = join(sorted({int(r["item"]) for r in resourceEdges
                                     if r["system"] == row["system"] and r["direction"] == relation}))
for row in tables["features"]:
    s = row["feature"][:3]
    row["role"] = roles[s]
    for field in ("local","target","report","acceptance"):
        row["historical_" + field] = row.pop(field)
    row["latestProof"] = join(dict.fromkeys(proof[t] for t in verified.get(s, [])))
    if s in ("S18","S20","S26"):
        row["audit"] = "活动及藏品按最新证明限定范围，150002 派发归 MW-081"
    if s == "S53":
        row["audit"] = roles[s]
    if s == "S22" and row["feature"] == "S22-07":
        row["audit"] = "支线派发及触发奖励归 MW-081"
    if s == "S13":
        row["audit"] = "MW-042 真实周界已核，64226 归 MW-053"
    if row["feature"] in ("S12-03","S14-06"):
        row["audit"] = "70044/83035 非必需补给，参见 MW-082"
        row["latestProof"] = proof["MW-082"]

for row in tables["guides"]:
    node = int(row["node"])
    row["save"] = legacy["rawguide"][node]["NeedSave"]
    row["navigation"] = "9004003 缺目标后正常退出" if node == 9004003 else ""
    row["gapOwner"] = "MW-081" if int(row["task"]) == 150005 and int(row["success"]) == 1028008 else ""

dailyProof = {}
for line in read("tools/joint3740/daily/README.md").splitlines():
    if line.startswith("|800"):
        key, pool, condition, guide, action, outcome = line.strip("|").split("|")
        assert int(guide) == local[int(key)]["GuideID"]
        dailyProof[int(key)] = action, outcome
trialProof = {int(r["taskID"]): r for r in rows("joint3740/growth/matrix")}
assert dailyProof.keys() == daily.keys() and trialProof.keys() == trial.keys()
openByTask = defaultdict(list)
for feature in tb("featureunlock"):
    for c in feature["UnlockNeedCondition"]:
        if c["Type"]["name"] == "ChapterTask":
            openByTask[c["Value"]].append(feature["ID"]["value"])
for i, row in positions.items():
    systems = row["system"].split("|")
    ids = set(ticketrefs[i])
    links = set()
    for s in systems:
        links.update(jobs(s))
    links.difference_update({"MW-053","MW-057","MW-087"})
    if i in main:
        links.add(batch[i])
    if i in daily:
        links.add("MW-037")
    if i in trial:
        links.add("MW-040")
    if i in side:
        links.add("MW-081")
        row["risk"] = "支线未签，1028008 断点" if i == 150005 else "支线未签"
        row["basis"] = row["entry"]
        row["restore"] = "待 MW-081 派发及触发奖励事务"
    if i in (64224,64225,64226):
        links.add("MW-053")
    if i in db["MW-080"]["original_task_ids"]:
        links.add("MW-080")
        if row["risk"] == "导航冲突":
            row["risk"] = "保留原链，缺目标退出，手动操作"
    if i in daily or i in trial:
        row["restore"] = "daily / 周期与永久收据" if i in daily else "growthTrial / 分组与阶段收据"
        if i in daily:
            row["basis"] = dailyProof[i][0]
        else:
            r = trialProof[i]
            assert row["condition"] == r["condition"] and row["target"] == r["finish"]
            row["basis"] = r["requiredProducer"]
        row["evidence"] = proof["MW-037"]
        if "S26" in systems:
            row["consumer"] = "TryDrawRelic → ObserveDaily" if i in daily else "ObserveRelicTrial → CountOwned"
            row["risk"] = "功能 1024 与开服日门槛"
    if i == 61431:
        row["consumer"] = "DailyTaskSystem.Observe → OpenSystem(1)"
    history = row.pop("restore")
    if i in main:
        row["ledger"] = legacy["conditions"][row["condition"]]["ledger"] + " / TaskReceipt"
    else:
        row["ledger"] = history
    row["history"] = history if i in main else ""
    row["batch"] = batch.get(i, "")
    row["capability"] = cap[i]["capability_group"] if i in main else ""
    row["receipt"] = receipts.get(i, {}).get("history", "")
    if i in daily:
        row["receipt"] = dailyProof[i][1]
    if i in trial:
        row["receipt"] = join(trialProof[i][k] for k in ("status","receipt","additionalReceipt"))
    if i in (61431,61423):
        row["receipt"] = history.split(" / ")[0] + " / joint3740/ACCEPTANCE-R1.md"
    if i in main:
        original = legacy["hist"][i]
        for key in ("prerequisite", "cost", "material_sources", "resources"):
            row[key] = original.get(key, "")
    else:
        row.update(prerequisite=row["entry"], cost="", material_sources="", resources="")
    row["parent"] = 61431 if i in daily else 61423 if i in trial else ""
    row["children"] = join(daily if i == 61431 else trial if i == 61423 else [])
    row["triggerReward"] = join(f"{x['Id']}×{x['Num']}" for x in side.get(i, {}).get("TriggerReward", []))
    row["featureCandidates"] = join(sorted({k for s in systems for k in families.get(s, [])}))
    row["opens"] = join(openByTask[i])
    row["tickets"] = legacy["state"](links)
    row["originalRefs"] = join(sorted(ids))
    row["proof"] = join(sorted({proof[k] for k in links | ids if k in proof}))
    row["producerTickets"] = join(sorted({k for s in walk(systems) for k in jobs(s)} - {"MW-053","MW-057","MW-087"}))
    row["resourceCandidates"] = join(sorted({int(r["item"]) for r in resourceEdges
                                              if r["system"] in systems and r["direction"] == "inputs"}))
    assert row["consumer"] and row["ledger"] and row["tickets"]
    assert row["risk"] not in ("导航冲突", "缺藏品")

tables["mechanism-work"] = []
tables["chapter-content"] = []
for t in tables["tickets"]:
    obj = {k:t[k] for k in ("id","title","kind","status","first","direct","openDirect","scope","acceptance","evidence")}
    if t["id"] in batches:
        obj.update(positions=len(db[t["id"]]["original_task_ids"]), boundary="终验" if t["id"]=="MW-057" else "章节配置和分段验收")
        tables["chapter-content"].append(obj)
    elif t["kind"] not in ("audit","planning","chapter-acceptance","content-batch") and t["id"] not in ("MW-015","MW-025"):
        tables["mechanism-work"].append(obj)
tables["chapter-content"].sort(key=lambda r:batches.index(r["id"]))
tables["mechanism-work"].sort(key=lambda r:order.get(r["first"],len(order)))
for group in groups + conditions:
    first = positions[group["first"]]
    group["history"] = first["receipt"]
    group["producer"] = first["consumer"]
    group["mechanism"] = first["basis"]
    group["proof"] = first["proof"]
    group["related"] = first["originalRefs"]
    if group["first"] == 63828:
        group["proof"] = "mainline-chapters-41-113/evidence-reuse.csv#ForgeAnyEquipment"
        read("tools/mainline-chapters-41-113/evidence-reuse.csv")
    if group["chapter"] == 114:
        group["proof"] = "mainline-preflight-mw053/DELIVERY.md (仅机制，正式派发按本批独立证据)"
        read("tools/mainline-preflight-mw053/DELIVERY.md")

tables["external"] = [positions[int(x["id"])] for x in tables["external"]]
assert len(tables["external"]) == 64
for row in tables["conditions"]:
    for field in ("historical", "future", "future_ids"):
        row["preflight_" + field] = row.pop(field)
    row["chapter114"] = join(i for i in main if main[i][0] == 114 and positions[i]["condition"] == row["condition"])
for row in tables["task-boundary"]:
    i = int(row["id"])
    row["additionalRefs"] = join(f"{x['table']}#{x['id']}.{x['field']}" for x in legacy["refs"] if x["task"] == i)
    row["tickets"] = join(sorted(ticketrefs[i]))
    if row["category"].startswith("其他"):
        row["category"] = "其他活动" if row["activities"] else "四类入口外"
tables["issues"] = []
for owner, scope, status in [
    ("MW-053","64224/64225/64226","激活后按独立计数验证，本批独立验收"),
    ("MW-057","64221～64227","本批末章与全线终验，须在 053 签收后"),
    ("MW-081","150001～150006","支线派发、触发奖、重启防重及 150005 的 1028008 断点"),
    ("MW-084","150003","宠物捕捉"), ("MW-085","150004","专精书抄录"), ("MW-086","150001","商队预览"),
    ("MW-087","背包、外围功能","非主线门槛，待分流"),
    ("MW-082","76024/70044/83035","原作未证可达消费或非必需补给，未新增来源"),
    ("MW-083","早期十四单及八条边","联合 R2 通过，保留 R1 退回记录")
]:
    tables["issues"].append(dict(ticket=owner, status=db[owner]["status"], scope=scope, limit=status,
                                 definition=db[owner]["definition_sha256"]))
assert all(t in closure("MW-057") for t in proof)
assert all(t in closure(k) for k in ("MW-037","MW-040") for t in ("MW-079","MW-080"))
assert not closure("MW-057").intersection({"MW-081","MW-084","MW-085","MW-086","MW-087"})
for parent, children in ((61431,daily), (61423,trial)):
    assert positions[parent]["children"] == join(children)
    assert "S26" in positions[parent]["recursive"].split("|")
    for child in children:
        assert positions[child]["parent"] == parent and positions[child]["receipt"]
assert set(dailyProof) == set(range(80001,80012))
assert {i for i in trial if positions[i]["system"] == "S26"} == set(range(90041,90050))
assert set(legacy["late"]) == {i for i in main if main[i][0] == 114}
assert [i for i in main if "MW-053" in positions[i]["tickets"]] == [64224,64225,64226]
assert local[80011]["GuideID"] == 0
assert {i for i in positions if "9004003" in positions[i]["nodes"].split("|")} == {80007,90032,90033,90034,90035}
assert {i for i in positions if positions[i]["risk"].startswith("支线")} == set(side)
assert len(tables["tickets"]) == len(db) and set(ticketrefs).issubset(source)
assert len(tables["unlocks"]) == len(tb("featureunlock")) == 80
assert sum(r["homeFeature"] != "独立判断或未接" for r in tables["unlocks"]) == len(legacy["hf"])
build_matrix(legacy, tables, positions, batch, proof)
out.mkdir(exist_ok=not args.snapshot)
for name, records in tables.items():
    with (out / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as f:
        w = csv.DictWriter(f, fieldnames=list(records[0]))
        w.writeheader()
        w.writerows(records)
def dump(name, data):
    (out / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

dump("capability-priority-queue.json", queue)
result = dict(head=queue["head"], tickets=len(db), status=Counter(t["status"] for t in db.values()),
              definitions={k:t["definition_sha256"] for k,t in db.items()},
              mandatory057=sorted(closure("MW-057") - {"MW-057"}),
              open057=legacy["pending"](closure("MW-057") - {"MW-057"}),
              positions=Counter(p["group"] for p in positions.values()), source=len(source),
              occurrences=Counter(e["kind"] for e in entries), groups=len(groups), conditions=len(conditions),
              features=len(tables["features"]), systems=len(roles), assets=len(tables["assets"]),
              broken=sorted(legacy["broken"]), next113=legacy["ch"][113]["NextChapterID"],
              terminal114=legacy["ch"][114]["NextChapterID"], mainline=len(tables["mainline"]),
              external=len(tables["external"]), mappedCriteria=len(tables["criteria"]),
              files=inputs, outputs={p.name:hashlib.sha256(p.read_bytes()).hexdigest()
                                     for p in sorted(out.iterdir()) if p.name != "validation.json"})
dump("validation.json", result)
print("MW-057", {k:v for k,v in result.items() if k not in ("definitions","mandatory057","files","outputs")})
