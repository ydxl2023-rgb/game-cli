"""Inspect static MW-079 configuration and inactive test checkpoints. No gameplay or database writes."""
import csv
import hashlib
import json
import re
import sqlite3
import stat
from collections import Counter
from contextlib import closing
from fractions import Fraction
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
GAME = ROOT / "client/Library/GameCLI"
WORK = GAME / "RelicSystem"
CONFIG = ROOT / "client/Assets/Data/Jsons/Excels"
BASE = GAME / "Continuous/MW052-R3-113/20261218-100904-685f45d3"
SOURCE = BASE / "checkpoints/00021.json"
HASH = "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"


def regular(path):
    check = ROOT
    for part in path.relative_to(ROOT).parts:
        check = check / part
        if not check.exists() or check.lstat().st_mode == 0 or check.is_symlink():
            return False
        if getattr(check.lstat(), "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            return False
    return True


def read(path):
    assert regular(path)
    return json.loads(path.read_bytes())


def table(name):
    return {int(key): row for key, row in read(CONFIG / (name + "Config.bytes"))["data"].items()}


def eligibility():
    allowed = set(table("HomeBuildingItem")) | set(table("BlacksmithMaterial"))
    allowed.update(i for i, row in table("TaskRewardDisplay").items() if row["ShowType"] in {99, 9, 15, 4, 27, 0})
    allowed.difference_update(table("TaskSetting")[1]["AutoUseItemIDs"])
    allowed.difference_update(row["ItemID"] for row in table("DailyStage").values())
    allowed.difference_update(row["ScoreItemID"] for row in table("GrowthTrialSetting").values())
    return allowed


def pools():
    data = {}
    with (ROOT / "tools/relic-system/probabilities.csv").open(encoding="utf-8-sig") as source:
        for row in csv.DictReader(source):
            if row["branch"] in ("fragment", "whole"):
                data.setdefault(int(row["relic"]), {})[row["branch"]] = Fraction(row["probability"])
    return data


def inspect(path, definitions):
    data = {"path": str(path.relative_to(ROOT)).replace(chr(92), "/")}
    if not regular(path) or any(path.parent.glob("miniwow.db-*")):
        return dict(data, skipped="missing, linked or journal sidecar")
    before = hashlib.sha256(path.read_bytes()).hexdigest()
    with closing(sqlite3.connect(path.as_uri() + "?mode=ro&immutable=1", uri=True)) as db:
        db.execute("PRAGMA query_only=ON")
        if db.execute("PRAGMA quick_check").fetchall() != [("ok",)]:
            return dict(data, skipped="failed quick_check")
        if db.execute("SELECT initialized,chapter FROM profile WHERE slot=1").fetchone() != (2,113):
            return dict(data, skipped="not isolated chapter 113")
        task = db.execute("SELECT status FROM task WHERE id=63213").fetchone()
        receipt = db.execute("SELECT 1 FROM ledger_receipts WHERE id=63213").fetchone()
        row = db.execute("SELECT payload FROM section WHERE name='relicDraw'").fetchone()
        state = json.loads(row[0]) if row else {}
        inventory = dict(db.execute("SELECT id,amount FROM ledger_items"))
        owned = set(map(int, state.get("owned", {})))
        ready = sum(i not in owned and inventory.get(r["FragmentID"],0) >= r["Synthesis"] for i,r in definitions.items())
    if before != hashlib.sha256(path.read_bytes()).hexdigest():
        return dict(data, skipped="changed during inspection")
    return dict(data, sha256=before, task63213=bool(task == (2,) and receipt), pending=bool(state.get("pending")),
                eligible_unowned=ready, acquired=len(owned))


def scan():
    assert regular(SOURCE) and hashlib.sha256(SOURCE.read_bytes()).hexdigest() == HASH
    restoration = read(BASE / "restoration.json")
    assert restoration["exactNamespace"] and restoration["exactTyped"] and not restoration["backupActive"]
    village = json.loads(read(SOURCE)["home.homeentity.village"])
    definitions = table("RelicDefinition")
    fragments = {r["FragmentID"] for r in definitions.values()}
    assert len(fragments) == len(definitions) == 46
    gm = eligibility()
    choices = pools()
    chance = Counter()
    for key,row in definitions.items():
        weight = choices[key]
        p = weight["fragment"] / (weight["whole"] + weight["fragment"])
        chance[(row["PoolID"],row["Quality"],row["Synthesis"],p)] += 1
    probabilities = [dict(pool=pool,quality=q,threshold=k,count=n,conditional=str(p),one=float(p**k))
                     for (pool,q,k,p),n in sorted(chance.items())]
    paths = []
    for run in sorted(WORK.glob("storage-*")):
        provenance = run / "provenance.json"
        if not regular(provenance):
            continue
        evidence = read(provenance)
        if evidence.get("source_sha256") != HASH:
            continue
        checkpoint = run / "checkpoint"
        if Path(evidence["MINIWOW_SAVE_DIR"]) == checkpoint:
            paths.append(checkpoint / "miniwow.db")
    paths.extend(WORK / name / "miniwow.db" for name in ("isolated-113-ui","isolated-113-convert"))
    checks = [inspect(p, definitions) for p in paths]
    terms = set(fragments) | {83061,83062}
    hits = {}
    for path in sorted(CONFIG.glob("*.bytes")):
        if regular(path):
            found = {int(x) for x in re.findall(rb"(?<!\d)\d{5,6}(?!\d)",path.read_bytes())} & terms
            if found:
                hits[path.name] = sorted(found)
    return dict(source=str(SOURCE.relative_to(ROOT)).replace(chr(92), "/"),source_sha256=HASH,
                original_fragment_ids=sorted(fragments & set(map(int,village["items"]))),
                gm_fragments=sorted(gm & fragments),gm_boxes=sorted(gm & {83061,83062}),
                gm_scroll=190004 in gm,gm_count=len(gm),
                shop_sources=[r["ID"] for r in table("ShopGoods").values() if r["ItemID"] in terms],
                installed_id_occurrences=hits, probabilities=probabilities,
                checkpoint_count=len(checks),skipped=sum("skipped" in item for item in checks),
                eligible=sum(item.get("eligible_unowned",0) for item in checks), checkpoints=checks)


if __name__ == "__main__":
    print(json.dumps(scan(),ensure_ascii=False,indent=2))
