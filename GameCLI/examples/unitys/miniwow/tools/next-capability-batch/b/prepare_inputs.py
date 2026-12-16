"""Select original hero inputs and prepare source-sheet requests; never edit official assets."""
import hashlib
import json
from pathlib import Path
from openpyxl import load_workbook

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
TABLES = ROOT / "research/config-study/tables"


def table(name):
    return json.loads((TABLES / (name + ".json")).read_text(encoding="utf-8"))


def find(name, identity):
    return next(row for row in table(name) if row.get("ID", row.get("Id", row.get("TaskID"))) == identity)


def rows(file, sheet):
    book = load_workbook(ROOT / "config" / file, read_only=True, data_only=True)
    values = list(book[sheet].values)
    book.close()
    return [dict(zip(values[1], value)) for value in values[3:] if value[0] is not None]


source = {
    "hero": find("tbhero", 138),
    "starSkills": find("tbherostarmaptoskilllist", 138),
    "level": find("tbherolevel", 138001),
    "skills": [find("tbheroskill", identity) for identity in [1380101, 1380102, 1380103]],
    "activeEffect": find("tbheroskilleffect", 138010101),
    "activationItems": [find("tbitem", identity) for identity in [30127, 30138, 30139, 30143]],
    "tasks": [find("tbtask", identity) for identity in [60540, 60753, 60754, 60755, 60975, 60980, 61709]],
    "offers": [find("tbshop", identity) for identity in [405, 411, 12004]],
    "shops": table("tbshopshow"),
    "sourceFiles": {},
    "limitations": ["Static recovered client/config evidence; no original server task or activation implementation.",
                    "Only initial-star skill1380101 is executable; recommended skill1380102/03 remain locked.",
                    "InitialGold138 follows the offline HeroInitialGold rule, not a verified server grant."]
}
for name in ["tbglobal", "tbhero", "tbherostarmaptoskilllist", "tbherolevel", "tbheroskill", "tbheroskilleffect",
             "tbitem", "tbtask", "tbshop", "tbshopshow"]:
    source["sourceFiles"][name] = hashlib.sha256((TABLES / (name + ".json")).read_bytes()).hexdigest()
(HERE / "source-evidence.json").write_text(json.dumps(source, ensure_ascii=False, indent=2), encoding="utf-8")

hero = source["hero"]
resultRows = []
for row in rows("propRecruitResult.xlsx", "RecruitResult"):
    original = find("tbitem", 30000 + row["ID"])
    assert original["AutoUse"] and original["UseEffect"]["HeroId"] == row["ID"]
    resultRows.append({"ID": row["ID"], "AutoUseItemID": original["Id"]})
resultRows.append({"ID": 138, "InitialStar": hero["InitStar"], "ChipID": hero["ChipID"],
                   "StarCost": find("tbherostar", 2001)["CostValue"], "RepeatWeight": 0,
                   "DuplicateFragments": hero["TranslateChip"],
                   "ChipIconPath": "Assets/Data/Widgets/Common/Icons/icon_samll_item_3120038.png",
                   "TradeIconPath": "Assets/Data/Widgets/Common/Icons/zhiye_04.png", "AutoUseItemID": 30138})
languages = [{"ID": "TEXT_RECRUIT_HERO_138", "NumID": 307138, "Context": hero["Name"]},
             {"ID": "TEXT_HERO_REWARD_SKILL_LEVEL", "NumID": 9071300, "Context": "1级"},
             {"ID": "TEXT_HERO_REWARD_SKILL_LOCKED", "NumID": 9071301, "Context": "{0}星解锁"}]
for result in resultRows:
    sourceHero = find("tbhero", result["ID"])
    skills = [find("tbheroskill", identity) for identity in sourceHero["RecommendedSkills"]]
    unlocks = find("tbherostarmaptoskilllist", result["ID"])["StarMapToSkillList"]
    textIDs = [90700000 + skill["ID"] for skill in skills]
    for skill, textID in zip(skills, textIDs):
        languages.append({"ID": "TEXT_HERO_REWARD_SKILL_" + str(skill["ID"]),
                          "NumID": textID, "Context": skill["Name"]})
    trade = sourceHero["TradeType"]["value"]
    tradeTextID = 9071320 + trade
    if not any(row["NumID"] == tradeTextID for row in languages):
        languages.append({"ID": "TEXT_HERO_REWARD_TRADE_" + str(trade), "NumID": tradeTextID,
                          "Context": {0: "盾战", 3: "法师", 4: "牧师"}[trade]})
    result.update(RewardTradeTextID=tradeTextID, RewardQualityIconPath=
                  "Assets/Data/Widgets/Recruit/HeroReward/hero_quality_"
                  + sourceHero["HeroQuality"]["name"].lower() + "_native.png",
                  RewardSkillTextIDs=textIDs, RewardSkillIconPaths=[
                      "Assets/Data/Widgets/Recruit/HeroReward/" + skill["Icon"].split("/")[-1] + ".png"
                      for skill in skills], RewardSkillUnlockStars=[
                      min(int(star) for star, values in unlocks.items() if skill["ID"] in values)
                      for skill in skills])
recruit = {"ID": 138, "ActorID": 0, "TaskID": 0, "NameTextID": 307138, "Model": "hero_20038",
           "SkeletonPath": "Assets/Data/Scenes/FirstBattle/hero_20038/Skeleton.asset",
           "StartX": 0, "StartY": 0, "StartZ": 0, "EndX": 0, "EndY": 0, "EndZ": 0,
           "InitialHealthPercent": 100, "InitialGold": table("tbglobal")[0]["HeroInitialGold"]}
model = {"ID": 138, "AttackPlayID": hero["AttackPlayId"], "SkillPlayID": 2003801,
         "SkillID": 1380101, "SkillTargetCount": 3, "SkillRounds": 3, "InitialSkillRound": 0,
         "SkillDamageBps": 6500, "SkillHits": 1, "SkillHeals": False, "SkillAddAttack": False,
         "ComboRateBps": 0, "BlockRateBps": 0, "CounterRateBps": 0, "SkillBuffRounds": 0,
         "LifeStealBps": 0, "LifeStealRounds": 0, "EnemyAttack": 0, "EnemyHealth": 0,
         "EnemyArmor": 0, "Power": 0, "TradeType": 3, "SkillSelf": 0, "Level": 1,
         "IsBoss": False, "Column": hero["Column"], "IsElite": False}
bounds = json.loads((HERE / "hero138-bounds.json").read_text(encoding="utf-8"))["models"][0]
model["DisplayHeight"] = bounds["bounds"][3]
request = {
    "addColumns": [{"file": "config/propRecruitResult.xlsx", "sheet": "RecruitResult", "fields": [
        {"name": "AutoUseItemID", "type": "int", "comment": "Original AutoUse HeroActiveEffect item; 0 means no item mapping"},
        {"name": "RewardTradeTextID", "type": "int"},
        {"name": "RewardQualityIconPath", "type": "string"},
        {"name": "RewardSkillTextIDs", "type": "List<int>"},
        {"name": "RewardSkillIconPaths", "type": "List<string>"},
        {"name": "RewardSkillUnlockStars", "type": "List<int>"}]}],
    "mergeRows": [
        {"file": "config/propRecruitResult.xlsx", "sheet": "RecruitResult", "rows": resultRows},
        {"file": "config/propRecruit.xlsx", "sheet": "RecruitHero", "rows": [recruit]},
        {"file": "config/propFight.xlsx", "sheet": "FightModel", "rows": [model]},
        {"file": "config/propBlacksmith.xlsx", "sheet": "BlacksmithHero", "rows": [
            {"ID": 138, "HeadIconPath": "Assets/Data/Widgets/Common/Icons/hero_head_20038_native.png"}]}],
    "lang": languages,
    "requiredFollowups": ["M/A append SkillRandomTargets configuration field after agreement.",
                          "M import source hero138 Spine/head/chip/skill resources and generate native bindings.",
                          "M preserve RecruitResult three-candidate filtering by RecruitHero.TaskID60219.",
                          "M maintain existing source configuration validation mirrors; no generated C# edits."]
}
plays = []
for playID in [30014, 2003801]:
    original = find("tbskillplay", playID)
    animation = original["Animations"][0]
    bullet = original["BulletParam"]
    cast = original["Particles"][0]
    row = {"ID": playID, "Clip": animation["Name"], "Duration": animation["Time"],
           "HitTimes": original["HitTimes"], "DamageDelay": original["DamageTimes"],
           "AdditionalTime": original["AdditionalTime"], "CastDelay": 0, "Projectile": 1,
           "NameTextID": 90700000 + 1380101 if playID == 2003801 else 0,
           "BulletDelay": bullet["FireTime"][0], "BulletMoveTime": bullet["MoveTime"],
           "SourceCastDelay": cast["Delay"], "HitAtFeet": original["HitPoint"]["name"] == "Foot"}
    for axis in ["X", "Y", "Z"]:
        row["BulletStart" + axis] = bullet["StartOffset"][axis]
        row["BulletEnd" + axis] = bullet["EndOffset"][axis]
        row["SourceCast" + axis] = cast["Offset"][axis]
        row["Hit" + axis] = original["HitParticle"]["Offset"][axis]
    plays.append(row)
request["mergeRows"].append({"file": "config/propFight.xlsx", "sheet": "FightPlay", "rows": plays})
source["plays"] = [find("tbskillplay", identity) for identity in [30014, 2003801]]
(HERE / "source-evidence.json").write_text(json.dumps(source, ensure_ascii=False, indent=2), encoding="utf-8")
(HERE / "source-table-request-b.json").write_text(json.dumps(request, ensure_ascii=False, indent=2), encoding="utf-8")

folder = ROOT / "extracted-resources/assets/data/spines/hero_20038"
transforms = {path.name.split("__")[0]: (path, json.loads(path.read_text(encoding="utf-8")))
              for path in (folder / "_subassets/Transform").glob("*.json")}
names = {}
for path in (folder / "_subassets/GameObject").glob("*.json"):
    obj = json.loads(path.read_text(encoding="utf-8"))
    for entry in obj["m_Component"]:
        identity = str(entry["component"]["m_PathID"])
        if identity in transforms:
            names[identity] = obj["m_Name"]
obj = json.loads((folder / "hero_20038.prefab.json").read_text(encoding="utf-8"))
root = next(str(entry["component"]["m_PathID"]) for entry in obj["m_Component"]
            if str(entry["component"]["m_PathID"]) in transforms)
names[root] = obj["m_Name"]
nodes = []


def walk(identity, parent):
    path, transform = transforms[identity]
    nodePath = parent + "/" + names.get(identity, "<unresolved>")
    nodes.append({"path": nodePath, "name": names.get(identity, "<unresolved>"),
                  "position": transform["m_LocalPosition"], "scale": transform["m_LocalScale"],
                  "rotation": transform["m_LocalRotation"], "source": path.relative_to(ROOT).as_posix(),
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    for entry in transform["m_Children"]:
        walk(str(entry["m_PathID"]), nodePath)


walk(root, "")
imports = []
for suffix in [".png", ".atlas.txt", ".skel.bytes"]:
    path = folder / ("hero_20038" + suffix)
    imports.append({"source": path.relative_to(ROOT).as_posix(),
                    "destination": "Assets/Data/Scenes/FirstBattle/hero_20038/" + path.name,
                    "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
(HERE / "hero138-resource-request.json").write_text(json.dumps({"nodes": nodes, "imports": imports,
    "existingEffect": "Assets/Data/Scenes/Home/Opening/Recovered/e_chouka_2.prefab",
    "sourceNewHeroPage": "extracted-resources/fairygui/Hero/NewHeroPage.json"}, indent=2), encoding="utf-8")
print("Prepared source evidence, source sheet request and original hero138 node/resource request.")
