"""Independently check approved local v3 damage/heal/target/state rules in real reports.

Uses captured opening participants and frozen configuration, never the resolver
or a substituted HeroEntity. Scheduling/combo/reaction animation still requires
separate evidence; this checker does not certify UI or a complete work order.
"""
import argparse
from fractions import Fraction
import json
from pathlib import Path
from check_party_report import load, members


def audit_effects(report, frozen):
    assert report["ruleVersion"] == 3
    rule = frozen["rule"]
    models = frozen["models"]
    waves = {row["ID"]: row for row in frozen["waves"]}
    # These are agreed local/source facts, not inferred from whatever erroneous
    # bool values an exporter happened to place in the captured inputs.
    assert models["143"]["SkillHeals"] is True
    assert models["127"]["SkillAddAttack"] is True
    assert models["129"]["SkillAddAttack"] is True
    assert models["50002"]["IsBoss"] is True
    findings, counts = [], {}
    for lane in report["formation"]:
        party = members(lane)
        actors = {actor["instanceId"]: actor for actor in party}
        hp = {key: actor["health"] for key, actor in actors.items()}
        turns, first_in_round, defense, block, lifesteal = {}, set(), {}, {}, {}
        for encounter in lane["encounters"]:
            enemies = encounter["enemies"]
            actors.update({actor["instanceId"]: actor for actor in enemies})
            hp.update({actor["instanceId"]: actor["health"] for actor in enemies})
            for round_ in encounter["rounds"]:
                for action_index, action in enumerate(round_["actions"]):
                    caster = action["casterId"]
                    actor = actors[caster]
                    model = models[str(actor["modelId"])]
                    if (round_["number"], caster) not in first_in_round:
                        first_in_round.add((round_["number"], caster))
                        turns[caster] = turns.get(caster, 0) + 1
                    own = party if caster > 0 else enemies
                    opposition = enemies if caster > 0 else party
                    skill = action["playId"] == model["SkillPlayID"] and model["SkillPlayID"] != 0
                    kind = "skill" if skill else "basic"
                    counts[(actor["modelId"], kind)] = counts.get((actor["modelId"], kind), 0) + 1
                    before_action = hp.copy()
                    if skill and model["SkillHeals"]:
                        selected = sorted((row for row in own if 0 < hp[row["instanceId"]] < row["maxHealth"]),
                            key=lambda row: (Fraction(hp[row["instanceId"]], row["maxHealth"]), row["slot"]))[:model["SkillTargetCount"]]
                        actual = [target["instanceId"] for effect in action["effects"] for target in effect["targets"]]
                        expected = [row["instanceId"] for row in selected] or [caster]
                        assert actual == expected, ("healer exact HP-ratio selection", actual, expected)
                    elif skill and model["SkillSelf"]:
                        assert len(action["effects"]) == 1 and action["effects"][0]["targets"] == [
                            {**action["effects"][0]["targets"][0], "instanceId": caster, "delta": 0, "health": hp[caster]}]
                        defense[caster] = turns[caster] + model["SkillBuffRounds"] - 1
                    prior_damage = None
                    damage_groups = 0
                    status_seen = False
                    active_lifesteal = lifesteal.get(caster, -1) >= turns[caster]
                    for effect_index, effect in enumerate(action["effects"]):
                        targets = effect["targets"]
                        is_damage = any(target["delta"] < 0 for target in targets)
                        if is_damage:
                            assert not status_seen
                            assert not (model["LifeStealBps"] and active_lifesteal and prior_damage is not None), "Missing ordered lifesteal heal before the next damage group."
                            selected = [row["instanceId"] for row in opposition if hp[row["instanceId"]] > 0]
                            amount = model["SkillTargetCount"] if skill else 1
                            actual = [target["instanceId"] for target in targets]
                            if skill and model.get("SkillRandomTargets", False):
                                expected_count = len(selected) if amount == 0 else min(amount, len(selected))
                                assert len(actual) == len(set(actual)) == expected_count, ("distinct random target count", selected, targets)
                                assert set(actual) <= set(selected), ("live opposing random targets", selected, targets)
                            else:
                                selected = selected if amount == 0 else selected[:amount]
                                assert actual == selected, ("live ordered targets", selected, targets)
                            coefficient = model["SkillDamageBps"] if skill else rule["BasisPoints"]
                            divisor = 1 if caster > 0 else waves[action["waveId"]]["DamageDivisor"]
                            dealt = 0
                            for target in targets:
                                identity = target["instanceId"]
                                victim = actors[identity]
                                expected = max(1, actor["attack"] * coefficient * rule["ArmorDenominator"] //
                                    (rule["BasisPoints"] * (rule["ArmorDenominator"] + victim["armor"]) * divisor))
                                victim_model = models[str(victim["modelId"])]
                                defensive = defense.get(identity, 0) > 0 and defense[identity] >= turns.get(identity, 0)
                                blocked = False
                                if defensive and victim_model["BlockRateBps"]:
                                    block[identity] = block.get(identity, 0) + victim_model["BlockRateBps"]
                                    if block[identity] >= rule["BasisPoints"]:
                                        block[identity] -= rule["BasisPoints"]
                                        expected = max(1, expected * rule["BlockDamageBps"] // rule["BasisPoints"])
                                        blocked = True
                                expected = min(hp[identity], expected)
                                assert target["delta"] == -expected and target["health"] == hp[identity] - expected, ("damage", action, target, expected)
                                hp[identity] -= expected
                                dealt += expected
                                findings.append({"lane": lane["number"], "round": round_["number"],
                                    "action": action_index, "effect": effect_index, "caster": caster,
                                    "target": identity, "expectedDamage": expected, "blocked": blocked})
                            prior_damage = (effect["hitIndex"], dealt)
                            damage_groups += 1
                        else:
                            assert len(targets) == 1
                            target = targets[0]
                            identity = target["instanceId"]
                            maximum = actors[identity]["maxHealth"]
                            if skill and model["SkillHeals"]:
                                requested = actor["attack"] * model["SkillDamageBps"] // rule["BasisPoints"] if any(
                                    0 < before_action[row["instanceId"]] < row["maxHealth"] for row in own) else 0
                                expected = min(maximum - hp[identity], requested)
                            elif model["LifeStealBps"] and active_lifesteal and prior_damage is not None:
                                assert identity == caster and effect["hitIndex"] == prior_damage[0]
                                expected = min(maximum - hp[identity], prior_damage[1] * model["LifeStealBps"] // rule["BasisPoints"])
                                prior_damage = None
                            else:
                                assert identity == caster and target["delta"] == 0
                                expected = 0
                                if skill and model["LifeStealBps"]:
                                    assert damage_groups > 0 and effect_index == len(action["effects"]) - 1
                                    status_seen = True
                                    lifesteal[caster] = turns[caster] + model["LifeStealRounds"] - 1
                            assert target["delta"] == expected and target["health"] == hp[identity] + expected, ("heal/state", action, target, expected)
                            hp[identity] += expected
                    if skill and model["LifeStealBps"]:
                        assert status_seen, "Boss status must follow all three damage groups, with no retroactive heal."
                    if model["LifeStealBps"] and active_lifesteal:
                        assert prior_damage is None, "Missing heal after active-lifesteal damage."
                    if skill and not model["SkillSelf"] and not model["SkillHeals"]:
                        assert 0 < damage_groups <= model["SkillHits"]
    return {"capturedV3EffectsPassed": True, "damageTargetsChecked": len(findings), "checks": findings,
        "actionCounts": [{"modelId": key[0], "kind": key[1], "count": value} for key, value in sorted(counts.items())],
        "limits": "Checks ordered live targets, approved integer damage/block clamp, exact-ratio healer selection and ordered lifesteal/status. Does not certify full action schedule/combo/counter frequency or actual model/animation/UI."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--frozen", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = audit_effects(load(args.report), load(args.frozen))
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps({key: value for key, value in result.items() if key != "checks"}))
