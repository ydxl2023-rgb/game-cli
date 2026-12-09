"""Compare actual frame observations with independently derived source room phases."""
from collections import defaultdict
import hashlib
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
folder = Path(sys.argv[1]).resolve()
raw = folder / sys.argv[2]
report_file = folder / sys.argv[3]
frames = json.loads(raw.read_text(encoding="utf8"))
report = json.loads(report_file.read_text(encoding="utf8"))
source_file = HERE.parent.parent / "room-flow-source/source.json"
source = json.loads(source_file.read_text(encoding="utf8"))
layout_file = HERE.parent.parent / "presentation-source/layout.json"
layout = json.loads(layout_file.read_text(encoding="utf8"))
# Original CharacterTeam.SortCharacter single-member branch: localX=-2*individualSpacing.
source_hero_standing_x = layout["sourceTeamRoots"]["hero"][0] - 2 * layout["sourceSort"]["individualSpacing"]
jumps = {hero["model"]: hero["jumpSeconds"] for hero in source["heroes"]}
lanes = sorted(report["formation"], key=lambda lane: lane["displayOrder"])
stats = defaultdict(lambda: {"samples": 0, "maxError": 0.0})
failures = []
events = []
previous = {}
previous_times = {}
previous_speeds = {}
jump_rows = {}


def check(name, error, limit, frame, room):
    stats[name]["samples"] += 1
    stats[name]["maxError"] = max(stats[name]["maxError"], abs(error))
    if abs(error) > limit:
        failures.append({"check": name, "frame": frame["frame"], "room": room["id"],
                         "error": error, "limit": limit})


def quad(elapsed, start, duration, maximum=1.0):
    progress = max(0.0, min(1.0, (elapsed - start) / duration))
    return maximum * (1 - (1 - progress) ** 2)


for frame in frames:
    if not frame.get("passages"):
        continue
    ui = frame["passages"][0]
    for room in frame["rooms"]:
        if room["closed"]:
            check("closedSequences", float(any(room.get(key) for key in
                  ("roomSequence", "entranceSequence", "heroHealthFade"))), 0, frame, room)
            check("closedCallbacks", float(room.get("encounterCallbackAttached", False)
                  or room.get("outcomeCallbackAttached", False)), 0, frame, room)
            continue
        index = round((room["x"] - 1000) / 120)
        hero = next(actor for actor in frame["actors"]
                    if actor["room"] == room["id"] and "/hero_" in actor["model"])
        model = next(name for name in jumps if name in hero["model"])
        old = previous.get(room["id"], {})
        if frame.get("progressIndicators"):
            indicators = frame["progressIndicators"][0]
            actual = [indicators[key][index] for key in ("first", "middle", "boss")]
            expected = [float(room["encounter"] == part) for part in range(3)]
            check("selectedEncounter", max(abs(a - b) for a, b in zip(actual, expected)),
                  1e-7, frame, room)
        for field, ui_field, start_field in (("boss", "warning", "bossStartUi"),
                                               ("outcomeReady", "outcomeStarted", "outcomeStartUi")):
            if room[field] and not old.get(field):
                event = {"event": field, "room": room["id"], "frame": frame["frame"],
                         "uiActive": ui[ui_field][index], "uiTime": frame["uiTime"],
                         "notificationUiTime": ui[start_field][index]}
                events.append(event)
                check(field + "SameFrameActive", float(not event["uiActive"]), 0,
                      frame, room)
                check(field + "ClockOrigin", event["uiTime"] - event["notificationUiTime"],
                      1e-6, frame, room)
        if room["boss"]:
            age = frame["uiTime"] - ui["bossStartUi"][index]
            check("bossHudAlpha", ui["bossHudAlpha"][index] - quad(age, 1.5, .25),
                  2e-5, frame, room)
            check("bossWarningVisibility", float(ui["warning"][index] != (age < 1.5)),
                  0, frame, room)
            check("bossHudVisibility", float(ui["bossHud"][index] != (age >= 1.5)),
                  0, frame, room)
        if room["outcomeReady"]:
            age = frame["uiTime"] - ui["outcomeStartUi"][index]
            check("routeShade", ui["shadeAlpha"][index] - quad(age, 0, .5, 153 / 255),
                  2e-5, frame, room)
            check("routeSeal", ui["sealAlpha"][index] - quad(age, .5, .25),
                  2e-5, frame, room)
        encounter = lanes[index]["encounters"][room["encounter"]]
        final_action = encounter["rounds"][-1]["actions"][-1]
        won = final_action["heroHp"] > 0
        death_wait = .5 if any(target["health"] == 0 for effect in final_action["effects"]
                                for target in effect["targets"]) else 0
        clear = (1.5 if room["boss"] else .2) + jumps[model] + 1.4 if won else 0
        end = room["encounter"] == len(lanes[index]["encounters"]) - 1
        exit_duration = .4 + (3 if won else 1) if end else 0
        sequence = room["roomSequence"]
        if sequence:
            check("clearExitDuration", sequence["duration"] - (death_wait + clear + exit_duration),
                  2e-6, frame, room)
            key = (index, room["encounter"])
            if hero["track"] == "jump" and key not in jump_rows:
                expected_start = death_wait + (1.5 if room["boss"] else .2)
                residual = sequence["elapsed"] - expected_start
                gap = frame["uiTime"] - previous_times.get(room["id"], frame["uiTime"])
                prior_speed = previous_speeds.get(room["id"], sequence["speed"])
                maximum_frame_speed = max(prior_speed, sequence["speed"])
                jump_rows[key] = {"index": index, "encounter": room["encounter"], "model": model,
                                  "frame": frame["frame"], "sequenceTime": sequence["elapsed"],
                                  "expectedStart": expected_start, "residual": residual,
                                  "precedingUiFrameGap": gap, "speed": sequence["speed"],
                                  "previousSpeed": prior_speed, "frameSpeedBound": maximum_frame_speed}
                check("jumpNotEarly", min(0, residual), 2e-5, frame, room)
                check("jumpFrameResidual", max(0, residual - gap * maximum_frame_speed), .03,
                      frame, room)
            if end:
                threshold = death_wait + clear + .4
                check("outcomeGate", float(room["outcomeReady"] !=
                                           (sequence["elapsed"] >= threshold - 1e-6)),
                      0, frame, room)
                if won and room["outcomeReady"]:
                    expected_x = source_hero_standing_x + 12 * max(0, min(1, (sequence["elapsed"] - threshold) / 3))
                    check("finalExitX", hero["localPosition"][0] - expected_x, 2e-4, frame, room)
        entrance = room["entranceSequence"]
        if entrance:
            part = room["encounter"]
            duration = 2 if part == 0 else 1.5
            progress = max(0, min(1, entrance["elapsed"] / duration))
            expected_room = -index * 2.3 - 5 * (part - 1 + progress) if part else -index * 2.3
            check("roomParallaxRoot", room["roomX"] - expected_room, 2e-4, frame, room)
            for group, x in enumerate(room["parallaxX"]):
                expected_group = group * (part - 1 + progress) if part else 0
                check("roomParallaxGroup" + str(group), x - expected_group, 2e-4, frame, room)
        previous[room["id"]] = room
        previous_times[room["id"]] = frame["uiTime"]
        if sequence:
            previous_speeds[room["id"]] = sequence["speed"]

expected_jumps = sum(encounter["rounds"][-1]["actions"][-1]["heroHp"] > 0
                     for lane in lanes for encounter in lane["encounters"])
if len(jump_rows) != expected_jumps:
    failures.append({"check": "observedNativeJumpPaths", "expected": expected_jumps,
                     "actual": len(jump_rows)})

result = {"scope": "Independent source-derived comparison of actual frame streams; input origin determined by the named recording, no original pixel-identity claim",
          "passed": not failures, "frames": len(frames), "events": events,
          "stats": dict(stats), "failures": failures,
          "nativeJumpPaths": list(jump_rows.values()), "expectedJumpPaths": expected_jumps,
          "inputHashes": {str(path): hashlib.sha256(path.read_bytes()).hexdigest()
                          for path in (raw, report_file, source_file, layout_file)}}
target = HERE / (folder.name + "-independent-source-room-flow.json")
target.write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({"passed": result["passed"], "failures": len(failures),
                  "frames": len(frames), "checks": len(stats), "output": str(target)}))
