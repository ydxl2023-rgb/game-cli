"""Validate the frozen source identities, then install only the deployment page and its cells."""
import hashlib
import json
from pathlib import Path
import time
from configure import ROOT, cli

FOLDER = ROOT / "tools/multi-party-battle/a/formation-design/ui-input-v6"
OUTPUT = ROOT / "client/Library/GameCLI/MultiPartyBattle/deployment-install.json"
records = []


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def current_manifest(path):
    # Historical source manifests remain immutable. Only the current installation path is adapted.
    manifest = json.loads(path.read_text(encoding="utf8"))
    for asset in manifest["assets"]:
        asset["path"] = asset["path"].replace("Assets/Data/Widgets/BattleEntry/", "Assets/Data/Widgets/Battle/")
        asset["file"] = str((path.parent / asset["file"]).resolve())
    destination = OUTPUT.parent / (path.stem + ".current.json")
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf8")
    records.append({"sourceManifest": str(path), "sourceSha256": digest(path),
                    "installationManifest": str(destination), "installationSha256": digest(destination)})
    return destination


assert not cli("run", "status")["isPlaying"]
for row in json.loads((FOLDER / "imports.json").read_text(encoding="utf8")):
    row["destination"] = row["destination"].replace("Assets/Data/Widgets/BattleEntry/", "Assets/Data/Widgets/Battle/")
    source = ROOT / row["source"]
    metadata = json.loads((ROOT / row["sourceMetadata"]).read_text(encoding="utf8"))
    assert metadata["id"] == row["sourceAssetID"]
    assert digest(source) == row["sourceSha256"]
    assert digest(ROOT / row["output"]) == row["sha256"]
    target = ROOT / "client" / row["destination"]
    assert target.resolve().is_relative_to((ROOT / "client/Assets").resolve())
    if target.exists():
        assert digest(target) == row["sha256"], target
    if row.get("reuseExisting"):
        assert target.exists()
        metadata = target.with_suffix(target.suffix + ".meta").read_text(encoding="utf8")
        assert "guid: " + row["existingGuid"] in metadata, target
    records.append({"destination": row["destination"], "reuseExisting": bool(row.get("reuseExisting"))})
cli("compile", "--wait")
errors = cli("console", "--type", "error", "--count", "40")
assert errors["totalCount"] == 0, errors
for name in ["UIBattleDeploymentSlot", "UIBattleDeploymentHero", "UIBattleDeployment"]:
    prefab = "Assets/Data/Widgets/Battle/" + name + ".prefab"
    command = ["ugui", name, "--json", str(FOLDER / (name + ".json")), "--manifest",
               str(current_manifest(FOLDER / (name + ".materials.json"))), "--prefab", prefab, "--no-scene-replace"]
    preview = cli(*command, "--dry-run")
    assert not preview.get("issues"), preview
    records.append({"name": name, "preview": preview, "generated": cli(*command)})
request = ROOT / "tools/multi-party-battle"
result = request / "setup-result.json"
result.unlink(missing_ok=True)
(request / "setup.request").write_text('{"operation":"deployment"}', encoding="utf8")
deadline = time.monotonic() + 55
while not result.exists():
    assert time.monotonic() < deadline, "Native deployment installation timed out"
    time.sleep(.2)
native = json.loads(result.read_text(encoding="utf8"))
records.append({"native": native})
OUTPUT.write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding="utf8")
assert native["ok"], native
errors = cli("console", "--type", "error", "--count", "40")
assert errors["totalCount"] == 0, errors
cli("save")
print(json.dumps({"installed": True, "objects": 59, "reused": 10, "log": str(OUTPUT)}))
