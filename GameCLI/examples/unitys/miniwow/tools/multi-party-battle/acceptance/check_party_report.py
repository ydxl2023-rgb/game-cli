"""Audit captured battle identities and ordered HP ledgers; never a UI verdict.

Reads exported reports only. Does not run Unity, invent outcomes, or modify saves.
For v3 normalization, supply the independently captured pre-entry input JSON:
{"heroes":[{"heroId":125,"healthPercent":100,"attributes":{...}}]}.
"""
import argparse
import hashlib
import json
from pathlib import Path


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def members(lane):
    return lane.get("members") or ([lane["hero"]] if lane.get("hero") else [])


def opening_projection(report, captured):
    source = {row["heroId"]: row for row in captured["heroes"]}
    findings = []
    for member in [member for lane in report["formation"] for member in members(lane)]:
        owned = source[member["ownedHeroId"]]
        attributes = owned["attributes"]
        assert attributes["heroId"] == member["ownedHeroId"]
        percent = owned["healthPercent"]
        assert 0 < percent <= 100
        maximum = ((attributes["baseHealth"] + attributes["equipmentHealth"]) * 100 + 575) // 576
        expected = {"maxHealth": maximum, "health": max(1, maximum * percent // 100),
                    "attack": max(1, (attributes["baseAttack"] + attributes["equipmentAttack"]) * 20 // 60),
                    "armor": max(0, (attributes["baseArmor"] + attributes["equipmentArmor"]) * 100 // 576),
                    "equipmentIds": attributes["equipmentIds"]}
        for key, value in expected.items():
            assert member[key] == value, (member["ownedHeroId"], key, member[key], value)
        findings.append({"heroId": member["ownedHeroId"], "instanceId": member["instanceId"], **expected})
    return findings


def audit(report, captured=None):
    assert report["stageId"] in [101001, 101002]
    assert len(report["formation"]) == report["lanes"] == 3
    assert sorted(lane["number"] for lane in report["formation"]) == [1, 2, 3]
    assert sorted(lane["displayOrder"] for lane in report["formation"]) == [1, 2, 3]
    allies = [member for lane in report["formation"] for member in members(lane)]
    enemies = [enemy for lane in report["formation"] for room in lane["encounters"] for enemy in room["enemies"]]
    identities = [actor["instanceId"] for actor in allies + enemies]
    assert len(set(identities)) == len(identities), "Battle instance keys must be globally unique."
    assert all(member["instanceId"] > 0 for member in allies)
    assert all(enemy["instanceId"] < 0 for enemy in enemies)
    if report["formatVersion"] >= 5:
        owned = [member["ownedHeroId"] for member in allies]
        assert all(key > 0 for key in owned) and len(set(owned)) == len(owned)
        assert all(lane.get("members") and not lane.get("hero") for lane in report["formation"])
        for lane in report["formation"]:
            assert [member["slot"] for member in members(lane)] == list(range(1, len(members(lane)) + 1))
    result = []
    all_plays = set()
    casts_by_owner = {}
    for lane in report["formation"]:
        party = members(lane)
        health = {member["instanceId"]: member["health"] for member in party}
        maxima = {member["instanceId"]: member.get("maxHealth") or 100 for member in party}
        owners = {member["instanceId"]: member.get("ownedHeroId", member["modelId"]) for member in party}
        trace = []
        previous_round = 0
        for room in lane["encounters"]:
            current_enemies = {enemy["instanceId"] for enemy in room["enemies"]}
            for enemy in room["enemies"]:
                health[enemy["instanceId"]] = enemy["health"]
                maxima[enemy["instanceId"]] = enemy.get("maxHealth") or enemy["health"]
            allowed = set(owners) | current_enemies
            for round_ in room["rounds"]:
                assert round_["number"] > previous_round
                previous_round = round_["number"]
                for index, action in enumerate(round_["actions"]):
                    caster = action["casterId"]
                    assert caster in allowed and health[caster] > 0, ("dead or wrong-wave caster", caster)
                    assert action["laneId"] == lane["id"] and action["waveId"] == room["waveId"]
                    assert action["round"] == round_["number"]
                    if caster in owners:
                        casts_by_owner[owners[caster]] = casts_by_owner.get(owners[caster], 0) + 1
                    playback = action.get("playback")
                    if report["formatVersion"] >= 4:
                        assert playback and playback["ID"] == action["playId"] and playback["HitTimes"]
                    all_plays.add(action["playId"])
                    for effect_index, effect in enumerate(action["effects"]):
                        for target in effect["targets"]:
                            identity = target["instanceId"]
                            assert identity in allowed, ("wrong-wave target", identity)
                            before = health[identity]
                            delta = target["delta"]
                            assert before > 0 or delta == 0, ("dead target changed", identity, delta)
                            assert before + delta == target["health"], (identity, before, delta, target["health"])
                            assert 0 <= target["health"] <= maxima[identity]
                            if target.get("evaded"):
                                assert delta == 0
                            health[identity] = target["health"]
                            trace.append({"wave": room["waveId"], "round": round_["number"], "action": index,
                                "effect": effect_index, "caster": caster, "target": identity,
                                "before": before, "delta": delta, "after": health[identity]})
        alive = any(health[member["instanceId"]] > 0 for member in party)
        last_enemies_dead = bool(lane["encounters"]) and all(health[enemy["instanceId"]] == 0
            for enemy in lane["encounters"][-1]["enemies"])
        if lane.get("won") is not None:
            assert lane["won"] == (alive and last_enemies_dead)
        result.append({"laneId": lane["id"], "members": len(party), "won": lane.get("won"),
            "final": {identity: health[identity] for identity in owners}, "effects": len(trace),
            "traceSha256": hashlib.sha256(json.dumps(trace, sort_keys=True).encode()).hexdigest()})
    if report["formatVersion"] >= 5:
        assert report["wins"] == sum(bool(row["won"]) for row in result)
        assert report["won"] == (report["wins"] >= 2)
    normalized = None
    if report["ruleVersion"] >= 3:
        assert captured is not None, "Actual pre-entry ownership/HP/attributes required for v3 audit."
        normalized = opening_projection(report, captured)
    return {"stage": report["stageId"], "attempt": report["attemptId"], "format": report["formatVersion"],
            "rule": report["ruleVersion"], "members": len(allies), "lanes": result,
            "castsByOwnedHero": casts_by_owner, "playIds": sorted(all_plays), "normalized": normalized,
            "passedCapturedLedgerAudit": True, "uiOrFullWorkOrderPassed": False,
            "limits": "Checks captured identity/HP ordering and approved opening normalization; skill-choice/damage formula, actual playback and UI need independent case evidence."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--opening-input", type=Path)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    outcome = audit(load(args.report), load(args.opening_input) if args.opening_input else None)
    rendered = json.dumps(outcome, ensure_ascii=False, indent=2)
    if args.output:
        args.output.write_text(rendered, encoding="utf8")
    print(rendered)
