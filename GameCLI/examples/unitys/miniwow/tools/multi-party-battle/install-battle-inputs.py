"""Validate exact source inputs before M imports the frozen battle presentation assets."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "tools/multi-party-battle"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def collect():
    rows = json.loads((FOLDER / "b/battle-input-v9/imports.json").read_text(encoding="utf8"))
    for row in rows:
        row["installSource"] = row.get("output", row["source"])
    effects = {}
    for name in ["extra-effects-imports.json", "extra-effects-02-imports.json", "extra-effects-03-imports.json"]:
        manifest = json.loads((FOLDER / name).read_text(encoding="utf8"))
        for bundle in manifest["bundles"]:
            assert digest(ROOT / bundle["path"]) == bundle["sha256"], bundle["path"]
        for row in manifest["assets"]:
            existing = effects.get(row["destination"])
            assert existing is None or existing["sha256"] == row["sha256"], row["destination"]
            entry = dict(row)
            entry["installSource"] = "client/Library/GameCLI/MultiPartyBattle/effects-staging/client/" + row["destination"]
            effects[row["destination"]] = entry
    rows.extend(effects.values())
    for row in rows:
        target = ROOT / "client" / row["destination"]
        assert target.resolve().is_relative_to((ROOT / "client/Assets").resolve())
        assert digest(ROOT / row["installSource"]) == row["sha256"], row
        if target.exists():
            assert digest(target) == row["sha256"], "Existing asset differs: " + str(target)
    return rows


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    arguments = parser.parse_args()
    rows = collect()
    if arguments.apply:
        for row in rows:
            target = ROOT / "client" / row["destination"]
            if not target.exists():
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(ROOT / row["installSource"], target)
        (FOLDER / "RESOURCE-MAP-battle-inputs.json").write_text(
            json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    print(json.dumps({"validated": len(rows), "applied": arguments.apply}))
