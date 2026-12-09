"""Adapt B's source request to the installed merger and allocate collision-free text identities."""
import hashlib
import json
from pathlib import Path
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "tools/multi-party-battle"
source = FOLDER / "b/source-table-request-060.json"
request = json.loads(source.read_text(encoding="utf8"))
request["lang"] = request.pop("commonTexts")
request["integrationSourceSha256"] = hashlib.sha256(source.read_bytes()).hexdigest()
book = load_workbook(ROOT / "config/propCommonText.xlsx", read_only=True, data_only=True)
sheet = book["CommonText"]
sheet.reset_dimensions()
values = list(sheet.values)
rows = [dict(zip(values[1], row)) for row in values[3:] if row and row[0] is not None]
book.close()
last = max(int(row["NumID"]) for row in rows)
remap = {}
for entry in request["lang"]:
    old = entry["NumID"]
    found = next((row for row in rows if row["ID"] == entry["ID"]), None)
    if found:
        entry["NumID"] = int(found["NumID"])
    else:
        last += 1
        entry["NumID"] = last
    remap[old] = entry["NumID"]
for sheet in request["sheets"]:
    for row in sheet.get("mergeRows", []):
        if row.get("NameTextID") in remap:
            row["NameTextID"] = remap[row["NameTextID"]]
request["integrationLanguageRemap"] = remap
(FOLDER / "source-table-request-battle-integrated.json").write_text(
    json.dumps(request, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
print(json.dumps({"sourceSha256": request["integrationSourceSha256"], "languageRemap": remap, "applied": False}))
