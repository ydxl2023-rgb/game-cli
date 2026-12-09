"""Audit actual138 target groups against original initial-star skill inputs; no resolver calls."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def audit(report, target_count=3, declared_parameter=False):
    skills = json.loads((ROOT / "research/config-study/tables/tbheroskill.json").read_text(encoding="utf-8"))
    skill = next(row for row in skills if row["ID"] == 1380101)
    unlocks = json.loads((ROOT / "research/config-study/tables/tbherostarmaptoskilllist.json")
        .read_text(encoding="utf-8"))
    assert next(row for row in unlocks if row["ID"] == 138)["StarMapToSkillList"]["1"] == [1380101]
    assert skill["Target"]["Type"]["name"] == "RandomEnemy" and skill["Target"]["Num"] == 3
    assert target_count == 3 or declared_parameter and target_count == 1
    observations = []
    for lane in report["formation"]:
        party = lane["members"]
        health = {member["instanceId"]: member["health"] for member in party}
        caster_ids = {member["instanceId"] for member in party if member["modelId"] == 138}
        for encounter in lane["encounters"]:
            enemies = {enemy["instanceId"] for enemy in encounter["enemies"]}
            health.update({enemy["instanceId"]: enemy["health"] for enemy in encounter["enemies"]})
            for round_ in encounter["rounds"]:
                for action in round_["actions"]:
                    if action["casterId"] in caster_ids and action["playId"] == skill["PlayId"]:
                        living = {identity for identity in enemies if health[identity] > 0}
                        assert len(action["effects"]) == 1
                        targets = [row["instanceId"] for row in action["effects"][0]["targets"]]
                        assert len(targets) == len(set(targets)) == min(target_count, len(living))
                        assert set(targets) <= living
                        observations.append({"wave": encounter["waveId"], "round": round_["number"],
                            "caster": action["casterId"], "livingEnemies": len(living), "orderedTargets": targets})
                    for effect in action["effects"]:
                        for target in effect["targets"]:
                            identity = target["instanceId"]
                            assert health[identity] + target["delta"] == target["health"]
                            health[identity] = target["health"]
    assert observations, "No actual138 active cast was observed; do not infer target coverage from model presence."
    return {"passed": True, "sourceSkill": 1380101, "initialStarOnly": True,
        "originalTargetMaximum": 3, "executedTargetMaximum": target_count,
        "declaredGenericParameterFixture": declared_parameter,
        "groups": observations, "targetCountsObserved": sorted({len(row["orderedTargets"]) for row in observations}),
        "naturalChapterEvidence": False,
        "limit": "Distinct living opposing targets, original maximum3 and ordered HP are checked. Server RNG equivalence is not claimed; damage formula/playback have separate evidence."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--target-count", type=int, choices=[1, 3], default=3)
    parser.add_argument("--declared-parameter-fixture", action="store_true")
    args = parser.parse_args()
    result = audit(json.loads(args.report.read_text(encoding="utf-8")), args.target_count, args.declared_parameter_fixture)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result))
