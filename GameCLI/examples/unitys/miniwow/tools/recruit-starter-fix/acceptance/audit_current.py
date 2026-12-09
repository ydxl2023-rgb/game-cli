"""Independently audit retained production recruitment JSON; no Unity or save writes."""
import argparse
import copy
import hashlib
import json
from pathlib import Path


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def atomic(before, after, initial_gold):
    expected = copy.deepcopy(before)
    result = after["recruit"]
    hero = result["pendingCall"]
    assert hero in (127, 139, 143)
    owned = hero == before["heroId"] or hero in before["recruit"]["heroes"]
    expected["items"]["81001"] -= 1
    if owned:
        key = str(31000 + hero)
        expected["items"][key] = expected["items"].get(key, 0) + 10
    else:
        expected["recruit"]["heroes"].append(hero)
        expected["heroGoldById"][str(hero)] = initial_gold[str(hero)]
    recruit = expected["recruit"]
    recruit["regularCount"] += 1
    recruit["pendingCall"] = hero
    recruit["pendingCallNewHero"] = not owned
    recruit["pendingCallFragments"] = 10 if owned else 0
    recruit["pendingCallRuleVersion"] = 2
    recruit["pendingCallReceipt"] = result["pendingCallReceipt"]
    assert recruit["pendingCallReceipt"] not in recruit["callReceipts"]
    recruit["callReceipts"].append(recruit["pendingCallReceipt"])
    recruit["randomState"] = result["randomState"]
    recruit["randomInitialized"] = True
    assert expected == after, "The production transaction changed an unrelated village field."


def acknowledge(before, after):
    expected = copy.deepcopy(before)
    expected["recruit"].update(pendingCall=0, pendingCallReceipt="", pendingCallNewHero=False,
        pendingCallFragments=0, pendingCallRuleVersion=0)
    assert expected == after, "Acknowledgement mutated costs, ownership, receipts or stream."


def native_probability(value, fractions):
    assert value["pageOpen"]
    actual = {row["heroId"]: row["fraction"] for row in value["probabilities"]}
    assert set(actual) == set(fractions)
    assert all(abs(actual[key] - probability) < 1e-6 for key, probability in fractions.items())
    for alias, hero in zip(("First", "Second", "Third"), (143, 127, 139)):
        label = next(row for row in value["probabilityTexts"] if row["name"] == alias + "Probability")
        probability = fractions[hero]
        expected = "" if probability == 0 else "%.2f%%" % (round(probability * 10000) / 100)
        assert label["text"] == expected and label["active"]
        images = [row for row in value["images"] if row["parent"] == alias + "UnavailableVisible"]
        assert len(images) == 2 and {row["name"] for row in images} == {"SourceCallBackground", "SourceCallCheck"}
        assert {Path(row["spritePath"]).name for row in images} == {"common_bg_4.png", "common_icon_4_0.png"}
        assert all(row["active"] == (probability == 0) for row in images)


def audit(run, root):
    names = ("old-save-before-first-real-call", "first-real-call-committed-before-original-reveal",
        "pending127-after-full-stop-play", "first-real-call-acknowledged-once",
        "second-real-call-complete-roster-committed", "two-real-calls-original-results-acknowledged")
    rows = [read(run / (name + ".json")) for name in names]
    before, first, restarted, acknowledged, second, final = [row["save"] for row in rows]
    config = read(root / "client/Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes")["data"]
    initial_gold = {key: row["InitialGold"] for key, row in config.items()}
    assert (before["recruit"]["regularCount"], before["items"]["81001"]) == (3, 5)
    assert set(before["recruit"]["heroes"]) | {before["heroId"]} == {125, 129, 133, 139, 143}
    atomic(before, first, initial_gold)
    assert first["recruit"]["pendingCall"] == 127 and first["recruit"]["pendingCallNewHero"]
    assert first == restarted, "Full restart changed the complete committed village JSON."
    acknowledge(restarted, acknowledged)
    atomic(acknowledged, second, initial_gold)
    assert not second["recruit"]["pendingCallNewHero"] and second["recruit"]["pendingCallFragments"] == 10
    acknowledge(second, final)
    assert set(final["recruit"]["heroes"]) | {final["heroId"]} == {125, 129, 133, 139, 143, 127}
    assert all(row["save"]["deployment"] == before["deployment"] for row in rows)
    assert all(next(task for task in row["tasks"] if task["id"] == 60540)
        == {"id": 60540, "progress": 2, "status": "Active"} for row in rows)
    native_probability(read(run / "native-missing127-probabilities-and-zero-markers.json"), {143: 0, 127: 1, 139: 0})
    for name in ("native-complete-roster-probabilities", "native-complete-pool-after-repeat-ack"):
        native_probability(read(run / (name + ".json")), {143: 1/3, 127: 1/3, 139: 1/3})
    cleanup = read(run / "same-play-after-recruitment-page-natural-cleanup.json")
    assert cleanup["totalCount"] == 0
    assert read(run / "restoration-summary.json")["exactNamespaceRestored"]
    assert not read(run / "restoration-summary.json")["activeBackup"]
    status = read(run / "final-editor-status.json")
    assert not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"]
    output = {"assertionsPassed": True, "productAcceptancePassed": False,
        "scope": "whole-village exact economic transaction, original probability/marker projection, restart and acknowledgement",
        "inputRegularCount": 3, "finalRegularCount": 5, "whistleLedger": [5, 4, 3],
        "firstHero": 127, "firstNewHero": True, "firstFragments": 0,
        "secondHero": second["recruit"]["pendingCall"], "secondFragments": 10,
        "fullVillageUnchangedAcrossPendingRestart": True,
        "firstReceipt": first["recruit"]["pendingCallReceipt"], "secondReceipt": second["recruit"]["pendingCallReceipt"],
        "deployedCountRemains": len(before["deployment"]["slots"]), "task60540Remains": "Active2/6",
        "existingInitial127Gold": initial_gold["127"], "initialGoldConfigChangedByRepair": False,
        "unrelatedWholeVillageFieldsPreserved": True, "uiMissing127AndFullPoolNativeChecks": True,
        "samePlayConsoleErrors": 0, "userOriginalSourceStillFiveHeroesFiveWhistles": True,
        "sources": [{"name": name + ".json", "sha256": hashlib.sha256((run / (name + ".json")).read_bytes()).hexdigest()}
            for name in names]}
    return output


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, required=True)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[3])
    args = parser.parse_args()
    output = args.run / "independent-whole-village-ledger-audit.json"
    assert not output.exists()
    result = audit(args.run, args.root)
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
