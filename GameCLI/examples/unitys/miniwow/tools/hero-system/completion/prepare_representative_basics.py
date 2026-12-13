"""Prepare the six existing isolated representatives' missing model/basic contracts only."""
import hashlib
import json
import re
from pathlib import Path

from playback_projection import hero_speed, play_fields
from prepare_playback_config import BYTES, PRODUCT, exported, new_play, original, projectile


HERE = Path(__file__).resolve().parent
OUTPUT = PRODUCT / "client/Library/GameCLI/HeroSystem/completion/fixes/representative-basics"
HEROES = [132, 152, 153, 155, 158, 161]
BASICS = [2005202, 2005302, 2005502, 2005802, 2006102]


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    heroes, skills, plays, maps = (original(name) for name in
        ("hero", "heroskill", "skillplay", "herostarmaptoskilllist"))
    models, installed_skills, installed_plays = (exported(name) for name in
        ("FightModel", "FightSkill", "FightPlay"))
    levels = list(original("herolevel").values())
    report_path = PRODUCT / "client/Library/GameCLI/HeroSystem/completion/resources-delegate-apply-02.json"
    report = json.loads(report_path.read_bytes())
    assert report["ok"]
    geometry = {row["heroId"]: row for row in report["geometry"]}
    source_report = json.loads((HERE / "representative-resources.json").read_bytes())
    native = {row["heroId"]: row for row in source_report["models"]}
    model_rows, mapping_rows, model_sources = [], [], []
    for identity in HEROES:
        hero = heroes[identity]
        learned = maps[identity]["StarMapToSkillList"][str(hero["InitStar"])]
        active = skills[next(key for key in learned if skills[key]["SkillType"]["value"] == 1)]
        assert hero["AttackPlayId"] in BASICS or hero["AttackPlayId"] in installed_plays
        assert active["PlayId"] in installed_plays
        # Preserve the actual generic schema without borrowing another hero's numerical shortcut values.
        model = {key: False if isinstance(value, bool) else 0 for key, value in models[145].items()}
        measured = geometry[identity]
        meta = PRODUCT / "client" / (measured["skeletonPath"] + ".meta")
        assert re.search(r"^guid: (\w+)$", meta.read_text(), re.M)[1] == measured["guid"]
        model.update(ID=identity, AttackPlayID=hero["AttackPlayId"], SkillPlayID=active["PlayId"],
            SkillID=active["ID"], SkillRounds=active["CD"], InitialSkillRound=active["InitCD"],
            TradeType=hero["TradeType"]["value"], Column=hero["Column"], Level=1,
            RebirthPlayID=hero["RebirthPlayId"], Speed=hero_speed(levels, hero),
            DisplayHeight=measured["displayHeight"])
        model_rows.append(model)
        mapping_rows.append(dict(ID=identity, SkillIDs=learned, BasicSkillID=0, InitialBuffIDs=[]))
        model_sources.append(dict(heroId=identity, originalHero=hero, learned=learned, active=active,
            measured=measured, nativeBundleSha256=native[identity]["bundleSha256"],
            nativeContainer=native[identity]["container"], skeletonMetaSha256=digest(meta)))
    play_rows = []
    for identity in BASICS:
        row = new_play(plays[identity], installed_skills)
        row.update(play_fields(plays[identity]))
        play_rows.append(row)
    plan = dict(schema="miniwow-existing-representative-basics/1", sheets=[
        dict(file="propFight.xlsx", sheet="FightModel", fields=[], rows=model_rows),
        dict(file="propFight.xlsx", sheet="FightModelSkill", fields=[], rows=mapping_rows),
        dict(file="propFight.xlsx", sheet="FightPlay", fields=[], rows=play_rows),
        dict(file="propFight.xlsx", sheet="FightProjectile", fields=[],
            rows=[projectile(plays[key]) for key in BASICS if plays[key]["FireBullet"]])],
        limits="Only six of the already installed eight representatives; isolated consumers only. No HeroResource/business-readiness update; business representative stays145.",
        originalSourcePlays=[plays[key] for key in BASICS], originalModelInputs=model_sources,
        geometryReport=str(report_path), geometryReportSha256=digest(report_path),
        sourceHashes={f"research/config-study/tables/tb{name}.json":
            digest(PRODUCT / "research/config-study/tables" / f"tb{name}.json")
            for name in ("hero", "heroskill", "skillplay", "herostarmaptoskilllist", "herolevel")},
        formalInputHashes={f"{name}Config.bytes": digest(BYTES / f"{name}Config.bytes")
            for name in ("FightModel", "FightSkill", "FightPlay")})
    (OUTPUT / "config-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    needed = set()
    for key in BASICS:
        row = plays[key]
        needed.update(item["Name"] for item in row["Particles"])
        if row["HitParticle"]:
            needed.add(row["HitParticle"]["Name"])
        if row["BulletParam"]:
            needed.add(row["BulletParam"]["Particle"])
    reused, missing = {}, []
    for name in sorted(needed):
        matches = [path for folder in ["Assets/Data/Scenes/FirstBattle/Effects", "Assets/Data/Widgets/Battle/RecoveredSkills"]
                   if (path := PRODUCT / "client" / folder / (name.split("/")[-1]+".prefab")).is_file()]
        assert len(matches) <= 1, (name, matches)
        if matches:
            reused[name] = dict(path=matches[0].relative_to(PRODUCT / "client").as_posix(),
                sha256=digest(matches[0]), metaSha256=digest(Path(str(matches[0])+".meta")))
        else:
            missing.append(name)
    assert len(missing) == 4, missing
    request = dict(schema="miniwow-existing-representative-basic-resources/1", models=[],
        manifest=str(PRODUCT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"),
        baseUrl="https://res-xqsccc.hy11g.com/WeChat_106_Release",
        recoveryCache=str(PRODUCT / "client/Library/GameCLI/HeroSystem/completion/resources/recovery"),
        outputRoot=str(OUTPUT / "resources"), particles=missing,
        bundles=["assets_data_effects_prefabs_"+name.replace("/", "_")+".bundle" for name in missing],
        plays=[plays[key] for key in BASICS], reusedEffects=reused,
        limits="Only four missing native effects of already installed 158/161; reuse existing 152/153/155 effects by exact path/hash; no model recollection.")
    (OUTPUT / "resource-request.json").write_text(json.dumps(request, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps(dict(configPlan=str(OUTPUT / "config-plan.json"), resourceRequest=str(OUTPUT / "resource-request.json"),
        models=len(model_rows), plays=len(play_rows), projectiles=2, newParticles=len(missing), reusedEffects=len(reused), applied=False)))


if __name__ == "__main__":
    main()
