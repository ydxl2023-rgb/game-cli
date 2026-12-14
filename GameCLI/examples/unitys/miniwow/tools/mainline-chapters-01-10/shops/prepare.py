"""Stage the chapter-eight shop conversations. Only the Unity owner may pass --apply."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import sys
import time

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
CLIENT = ROOT / "client"
sys.path.insert(0, str(ROOT / "tools/explore-system/configuration"))
from prepare_regions import apply_plan, read_sheet, read_source


def build():
    tasks = {r["TaskID"]: r for r in read_source("tbtask")}
    order = next(r["TaskId"] for r in read_source("tbchaptertask") if r["ID"] == 8)
    buildings = {r["BuildingType"]["value"]: r for r in read_source("tbbuilding") if r["ID"] in (60003, 60016)}
    language = {r["ID"]: r["SimpleChinese"] for r in read_source("tblanguage")}
    steps, lines, texts, assets = [], [], [], []
    for index, identity in enumerate(order):
        task = tasks[identity]
        group = task["NPCTalkID"]
        if not group:
            continue
        building = buildings[task["BuildingType"]["value"]]
        assert index > 0 and task["FinishConditionType"]["name"] == "FinishTalk"
        steps.append(dict(ID=identity, Kind=1, BuildingID=building["ID"], RequiredTaskID=order[index-1],
                          DialogueGroupID=group, HeroID=0, CostItemID=0, CostCount=0,
                          AutoClaim=0, RequiredBuildingLevel=1))
        for line in read_source("tbconversation"):
            if line["GroupID"] != group:
                continue
            assert not line["ExImage"] and line["CharacterImg"].startswith("FullBody/")
            key = line["ID"]
            name = Path(line["CharacterImg"]).name.lower() + ".png"
            source = ROOT / "extracted-resources/assets/data/ui/fullbody" / name
            destination = "Assets/Data/Widgets/Recruit/Portraits/" + name
            digest = hashlib.sha256(source.read_bytes()).hexdigest()
            asset = CLIENT / destination
            if asset.exists():
                assert hashlib.sha256(asset.read_bytes()).hexdigest() == digest, asset
            assets.append(dict(source=source.relative_to(ROOT).as_posix(), destination=destination, sha256=digest))
            speaker = 10000000 + key * 2
            for offset, field in enumerate(("CharacterName", "Content")):
                texts.append(dict(ID=f"TEXT_CONVERSATION_{key}_{field.upper()}", NumID=speaker+offset,
                                  Context=language.get(line[field], line[field])))
            lines.append(dict(ID=key, GroupID=group, SpeakerTextID=speaker, ContentTextID=speaker+1,
                              PortraitPath=destination, Direction=line["Direction"]))
    assert [s["DialogueGroupID"] for s in steps] == [3039, 3040]
    assert [r["ID"] for r in lines] == [3039001, 3040001]
    sheets = [dict(file="propRecruit.xlsx", sheet="RecruitStep", fields=[], rows=steps),
              dict(file="propRecruit.xlsx", sheet="RecruitDialogue", fields=[], rows=lines),
              dict(file="propCommonText.xlsx", sheet="CommonText", fields=[], rows=texts)]
    return dict(sheets=sheets, assets=assets)


def verify_rows(plan, required):
    for entry in plan["sheets"]:
        existing = read_sheet(entry["file"], entry["sheet"])
        by_id = {row["ID"]: row for row in existing}
        assert len(by_id) == len(existing)
        for row in entry["rows"]:
            if "NumID" in row:
                assert not any(old["NumID"] == row["NumID"] and old["ID"] != row["ID"] for old in existing)
            if required or row["ID"] in by_id:
                assert by_id.get(row["ID"]) == row, row


def import_assets(assets, output, operation):
    request = CLIENT / "Library/GameCLI/NextCapabilityBatch/conversation-setup.request"
    request.parent.mkdir(parents=True, exist_ok=True)
    for dry in (True, False):
        result = output / (operation + ("-dry.json" if dry else "-apply.json"))
        payload = dict(operation=operation, dryRun=dry, resultPath=str(result),
                       assets=[dict(source=str(ROOT / a["source"]), destination=a["destination"]) for a in assets])
        stage = output / ("request-dry.json" if dry else "request-apply.json")
        stage.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf8")
        stage.rename(request)
        for _ in range(600):
            if result.exists() and result.stat().st_size:
                break
            time.sleep(0.2)
        else:
            if request.exists() and json.loads(request.read_bytes()) == payload:
                request.unlink()
            raise TimeoutError(result)
        reply = json.loads(result.read_bytes())
        assert reply["ok"] and reply["dryRun"] == dry, reply
        if operation == "shop-entrances":
            assert {r["building"]: r["button"] for r in reply["shops"]} == {
                60002: "ForgeClick", 60016: "ArmorClick", 60003: "AccessoriesClick"}, reply
            continue
        assert len(reply["assets"]) == len(assets), reply
        if not dry:
            assert all(row["guid"] for row in reply["assets"]), reply
            for row in assets:
                assert hashlib.sha256((CLIENT / row["destination"]).read_bytes()).hexdigest() == row["sha256"]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--apply", action="store_true")
    mode.add_argument("--bind", action="store_true")
    args = parser.parse_args()
    identity = json.loads((CLIENT / "ProjectSettings/GameCLIProject.json").read_bytes())
    assert identity["projectId"] == "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"
    assert identity["unityProjectId"] == "83c29c9f-21c1-4597-9691-6707ca146fa7"
    plan = build()
    manifest = OUT / "dialogue.json"
    verify_rows(plan, False)
    if args.apply or args.bind:
        assert json.loads(manifest.read_bytes()) == plan
        run = CLIENT / "Library/GameCLI/MainlineShops" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
        run.mkdir(parents=True)
        print(run, flush=True)
        if args.bind:
            import_assets([], run, "shop-entrances")
        else:
            import_assets(plan["assets"], run, "portraits")
            apply_plan(plan, run)
            verify_rows(plan, True)
    else:
        manifest.write_text(json.dumps(plan, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(manifest)
