"""Prepare the three existing starter identities missing from the exploration dispatch pool.

This does not grant heroes, create dispatch saves, refill stamina or alter personal wallets.
The integration owner alone may apply the three rows through the installed Excel CLI.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

from prepare_regions import ROOT, apply_plan, read_sheet, read_source


def build_plan():
    recruits = {row["ID"]: row for row in read_sheet("propRecruit.xlsx", "RecruitHero")}
    current = {row["ID"]: row for row in read_sheet("propExploreDispatch.xlsx", "ExploreDispatchHero")}
    expected = {125, 127, 129, 133, 138, 139, 143}
    assert set(current) <= expected and {125, 129, 133, 138} <= set(current)
    rows = []
    for identity in [139, 127, 143]:
        source = recruits[identity]
        assert source["TaskID"] == 60219 and source["ActorID"] == {139: 10, 127: 9, 143: 11}[identity]
        row = dict(ID=identity, ActorID=source["ActorID"],
                   ReturnX=source["EndX"], ReturnY=source["EndY"], ReturnZ=source["EndZ"])
        if identity in current:
            assert current[identity] == row, ("An existing dispatch mapping changed", identity)
        rows.append(row)
    expanded = dict(current)
    expanded.update({row["ID"]: row for row in rows})
    assert set(expanded) == expected and len({row["ActorID"] for row in expanded.values()}) == 7
    native = read_source("tbglobal")[0]
    assert native["AreaMaxHeroNum"] == 6 and native["AdventureInitPower"] == 5
    paths = [ROOT / "config/propRecruit.xlsx", ROOT / "config/propExploreDispatch.xlsx"]
    original = ROOT / "research/code-study/managed/decompiled/HotUpdate"
    paths += [original / name for name in ["Zombie/BuildingHeroAI.cs", "Zombie/BuildingHeroStateExplore.cs", "ExploreSystem.cs"]]

    return dict(schema="miniwow-explore-roster/1",
                sourceHashes={str(path.relative_to(ROOT)): hashlib.sha256(path.read_bytes()).hexdigest() for path in paths},
                sheets=[dict(file="propExploreDispatch.xlsx", sheet="ExploreDispatchHero", fields=[], rows=rows)],
                supportedPool=sorted(expected), originalMaximumConcurrent=6,
                originalNewConsumerInitialPower=5,
                unchangedState="Actual ownership, existing dispatch stamina/capacity, actual HP, wallets and receipts remain untouched.",
                mechanism="Reuse existing owned-hero eligibility, real transfer/exit arrivals and source ActorID bindings.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/ExploreSystem/configuration" \
        / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-roster")
    output.mkdir(parents=True, exist_ok=True)
    plan = build_plan()
    (output / "roster-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply, rows=len(plan["sheets"][0]["rows"]),
                          supportedPool=plan["supportedPool"], maximumConcurrent=6)))


if __name__ == "__main__":
    main()
