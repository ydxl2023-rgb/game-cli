"""Independent exported-data/closure and current verifier evidence, never workbook authoring."""
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[4]
REPO = ROOT.parents[2]


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def raw(name):
    rows = json.loads((ROOT / f"research/config-study/tables/tb{name}.json").read_bytes())
    return {row.get("ID", row.get("Id")): row for row in rows}


def exported(name):
    return json.loads((ROOT / f"client/Assets/Data/Jsons/Excels/{name}Config.bytes").read_bytes())["data"]


def closure():
    maps, skills, effects, buffs = (raw(name) for name in ("herostarmaptoskilllist", "heroskill", "heroskilleffect", "heroskillbuff"))
    direct = {skill for hero in maps.values() for entries in hero["StarMapToSkillList"].values() for skill in entries}
    selected = set(direct)
    queue = list(direct)
    while queue:
        row = skills[queue.pop()]
        if row["Target"]["Type"]["value"] != 20:
            continue
        for child in row["Target"]["Ids"]:
            if child not in selected:
                selected.add(child)
                queue.append(child)
    actions = {key for identity in selected for key in skills[identity]["Effects"]}
    states = set()
    queue = [effects[key] for key in actions]
    while queue:
        data = queue.pop()["Effect"] or {}
        for identity in [data.get(key) for key in ("BuffId", "ShieldId", "Id", "TargetBuffId", "AddBuffId")] + data.get("Ids", []):
            if isinstance(identity, int) and identity in buffs and identity not in states:
                states.add(identity)
                queue.append(buffs[identity])
    assert (len(maps), sum(len(row["StarMapToSkillList"]) for row in maps.values()), len(direct), len(selected), len(actions), len(states)) == (57, 1368, 570, 582, 729, 575)
    dst_skills, dst_effects, dst_buffs = (exported(name) for name in ("FightSkill", "FightSkillEffect", "FightBuff"))
    rows = []
    for key in selected:
        assert dst_skills[str(key)]["EffectIDs"] == skills[key]["Effects"]
        assert dst_skills[str(key)]["TargetType"] == skills[key]["Target"]["Type"]["value"]
        rows.append({"kind": "skill", "id": key, "consumer": "CastMechanicsSkill/MechanicsTargets"})
    for key in actions:
        assert dst_effects[str(key)]["EffectType"] == effects[key]["EffectType"]["value"]
        rows.append({"kind": "effect", "id": key, "consumer": "ApplyMechanicsEffect/MechanicsDamageNumerator"})
    for key in states:
        assert dst_buffs[str(key)]["EffectType"] == buffs[key]["EffectType"]["value"]
        rows.append({"kind": "buff", "id": key, "consumer": "TriggerOneMechanics/MechanicsCondition/FinishMechanics/Stat"})
    return {"counts": {"heroes": 57, "maps": 1368, "directSkills": 570, "skills": len(selected), "effects": len(actions), "buffs": len(states)},
            "rows": rows, "evidenceScope": "Exact specified data fields only; consumers and visible playback have separate runtime evidence"}


def formal():
    heroes, levels, calls, pools = (raw(name) for name in ("hero", "herolevel", "herocalllevel", "herocallpool"))
    growth, target_levels, target_calls, target_pools = (exported(name) for name in ("HeroGrowth", "HeroLevel", "RecruitCallLevel", "RecruitCallPool"))
    for key, row in heroes.items():
        dst = growth[str(key)]
        for field in ("LevelGroup", "MaxLevel", "InitStar", "StarGroup", "ChipID", "TranslateChip", "Limit"):
            assert dst[field] == row[field], (key, field)
    for key, row in levels.items():
        dst = target_levels[str(key)]
        for field in ("LevelGroup", "Level", "CostID", "CostValue"):
            assert dst[field] == row[field]
        assert (dst["NeedBuildingType"], dst["NeedBuildingLevel"]) == (row["NeedBuilding"]["Type"], row["NeedBuilding"]["Lv"])
    for key, row in calls.items():
        dst = target_calls[str(key)]
        assert dst["NeedExp"] == row["NeedExp"]
        assert dst["PoolIDs"] == [item["Id"] for item in row["Drop"]]
        assert dst["Weights"] == [item["Num"] for item in row["Drop"]]
    # Field names are the actual final formal schema, not source-workbook positions.
    for key, row in pools.items():
        dst = target_pools[str(key)]
        assert (dst["PoolID"], dst["HeroID"], dst["Probability"]) == (row["PoolId"], row["HeroId"], row["Probability"])
        assert dst["NeedActive"] == row["NeedActive"] and dst["WishWeight"] == row["WishWeight"]
    setting = exported("HeroGrowthSetting")["1"]
    assert setting["NeedBuildingVillageType"] == 60023 and setting["ZeroMonsterExperience"] == 60
    plays = raw("skillplay")
    for key, dst in exported("FightPlay").items():
        if int(key) not in plays:
            continue
        row = plays[int(key)]
        assert dst["AnimationClips"] == [item["Name"] for item in row["Animations"]]
        assert all(abs(a - b) < .00001 for a, b in zip(dst["AnimationDurations"], [item["Time"] for item in row["Animations"]]))
        assert dst["CastParticleKeys"] == [item["Name"] for item in row["Particles"]]
        if row["HideModel"]:
            assert abs(dst["HideDelay"] - row["HideModel"]["Delay"]) < .00001
            assert abs(dst["HideDuration"] - row["HideModel"]["Duration"]) < .00001
    return {"heroes": len(heroes), "levels": len(levels), "recruitLevels": len(calls), "pools": len(pools), "specifiedFieldAssertions": True}


def hrefs():
    source = raw("heroskill")
    expected = {match for row in source.values() for match in re.findall(r"<a\s+href\s*=\s*([^>\s]+)", row.get("Description", ""))}
    expected = {key.strip("\"'") for key in expected}
    links = exported("HeroDescriptionLink")
    assert {row["Href"] for row in links.values()} == expected and len(expected) == 13
    language = exported("Language")
    for row in links.values():
        assert language.get(row["Description"], row["Description"])
    abilities = exported("HeroAbility")
    for key, row in source.items():
        if str(key) not in abilities or "<a" not in row.get("Description", ""):
            continue
        dst = language.get(abilities[str(key)]["Description"], abilities[str(key)]["Description"])
        for href in re.findall(r"<a\s+href\s*=\s*([^>\s]+)", row["Description"]):
            assert href.strip("\"'") in dst, (key, href)
    return {"hrefs": sorted(expected), "sourceMeaning": "Language(href), never a runtime Buff instance", "allSourceAnchorsRetained": True}


def verify_sources(output):
    output = Path(output)
    output.mkdir(parents=True, exist_ok=False)
    sources = [path for path in (ROOT / "client/Assets/Scripts").rglob("*.cs")
               if "Config" not in path.relative_to(ROOT / "client/Assets/Scripts").parts]
    payload = [{"path": path.relative_to(ROOT / "client").as_posix(), "content": path.read_text(encoding="utf-8-sig")} for path in sources]
    binary = REPO / "clis/code-verify/bin/Release/net8.0/CodeVerify.dll"
    assert binary.is_file() and sha(binary.with_name("rules.json")) == sha(REPO / "clis/code-verify/rules.json")
    environment = dict(os.environ, DOTNET_ROLL_FORWARD="Major")
    result = {"sourceFiles": [{"path": str(path), "sha256": sha(path)} for path in sources], "excluded": "Generated Assets/Scripts/Config only", "tool": str(binary), "toolSha256": sha(binary)}
    for mode in (None, "architecture"):
        process = subprocess.run(["dotnet", str(binary)], input=json.dumps({"files": payload, "mode": mode}),
            capture_output=True, text=True, encoding="utf-8", errors="replace", env=environment, timeout=120)
        record = {"exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
                  "result": json.loads(process.stdout) if process.returncode == 0 else None}
        result[mode or "code"] = record
    (output / "verification.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result
