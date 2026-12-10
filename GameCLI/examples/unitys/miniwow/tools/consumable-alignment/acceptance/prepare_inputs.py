"""Create explicit UI-level boundary inputs without granting money or products."""
from pathlib import Path
import hashlib
import json

PRODUCT = Path(__file__).resolve().parents[3]
SOURCE = PRODUCT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json"
SOURCE_SHA = "b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425"


def main():
    assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == SOURCE_SHA
    folder = PRODUCT / "client/Library/GameCLI/ConsumableAlignment/acceptance/inputs-r01"
    folder.mkdir(parents=True, exist_ok=False)
    original = json.loads(SOURCE.read_text(encoding="utf-8-sig"))
    before = json.loads(original["home.homeentity.village"])
    rows = []
    for level, count in [(1, 1), (11, 2), (51, 6)]:
        preferences = dict(original)
        saved = json.loads(original["home.homeentity.village"])
        saved["buildings"]["60017"] = level
        saved["buildings"]["60018"] = level
        expected = json.loads(json.dumps(before))
        expected["buildings"]["60017"] = level
        expected["buildings"]["60018"] = level
        assert saved == expected
        preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
        path = folder / ("level" + str(level) + "-preferences.json")
        path.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        rows.append({"level": level, "count": count, "path": str(path),
                     "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                     "declaredOnly": ["buildings[60017]=" + str(level), "buildings[60018]=" + str(level)],
                     "source": str(SOURCE), "sourceSha256": SOURCE_SHA,
                     "inventoryWalletOwnershipTasksSeedsUnchanged": True})
    (folder / "origins.json").write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(rows))


if __name__ == "__main__":
    main()
