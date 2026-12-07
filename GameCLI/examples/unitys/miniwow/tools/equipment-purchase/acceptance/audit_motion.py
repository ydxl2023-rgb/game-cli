"""Audit actual Actor/Spine/route observations; no Unity access and no shadow clock."""
import argparse
import json
import math
from pathlib import Path


def close(actual, expected):
    return isinstance(actual, (int, float)) and abs(actual - expected) < .0002


def audit(path, hero, actor_id, expected_kinds):
    frames = [json.loads(line) for line in path.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
    assert not any(row.get("samplerError") for row in frames)
    frames = [row for row in frames if row.get("homePresent")]
    observations = {kind: [] for kind in ("purchase", "tax-ordinary", "tax-purchase", "Returning", "Recalling", "idle")}
    mismatches = []
    for frame in frames:
        actor = next((row for row in frame["actors"] if row["actorId"] == actor_id), None)
        shape = next((row for row in frame["shapes"] if row["boundActor"] == actor_id), None)
        if not actor or not shape:
            continue
        route = frame["actualOwnerFields"]["routes"].get(str(hero))
        tax = frame["actualOwnerFields"]["tax"]["routes"].get(str(hero))
        dispatch = (frame.get("dispatches") or {}).get(str(hero))
        if actor["phase"] == "Waiting" and shape["state"] == "Waiting":
            observations["idle"].append({"frame": frame["frame"], "animation": shape["animation"],
                "effectiveTimeScale": shape["componentTimeScale"] * shape["stateTimeScale"] * shape["trackTimeScale"]})
            continue
        if actor["phase"] != "Moving" or shape["state"] != "Moving":
            continue
        kind = None
        if route and not route["arrived"]:
            kind, speed, animation, scale = "purchase", 11.2, "run", 3.5 / 1.5
        elif tax and not tax["arrived"]:
            if tax.get("purchaseId"):
                kind, speed, animation, scale = "tax-purchase", 11.2, "run", 3.5 / 1.5
            else:
                kind, speed, animation, scale = "tax-ordinary", 3.2, "walk", 1
        elif dispatch and dispatch["phase"] == 5:
            kind, speed, animation, scale = "Returning", 9.6, "run", 2
        elif dispatch and dispatch["phase"] == 7:
            kind, speed, animation, scale = "Recalling", 11.2, "run", 3.5 / 1.5
        if kind is None:
            continue
        effective = shape["componentTimeScale"] * shape["stateTimeScale"] * shape["trackTimeScale"]
        evidence = {"frame": frame["frame"], "gameTime": frame["gameTime"], "speed": actor["moveSpeed"],
            "animation": shape["animation"], "effectiveTimeScale": effective, "trackTime": shape["trackTime"],
            "position": actor["position"], "route": actor["route"], "waypoint": actor["waypoint"]}
        observations[kind].append(evidence)
        if not (close(actor["moveSpeed"], speed) and shape["animation"] == animation and close(effective, scale)):
            mismatches.append({"kind": kind, "actual": evidence, "expected": [speed, animation, scale]})
    assert not mismatches, mismatches[:10]
    assert observations["idle"] and all(close(row["effectiveTimeScale"], 1) and row["animation"] == "idle"
        for row in observations["idle"]), "Real arrival did not restore idle/1."
    for kind in expected_kinds:
        rows = observations[kind]
        assert len(rows) >= 3, ("Insufficient actual moving samples", kind, len(rows))
        assert any(b["trackTime"] > a["trackTime"] for a, b in zip(rows, rows[1:])), (
            "Spine clock did not actually advance", kind)
        assert any(math.dist(a["position"], b["position"]) > .01 for a, b in zip(rows, rows[1:])), (
            "Actor position did not actually advance", kind)
    return {"trace": str(path.resolve()), "hero": hero, "actor": actor_id,
        "observations": {kind: {"samples": len(rows), "first": rows[0] if rows else None,
            "last": rows[-1] if rows else None} for kind, rows in observations.items()},
        "expectedKinds": expected_kinds, "assertionsPassed": True, "productAcceptancePassed": False,
        "scope": "Actual authoritative speed, actual installed Spine gait/multipliers/clocks and positions only."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--trace", type=Path, required=True)
    parser.add_argument("--hero", type=int, required=True)
    parser.add_argument("--actor", type=int, required=True)
    parser.add_argument("--expect", nargs="+", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert not args.output.exists()
    result = audit(args.trace, args.hero, args.actor, args.expect)
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
