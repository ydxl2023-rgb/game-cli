"""Time-only overlays in newly staged copies. No OS clock, reward or progress mutation."""
from contextlib import closing
from datetime import date
import json
from pathlib import Path
import re
import shutil
import sqlite3
import sys

TOOLS = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(TOOLS / "save-db"))
import save_db as store

ROOT = TOOLS.parent / "client/Library/GameCLI"
PARENT = ROOT / "Continuous/MW052-R3-113/20261218-100904-685f45d3"
HASH = "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"


def overlay(raw, offset, prefix):
    trial = json.loads(raw)
    for key in prefix:
        trial = trial[key]
    assert trial["pendingTasks"] is None and trial["pendingBoxes"] is None
    startIndex = raw.index('"growthTrial":') + len('"growthTrial":') if prefix else 0
    parsed, endIndex = json.JSONDecoder().raw_decode(raw, startIndex)
    assert parsed == trial
    edit = raw[startIndex:endIndex]
    changes = {}
    for key in ("period", "lastLogin"):
        start = trial[key]
        old = f'"{key}":{start}'
        new = f'"{key}":{start+offset}'
        assert edit.count(old) == 1, key
        edit = edit.replace(old, new)
        changes["growthTrial." + key] = [start, start+offset]
    edit = raw[:startIndex] + edit + raw[endIndex:]
    frozen = json.loads(edit)
    observed = frozen
    for key in prefix:
        observed = observed[key]
    for key in ("period", "lastLogin"):
        observed[key] -= offset
    assert frozen == json.loads(raw)
    return edit, changes


def stage(work, mode):
    assert work.parent == (ROOT/"RelicSystem").resolve() and re.fullmatch(r"trial-[a-f0-9]{32}",work.name)
    today = date.today().toordinal() - 1
    if mode in ("ready","day2","day3"):
        parents={"ready":(PARENT,"00021",HASH,5,739967),
                 "day2":(ROOT/"Continuous/assisted/20261215-070714-02693c75","00011",
                         "87f7347849911ebec7a46bf1d5a068c3b6152949bc2590792ae166fbe32b7f14",2,739964),
                 "day3":(ROOT/"Continuous/Plunder-R5Main/20261217-085710-a7bf465a","00171",
                         "6340d1afeb253f6421ceac6a2e5dfb3d6f9b3e64706ebecf1932eb3a5b00c92e",3,739966)}
        parent, key, sha, day, login = parents[mode]
        proof = json.loads((parent / "restoration.json").read_bytes())
        assert proof["exactNamespace"] and proof["exactTyped"] and not proof["backupActive"]
        evidence = store.stage(parent / f"checkpoints/{key}.json",work / mode, sha)
        source = work / mode / "home.homeentity.village.json"
        raw = source.read_bytes().decode()
        trial = json.loads(raw)["growthTrial"]
        assert trial["period"] == 739964 and trial["lastLogin"] == login
        edit, changes = overlay(raw, today + 1 - day - trial["period"], ["growthTrial"])
        label = "" if mode=="ready" else mode+"-"
        (work/(label+"before-migration.json")).write_bytes(raw.encode())
        source.write_bytes(edit.encode())
        (work/(label+"after-migration.json")).write_bytes(edit.encode())
        evidence.update(changes=changes, staged=store.digest(source), localDay=today)
    else:
        src, shift = {"award":("ready",0), "last":("ready",-2), "expired":("last",-1),
                      "paid-end":("award",-3), "mixed":("ready",0), "mixed-end":("mixed",-3),
                      "milestones":("award",0), "postdraw":("last",-1), "rollback":("ready",1)}[mode]
        original = work/src/"miniwow.db"
        db, _ = store.duplicate(original,work/mode)
        for name in ("miniwow.db.initialized","home.homeentity.opening.txt","home.homeentity.village.json",
                     "task.taskcollectionentity.chapterid.json"):
            shutil.copyfile(original.parent/name,db.parent/name)
        before = work / (mode+"-source.json")
        after = work / (mode+"-copy.json")
        store.export(original,before)
        changes = {}
        if shift:
            with closing(sqlite3.connect(db)) as conn, conn:
                raw, = conn.execute("SELECT payload FROM section WHERE name='growthTrial'").fetchone()
                edit,changes = overlay(raw, shift, [])
                assert conn.execute("UPDATE section SET payload=? WHERE name='growthTrial' AND payload=?", (edit,raw)).rowcount==1
        store.export(db,after)
        frozen = json.loads(before.read_bytes())
        actual = json.loads(after.read_bytes())
        for row in frozen["tables"]["section"]:
            if row["name"]=="growthTrial" and shift:
                row["payload"], _ = overlay(row["payload"],shift,[])
        assert actual == frozen
        evidence = dict(source=str(original),sha256=store.digest(original),staged=store.digest(db),
                        localDay=today,changes=changes,before=store.digest(before),after=store.digest(after))
    (work/(mode+"-provenance.json")).write_text(json.dumps(evidence,indent=2))


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Assertions required")
    stage(Path(sys.argv[1]).resolve(),sys.argv[2])
