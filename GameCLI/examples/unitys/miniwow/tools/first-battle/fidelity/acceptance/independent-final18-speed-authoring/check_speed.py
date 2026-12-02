"""Independent expectations for actual control-call propagation and stable manual effect clocks."""
from pathlib import Path
import hashlib
import json
import sys

folder = Path(sys.argv[1]).resolve()
click_path = folder / "independent-speed-clicks.json"
frame_path = folder / "independent-speed-frames.json"
clicks = json.loads(click_path.read_text(encoding="utf8"))
frames = json.loads(frame_path.read_text(encoding="utf8"))
failures = []
coverage = {"entrance": 0, "completion": 0, "effects": 0, "to1": 0, "to2": 0}
clock_samples = {"1": 0, "2": 0}
particle_samples = {"1": 0, "2": 0}
portal_speed_samples = 0
maximum_clock_error = 0.0
maximum_particle_error = 0.0


def require(condition, name, detail):
    if not condition:
        failures.append({"check": name, **detail})


for click in clicks:
    before = click["before"]
    after = click["after"]
    detail = {"label": click["label"], "frame": after["frame"]}
    expected = 2 if before["runtimeSpeed"] == 1 else 1
    require(click["clicked"], "realRaycastControlDispatched", detail)
    require(before["frame"] == after["frame"] and before["uiTime"] == after["uiTime"],
            "sameCallStackNoClockAdvance", detail)
    require(after["runtimeSpeed"] == expected, "actualSpeedToggled", detail)
    coverage["to" + str(expected)] += 1
    before_effects = {effect["id"]: effect for effect in before["effects"]}
    before_lanes = {lane["id"]: lane for lane in before["lanes"]}
    for lane in after["lanes"]:
        if lane["closed"]:
            continue
        old_lane = before_lanes[lane["id"]]
        old_actors = {actor["id"]: actor for actor in old_lane["actors"]}
        for actor in lane["actors"]:
            require(actor["speed"] == expected, "actorSynchronousSpeed",
                    {**detail, "lane": lane["id"], "actor": actor["id"], "actual": actor["speed"]})
            require(actor["trackTime"] == old_actors[actor["id"]]["trackTime"]
                    and actor["trackIdentity"] == old_actors[actor["id"]]["trackIdentity"],
                    "notificationRetainsNativeTrack", {**detail, "actor": actor["id"]})
        for key in ("entrance", "completion"):
            if lane[key] is not None:
                coverage[key] += 1
                require(lane[key]["speed"] == expected, "sequenceSynchronousSpeed",
                        {**detail, "lane": lane["id"], "kind": key, "actual": lane[key]["speed"]})
                require(old_lane[key] is not None and lane[key]["elapsed"] == old_lane[key]["elapsed"],
                        "notificationDoesNotAdvanceSequence", {**detail, "lane": lane["id"], "kind": key})
    for effect in after["effects"]:
        actual_expected = expected if effect["lane"] else 1
        if effect["lane"]:
            coverage["effects"] += 1
        require(effect["speed"] == actual_expected, "effectSynchronousSpeed",
                {**detail, "effect": effect["id"], "actual": effect["speed"]})
        old = before_effects.get(effect["id"])
        if old:
            require(effect["elapsed"] == old["elapsed"], "notificationDoesNotSimulateEffect",
                    {**detail, "effect": effect["id"]})
            old_particles = {particle["id"]: particle for particle in old["particles"]}
            for particle in effect["particles"]:
                if particle["id"] in old_particles:
                    require(particle["time"] == old_particles[particle["id"]]["time"],
                            "notificationDoesNotSimulateParticles",
                            {**detail, "particle": particle["id"]})

previous = None
for frame in frames:
    if "observerError" in frame:
        require(False, "externalObserverError", frame)
        continue
    for lane in frame["lanes"]:
        if lane["closed"]:
            continue
        for actor in lane["actors"]:
            require(actor["speed"] == frame["runtimeSpeed"], "perFrameActorSpeed",
                    {"frame": frame["frame"], "actor": actor["id"],
                     "actual": actor["speed"], "expected": frame["runtimeSpeed"]})
        for key in ("entrance", "completion"):
            if lane[key] is not None:
                require(lane[key]["speed"] == frame["runtimeSpeed"], "perFrameSequenceSpeed",
                        {"frame": frame["frame"], "lane": lane["id"], "kind": key})
    for effect in frame["effects"]:
        if not effect["lane"]:
            portal_speed_samples += 1
            require(effect["speed"] == 1, "portalRetainsIndependentSpeed", {"frame": frame["frame"]})
    if previous and frame["frame"] == previous["frame"] + 1:
        old_effects = {effect["id"]: effect for effect in previous["effects"]}
        for effect in frame["effects"]:
            if not effect["lane"]:
                continue
            old = old_effects.get(effect["id"])
            if old is None or old["speed"] != effect["speed"]:
                continue
            if effect["lane"] and frame["runtimeSpeed"] != previous["runtimeSpeed"]:
                continue
            expected_delta = frame["rawDelta"] * effect["speed"]
            actual_delta = effect["elapsed"] - old["elapsed"]
            error = abs(actual_delta - expected_delta)
            maximum_clock_error = max(maximum_clock_error, error)
            clock_samples[str(int(effect["speed"]))] += 1
            require(error < 2e-5, "effectSpeedAppliedExactlyOnce",
                    {"frame": frame["frame"], "effect": effect["id"],
                     "actualDelta": actual_delta, "expectedDelta": expected_delta})
            old_particles = {particle["id"]: particle for particle in old["particles"]}
            for particle in effect["particles"]:
                old_particle = old_particles.get(particle["id"])
                if not old_particle or particle["loop"] or old_particle["time"] <= 0:
                    continue
                expected_particle_delta = expected_delta * particle["simulationSpeed"]
                expected_time = old_particle["time"] + expected_particle_delta
                if expected_time >= particle["duration"] or particle["time"] >= particle["duration"]:
                    continue
                error = abs(particle["time"] - expected_time)
                maximum_particle_error = max(maximum_particle_error, error)
                if effect["lane"]:
                    particle_samples[str(int(effect["speed"]))] += 1
                require(error < 2e-4, "actualParticleSimulationNotDoubled",
                        {"frame": frame["frame"], "particle": particle["id"], "error": error})
    previous = frame

for key, count in coverage.items():
    require(count > 0, "actualControlCoverage", {"kind": key, "samples": count})
for speed in ("1", "2"):
    require(clock_samples[speed] > 0, "actualStableClockCoverage", {"speed": speed})
    require(particle_samples[speed] > 0, "actualParticleCoverage", {"speed": speed})
require(portal_speed_samples > 0, "actualIndependentPortalCoverage", {"samples": portal_speed_samples})

result = {"passed": not failures, "coverage": coverage, "clockSamples": clock_samples,
          "particleSamples": particle_samples, "maximumClockError": maximum_clock_error,
          "portalSpeedSamples": portal_speed_samples,
          "maximumParticleError": maximum_particle_error, "failures": failures,
          "inputHashes": {path.name: hashlib.sha256(path.read_bytes()).hexdigest()
                          for path in (click_path, frame_path)}}
(folder / "independent-speed-comparison.json").write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({key: value for key, value in result.items() if key not in ("failures", "inputHashes")}))
