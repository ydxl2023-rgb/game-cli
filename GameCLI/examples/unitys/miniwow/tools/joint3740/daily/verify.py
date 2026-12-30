"""Read-only cross-check of original tables, generated configuration, staged copies and persisted claims."""
from contextlib import closing
from pathlib import Path
import json, sqlite3, hashlib, sys, re
tools=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(tools/"mw080"))
from check_business import check, source, export, workbook_rows, ROOT

def read(path):
    return json.loads(path.read_bytes())

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

run=sys.argv[1] if len(sys.argv)>1 else "e16f1ec36333411d84693af616e89232"
if not __debug__ or not re.fullmatch("[a-f0-9]{32}",run):
    raise ValueError("Run with assertions enabled and a valid run ID.")
base=ROOT/"client/Library/GameCLI/Joint3740Daily"/run
check()
for row in read(base/"hashes.json"):
    path=Path(row["Path"])
    if path.suffix==".dll" and not path.exists():
        continue
    assert digest(path)==row["Hash"].lower()
gate=export("DailySetting")["1"]
assert (gate["RequiredTaskID"],gate["MarketRequiredTaskID"],gate["OpenSystem"])==(61316,61431,1)
entry=next(row for row in source("task") if row["TaskID"]==61431)
target=export("Task")["61431"]
assert entry["FinishConditionType"]["name"]=="OpenSystem"
assert target["Param1"]==entry["FinishConditionValues"]["Param1"]==1
assert target["GuideID"]==entry["JumpType"]==1055006
assert target["Rewards"]==[{"Id":81001,"Num":3}]
stages=export("DailyStage")
raw={r["ID"]:r for r in source("progresstask")}
sheets=workbook_rows("Daily","DailyStage",{1,2,3})
for n in range(1,4):
    x=stages[str(n)]
    assert x["Threshold"]==raw[n]["ProgressValue"]==sheets[n]["Threshold"]==30*n
    assert x["ItemID"]==raw[n]["ProgressItemID"]==sheets[n]["ItemID"]==20005
    assert x["Rewards"]==[{k:r[k] for k in ("Id","Num")} for r in raw[n]["Reward"]]
    assert sheets[n]["Rewards"]==",".join("{%s,%s}"%(r["Id"],r["Num"]) for r in x["Rewards"])
for i in (1,2):
    pool=export("DailyPool")[str(i)]
    assert pool["TaskIDs"]==list(range(80001,80008 if i==1 else 80012))
    assert pool["StageIDs"]==list(range(1,i+2))
assert export("Task")["80011"]["GuideID"]==0
for row in read(Path(__file__).with_name("effects-imports.json"))["assets"]:
    assert digest(ROOT/"client"/row["destination"])==row["sha256"]
for row in read(Path(__file__).with_name("effects-imports.json"))["bundles"]:
    assert digest(ROOT/row["path"])==row["sha256"]
print("PASS 61431, 7/11, stage thresholds and rewards, no cheer route, 2 native textures, 5 source bundles")
count=0
for m in ("first","later","last","second","midnight","cheer","gather","draw"):
    proof=read(base/(m+"-source.json"))
    src=Path(proof["source"])
    assert digest(src)==proof["source_sha256"]
    data=read(src)
    village=json.loads(data["home.homeentity.village"])
    for field,(old,new) in proof["changes"].items():
        assert field in ("daily.day","createdDay")
        target=village if field=="createdDay" else village["daily"]
        key=field.split(".")[-1]
        assert old==target[key]
        target[key]=new
    staged=base/m/"home.homeentity.village.json"
    assert digest(staged)==proof["staged"] and read(staged)==village
    for f,h in proof["files"].items():
        if f!=staged.name:
            assert digest(base/m/f)==h
    result=read(base/(m+".json"))
    reboot=read(base/(m+"-reopen.json"))
    assert village["daily"]==result["initial"]["daily"]
    assert result["final"]==reboot["initial"]==reboot["final"]
    daily=result["final"]["daily"]
    assert daily["tasks"] and all(daily["progress"][str(i)]==1 for i in daily["tasks"])
    with closing(sqlite3.connect((base/m/"miniwow.db").as_uri()+"?mode=ro",uri=True)) as db:
        assert db.execute("pragma integrity_check").fetchone()==("ok",)
        assert json.loads(db.execute("select payload from section where name='daily'").fetchone()[0])==daily
        items={str(k):v for k,v in db.execute("select id,amount from ledger_items")}
        assert all(items.get(k,0)==v for k,v in result["final"]["items"].items())
    for suffix in (".log","-reopen.log"):
        count+=(base/(m+suffix)).read_text("utf8").count("PASS ")
    print(m,proof["changes"],daily["tasks"],daily["stages"],result["final"]["items"])
assert count==200
print("PASS 8 staged cases, 16 Mono processes, 200 checks and 8 reopened SQLite stores")
