"""Verify installed source sprites and record their exact original and Unity identities."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "tools/multi-party-battle"
rows = json.loads((FOLDER / "b/ui-input/imports.json").read_text(encoding="utf8"))
rows.append(json.loads((FOLDER / "b/ui-input-v7/resource-map.json").read_text(encoding="utf8")))
for row in rows:
    source = ROOT / row["source"]
    metadata = json.loads(source.with_suffix(".json").read_text(encoding="utf8"))
    assert metadata["id"] == row["sourceAssetID"]
    target = ROOT / "client" / row["destination"]
    assert hashlib.sha256(target.read_bytes()).hexdigest() == row["sha256"], target
    assert hashlib.sha256(source.read_bytes()).hexdigest() == row.get("sourceSha256", row["sha256"])
    row.update(sourceAssetId=metadata["id"], sourceId=metadata["source_id"],
               parentAssetId=metadata["parent_asset_id"], sprite=metadata["sprite"])
    row["unityGuid"] = next(line.split(":", 1)[1].strip()
                            for line in target.with_suffix(target.suffix + ".meta").read_text().splitlines()
                            if line.startswith("guid:"))
(FOLDER / "RESOURCE-MAP-equipment.json").write_text(
    json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
print(json.dumps({"verified": len(rows)}))
