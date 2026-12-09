"""Record installed battle inputs and generated source objects with their Unity identities."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "tools/multi-party-battle"
MANIFEST = ROOT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"


def identity(path):
    target = ROOT / "client" / path
    metadata = target.with_suffix(target.suffix + ".meta")
    guid = next(line.split(":", 1)[1].strip() for line in metadata.read_text(encoding="utf8").splitlines()
                if line.startswith("guid:"))
    return dict(destination=path, unityGuid=guid, sha256=hashlib.sha256(target.read_bytes()).hexdigest())


rows = json.loads((FOLDER / "RESOURCE-MAP-battle-inputs.json").read_text(encoding="utf8"))
for row in rows:
    installed = identity(row["destination"])
    assert installed["sha256"] == row["sha256"]
    row.update(installed)
    if row.get("sourceAssetID"):
        metadata = json.loads((ROOT / row["source"]).with_suffix(".json").read_text(encoding="utf8"))
        assert metadata["id"] == row["sourceAssetID"]
        row.update(parentAssetId=metadata["parent_asset_id"], sourceId=metadata["source_id"],
                   sprite=metadata["sprite"])
for name in ["extra-effects-source.json", "extra-effects-02-source.json", "extra-effects-03-source.json"]:
    for source in json.loads((FOLDER / name).read_text(encoding="utf8")):
        installed = identity("Assets/Data/Widgets/BattleEntry/RecoveredSkills/" + source["name"] + ".prefab")
        rows.append(dict(**installed, sourceIdentity=source["sourceIdentity"], sourceManifest=name))
for model in json.loads((FOLDER / "b/native-model-layout.json").read_text(encoding="utf8"))["models"]:
    folder = "Town/Spine" if model["model"].startswith("hero_") else "FirstBattle"
    installed = identity("Assets/Data/Scenes/" + folder + "/" + model["model"] + "/Skeleton.asset")
    rows.append(dict(**installed, modelId=model["modelId"], sourceIdentity=model))
legacy_path = ROOT / "tools/first-battle/fidelity/strict/effects.json"
baseline = json.loads((ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/manifest.json").read_text(
    encoding="utf8"))
for source in json.loads(legacy_path.read_text(encoding="utf8"))["effects"]:
    if source["name"] not in {"ef_yx_1_attack", "ef_yx_1_attack_hit"}:
        continue
    installed = identity("Assets/Data/Scenes/FirstBattle/Effects/" + source["name"] + ".prefab")
    previous = next(row for row in baseline["files"] if row["path"] == "client/" + installed["destination"])
    assert previous["sha256"] == installed["sha256"], "Legacy source effect changed"
    native = next(node for node in source["nodes"] if node["name"] == source["name"])
    rows.append(dict(**installed, sourceBundle=source["source"], gameObjectPathId=native["id"],
                     sourceEvidence=legacy_path.relative_to(ROOT).as_posix(),
                     sourceEvidenceSha256=hashlib.sha256(legacy_path.read_bytes()).hexdigest(),
                     unchangedFromS0=True, verification="Reuse the previously accepted original hierarchy."))
result = dict(originalVersion="DefaultPackage_106.202611191278",
              manifestSha256=hashlib.sha256(MANIFEST.read_bytes()).hexdigest(), assets=rows)
(FOLDER / "RESOURCE-MAP-battle.json").write_text(
    json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
print(json.dumps({"mapped": len(rows)}))
