"""Read-only recheck of real business receipts, projected rows and original task definitions."""
import csv
from hashlib import sha256
import json
from pathlib import Path
import sqlite3
import sys

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
sys.path.insert(0,str(ROOT/"tools/mw080"))
from check_business import check, export, source

def load(path):
    return json.loads(path.read_bytes())

def digest(path):
    return sha256(path.read_bytes()).hexdigest()

def receipt(row):
    return {str(item["Id"]):item["Num"] for item in row["Rewards"]}

def observed(s, kind, row):
    p,q,r=(row["Param"+str(i)] for i in (1,2,3))
    if kind=="ClearDesignatedDungeonChapter":
        return int(str(p) in s["tower"]["victories"])
    if kind=="AllStatueLevelTo":
        return int(all(parts[str(s["statueParts"].get(str(i),part_ids[i]))]["Lv"]>=p for i in part_ids))
    if kind=="ManorReachLevel":
        return s["manor"]["level"]
    if kind=="AnyWorkerReachLevel":
        return max(worker["level"] for worker in s["manor"]["workers"])
    if kind=="HaveStatueNumber":
        equipped=(totems[str(item["defId"])] for item in s["totems"].values() if item["inStatue"])
        return sum(t["Tier"]>=p and t["Quality"]//2>=q for t in equipped)
    if kind=="HaveRelicLevelNumber":
        return sum(i["level"]>=p for i in s["relicDraw"]["owned"].values())
    if kind=="HaveRelicQualityNumber":
        return sum(i["quality"]==p for i in s["relicDraw"]["owned"].values())
    if kind=="HeroEquipmentLevel":
        return len({hero for slot in ("equipped","armor","rings")
                    for hero,item in s["blacksmith"][slot].items()
                    if int(hero) in s["recruit"]["heroes"] and eligible(recipes[str(item["recipeId"])],p,q,r)})
    return s["growthTrial"]["counts"].get(kind,0)

def eligible(item,tier,quality,slot):
    return item["Tier"]>=tier and item["Quality"]>=quality and item["Slot"]==slot

def main():
    check()
    runtime=export("Task")
    runs=load(HERE/"runs.json")
    root=ROOT/"client/Library/GameCLI/TrialBusiness"
    result={}
    for phase,key in runs.items():
        directory=root/key
        name=phase.split("-")[0]
        db=directory/"branch/miniwow.db"
        provenance=load(directory/"input.json")
        assert digest(Path(provenance["source"]))==provenance["sha256"]
        assert load(directory/"source.json")==load(directory/"copy.json")
        if (directory/"changes.json").exists():
            before=load(directory/"copy.json")
            changes=load(directory/"changes.json")
            assert set(changes)=={"growthTrial.period","growthTrial.lastLogin"}
            row=next(x for x in before["tables"]["section"] if x["name"]=="growthTrial")
            for field,(a,b) in changes.items():
                label=field.split(".")[1]
                row["payload"]=row["payload"].replace(f'"{label}":{a}',f'"{label}":{b}')
            assert before==load(directory/"shifted.json")
        saved=load(directory/f"{name}-after.json")
        tr=saved["growthTrial"]
        conn=sqlite3.connect(db.as_uri()+"?mode=ro",uri=True)
        assert conn.execute("pragma integrity_check").fetchone()==("ok",)
        stored=json.loads(conn.execute("select payload from section where name='growthTrial'").fetchone()[0])
        conn.close()
        assert stored==tr
        for task,grant in tr["tasks"].items():
            assert receipt(runtime[task])==grant
        score=sum(g["83001"] for g in tr["tasks"].values())
        assert saved["items"]["83001"]==score and not tr["extra"]
        stages=export("GrowthTrialProgress")
        for stage,grant in tr["normal"].items():
            assert stages[stage]["ProgressValue"]<=score and receipt(stages[stage])==grant
        if name in ("expired","sealed"):
            assert tr["pendingBoxes"]=={k:receipt(stages[k]) for k in ("304","305")}
            assert not tr["pendingTasks"] and saved["items"]==load(directory/f"{name}-before.json")["items"]
        log=directory/f"{name}.log"
        result[phase]=dict(score=score,claims=len(tr["tasks"]),boxes=list(tr["normal"]),db=digest(db),
                           log=digest(log),assertions=log.read_text(encoding="utf-8-sig").count("PASS "),
                           assembly=load(directory/"hashes.json")[0]["Hash"])
    assert [result[n]["score"] for n in ("land","statue","arena","recruit","gather")]==[73,91,101,111,121]
    assert load(root/runs["boxes"]/"boxes-after.json")==load(root/runs["reopen"]/"reopen-after.json")
    older=ROOT/"client/Library/GameCLI/MW080Business/32a13c1d3360474c8fa65fa834ca898b"
    for day in (1,2,3,4,5):
        path=older/f"day{day}-initial.json" if day<5 else root/runs["land"]/"land-initial.json"
        snap=load(path)
        expected={str(t) for k,v in export("GrowthTrialTask").items() if int(k)<=day for t in v["TaskIDs"]}
        assert day==snap["day"] and expected==snap["values"].keys()==snap["status"].keys()
        print("day",day,len(expected),digest(path))
    for name in ("boxes","boxes-base","boxes-retry"):
        original=load(root/runs[name]/"boxes-before.json")
        paid=load(root/runs[name]/"boxes-after.json")
        assert paid["items"]["31156"]-original["items"]["31156"]==220
        assert paid["growthTrial"]["tasks"]==original["growthTrial"]["tasks"]
        assert paid==load(root/runs[name.replace("boxes","reopen")]/"reopen-after.json")
    assert load(root/runs["interruption"]/"interruption-before.json")==load(root/runs["interruption"]/"interruption-after.json")
    labels={}
    for name in ("land","statue","arena","recruit","gather"):
        directory=root/runs[name]
        before=load(directory/f"{name}-before.json")["growthTrial"]["tasks"]
        after=load(directory/f"{name}-after.json")["growthTrial"]["tasks"]
        for key in after.keys()-before.keys():
            labels[key]=name
    extra={}
    for name in ("tower","tier","harvest"):
        directory=root/runs[name]
        before=load(directory/f"{name}-before.json")
        after=load(directory/f"{name}-after.json")
        projected=load(directory/f"{name}-final.json")
        for key in after["growthTrial"]["tasks"].keys()-before["growthTrial"]["tasks"].keys():
            assert projected["status"][key]==2
            assert projected["values"][key]==runtime[key]["FinishValue"]
            extra[key]=name
        if name=="tower":
            assert set(after["tower"]["victories"])-set(before["tower"]["victories"])==set(map(str,range(10176,10301)))
        if name=="harvest":
            assert after["growthTrial"]["counts"]["ManorGatherResourceTimes"]==12
            assert after["growthTrial"]["counts"]["ManorPlunderResourceTimes"]==10
    assert len(extra)==8
    data=load(root/runs["reopen"]/"reopen-after.json")
    view=load(root/runs["reopen"]/"reopen-initial.json")
    sources={str(row["TaskID"]):row for row in source("task")}
    assert len(view["status"])==85
    rows=[]
    with (ROOT/"tools/growth-trial/config/consumers.csv").open(encoding="utf-8-sig") as f:
        for item in csv.DictReader(f):
            key=item["taskID"]
            row=runtime[key]
            assert item["condition"]==sources[key]["FinishConditionType"]["name"]
            assert int(item["guideID"])==row["GuideID"] and int(item["finish"])==row["FinishValue"]
            assert item["rewards"]==" ".join(f"{k}×{v}" for k,v in receipt(row).items())
            value=observed(data,item["condition"],row)
            assert view["values"][key]==min(value,row["FinishValue"]),(key,value,view["values"][key])
            paid=key in data["growthTrial"]["tasks"]
            assert view["status"][key]==(2 if paid else 0) and paid==(value>=row["FinishValue"]),key
            del item["owner"]
            item.update(observed=value,clamped=view["values"][key],status="已领取" if paid else "不足拒绝",
                        receipt=labels.get(key,"MW079 milestones" if paid else "无"),
                        additionalReceipt=extra.get(key,""),actualTarget="WorldBtn→Manor，后续TurfWar缺目标退出" if row["GuideID"]==9004001 else "")
            rows.append(item)
    assert len(rows)==85 and len(set(r["group"] for r in rows))==15
    assert len({item["condition"] for item in rows if item["receipt"]!="无" or item["additionalReceipt"]})==15
    with (HERE/"matrix.csv").open("w",encoding="utf-8-sig",newline="") as f:
        writer=csv.DictWriter(f,fieldnames=rows[0])
        writer.writeheader()
        writer.writerows(rows)
    (HERE/"summary.json").write_text(json.dumps(result,indent=2)+"\n")
    print("PASS",len(rows),"projections",sum(x["assertions"] for x in result.values()),"assertions")

if __name__=="__main__":
    if not __debug__:
        raise RuntimeError("Enable assertions")
    recipes=export("BlacksmithRecipe")
    parts=export("StatuePart")
    part_ids={i["Part"]:i["ID"] for i in parts.values() if i["Lv"]==1}
    totems=export("Totem")
    main()



