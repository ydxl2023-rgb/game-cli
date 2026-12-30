"""Verify an exported Rpg3x chapter against its source. Run from the rpg3x directory."""
import base64
from collections import Counter, deque
import json
import math
import re
from pathlib import Path
import sys


def check(ok, message):
    if not ok:
        raise ValueError(message)


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def position(p):
    return p["x"], p["z"]


def cell(pair):
    return pair[0] // 5, 255 - pair[1] // 5


def flood(grid, origin, bridge):
    visited = set()
    queue = deque([origin])
    while queue:
        x, z = queue.popleft()
        if (x, z) in visited or not (0 <= x < 256 and 0 <= z < 256):
            continue
        tile = grid[x + z * 256]
        if tile & 128 or (not bridge and tile == 6):
            continue
        visited.add((x, z))
        queue.extend(((x-1,z), (x+1,z), (x,z-1), (x,z+1)))
    return visited


def scene_points(path):
    """Read saved Unity marker positions, including moved parent groups."""
    names, transforms, result = {}, {}, {}
    if not path.exists():
        return result
    for block in path.read_text(encoding="utf-8-sig").split("--- !u!")[1:]:
        header, _, body = block.partition("\n")
        if not header.startswith(("1 &", "4 &")) or " stripped" in header:
            continue
        ident = header.split("&")[1]
        if header.startswith("1 "):
            names[ident] = re.search(r"  m_Name: (.*)", body)[1].strip("'\"")
            continue

        def values(key):
            fields = re.search(r"  m_Local" + key + r": \{([^}]+)", body)[1]
            return tuple(float(part.split(":")[1]) for part in fields.split(","))

        owner = re.search(r"  m_GameObject: \{fileID: (-?\d+)", body)[1]
        parent = re.search(r"  m_Father: \{fileID: (-?\d+)", body)[1]
        transforms[ident] = owner, parent, values("Position"), values("Scale"), values("Rotation")

    def cross(a, b):
        return tuple(a[(i+1)%3]*b[(i+2)%3] - a[(i+2)%3]*b[(i+1)%3] for i in range(3))

    for key in transforms:
        parts = []
        pos = (0, 0, 0)
        while key != "0":
            owner, key, offset, scale, q = transforms[key]
            parts.append(names[owner])
            v = tuple(a*b for a, b in zip(pos, scale))
            t = cross(q, v)
            u = cross(q, t)
            pos = tuple(offset[i]+v[i]+2*(q[3]*t[i]+u[i]) for i in range(3))
        if len(parts) >= 3 and parts[-2] in ("MonsterPoints", "SpawnPoints"):
            name = "/".join(reversed(parts[:-1]))
            check(name not in result, f"duplicate scene marker {name}")
            result[name] = math.floor(pos[0]*2), math.floor(pos[2]*2)
    check("SpawnPoints/Start" in result, "missing chapter start")
    return result


def validate(number, override=None):
    key = f"Chapter{number:03}"
    plan = read(f"config/levels/{key}.json")
    route = read(override or f"client/Assets/Data/Levels/{key}/Route.bytes")
    terrain = route["terrain"]
    if plan.get("thumbnail"):
        overview = route["thumbnail"]
        for field in ("frame", "labels"):
            check(overview[field] == plan["thumbnail"][field], f"map {field}")
        check(len(overview["labels"]) == len(plan["stages"]), "missing map button")
        if not override:
            with Path(f"client/Assets/Data/Levels/{key}/Overview.png").open("rb") as stream:
                header = stream.read(24)
            check(overview["width"] == int.from_bytes(header[16:20], "big")
                  and overview["height"] == int.from_bytes(header[20:24], "big"), "map source size")
    check(not any(o["kind"] == "Wall" for o in terrain["objects"]), "legacy wall fragments")
    if not override:
        folder = Path(f"client/Assets/Data/Levels/{key}")
        with (folder / "Landscape.png").open("rb") as stream:
            header = stream.read(24)
        check(header[:8] == bytes.fromhex("89504e470d0a1a0a") and
              header[16:24] == (1024).to_bytes(4, "big") * 2, "landscape size")
        check((folder / "Ramparts.asset").stat().st_size > 0, "missing wall mesh")

    grid = base64.b64decode(terrain["cells"], validate=True)
    check(terrain["width"] == terrain["height"] == 256 and len(grid) == 65536, "grid")
    check(all(1 <= (b & 127) <= 8 and b != 5 for b in grid), "void or walkable water")
    authored = scene_points(Path(f"client/Assets/Scenes/Levels/{key}.unity")) if not override else {}

    def marker(name, fallback):
        return authored[name] if authored else cell(fallback)

    start = marker("SpawnPoints/Start", plan["start"])
    check(start == position(terrain["start"]) and terrain["seed"] == plan["seed"], "start/seed")
    check(5 <= len(route["stages"]) == len(plan["stages"]) <= 10, "stage count")
    reachable = flood(grid, start, True)
    isolated = flood(grid, start, False)
    counts = Counter()
    used = set()
    for n, (spec, stage) in enumerate(zip(plan["stages"], route["stages"]), 1):
        region, = [r["name"] for r in plan["regions"] if r["from"] <= n <= r["to"]]
        check(stage["regionName"] == region and stage["roomName"] == spec["name"], f"name {n}")
        check(stage["number"] == n and stage["chapter"] == number and stage["version"] == 4, f"id {n}")
        camp, = stage["camps"]
        entry = marker(f"SpawnPoints/{n:02}", spec["entry"])
        check(entry == position(camp["entry"]) and entry in reachable, f"entry {n}")
        group = f"MonsterPoints/{n:02}/"
        expected = [(marker(group + f"Guard_{i:02}", p), 0) for i, p in enumerate(spec["points"], 1)]
        for key, rank in [("elite", 3), ("boss", 4)]:
            if spec.get(key):
                expected.append((marker(group + key.title(), spec[key]), rank))
        actual = [(position(m["point"]), m["rank"]) for m in camp["monsters"]]
        check(expected == actual, f"spawn mismatch {n}")
        for point, rank in actual:
            check(point not in used and point in reachable, f"blocked or duplicate {point}")
            used.add(point)
            counts[rank] += 1
    check(counts[4] == 1 and actual[-1][1] == 4, "final boss")
    if plan.get("bridge"):
        check(entry not in isolated and 6 in grid, "bypass around bridge")
    print(f"{plan['name']} stages={n} normal={counts[0]} elite={counts[3]} boss={counts[4]} "
          f"reachable={len(used)} props={len(terrain['objects'])} bridgeCut={entry not in isolated}")


if __name__ == "__main__":
    validate(int(sys.argv[1]) if len(sys.argv) > 1 else 1, *sys.argv[2:])
