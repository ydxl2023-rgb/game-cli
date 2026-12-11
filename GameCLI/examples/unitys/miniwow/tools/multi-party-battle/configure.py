"""Merge scoped source-sheet schemas, then preview and apply business values through UnityCLI."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import time
from xml.etree import ElementTree
from zipfile import ZipFile
from openpyxl import load_workbook
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[2]
CLI = ROOT / "client/Library/UnityCLI/UnityCLI.exe"
OUT = ROOT / "client/Library/GameCLI/MultiPartyBattle/configuration"
OUT.mkdir(parents=True, exist_ok=True)


def cli(*arguments):
    for attempt in range(3):
        result = subprocess.run([str(CLI), "--project", str(ROOT / "client"), "--format", "json",
                                 *map(str, arguments)], capture_output=True, text=True, encoding="utf8", timeout=60)
        with (OUT / "excel.jsonl").open("a", encoding="utf8") as stream:
            stream.write(json.dumps({"args": arguments, "stdout": result.stdout, "stderr": result.stderr},
                                    ensure_ascii=False) + "\n")
        value = json.loads(result.stdout) if result.stdout.strip() else {}
        if value.get("error", {}).get("code") == "unauthorized" and attempt < 2:
            time.sleep(.2)
            continue
        if not value.get("ok"):
            raise RuntimeError(value or result.stderr)
        return value["data"]


def mutate(*arguments):
    preview = cli(*arguments, "--dry-run")
    if preview.get("issues"):
        raise RuntimeError(preview)
    return cli(*arguments)


def read_rows(path, name):
    book = load_workbook(path, read_only=True, data_only=True)
    sheet = book[name]
    sheet.reset_dimensions()
    values = list(sheet.values)
    book.close()
    return list(values[1]), [dict(zip(values[1], row)) for row in values[3:] if row and row[0] is not None]


def extend_schema(path, name, fields):
    # Installed native excel set cannot address columns absent from its header model.
    # Stage only new header/type cells; assert that every pre-existing cell value survives.
    book = load_workbook(path, read_only=True)
    sheet = book[name]
    existing = {(row_index, column_index): cell.value
                for row_index, row in enumerate(sheet, 1) for column_index, cell in enumerate(row, 1)}
    names = [cell.value for cell in sheet[2]]
    book.close()
    changes = []
    for field in fields:
        key, kind = field[:2]
        if key in names:
            continue
        column = len(names) + 1
        names.append(key)
        changes.append({"column": column, "name": key, "type": kind,
                        "comment": field[2] if len(field) > 2 else key})
    if changes:
        token = datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f")
        shutil.copy2(path, OUT / (token + "-" + path.name))
        staged = OUT / (token + "-schema.xlsx")
        # Preserve existing worksheet cells verbatim in structure, including native empty inline strings.
        # Workbook save would turn those strings into missing cells, so only extend three schema rows.
        namespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
        relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
        ns = {"s": namespace}
        ElementTree.register_namespace("", namespace)
        with ZipFile(path) as source:
            workbook_xml = ElementTree.fromstring(source.read("xl/workbook.xml"))
            relationship_id = next(item.attrib["{" + relationships + "}id"]
                                   for item in workbook_xml.find("s:sheets", ns) if item.attrib["name"] == name)
            rels = ElementTree.fromstring(source.read("xl/_rels/workbook.xml.rels"))
            target = next(item.attrib["Target"] for item in rels if item.attrib["Id"] == relationship_id)
            member = target.lstrip("/") if target.startswith("/") else "xl/" + target
            document = ElementTree.fromstring(source.read(member))
            data = document.find("s:sheetData", ns)
            for change in changes:
                for number, value in [(1, change["comment"]), (2, change["name"]), (3, change["type"])]:
                    row = next(item for item in data if item.attrib["r"] == str(number))
                    cell = ElementTree.SubElement(row, "{" + namespace + "}c",
                        {"r": get_column_letter(change["column"]) + str(number), "t": "inlineStr"})
                    inline = ElementTree.SubElement(cell, "{" + namespace + "}is")
                    ElementTree.SubElement(inline, "{" + namespace + "}t").text = value
            dimension = document.find("s:dimension", ns)
            if dimension is not None:
                dimension.attrib["ref"] = "A1:" + get_column_letter(len(names)) + str(max(row for row, _ in existing))
            with ZipFile(staged, "w") as destination:
                for item in source.infolist():
                    destination.writestr(item, ElementTree.tostring(document, encoding="utf-8", xml_declaration=True)
                                         if item.filename == member else source.read(item.filename))
        checked = load_workbook(staged, read_only=True)
        assert all(checked[name].cell(row, column).value == value
                   for (row, column), value in existing.items()), "Schema changed existing business data."
        checked.close()
        with (OUT / "schema.jsonl").open("a", encoding="utf8") as stream:
            stream.write(json.dumps({"file": str(path), "sheet": name, "newColumns": changes,
                                     "previousCellsUnchanged": True,
                                     "beforeSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                                     "afterSha256": hashlib.sha256(staged.read_bytes()).hexdigest()}) + "\n")
        shutil.copy2(staged, path)


def upsert(path, name, row, key="ID"):
    _, rows = read_rows(path, name)
    matches = [item for item in rows if str(item[key]) == str(row[key])]
    assert len(matches) <= 1, (path, name, key, row[key])
    base = ["--file", str(path), "--sheet", name, "--header-row", "2"]
    def stringify(value):
        if isinstance(value, bool):
            # The actual e2cs scalar reader accepts native Boolean cells or numeric 1/0.
            return "1" if value else "0"
        return "{" + ",".join(map(str, value)) + "}" if isinstance(value, list) else str(value)
    if not matches:
        mutate("excel", "insert", *base, "--values-json",
               json.dumps({field: stringify(value) for field, value in row.items()}, ensure_ascii=False))
    else:
        for field, value in row.items():
            if str(matches[0].get(field)) != stringify(value):
                mutate("excel", "set", *base, "--key-field", key, "--key", str(row[key]),
                       "--field", field, "--value", stringify(value))


def apply(request):
    if "sheets" in request:
        path = ROOT / request["source"]
        for sheet in request["sheets"]:
            extend_schema(path, sheet["name"], sheet.get("addColumns", []))
            for row in sheet.get("mergeRows", []):
                upsert(path, sheet["name"], row)
    for addition in request.get("addColumns", []):
        fields = [[field["name"], field["type"], field.get("comment", field["name"])]
                  for field in addition["fields"]]
        extend_schema(ROOT / addition["file"], addition["sheet"], fields)
    for merge in request.get("mergeRows", []):
        for row in merge["rows"]:
            upsert(ROOT / merge["file"], merge["sheet"], row)
    for language in request.get("lang", []):
        path = ROOT / "config/propCommonText.xlsx"
        _, rows = read_rows(path, "CommonText")
        found = next((row for row in rows if row["ID"] == language["ID"]), None)
        if language["NumID"] == "M_ALLOCATE":
            language["NumID"] = found["NumID"] if found else max(int(row["NumID"]) for row in rows) + 1
        occupied = next((row for row in rows if str(row["NumID"]) == str(language["NumID"])), None)
        assert occupied is None or occupied["ID"] == language["ID"], "CommonText numeric identity belongs to another alias."
        upsert(path, "CommonText", language, "NumID")
    with (OUT / "applied-requests.jsonl").open("a", encoding="utf8") as stream:
        stream.write(json.dumps(request, ensure_ascii=False) + "\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("requests", nargs="+", type=Path)
    arguments = parser.parse_args()
    assert not cli("run", "status")["isPlaying"]
    for path in arguments.requests:
        apply(json.loads(path.read_text(encoding="utf8")))
        print("Applied source request: " + str(path), flush=True)
