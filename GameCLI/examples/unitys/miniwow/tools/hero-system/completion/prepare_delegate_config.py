"""Prepare only original hero157's required delegate representative delta; no Excel or Unity writes."""
import hashlib
import json
from pathlib import Path

from playback_projection import hero_speed, play_fields
from prepare_playback_config import BYTES, PRODUCT, exported, new_play, original


OUTPUT = PRODUCT / "client/Library/GameCLI/HeroSystem/completion/delegate"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    heroes, skills, plays, maps, buffplays = (original(name) for name in
        ("hero", "heroskill", "skillplay", "herostarmaptoskilllist", "buffplay"))
    installed = {name: exported(name) for name in ("FightModel", "FightSkill", "FightBuffPlay")}
    hero = heroes[157]
    learned = maps[157]["StarMapToSkillList"][str(hero["InitStar"])]
    active = skills[next(key for key in learned if skills[key]["SkillType"]["value"] == 1)]
    assert active["Target"]["Type"]["value"] == 20 and active["PlayId"] == 0
    chosen = [2005702, 2005703, 2005704, 2005705]
    rows = []
    for key in chosen:
        row = new_play(plays[key], installed["FightSkill"])
        row.update(play_fields(plays[key]))
        assert not plays[key]["FireBullet"]
        rows.append(row)
    # Use exactly the existing generic-model schema with neutral shortcut columns.
    # Original157 supplies identity/cooldowns/category; business attributes come from its own HeroAttributes.
    model = {key: False if isinstance(value, bool) else 0
             for key, value in installed["FightModel"][145].items()}
    model.update(ID=157, AttackPlayID=hero["AttackPlayId"], SkillPlayID=active["PlayId"],
                 SkillID=active["ID"], SkillRounds=active["CD"], InitialSkillRound=active["InitCD"],
                 TradeType=hero["TradeType"]["value"], Column=hero["Column"], Level=1,
                 RebirthPlayID=hero["RebirthPlayId"],
                 Speed=hero_speed(list(original("herolevel").values()), hero))
    model.pop("DisplayHeight")
    reused_buffplays = [157010401, 157010501, 157010601]
    for key in reused_buffplays:
        assert installed["FightBuffPlay"][key]["Particle"] == buffplays[key]["Particle"]
    plan = dict(schema="miniwow-delegate-representative/1", sheets=[
        dict(file="propFight.xlsx", sheet="FightPlay", fields=[], rows=rows),
        dict(file="propFight.xlsx", sheet="FightModel", fields=[], rows=[model]),
        dict(file="propFight.xlsx", sheet="FightModelSkill", fields=[], rows=[
            dict(ID=157, SkillIDs=learned, BasicSkillID=0, InitialBuffIDs=[])])],
        requiresNativeGeometry=[dict(heroId=157, originalFightModel=hero["FightModel"],
            field="FightModel.DisplayHeight", status="main native author must measure; no copied geometry")],
        sourceDelegates=[skills[key] for key in sorted(skills) if str(key).startswith("157")
            and skills[key]["Target"]["Type"]["value"] == 20],
        reusesBuffPlayRows=reused_buffplays,
        inputHashes={f"client/Assets/Data/Jsons/Excels/{key}Config.bytes":
            digest(BYTES / f"{key}Config.bytes") for key in installed})
    (OUTPUT / "config-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2)+"\n", encoding="utf8")

    cast = {particle["Name"] for key in chosen for particle in plays[key]["Particles"]}
    hit = {plays[key]["HitParticle"]["Name"] for key in chosen if plays[key]["HitParticle"]}
    known_hit = "ef_yx_1_attack_hit"
    needed = sorted(cast | (hit - {known_hit}))
    existing = []
    for key in reused_buffplays:
        source = buffplays[key]["Particle"]
        path = PRODUCT / "client/Assets/Data/Widgets/Battle/RecoveredSkills" / (source.split("/")[-1]+".prefab")
        assert path.is_file(), path
        existing.append(dict(buffPlayId=key, particle=source, source=buffplays[key],
            prefab=str(path), prefabSha256=digest(path), metaSha256=digest(Path(str(path)+".meta"))))
    request = dict(schema="miniwow-delegate-representative-resources/1",
        scope="Only original157 model + seven missing cast/hit resources; existing three sprites/particles and sound reused",
        manifest=str(PRODUCT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"),
        baseUrl="https://res-xqsccc.hy11g.com/WeChat_106_Release",
        recoveryCache=str(PRODUCT / "client/Library/GameCLI/HeroSystem/completion/resources/recovery"),
        outputRoot=str(OUTPUT / "resources"), models=[dict(heroId=157, name="hero_20057",
            originalFightModel=hero["FightModel"], bundle="assets_data_spines_hero_20057.bundle",
            container="assets/data/spines/hero_20057/hero_20057.prefab")],
        plays=[plays[key] for key in chosen], particles=needed,
        bundles=["assets_data_spines_hero_20057.bundle"] + [
            "assets_data_effects_prefabs_"+key.replace("/", "_")+".bundle" for key in needed],
        reusedBuffPlays=existing, reusedHit=known_hit, reusedSound="A_Sfx_Tree_Impact_01",
        sourceHashes={f"research/config-study/tables/tb{key}.json":
            digest(PRODUCT / "research/config-study/tables" / f"tb{key}.json")
            for key in ("hero", "heroskill", "skillplay", "herostarmaptoskilllist", "buffplay", "herolevel")})
    (OUTPUT / "resource-request.json").write_text(json.dumps(request, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps(dict(configPlan=str(OUTPUT / "config-plan.json"),
        resourceRequest=str(OUTPUT / "resource-request.json"), models=1, plays=4, newParticles=len(needed),
        reusedBuffPlays=3, applied=False)))


if __name__ == "__main__":
    main()
