"""Audit actual frame observations against the delivered report, without advancing gameplay."""
from pathlib import Path
import argparse
import json


def audit(frames, report, require_multi=False, speed=1):
    lanes = report["formation"]
    hero_to_lane = {lane["hero"]["instanceId"]: index for index, lane in enumerate(lanes)}
    actions = [[action for encounter in lane["encounters"] for turn in encounter["rounds"] for action in turn["actions"]]
               for lane in lanes]
    participants = {}
    for lane in lanes:
        for person in [lane["hero"], *[enemy for encounter in lane["encounters"] for enemy in encounter["enemies"]]]:
            participants[person["instanceId"]] = (person, person["instanceId"] == lane["hero"]["instanceId"])
    mapping = {}
    seen = [set() for _ in lanes]
    encounters = [set() for _ in lanes]
    previous_cursor = {}
    observations = {}
    errors = []
    checks = 0
    multi_samples = {0: 0, 1: 0, 2: 0}
    multi_stable = {1: False, 2: False}
    multi_end = None
    multi_start = None
    for frame in frames:
        if "observerError" in frame:
            errors.append(frame)
            continue
        for room in frame["rooms"]:
            if room["closed"]:
                continue
            ident = room["id"]
            for bar in room["healthComponents"]:
                if bar["participant"] in hero_to_lane:
                    mapping[ident] = hero_to_lane[bar["participant"]]
            if ident not in mapping:
                continue
            lane_index = mapping[ident]
            cursor = room["cursor"]
            old = previous_cursor.get(ident, cursor)
            if cursor < old or cursor > old + 1:
                errors.append({"check": "monotonic action consumption", "frame": frame["frame"], "old": old, "new": cursor})
            previous_cursor[ident] = cursor
            encounters[lane_index].add(room["encounter"])
            action = room["playingAction"]
            for bar in room["healthComponents"]:
                if bar["instance"] is None:
                    continue
                person, is_hero = participants[bar["participant"]]
                expected_maximum = person.get("maxHealth") if person.get("maxHealth") is not None else 100 if is_hero else person["health"]
                if bar["maximum"] != expected_maximum:
                    errors.append({"check": "frozen maximum", "participant": bar["participant"], "actual": bar["maximum"], "expected": expected_maximum})
                checks += 1
            if action is None:
                if require_multi and lane_index == 0 and cursor == 1 and multi_start is not None and multi_end is None:
                    multi_end = frame["uiTime"]
                continue
            if cursor >= len(actions[lane_index]) or action != actions[lane_index][cursor]:
                errors.append({"check": "action identity/order", "frame": frame["frame"], "lane": lane_index, "cursor": cursor})
                continue
            seen[lane_index].add(cursor)
            choreography = action["playback"]
            times = choreography["HitTimes"]
            expected_damage = sum(room["actionTime"] + 0.00002 >= times[min(index, len(times) - 1)] + choreography["DamageDelay"]
                                  for index in range(len(action["effects"])))
            if room["nextDamage"] != expected_damage:
                errors.append({"check": "effect application boundary", "frame": frame["frame"], "lane": lane_index,
                               "cursor": cursor, "actual": room["nextDamage"], "expected": expected_damage})
            checks += 1
            observations.setdefault((lane_index, cursor), []).append((frame["uiTime"], room["actionTime"], room["nextDamage"]))
            if require_multi and lane_index == 0 and cursor == 0:
                multi_start = frame["uiTime"] if multi_start is None else multi_start
                count = room["nextDamage"]
                multi_samples[count] += 1
                if count in (1, 2):
                    applied_at = times[count - 1] + choreography["DamageDelay"]
                    # Native health uses its independent .1-second UI tween, so inspect after it can settle at either speed.
                    if room["actionTime"] >= applied_at + .25:
                        expected = {}
                        for effect in action["effects"][:count]:
                            for target in effect["targets"]:
                                expected[target["instanceId"]] = target["health"]
                        bars = {bar["participant"]: bar for bar in room["healthComponents"] if bar["instance"] is not None}
                        if all(key in bars and abs(bars[key]["displayedHealth"] - value) < .01 for key, value in expected.items()):
                            multi_stable[count] = True
    for index, lane in enumerate(lanes):
        if seen[index] != set(range(len(actions[index]))):
            errors.append({"check": "every ordered action observed", "lane": index,
                           "missing": sorted(set(range(len(actions[index]))) - seen[index])})
        if encounters[index] != set(range(len(lane["encounters"]))):
            errors.append({"check": "every room observed", "lane": index, "seen": sorted(encounters[index])})
    if require_multi:
        if not all(multi_samples.values()) or not all(multi_stable.values()) or multi_end is None:
            errors.append({"check": "two-target damage then heal coverage", "samples": multi_samples,
                           "stableActualHealth": multi_stable, "longActionEnded": multi_end is not None})
        if multi_end is not None:
            minimum = (actions[0][0]["playback"]["Duration"] + actions[0][0]["playback"]["AdditionalTime"]) / speed - .1
            if multi_end - multi_start < minimum:
                errors.append({"check": "long action completed too early", "actualUiSeconds": multi_end - multi_start, "minimum": minimum})
    return {"passed": not errors, "frames": len(frames), "checks": checks, "errors": errors,
            "observedActions": list(map(len, seen)), "expectedActions": list(map(len, actions)),
            "encounters": list(map(sorted, encounters)), "multiSamples": multi_samples,
            "multiStableActualHealth": multi_stable,
            "longActionUiSeconds": multi_end - multi_start if multi_end is not None else None,
            "scope": "Actual sampled action identity, consumption, effect groups, frozen maxima and actual tweened health. Native sampling is not an original-video pixel equality claim."}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("frames", "report", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--multi", action="store_true")
    parser.add_argument("--speed", type=int, choices=(1, 2), default=1)
    args = parser.parse_args()
    result = audit(json.loads(args.frames.read_text(encoding="utf-8")), json.loads(args.report.read_text(encoding="utf-8")), args.multi, args.speed)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"passed": result["passed"], "errors": len(result["errors"]), "checks": result["checks"]}))


if __name__ == "__main__":
    main()
