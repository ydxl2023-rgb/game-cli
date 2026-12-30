"""Append stable material and collection labels to a staged common workbook using the project editor."""
import json
import os
import subprocess
from pathlib import Path

import openpyxl
from check import ROOT, check, index, table

CLIENT = ROOT / "client"
STAGE = CLIENT / "Library/GameCLI/RelicSystem/TextStage"
BOOK = STAGE / "input/propCommonText.xlsx"


def labels():
    items = index(table("item"), "Id")
    for row in sorted(table("relic"), key=lambda x:x["ID"]):
        key = row["ID"]
        fid = row["FragNum"]["Id"]
        yield f"TEXT_RELIC_NAME_{key}", 7900000 + key, row["RelicName"]
        yield f"TEXT_RELIC_FRAGMENT_{fid}", 7900000 + fid, items[fid]["Name"]
    for row in sorted(table("relicset"), key=lambda x:x["ID"]):
        yield "TEXT_RELIC_SET_" + str(row["ID"]), 7900000 + row["ID"], row["SetName"]
    for row in sorted(table("relicmaterialconvert"), key=lambda x:x["ID"]):
        key = row["ID"]
        yield f"TEXT_RELIC_MATERIAL_{key}", 7900000 + key, items[key]["Name"]


    yield "TEXT_RELIC_LOCKED", 7950000, "完成主线32-13且开服第2天解锁"
    for group in ("draw", "album"):
        yield from json.loads(Path(__file__).with_name(group+"-labels.json").read_text(encoding="utf-8"))


def command(action, *args):
    result = subprocess.run([str(CLIENT/"Library/UnityCLI/UnityCLI.exe"), "--project", str(CLIENT),
        "--format", "json", "excel", action, "--file", str(BOOK), "--sheet", "CommonText",
        "--header-row", "2", *args], encoding="utf-8", capture_output=True, timeout=90,
        env={**os.environ, "DOTNET_ROLL_FORWARD":"Major"})
    with (STAGE/"cli.jsonl").open("a", encoding="utf-8") as out:
        out.write(json.dumps([action, args, result.stdout, result.stderr], ensure_ascii=False)+"\n")
    response = json.loads(result.stdout)
    if result.returncode or not response["ok"] or response["data"].get("issues"):
        raise RuntimeError(str(response)[:600])
    return response["data"]


def rows(path):
    book = openpyxl.load_workbook(path, read_only=True)
    try:
        sheet = book["CommonText"]
        sheet.reset_dimensions()
        return [tuple(map(str,row[:3])) for row in sheet.values if row and row[0] is not None]
    finally:
        book.close()


def verify(common, language):
    for key, item in common.items():
        value = item["Context"]
        if value and value.lstrip("+-").isdigit():
            check(int(value) in language, True, ("language key",key,value))
    for alias, number, text in labels():
        value = common[number]["Context"]
        check(language[int(value)] if value.isdigit() else value, text, alias)
    print("Verified numeric language references across",len(common),"entries. Empty contexts:", [k for k,v in common.items() if not v["Context"]])


def append():
    original = rows(ROOT/"config/propCommonText.xlsx")
    current = rows(BOOK)
    check(current[:len(original)] == original, True, "original content")
    additions = [tuple(map(str,row)) for row in labels()]
    check(len(set(x[1] for x in additions)), len(additions), "unique label ids")
    additions = [row for row in additions if row not in original]
    for col in (0,1):
        check({r[col] for r in original}.intersection(r[col] for r in additions),set(),"existing key collision")
    check(current[len(original):], additions[:len(current)-len(original)], "resume")
    for i,row in enumerate(additions[len(current)-len(original):]):
        args = ["--values-json",json.dumps(dict(zip(("ID","NumID","Context"),row)),ensure_ascii=False)]
        preview = command("insert", *args, "--dry-run")
        check(preview["dryRun"], True, "preview")
        check(command("insert", *args)["modified"], True, "insert")
        if i%10==0:
            print(row[0],flush=True)
    check(rows(BOOK) == original + additions,True,"all original and new labels")
    command("validate")
    print("Validated",len(additions),"labels")


if __name__ == "__main__":
    append()
