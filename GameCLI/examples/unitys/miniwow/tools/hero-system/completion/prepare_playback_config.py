"""Prepare the MW-070 playback/order source plan without reading or writing active Excel files.

Inputs are original decoded tables plus the last formal exported bytes. The main
integration owner applies the plan through prepare_regions.apply_plan and supplies
the separately measured native model geometry; this command performs no apply.
"""
import argparse
import hashlib
import json
from pathlib import Path

from playback_projection import hero_speed, monster_speed, play_fields, projectile_kind


PRODUCT = Path(__file__).resolve().parents[3]
BYTES = PRODUCT / "client/Assets/Data/Jsons/Excels"
REPRESENTATIVE_PLAYS = {2004501, 2004502, 2003201, 2005501, 2005201, 2005801, 2005301, 2006101}


def original(name):
    rows = json.loads((PRODUCT / "research/config-study/tables" / f"tb{name}.json").read_bytes())
    return {row.get("ID", row.get("Id")): row for row in rows}


def exported(name):
    data = json.loads((BYTES / f"{name}Config.bytes").read_bytes())["data"]
    return {int(key): value for key, value in data.items()}


def new_play(row, skills):
    """Retain the exact legacy-column projection used by build_requests.py, alongside full new arrays."""
    animation = row["Animations"][0]
    cast = row["Particles"][0] if row["Particles"] else None
    hit = row["HitParticle"]
    bullet = row["BulletParam"]
    names = {skill["NameTextID"] for skill in skills.values() if skill["PlayID"] == row["ID"]}
    assert len(names) <= 1, (row["ID"], names)
    result = dict(ID=row["ID"], Clip=animation["Name"], Duration=animation["Time"],
                  HitTimes=row["HitTimes"], DamageDelay=row["DamageTimes"],
                  AdditionalTime=row["AdditionalTime"], CastDelay=0, Projectile=int(row["FireBullet"]),
                  NameTextID=next(iter(names), 0), BulletDelay=bullet["FireTime"][0] if bullet else 0,
                  BulletMoveTime=bullet.get("MoveTime", 0) if bullet else 0,
                  HitAtFeet=row["HitPoint"]["value"] == 0, SourceCastDelay=cast["Delay"] if cast else 0)
    for axis in "XYZ":
        result["BulletStart" + axis] = bullet["StartOffset"][axis] if bullet else 0
        result["BulletEnd" + axis] = bullet["EndOffset"][axis] if bullet else 0
        result["SourceCast" + axis] = cast["Offset"][axis] if cast else 0
        result["Hit" + axis] = hit["Offset"][axis] if hit else 0
    return result


def projectile(row):
    """Preserve build_projectile_delta.py's source parameter projection, adding original lightning."""
    bullet = row["BulletParam"]
    horizontal = bullet.get("PointH", 0)
    vertical = bullet.get("PointV", 0)
    result = dict(ID=row["ID"], BulletKind=projectile_kind(row), HitPosition=row["HitPosition"]["value"],
                  HitPoint=row["HitPoint"]["value"], FireTimes=bullet["FireTime"],
                  MoveTime=bullet.get("MoveTime", 0), TotalTime=bullet.get("TotalTime", 0),
                  PointHMin=horizontal["X"] if isinstance(horizontal, dict) else horizontal,
                  PointHMax=horizontal["Y"] if isinstance(horizontal, dict) else horizontal,
                  PointVMin=vertical["X"] if isinstance(vertical, dict) else vertical,
                  PointVMax=vertical["Y"] if isinstance(vertical, dict) else vertical,
                  Rotate=bullet.get("Rotate", True), Interval=bullet.get("Interval", 0),
                  Reverse1=bullet.get("Reverse1", False), Reverse2=bullet.get("Reverse2", False),
                  EjectTime=bullet.get("EjectTime", 0))
    for prefix in ("Start", "End"):
        for axis in "XYZ":
            result[prefix + axis] = bullet[prefix + "Offset"][axis]
    return result


def plan():
    plays = original("skillplay")
    heroes = original("hero")
    monsters = original("monster")
    attributes = original("attribute")
    levels = list(original("herolevel").values())
    skills = original("heroskill")
    mappings = original("herostarmaptoskilllist")
    installed = {name: exported(name) for name in
                 ["FightPlay", "FightProjectile", "FightModel", "FightModelSkill", "FightRule", "FightSkill"]}
    selected_plays = set(installed["FightPlay"]) | REPRESENTATIVE_PLAYS
    play_rows = []
    for identity in sorted(selected_plays):
        source = plays[identity]
        row = {"ID": identity} if identity in installed["FightPlay"] else new_play(source, installed["FightSkill"])
        row.update(play_fields(source))
        play_rows.append(row)
    projectile_rows = []
    for identity in sorted(set(installed["FightProjectile"]) | REPRESENTATIVE_PLAYS):
        if plays[identity]["FireBullet"]:
            projected = projectile(plays[identity])
            if identity in installed["FightProjectile"]:
                for key, value in installed["FightProjectile"][identity].items():
                    if key != "EjectTime":
                        assert projected[key] == value, (identity, key, projected[key], value)
            projectile_rows.append(projected)
    model_rows = []
    for identity in sorted(installed["FightModel"]):
        speed = hero_speed(levels, heroes[identity]) if identity in heroes else monster_speed(monsters[identity], attributes)
        model_rows.append(dict(ID=identity, Speed=speed))
    hero = heroes[145]
    learned = mappings[145]["StarMapToSkillList"][str(hero["InitStar"])]
    active = skills[next(key for key in learned if skills[key]["SkillType"]["value"] == 1)]
    # Generic effects consume actual learned skills. The v3 shortcut-only fields are deliberately neutral,
    # as in the existing generic-model source author; no other hero's identity or artwork is copied.
    model = {key: False if isinstance(value, bool) else 0 for key, value in installed["FightModel"][125].items()}
    model.update(ID=145, AttackPlayID=hero["AttackPlayId"], SkillPlayID=active["PlayId"],
                 SkillID=active["ID"], SkillRounds=active["CD"], InitialSkillRound=active["InitCD"],
                 TradeType=hero["TradeType"]["value"], Column=hero["Column"], Level=1,
                 RebirthPlayID=hero["RebirthPlayId"], Speed=hero_speed(levels, hero))
    model.pop("DisplayHeight")
    model_rows.append(model)
    result = {"schema": "miniwow-hero-playback/1", "sheets": [
        dict(file="propFight.xlsx", sheet="FightPlay", fields=[
            ("AnimationClips", "List<string>"), ("AnimationDurations", "List<float>"),
            ("CastParticleKeys", "List<string>"), ("CastDelays", "List<float>"),
            ("CastX", "List<float>"), ("CastY", "List<float>"), ("CastZ", "List<float>"),
            ("HideDelay", "float"), ("HideDuration", "float"), ("SoundKeys", "List<string>"),
            ("SoundVolumes", "List<float>"), ("SoundDelays", "List<float>")], rows=play_rows),
        dict(file="propFight.xlsx", sheet="FightProjectile", fields=[("EjectTime", "float")], rows=projectile_rows),
        dict(file="propFight.xlsx", sheet="FightModel", fields=[("Speed", "int")], rows=model_rows),
        dict(file="propFight.xlsx", sheet="FightModelSkill", fields=[],
             rows=[dict(ID=145, SkillIDs=learned, BasicSkillID=0, InitialBuffIDs=[])]),
        dict(file="propFight.xlsx", sheet="FightRule", fields=[("OrderVersion", "int")],
             rows=[dict(ID=identity, OrderVersion=5 if row["Version"] >= 3 else 0)
                   for identity, row in sorted(installed["FightRule"].items())])],
        "requiresNativeGeometry": [dict(heroId=145, originalFightModel=hero["FightModel"],
                                        field="FightModel.DisplayHeight", status="main native author must measure")],
        "representativeSourcePlays": [plays[identity] for identity in sorted(REPRESENTATIVE_PLAYS)],
        "referenceProjection": ["tools/battle-system/config/build_requests.py (original B archive)",
                                "tools/battle-system/config/build_projectile_delta.py (original B archive)"],
        "preserved": "Existing legacy FightPlay columns and numerical FightRule.Version unchanged; no workbook read/write.",
        "inputHashes": {f"client/Assets/Data/Jsons/Excels/{name}Config.bytes":
                        hashlib.sha256((BYTES / f"{name}Config.bytes").read_bytes()).hexdigest()
                        for name in installed}}
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=PRODUCT / "client/Library/GameCLI/HeroSystem/completion/playback-plan.json")
    args = parser.parse_args()
    value = plan()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"plan": str(args.output), "applied": False,
                      "counts": {entry["sheet"]: len(entry["rows"]) for entry in value["sheets"]}}))
