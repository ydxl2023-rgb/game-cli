"""Independent read-only cross-check of the frozen development runs, excluding personal data."""
from collections import Counter
from contextlib import closing
from hashlib import sha256
from pathlib import Path
import json
import sqlite3
import gzip

PROJECT = Path(__file__).resolve().parents[4]
BASE = PROJECT / "client/Library/GameCLI/RelicSystem"
BATTLE = BASE / "gates-054d4e18408d4aad85848d768f327f8e"
LEVEL = BASE / "gates-b28bd7734b994147bbaba68812a7b939"
SOURCE = PROJECT / "client/Library/GameCLI/Continuous/DFIX500-R1/20261218-070402-394e7b8c"
EXCEL = PROJECT / "client/Assets/Data/Jsons/Excels"


def digest(file):
    return sha256(file.read_bytes()).hexdigest()


def read(file):
    return json.loads(file.read_bytes())


def snapshot(path):
    with closing(sqlite3.connect(path.resolve().as_uri() + "?mode=ro", uri=True)) as db:
        assert db.execute("PRAGMA integrity_check").fetchone() == ("ok",)
        sections = {n: json.loads(p) for n, p in db.execute("SELECT name,payload FROM section")}
        current = db.execute("SELECT reportId FROM village").fetchone()[0]
        reports = [json.loads(gzip.decompress(p) if p.startswith(b"\x1f\x8b") else p) for p, in db.execute("SELECT payload FROM reports ORDER BY id")]
        assert reports[-1] == json.loads(db.execute("SELECT payload FROM reports WHERE id=?", (current,)).fetchone()[0])
        return dict(reports=reports, sections=sections, items=dict(db.execute("SELECT * FROM ledger_items")),
                    tasks=list(db.execute("SELECT * FROM task ORDER BY id")),
                    receipts={n for n, in db.execute("SELECT id FROM ledger_fightReceipts")},
                    stages={n for n, in db.execute("SELECT id FROM ledger_passedStages")})


def verify():
    source = SOURCE / "checkpoints/00009.json"
    assert digest(source) == read(BATTLE / "provenance.json")["source_sha256"] == "827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa"
    restoration = read(SOURCE / "restoration.json")
    assert restoration["exactNamespace"] and restoration["exactTyped"] and not restoration["backupActive"]
    initial = read(source)
    v = json.loads(initial["home.homeentity.village"])
    chapter = json.loads(initial["task.taskcollectionentity.chapterid"])["chapterId"]
    assert chapter == 40 and 63213 in v["receipts"]
    assert 7 in v["explore"]["unlockedAreas"] and 8 not in v["explore"]["unlockedAreas"]
    db1, db2 = [directory / "checkpoint/miniwow.db" for directory in (BATTLE, LEVEL)]
    assert digest(db1) == read(LEVEL / "provenance.json")["sha256"] == "569cbcab253a80ffc4c2f8683b58910729cecb777f07e22ad459745992d49159"
    assert digest(db2) == "422b57be7e5677a8069a5e55605a4f02d4021d867e9ddb029163a506bf5a5e18"
    assert digest(LEVEL / "source.json") == digest(LEVEL / "copy.json") == read(LEVEL / "provenance.json")["copiedFields"]
    a, b = snapshot(db1), snapshot(db2)
    stages = list(range(107008, 107041))
    assert a["stages"] - set(v["passedStages"]) == set(stages)
    assert a["sections"]["explore"]["unlockedAreas"] == list(range(1, 9))
    for k in ("tasks", "stages", "reports", "receipts"):
        assert a[k] == b[k]
    victories, rounds = Counter(), 0
    for stage, report in zip(stages, a["reports"][-33:], strict=True):
        assert read(BATTLE / f"{stage}.json") == report
        assert report["won"] and report["mode"] == 0 and report["stageId"] == stage
        assert report["attemptId"] in a["receipts"]
        victories[report["wins"]] += 1
        assert len(report["formation"]) == 3
        for lane in report["formation"]:
            assert lane["members"] and lane["encounters"]
            for wave in lane["encounters"]:
                assert wave["rounds"]
                rounds += len(wave["rounds"])
    assert len({r["attemptId"] for r in a["reports"][-33:]}) == 33
    assert "relicDraw" not in a["sections"]
    draw = read(LEVEL / "draw-0.json")
    entry = b["sections"]["relicDraw"]
    assert draw["pending"]["cost"] == 10 and len(draw["pending"]["results"]) == 10
    assert entry["revision"] == 1 and entry["progressRevision"] == 30 and entry["pending"] is None
    assert entry["owned"]["20011"]["level"] == 29 and draw["owned"]["20011"]["level"] == 0
    expected = Counter(a["items"])
    expected[190004] -= 10
    for grant in draw["pending"]["results"]:
        if grant["itemId"]:
            expected[grant["itemId"]] += grant["amount"]
    expected.update({190003: 127, 190002: 320})
    craft = read(EXCEL / "RelicCraftConfig.bytes")["data"]["190001"]
    for item, price in zip(craft["CostIDs"], craft["CostAmounts"], strict=True):
        expected[item] -= 36 * price
    expected[190001] += 36
    levels = read(EXCEL / "RelicLevelConfig.bytes")["data"]
    for level in range(1, 30):
        cost = levels[str(20011000 + level)]
        for item, price in zip(cost["CostIDs"], cost["CostAmounts"], strict=True):
            expected[item] -= price
    assert expected == Counter(b["items"])
    final = levels["20011030"]
    assert final["RequiredMap"] == 8 and final["CostIDs"] == [190001] and final["CostAmounts"] == [5]
    assert b["items"][190001] == 5
    return dict(parent=digest(source), mapEight=digest(db1), ready=digest(db2), chapter=chapter, addedStages=len(stages),
                victoriesByLaneCount=victories, rounds=rounds, drawCost=10, relic=20011, level=29,
                stoneSupply={190003: 127, 190002: 320}, materialCrafted={190001: 36}, finalAvailable=5)


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Assertions required")
    print(json.dumps(verify(), indent=2))
