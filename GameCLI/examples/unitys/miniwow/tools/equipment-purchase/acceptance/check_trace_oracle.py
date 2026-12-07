"""Synthetic verifier selfcheck only; no Unity, input archive, or product acceptance."""
import argparse
import copy
import json
from pathlib import Path
import tempfile
from audit_trace import audit


def frame(index, seconds, owner_seconds=None, committed=False, active=True, arrived=True):
    state = {"heroId": 103, "heroGold": 10, "heroGoldById": {"139": 500072, "133": 500072},
             "items": {"76001": 18}, "blacksmith": {"nextId": 2,
                 "shelf": [{"id": 1, "recipeId": 110004}], "equipped": {}, "sold": {}, "forged": {}, "revenue": 0}}
    if committed:
        state["heroGoldById"]["139"] -= 500000
        state["blacksmith"].update(shelf=[], equipped={"139": {"id": 1, "recipeId": 110004}},
                                   sold={"110004": 1}, revenue=500000)
    purchase = {"purchaseId": "synthetic-verifier-only", "heroId": 139, "equipmentId": 1,
                "recipeId": 110004, "price": 500000, "committed": committed}
    routes = {"139": {"purchaseId": purchase["purchaseId"], "actorId": 139, "destination": [1, 0, 0],
                      "arrived": arrived, "arrivedSeconds": owner_seconds}} if owner_seconds is not None else {}
    return {"frame": index, "gameTime": seconds, "deltaTime": .1, "homePresent": True,
            "ownerContractRead": True, "purchaseContractRead": True, "purchases": [purchase] if active else [],
            "actualOwnerFields": {"routes": routes}, "economy": state,
            "actors": [{"actorId": 139, "phase": "Waiting" if arrived else "Moving",
                        "position": [1, 0, 0] if arrived else [0, 0, 0], "route": [[0, 0, 0], [1, 0, 0]]}],
            "counterPoints": [{"name": "Point_60002", "position": [1, 0, 0]}],
            "purchaseViews": [{"fields": {"visuals": {}, "results": {}}}]}


def run(output):
    frames = [frame(1, 0, active=False), frame(2, .1, 0, arrived=False), frame(3, .2, 0),
              frame(4, .4, .2), frame(5, .6, .4), frame(6, .7, .5, committed=True),
              frame(7, 2.6, 2.4, committed=True), frame(8, 2.7, committed=True, active=False),
              frame(9, 7, committed=True, active=False)]
    cancelled = [frame(1, 0, active=False), frame(2, .1, 0, arrived=False), frame(3, .2, active=False)]
    results = []
    with tempfile.TemporaryDirectory(prefix="miniwow-trace-oracle-") as temporary:
        def check(label, rows, outcome="success", rejected=False):
            target = Path(temporary) / (label + ".jsonl")
            target.write_text("\n".join(json.dumps(value) for value in rows), encoding="utf-8")
            error = None
            try:
                audit(target, 139, 1, 110004, 500000, outcome, cleanup=True)
            except AssertionError as issue:
                error = str(issue)
            assert bool(error) == rejected, (label, error, rejected)
            results.append({"label": label, "expectedRejection": rejected, "observedRejection": error})

        check("complete-exact-instance", frames)
        check("cancelled-no-economic-change", cancelled, "cancelled")
        value = copy.deepcopy(frames)
        value[5]["actualOwnerFields"]["routes"]["139"]["arrivedSeconds"] = .499
        check("early-commit", value, rejected=True)
        value = copy.deepcopy(frames)
        value[5]["economy"]["heroGoldById"]["133"] -= 1
        check("wrong-payer", value, rejected=True)
        value = copy.deepcopy(frames)
        value[5]["economy"]["blacksmith"]["shelf"] = [{"id": 1, "recipeId": 110004}]
        check("duplicated-instance", value, rejected=True)
        value = copy.deepcopy(frames)
        for row in value:
            row["purchaseContractRead"] = False
        check("missing-actual-contract", value, rejected=True)
        value = copy.deepcopy(frames)
        for row in value[3:5]:
            row["actualOwnerFields"]["routes"] = {}
        value[2]["actualOwnerFields"]["routes"] = {}
        check("no-pre-delay-window", value, rejected=True)
        value = copy.deepcopy(frames)
        value[7]["economy"]["blacksmith"]["revenue"] += 500000
        check("late-duplicate-credit", value, rejected=True)
        value = copy.deepcopy(cancelled)
        value[-1]["economy"]["heroGoldById"]["139"] -= 1
        check("cancelled-wallet-mutated", value, "cancelled", rejected=True)
        value = copy.deepcopy(frames)
        value[-1]["purchaseViews"][0]["fields"]["results"]["139"] = {"elapsed": 1}
        check("residual-result-owner", value, rejected=True)
    result = {"verifierSelfcheckOnly": True, "syntheticEvidence": True,
              "unityOperated": False, "productAcceptancePassed": False, "checks": results}
    assert not output.exists()
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"selfchecksPassed": len(results), "productAcceptancePassed": False}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    run(parser.parse_args().output)
