"""Reproduce the original 57-hero skill closure and mechanism-type inventory.

This reads original decoded tables and the formal product workbook. It writes only
lightweight research reports and makes no claim of runtime acceptance.
"""
import collections
import hashlib
import json
from pathlib import Path

import openpyxl


PRODUCT = Path(__file__).resolve().parents[3]
OUTPUT = Path(__file__).resolve().parent
TABLES = PRODUCT / "research/config-study/tables"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def load(name):
    rows = json.loads((TABLES / f"tb{name}.json").read_text(encoding="utf-8"))
    return {row.get("ID", row.get("Id")): row for row in rows}


def enum(value):
    if value is None:
        return "0:null"
    if isinstance(value, dict):
        return f"{value['value']}:{value['name']}"
    return str(value)


def buff_refs(row):
    data = row["Effect"] or {}
    key = data.get("Id", 0)
    refs = [data.get("BuffId", data.get("ShieldId", key if isinstance(key, int) else 0)),
            data.get("TargetBuffId", 0), data.get("AddBuffId", 0), *data.get("Ids", [])]
    return [key for key in refs if key]


def main():
    heroes, maps, skills, effects, buffs, plays, buff_plays = (
        load(name) for name in ("hero", "herostarmaptoskilllist", "heroskill",
                               "heroskilleffect", "heroskillbuff", "skillplay", "buffplay"))
    assert len(heroes) == len(maps) == 57
    origins = collections.defaultdict(set)
    direct = set()
    for hero_id, mapping in maps.items():
        assert len(mapping["StarMapToSkillList"]) == 24
        for star, selected in mapping["StarMapToSkillList"].items():
            for skill_id in selected:
                direct.add(skill_id)
                origins[("skill", skill_id)].add((hero_id, int(star)))

    closure = set(direct)
    pending = list(sorted(direct))
    while pending:
        skill_id = pending.pop()
        skill = skills[skill_id]
        if skill["Target"]["Type"]["value"] != 20:
            continue
        for child in skill["Target"]["Ids"]:
            origins[("skill", child)].update(origins[("skill", skill_id)])
            if child not in closure:
                closure.add(child)
                pending.append(child)

    effect_ids = set()
    for skill_id in closure:
        for effect_id in skills[skill_id]["Effects"]:
            effect_ids.add(effect_id)
            origins[("effect", effect_id)].update(origins[("skill", skill_id)])

    buff_ids = set()
    pending = [(effects[key], origins[("effect", key)]) for key in effect_ids]
    visited_edges = set()
    while pending:
        row, source_origins = pending.pop()
        for buff_id in buff_refs(row):
            edge = (row["$type"], row.get("ID", row.get("Id")), buff_id, tuple(sorted(source_origins)))
            if edge in visited_edges:
                continue
            visited_edges.add(edge)
            buff_ids.add(buff_id)
            before = len(origins[("buff", buff_id)])
            origins[("buff", buff_id)].update(source_origins)
            if len(origins[("buff", buff_id)]) != before:
                pending.append((buffs[buff_id], origins[("buff", buff_id)].copy()))

    play_ids = {skills[key]["PlayId"] for key in closure if skills[key]["PlayId"]}
    for skill_id in closure:
        if skills[skill_id]["PlayId"]:
            origins[("play", skills[skill_id]["PlayId"])].update(origins[("skill", skill_id)])
    for hero_id, hero in heroes.items():
        for field in ("AttackPlayId", "RebirthPlayId"):
            if hero[field]:
                play_ids.add(hero[field])
                origins[("play", hero[field])].add((hero_id, 0))

    groups = {}

    def group(name, selected, source, kind, accessor):
        values = collections.defaultdict(list)
        for key in sorted(selected):
            values[enum(accessor(source[key]))].append(key)
        groups[name] = []
        for label, keys in sorted(values.items(), key=lambda item: int(item[0].split(":")[0])):
            representative = keys[0]
            links = sorted(origins[(kind, representative)])
            groups[name].append({"type": label, "count": len(keys), "ids": keys,
                                 "representative": representative,
                                 "heroStar": list(links[0]) if links else None})

    group("skillType", closure, skills, "skill", lambda row: row["SkillType"])
    group("skillTrigger", closure, skills, "skill", lambda row: row["Trigger"]["Type"])
    group("target", closure, skills, "skill", lambda row: row["Target"]["Type"])
    group("effect", effect_ids, effects, "effect", lambda row: row["EffectType"])
    group("buffEffect", buff_ids, buffs, "buff", lambda row: row["EffectType"])
    group("buffTrigger", buff_ids, buffs, "buff", lambda row: row["TriggerType"]["Type"])
    group("buffCondition", buff_ids, buffs, "buff", lambda row: row["TriggerType"]["Condition"])
    group("buffFinish", buff_ids, buffs, "buff", lambda row: row["Finish"]["Type"])
    group("buffAdd", buff_ids, buffs, "buff", lambda row: row["AddType"])
    group("buffState", buff_ids, buffs, "buff", lambda row: row["Buffstate"])

    workbook_path = PRODUCT / "config/propFight.xlsx"
    workbook = openpyxl.load_workbook(workbook_path, read_only=True, data_only=True)
    installed = {sheet.title: {row[0] for row in list(sheet.values)[3:]} for sheet in workbook}
    buff_play_ids = {buffs[key]["PlayId"] for key in buff_ids if buffs[key]["PlayId"]}
    unusual = []
    for play_id in sorted(play_ids):
        row = plays[play_id]
        if len(row["Animations"]) > 1 or len(row["Particles"]) > 1 or row["HideModel"]:
            unusual.append({"id": play_id, "origins": sorted(origins[("play", play_id)]),
                            "animations": row["Animations"], "particles": row["Particles"],
                            "hide": row["HideModel"]})
    speed_ids = sorted(key for key in buff_ids if isinstance((buffs[key]["Effect"] or {}).get("Id"), dict)
                       and buffs[key]["Effect"]["Id"]["value"] == 10027)
    counts = {"heroes": len(heroes), "starMaps": sum(len(row["StarMapToSkillList"]) for row in maps.values()),
              "directSkills": len(direct), "skillsWithDelegates": len(closure), "effects": len(effect_ids),
              "buffs": len(buff_ids), "playsWithBasicAndRevival": len(play_ids),
              "buffPlays": len(buff_play_ids)}
    report = {
        "scope": "Original decoded 57 x 24 hero mappings; source inventory and static consumer study only",
        "counts": counts,
        "groups": groups,
        "nonSinglePlayback": unusual,
        "speedBuffs": speed_ids,
        "mutex": dict(collections.Counter(str((buffs[key]["Mutex"], buffs[key]["MutexGroup"],
                                              buffs[key]["MutexPriority"])) for key in buff_ids)),
        "missingFormalPlayRows": sorted(play_ids - installed["FightPlay"]),
        "missingFormalModelSkillRows": sorted(heroes.keys() - installed["FightModelSkill"]),
        "sourceHashes": {f"research/config-study/tables/tb{name}.json": digest(TABLES / f"tb{name}.json")
                         for name in ("hero", "herostarmaptoskilllist", "heroskill", "heroskilleffect",
                                      "heroskillbuff", "skillplay", "buffplay", "buffshow",
                                      "attribute", "totalattribute", "herolevel")},
        "formalWorkbookHash": digest(workbook_path),
    }
    (OUTPUT / "mechanism-types.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n",
                                                encoding="utf-8")
    lines = ["# 原表闭包分类（自动生成）", "", "本文件只证明静态分类，不是运行通过。", "",
             "重算：`python tools/hero-system/completion/study_mechanism_types.py`。", ""]
    for title, rows in groups.items():
        lines.extend([f"## {title}", "", "|原类型|记录数|代表ID|原英雄/最早星级|", "|---|---:|---:|---|"])
        for row in rows:
            origin = "/".join(map(str, row["heroStar"])) if row["heroStar"] else "-"
            lines.append(f"|{row['type']}|{row['count']}|{row['representative']}|{origin}|")
        lines.append("")
    (OUTPUT / "TYPE-INVENTORY.md").write_text("\n".join(lines), encoding="utf-8")
    print(json.dumps(counts))
    print("Wrote mechanism-types.json and TYPE-INVENTORY.md; no runtime acceptance implied.")


if __name__ == "__main__":
    main()
