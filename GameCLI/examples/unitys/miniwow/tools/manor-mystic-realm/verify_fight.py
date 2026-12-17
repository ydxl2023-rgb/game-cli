"""Read back the installed Mystic Realm battle room and compare every source identity."""
import json
import re
import struct
from pathlib import Path

from fight import OUT, exported
from verify_area2 import client, digest, guid, keys, lines, read

assert __debug__
bindings = json.loads((OUT/"bindings.json").read_bytes())
rules = exported("FightRule")
stages = exported("MysticRealmBattle")
room_path, = {rules[key]["RoomPath"] for key in stages}
room = client/room_path
prefab = read(room)
hud = read(client/"Assets/Data/Widgets/Battle/UIFight.prefab")
assert guid(room) in lines(hud, "stageRooms")[lines(hud, "roomPaths").index("  - " + room_path)]
identities = {}
payload = {}
for key, arrays in [
    ("monsterIds", ["monsterModels"]),
    ("textModelIds", ["textPoints", "buffPoints", "footPoints", "upPoints"]),
    ("nativeModelIds", ["nativeMeshPositions", "nativeMeshRotations", "nativeMeshScales"]),
    ("sourceEffectKeys", ["sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects"])]:
    ids = keys(prefab, key)
    identities[key] = {k:i for i,k in enumerate(ids)}
    for field in arrays:
        payload[field] = lines(prefab, field)
        assert len(payload[field]) == len(ids), field
for name, fmt in [("legacyColumns", "<i"), ("legacyBosses", "<?"), ("legacyElites", "<?")]:
    values = bytes.fromhex(re.search(r"^  "+name+r": ([\da-f]+)$", prefab, re.M)[1])
    payload[name] = [x[0] for x in struct.iter_unpack(fmt, values)]
    assert len(payload[name]) == len(identities["nativeModelIds"])

skeletons = {}
for row in bindings["models"]:
    key = row["id"]
    assert key in identities["textModelIds"]
    slot = identities["nativeModelIds"][key]
    assert payload["legacyColumns"][slot] == row["column"] and not payload["legacyBosses"][slot]
    assert payload["legacyElites"][slot] == row["isElite"]
    if row["model"] not in skeletons:
        base = room.parent/row["model"]
        skeleton = base/"MysticSkeleton.asset"
        if not skeleton.exists():
            skeleton = base/"Skeleton.asset"
        source = read(skeleton)
        assert guid(base/(row["model"]+".skel.bytes")) in source, key
        assert float(re.search(r"^  scale: (.+)$", source, re.M)[1]) == row["skeletonScale"], key
        skeletons[row["model"]] = guid(skeleton)
    assert skeletons[row["model"]] in payload["monsterModels"][identities["monsterIds"][key]], key

effects = client/"Assets/Data/Widgets/Battle/RecoveredSkills"
particles = lines(prefab, "sourceParticleKeys")
templates = lines(prefab, "sourceParticlePrefabs")
assert len(particles) == len(templates)
for row in bindings["plays"]:
    slot = identities["sourceEffectKeys"][row["id"]]
    for field, kind in [("sourceCastEffects", "cast"), ("sourceHitEffects", "hit"), ("sourceProjectileEffects", "bullet")]:
        name = row[kind]
        expected = guid(effects/(name.split("/")[-1]+".prefab")) if name else "fileID: 0"
        assert expected in payload[field][slot], (row["id"], kind)
        if kind == "cast" and name:
            assert expected in templates[particles.index("  - "+name)]
for asset in bindings["imports"]:
    assert digest(client/asset["destination"]) == asset["sha256"], asset["destination"]
report = dict(room=room_path, guid=guid(room), sha256=digest(room), bindings=digest(OUT/"bindings.json"),
              battleCount=len(stages), skeletons=len(skeletons), monsterCount=len(bindings["models"]),
              playCount=len(bindings["plays"]), importCount=len(bindings["imports"]),
              catalogCounts={k:len(v) for k,v in identities.items()})
print(report)
(OUT/"native-readback.json").write_text(json.dumps(report, indent=2))
