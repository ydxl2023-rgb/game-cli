"""Prepare fixed-stage source requests and exact installed-asset alias evidence; no Unity writes."""
from pathlib import Path
import copy
import hashlib
import json
from openpyxl import load_workbook
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
TABLES = ROOT / "research/config-study/tables"

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def table(name, key="ID"):
    return {row[key]: row for row in json.loads((TABLES / (name + ".json")).read_text(encoding="utf8"))}

def sheets(name):
    book = load_workbook(ROOT / "config" / name, read_only=True, data_only=True)
    result = {}
    for sheet in book:
        sheet.reset_dimensions()
        values = list(sheet.values)
        result[sheet.title] = [dict(zip(values[1], row)) for row in values[3:] if row and row[0] is not None]
    book.close()
    return result

def main():
    battles = table("tbbattle")
    monsters = table("tbmonster")
    groups = table("tbmonstergroup")
    items = table("tbitem", "Id")
    fight = sheets("propFight.xlsx")
    recruit = sheets("propRecruit.xlsx")
    lang = sheets("propCommonText.xlsx")["CommonText"]
    names = {row["ID"]: row for row in lang}
    used = max(row["NumID"] for row in lang)
    texts = []
    def text(alias, value):
        nonlocal used
        if alias in names:
            assert names[alias]["Context"] == value, alias
            return names[alias]["NumID"]
        used += 1
        texts.append(dict(ID=alias, NumID=used, Context=value))
        return used
    models = {row["ID"]: row for row in fight["FightModel"]}
    rule = next(row for row in fight["FightRule"] if row["ID"] == 101002)
    entry = next(row for row in recruit["BattleEntry"] if row["ID"] == 101002)
    lanes = [row for row in fight["FightLane"] if row["StageID"] == 101002]
    by_model = {}
    for mid in [30001,30003,30005,30006,30008,30009,30010,30013,30014,50001,50002]:
        if mid in models and mid in monsters:
            by_model[tuple(monsters[mid]["Model"])]=mid
    missing_models = []
    added_models = []
    aliases = []
    rules = []
    entries = []
    waves = []
    added_lanes = []
    evidence = []
    for stage in [101003, 101004]:
        original = battles[stage]
        normal = [row["Id"] for gid in original["NormalMonsterGroup"] for row in groups[gid]["Monster"]]
        elite = [row["Id"] for gid in original["EliteMonsterGroup"] for row in groups[gid]["Monster"]]
        boss = original["BossMonster"][0]
        for mid in normal + elite + [boss]:
            source = monsters[mid]
            alias = by_model.get(tuple(source["Model"]))
            if alias is None:
                missing_models.append(dict(id=mid, sourceModel=source["Model"], reason="Original model not installed; source payload exists, separate import required before selecting this unused pool member."))
                continue
            row = {key: (value if value is not None else 0) for key, value in models[alias].items()}
            attrs = {value["AttributeID"]: value["Min"] for value in source["BaseAttributeRange"]}
            assert source["Skill"] in [[], [8000001]]
            row.update(ID=mid, AttackPlayID=source["AttackPlayId"], EnemyAttack=attrs[4100],
                EnemyHealth=attrs[4101], EnemyArmor=attrs[4107], Level=source["MonsterLevel"],
                Column=source["Column"], IsBoss=source["MonsterQuality"]["name"] == "Boss",
                IsElite=source["MonsterQuality"]["name"] == "Elite")
            added_models.append(row)
            aliases.append(dict(id=mid, aliasFromModelId=alias, sourceModel=source["Model"],
                sourceAttackPlayId=source["AttackPlayId"], sourceSkills=source["Skill"]))
        reward = original["Reward"]
        row = copy.deepcopy(rule)
        row.update(ID=stage, WinsNeeded=original["PassedNeedWinTeamNum"],
            RewardItemID=reward[0]["Id"], RewardAmount=reward[0]["Num"],
            ExtraRewardItemID=reward[1]["Id"], ExtraRewardAmount=reward[1]["Num"])
        rules.append(row)
        row = copy.deepcopy(entry)
        row.update(ID=stage, TutorialTaskID=60543 if stage == 101003 else 60756,
            RecommendPower=original["RecommendPower"], NameTextID=text("TEXT_BATTLE_STAGE_" + str(stage), original["BattleName"]))
        entries.append(row)
        for lane in lanes:
            row = copy.deepcopy(lane)
            row.update(ID=stage * 100 + lane["Lane"], StageID=stage, MonsterID=boss,
                EnemyHP=(monsters[boss]["BaseAttributeRange"][2]["Min"] * rule["HealthOutput"] + rule["HealthInput"]-1)//rule["HealthInput"],
                EnemyDamage=max(1, monsters[boss]["BaseAttributeRange"][0]["Min"] * rule["AttackOutput"]//rule["AttackInput"]))
            added_lanes.append(row)
        formations = [normal[:3], [normal[0]] + elite, [boss]]
        for wave, lineup in enumerate(formations, 1):
            health = []
            for mid in lineup:
                attrs = {value["AttributeID"]: value["Min"] for value in monsters[mid]["BaseAttributeRange"]}
                health.append((attrs[4101]*rule["HealthOutput"]+rule["HealthInput"]-1)//rule["HealthInput"])
            waves.append(dict(ID=stage*100+wave,StageID=stage,Wave=wave,Monsters=lineup,
                Health=health,DamageDivisor=3,MiddleMonsters=lineup,LowerMonsters=lineup))
        evidence.append(dict(stage=stage,source=original,normalPool=normal,elitePool=elite,
            localFormations=formations,localPolicy="Existing MW-060 v3 deterministic minimum formation and normalization reused for this fixed-stage parameter extension; no server RNG equivalence asserted."))
    request = dict(mergeRows=[dict(file="config/propFight.xlsx",sheet=sheet,rows=rows) for sheet,rows in
        [("FightRule",rules),("FightModel",added_models),("FightLane",added_lanes),("FightWave",waves)]] +
        [dict(file="config/propRecruit.xlsx",sheet="BattleEntry",rows=entries)],lang=texts)
    rewards=[]
    for item in [83008,83003]:
        src=items[item]
        icon=src["Icon"].split("/")[-1]
        image=ROOT/"extracted-resources/fairygui/CommonIcon"/(icon+".png")
        metadata=json.loads(image.with_suffix(".json").read_text(encoding="utf8"))
        installed=list((ROOT/"client/Assets/Data/Widgets").rglob(icon+".png"))
        if item == 83003:
            installed=[p for p in installed if "/Common/Icons/" in p.as_posix()]
        if installed:
            destination=str(installed[0].relative_to(ROOT/"client")).replace("\\", "/")
            prepared=None
        else:
            native=Image.new("RGBA",tuple(metadata["sprite"]["original_size"]))
            native.alpha_composite(Image.open(image).convert("RGBA"),tuple(metadata["sprite"]["offset"]))
            prepared=OUT/(icon+".png")
            native.save(prepared)
            destination="Assets/Data/Widgets/Common/Icons/"+icon+".png"
        rewards.append(dict(id=item,destination=destination,prepared=str(prepared.relative_to(ROOT)) if prepared else None,
            preparedSha256=sha(prepared) if prepared else None,source=src,sourceImage=str(image.relative_to(ROOT)),sourceSha256=sha(image),
            metadata=metadata,installedCandidates=[dict(path=str(p.relative_to(ROOT/"client")),sha256=sha(p),
                metaSha256=sha(p.with_suffix(p.suffix+".meta"))) for p in installed]))
    inputs=[ROOT/"config/propFight.xlsx",ROOT/"config/propRecruit.xlsx",ROOT/"config/propCommonText.xlsx"]
    inputs += [TABLES/(name+".json") for name in ["tbbattle","tbmonstergroup","tbmonster","tbheroskill","tbheroskilleffect","tbskillplay","tbitem"]]
    output=dict(stageEvidence=evidence,aliases=aliases,uninstalledPoolMembers=missing_models,rewards=rewards,inputs=[dict(path=str(p.relative_to(ROOT)),sha256=sha(p)) for p in inputs],
        semantics=dict(firstClear="Known original first rewards only; aggregate commits after completed runtime. Unknown regular DropID1003/1004 remains unmapped, no new economic rule claimed.",
            tutorial="Gather task only observes real assembly; stage win remains independently necessary for village level3.",assets="Selected deterministic formations alias exact installed SkeletonDataAsset and native mounts; two unused pool identities 30018/30025 require original moster_4_chailangren import before selection."))
    for name,value in [("source-request-fixed-stages.json",request),("source-evidence-fixed-stages.json",output)]:
        (OUT/name).write_text(json.dumps(value,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print(json.dumps(dict(stages=len(rules),models=len(added_models),aliases=len(aliases),waves=len(waves),texts=len(texts))))

if __name__ == "__main__":
    main()
