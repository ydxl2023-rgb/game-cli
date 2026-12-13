"""Index actual source fields for independent consumer selection; never generate acceptance assertions."""
import hashlib
import json
from pathlib import Path

from prepare_playback_config import PRODUCT, original


HERE = Path(__file__).resolve().parent
R23 = Path("D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow/client/Library/GameCLI/BattleSystem/acceptance/rules-semantic-r23-execute-reject/independent-results-R.json")


def main():
    inventory = json.loads((HERE / "mechanism-types.json").read_bytes())
    buffs = original("heroskillbuff")
    old = json.loads(R23.read_bytes())

    def recorded_buffs(value):
        found = set()
        if isinstance(value, dict):
            if isinstance(value.get("buffId"), int):
                found.add(value["buffId"])
            for child in value.values():
                found.update(recorded_buffs(child))
        elif isinstance(value, list):
            for child in value:
                found.update(recorded_buffs(child))
        return found

    observed = {case["id"]: recorded_buffs(case) for case in old}
    rows = []
    consumers = {"buffTrigger": "TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics",
                 "buffCondition": "MechanicsCondition using actual state owner/other/opportunities/turns/buffId",
                 "buffFinish": "FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle",
                 "buffAdd": "AddMechanicsBuff; same owner+source+ID, rounds/max stacks; owner turn RoundReduce"}
    for name in consumers:
        for group in inventory["groups"][name]:
            identity = group["representative"]
            ids = set(group["ids"])
            rows.append(dict(group=name, type=group["type"], ids=group["ids"],
                representative=identity, heroStar=group["heroStar"], original=buffs[identity],
                consumer=consumers[name],
                oldR23RecordedStateIds={case: sorted(found & ids) for case, found in observed.items() if found & ids},
                evidenceBoundary="A recorded Buff ID proves that operation only; it does not prove every trigger/condition/finish branch or its negative boundary. Read that criterion and original fields."))
    selected = {key for group in inventory["groups"]["buffEffect"] for key in group["ids"]}
    attributes = {}
    for identity in sorted(selected):
        row = buffs[identity]
        if row["EffectType"]["value"] in (7, 19, 20, 30, 51):
            attribute = row["Effect"]["Id"]["value"]
            attributes.setdefault(attribute, []).append(identity)
    assert len(attributes) == 18 and sum(map(len, attributes.values())) == 358
    destinations = {10002: "MechanicsDamage critical Chance before current hit attributes",
        10003: "MechanicsDamage block Chance and original BlockDivisor",
        10004: "MechanicsDamage critical factor", 10005: "Attribute(1) attack scaling",
        10007: "Attribute(5) armor scaling", 10009: "MechanicsDamage incoming critical factor subtraction",
        10010: "MechanicsDamage earned counter Chance", 10014: "MechanicsBasic combo Chance",
        10018: "MechanicsDamage actual HP-loss lifesteal, not absorbed shield damage",
        10019: "MechanicsHeal outgoing heal factor", 10020: "MechanicsHeal received heal factor",
        10021: "MechanicsDamage outgoing final damage factor", 10022: "MechanicsDamage incoming final damage factor",
        10023: "MechanicsDamage nonperiodic basic/combo/counter factor",
        10025: "MechanicsDamage nonperiodic Skill factor", 10026: "MechanicsDamage incoming nonperiodic Skill factor",
        10027: "OrderParticipants new OrderVersion5 next-round effective speed",
        10030: "MechanicsDamage target evasion Chance"}
    for attribute, ids in sorted(attributes.items()):
        rows.append(dict(group="modifierAttribute", type=attribute, ids=ids, representative=ids[0],
            original=buffs[ids[0]], consumer="Stat -> " + destinations[attribute],
            oldR23RecordedStateIds={case: sorted(found & set(ids)) for case, found in observed.items() if found & set(ids)},
            evidenceBoundary="18 natural modifier IDs, not 19. Source-external 10008/10011/10024/10078 are not invented natural representatives; base Attribute1/2/5/48/49 are a separate consumer scope."))
    output = dict(scope="Source fields and old recorded-state index only; not runtime coverage or independent acceptance",
        counts=dict(trigger=23, condition=8, finish=7, add=2, modifierAttribute=18, modifierBuffRows=358),
        rows=rows, oldCriteria=[dict(id=case["id"], criterion=case["criterion"]) for case in old],
        oldResult=str(R23), oldResultSha256=hashlib.sha256(R23.read_bytes()).hexdigest(),
        sourceSha256=hashlib.sha256((PRODUCT / "research/config-study/tables/tbheroskillbuff.json").read_bytes()).hexdigest())
    (HERE / "consumer-representatives.json").write_text(json.dumps(output, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps(dict(rows=len(rows), counts=output["counts"], acceptanceClaimed=False)))


if __name__ == "__main__":
    main()
