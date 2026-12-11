"""Derive final05 natural ledgers only from that candidate's actual sole-fresh lineage."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
SHA = "5ced89d3c900bb9e239fc9de5d1f88c4d02e416a11d0f550363bb0d5af8bb176"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def record(path):
    return {"path": str(path.relative_to(ROOT)), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--final-run", type=Path, required=True)
    args = parser.parse_args()
    final_run = args.final_run.resolve()
    natural = read(final_run / "natural-result.json")
    assert natural["passed"] and natural["genuineFreshArchive"] and natural["MW031NewArchiveConditionSatisfied"]
    assert natural["sameFinalCandidate"] == SHA and natural["syntheticGameplayFields"] == []
    marker = ROOT / "client/Library/GameCLI/DungeonTaxBatch" / ("fresh-start-" + SHA + ".json")
    origin = read(marker)
    original_run = Path(origin["run"]).resolve()
    runs = []
    for directory in sorted((ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance").glob("20261206-*-party-dungeon-natural")):
        if not (directory / "execution-contract.json").exists():
            continue
        contract = read(directory / "execution-contract.json")
        if contract["manifestSha256"] != SHA:
            continue
        if directory != original_run:
            lineage = read(directory / "same-fresh-archive-continuation.json")
            assert Path(lineage["sourceRun"]).resolve() == original_run and lineage["syntheticGameplayFields"] == []
        runs.append(directory)
    assert original_run in runs and final_run in runs
    final_source = next(final_run.glob("*-same-candidate-natural-six-chapters-final.json"))
    state = read(final_source)
    saved = state["save"]
    assert all(row["status"] == "Claimed" for row in state["tasks"])
    random = []
    for directory in runs:
        for path in sorted(directory.glob("*-random-independent-conserved-ledger.json")):
            oracle = read(path)
            assert oracle["passed"] and oracle["gross"] == oracle["net"] + oracle["tax"]
            random.append({**record(path), "oracle": oracle})
    tax = saved["tax"]
    entries = list(tax["entries"].values())
    pending = sum(row["tax"] for row in entries if not row["submitted"])
    submitted = sum(row["tax"] for row in entries if row["submitted"])
    collected = sum(tax["collectionReceipts"].values())
    assert sum(row["gross"] for row in entries) == sum(row["net"] + row["tax"] for row in entries)
    assert submitted == tax["balance"] + collected
    income138 = sum(row["net"] for row in entries if row["heroId"] == 138)
    gear138 = saved["blacksmith"]["equipped"]["138"]
    assert gear138["recipeId"] == 110004
    recipes = read(ROOT / "client/Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes")["data"]
    price = recipes["110004"]["Price"]
    assert saved["heroGoldById"]["138"] == income138 - price
    receipts = saved["explore"]["randomEvents"]
    event_summary = {key: {name: value.get(name) for name in ["eventId", "defId", "status", "attemptId", "victories", "assemblies"]}
        for key, value in receipts.items()}
    result = {"candidateSha256": SHA, "finalCandidateNaturalFlowPassed": True,
        "syntheticGameplayFields": [], "soleFreshMarker": record(marker),
        "actualLineageRuns": [str(path.relative_to(ROOT)) for path in runs],
        "naturalResult": record(final_run / "natural-result.json"), "finalSource": record(final_source),
        "actualRandomResults": random, "finalVillageLevel": saved["settlementLevel"],
        "finalPassedStages": saved["passedStages"], "finalItems": saved["items"],
        "finalHeroWallets": {"primaryHero": saved["heroId"], "primaryGold": saved["heroGold"], "others": saved["heroGoldById"]},
        "finalBlacksmith": saved["blacksmith"], "finalTax": tax,
        "taxConservation": {"pending": pending, "submitted": submitted, "collected": collected,
            "available": tax["balance"], "allWithheld": pending + submitted},
        "finalInnRevenue": saved["innRevenue"], "normalRecruitmentCount": saved["recruit"]["regularCount"],
        "actualOwnedHeroes": [saved["heroId"], *saved["recruit"]["heroes"]],
        "deployment": saved["deployment"], "eventReceipts": event_summary,
        "completedTaskStatuses": state["tasks"], "hero138NetFromActualEntries": income138,
        "hero138ActualWeaponPrice": price, "hero138FinalPersonalGold": saved["heroGoldById"]["138"]}
    (HERE / "NATURAL-FINAL05-LEDGER.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    (HERE / "NATURAL-C05-LEDGER.json").write_bytes((HERE / "NATURAL-FINAL05-LEDGER.json").read_bytes())
    print(json.dumps({"offlineOnly": True, "actualRuns": len(runs), "actualRandomEvents": len(random),
        "hero138Net": income138, "taxConserved": True}))


if __name__ == "__main__":
    main()
