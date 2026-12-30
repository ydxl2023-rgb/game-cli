"""Audit lineage and recompute cumulative chapter receipts from each archived arena battle."""
import base64
import csv
import gzip
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
CLIENT = HERE.parents[2]/"client"
ROOT = CLIENT/"Library/GameCLI"
SOURCE = ROOT/"Continuous/MW052-R3-113/20261218-100904-685f45d3"


def digest(file):
    return hashlib.sha256(Path(file).read_bytes()).hexdigest()


def table(name):
    return json.loads((CLIENT/f"Assets/Data/Jsons/Excels/{name}Config.bytes").read_bytes())["data"]


if not __debug__:
    raise RuntimeError("Assertions required")
p = json.loads((SOURCE/"protection.json").read_bytes())
r = json.loads((SOURCE/"restoration.json").read_bytes())
assert p["nativeValuesStable"] and r["exactNamespace"] and r["exactTyped"]
assert r["namespaceHash"] == p["completeNamespaceCanonicalSha256"]
assert not (r["backupActive"] or r["recordingPids"] or r["errors"] or r["editor"]["isPlaying"])
for a,b,h in [("archive","mirror","sha256"), ("typed","typedMirror","typedSha256"),
              ("completeNamespace","completeNamespaceMirror","completeNamespaceSha256")]:
    assert digest(p[a]) == digest(p[b]) == p[h]
    print(a, "both", p[h])
archive = ROOT/"Joint4282/original.json"
assert digest(archive) == digest(SOURCE/"checkpoints/00021.json") == "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
raw = json.loads(archive.read_bytes())
v = json.loads(raw["home.homeentity.village"])
t = json.loads(raw["task.taskcollectionentity.chapterid"])
tasks = {x["id"]:x for x in t["tasks"]}
for key, count in [(61501,1),(61502,1),(61801,4),(62401,7)]:
    assert tasks[key]["status"] == 2 and tasks[key]["progress"] == count
    assert v["receipts"].count(key) == 1
    print(key,"claimed once, progress",count)
a = v["arena"]
assert t["chapterId"] == 113 and 64226 not in tasks and 64226 not in v["receipts"] and not a["activeCounts"]
assert a["participation"] == len(a["records"]) == 7
assert a["periods"] == {"401001":739967} and not a["pending"] and a["day"] == 739967
settings = table("ArenaSetting")["1"]
robots = table("ArenaRobot")
history = table("ArenaHistoryReward")
points = settings["InitialPoints"]
rank = -1
best = 501
with (HERE/"history.csv").open("w", encoding="utf8", newline="") as stream:
    writer = csv.writer(stream, lineterminator="\n")
    writer.writerow(["attempt","defender","version","actions","team","won","points","rank","70042","190003","70008","compressed_sha256"])
    for i, row in enumerate(reversed(a["records"]),1):
        packed = base64.b64decode(row["archive"], validate=True)
        report = json.loads(gzip.decompress(packed))
        assert row["id"] == i and report["attemptId"] == f"arena:{i}"
        assert row["uid"] == (1<<32) + report["defId"] and str(report["defId"]) in robots
        assert report["mode"] == 3 and len(report["formation"]) == 1 and report["ruleVersion"] == 4
        rounds = report["formation"][0]["encounters"][0]["rounds"]
        count = sum(len(r["actions"]) for r in rounds)
        assert count > 0
        team = [x["ownedHeroId"] for x in report["formation"][0]["members"] if x["ownedHeroId"]]
        assert len(set(team)) == len(team) and 0 < len(team) <= settings["TeamSize"]
        assert row["pointsBefore"] == points and row["rankBefore"] == rank
        prefix = "Victory" if report["won"] else "Defeat"
        points += settings[prefix+"BasePoints"] * (1 if report["won"] else -1)
        rank = 1 + sum(g["Scope"] > points for g in robots.values())
        assert row["pointsAfter"] == points and row["rankAfter"] == rank
        assert row["rewards"] == dict(zip(map(str, settings[prefix+"ItemIDs"]),settings[prefix+"Amounts"]))
        diamonds = sum(x["Amounts"][0] for x in history.values() if rank <= x["HistoryRank"] < best)
        assert row["history"] == ({"70008":diamonds} if diamonds else {})
        best = min(rank,best)
        writer.writerow([report["attemptId"],report["defId"],report["formatVersion"],count,
                         " ".join(map(str,team)),report["won"],points,rank,row["rewards"]["70042"],
                         row["rewards"]["190003"],diamonds,hashlib.sha256(packed).hexdigest()])
assert (a["points"],a["rank"],a["bestRank"],a["attack"]) == (points,rank,best,team)
print("PASS all seven reports, history grants, final attack order. No 64226 or activeCounts.")

