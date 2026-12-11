"""Read-only source/config verification for original settlement boss condition captions."""
from pathlib import Path
import argparse, hashlib, json, zipfile, xml.etree.ElementTree as ET
from openpyxl import load_workbook

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--root", type=Path, required=True)
parser.add_argument("--request", type=Path, default=Path(__file__).with_name("configuration-request.json"))
parser.add_argument("--exported", action="store_true")
parser.add_argument("--output", type=Path)
args = parser.parse_args()
root = args.root.resolve()
request = json.loads(args.request.read_text(encoding="utf8"))
source = json.loads((root / "research/config-study/tables/tbguildlevel.json").read_text(encoding="utf8"))
battles = {row["ID"]: row for row in json.loads((root / "research/config-study/tables/tbbattle.json").read_text(encoding="utf8"))}
changes = {row["ID"]: row for row in request["mergeRows"][0]["rows"]}
languages = {row["NumID"]: row for row in request["lang"]}
assert len(changes) == len(source) == 39
assert 309158 not in languages
assert len(languages) == 37
expected_names = {}
for row in source:
    boss_conditions = [item for item in row["UpgradeCondition"] if item["Type"]["name"] == "PassedBoss"]
    assert len(boss_conditions) <= 1
    text_id = changes[row["ID"]]["RequiredBossConditionTextID"]
    if not boss_conditions:
        assert text_id == 0
        continue
    boss = battles[boss_conditions[0]["Value"]]
    expected = boss["SceneName"] + boss["BattleName"]
    assert languages[text_id]["Context"] == expected + "通关"
    assert languages[text_id]["ID"] == "TEXT_SETTLEMENT_BOSS_CONDITION_" + str(boss["ID"])
    expected_names[row["ID"]] = expected
assert len(expected_names) == 37

def source_rows(path, name):
    book = load_workbook(path, read_only=True, data_only=True)
    sheet = book[name]
    sheet.reset_dimensions()
    values = list(sheet.values)
    book.close()
    headers = values[1]
    return headers, [dict(zip(headers, row)) for row in values[3:] if row and row[0] is not None]

common_headers, common_rows = source_rows(root / "config/propCommonText.xlsx", "CommonText")
common = {int(row["NumID"]): row for row in common_rows}
header, village_rows = source_rows(root / "config/propVillage.xlsx", "HomeSettlement")
namespace = {"s": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
with zipfile.ZipFile(root / "config/propVillage.xlsx") as archive:
    cells = ET.fromstring(archive.read("xl/worksheets/sheet3.xml")).findall(".//s:c", namespace)
    addresses = [cell.attrib["r"] for cell in cells]
assert "P2" in addresses
if not args.exported:
    assert "RequiredBossConditionTextID" not in header
    assert all(not address.startswith("Q") for address in addresses)
    assert all(not (309400 <= identity <= 309436) for identity in common)
    # Existing XML cell addresses, not field count, establish that Q/17 is unused.
    assert all("".join(char for char in address if char.isalpha()) in list("ABCDEFGHIJKLMNOP") for address in addresses)
else:
    assert header[16] == "RequiredBossConditionTextID"
    for row in village_rows:
        assert row["RequiredBossConditionTextID"] == changes[row["ID"]]["RequiredBossConditionTextID"]
    for identity, expected in languages.items():
        assert common[identity]["ID"] == expected["ID"]
        assert common[identity]["Context"] == expected["Context"]
    generated = root / "client/Assets/Data/Jsons/Excels"
    configs = {name: json.loads((generated / (name + "Config.bytes")).read_text(encoding="utf-8-sig"))["data"] for name in ["HomeSettlement", "CommonText", "Language"]}
    def text(identity):
        value = str(configs["CommonText"][str(identity)]["Context"])
        try:
            language_key = str(int(value))
        except ValueError:
            return value
        return configs["Language"][language_key]
    for row in source:
        next_row = configs["HomeSettlement"][str(row["ID"])]
        identity = changes[row["ID"]]["RequiredBossConditionTextID"]
        assert next_row["RequiredBossConditionTextID"] == identity
        if identity:
            assert text(identity) == expected_names[row["ID"]] + "通关"
    assert common[309158]["ID"] == "TEXT_SETTLEMENT_BOSS"
    assert common[309158]["Context"] == "通关关卡{0}"
    assert text(309158) == "通关关卡{0}"
    code = (root / "client/Assets/Scripts/Config/client/HomeSettlementConfig.cs").read_text(encoding="utf-8-sig")
    assert "int RequiredBossConditionTextID" in code

result = {"phase": "exported" if args.exported else "request", "passed": True, "settlementRows": 39, "bossNames": 37,
          "newColumn": {"letter": "Q", "index": 17, "basis": "actual source worksheet cell references and header/type rows"},
          "commonTextIdRange": [309400, 309436], "legacyUnusedFormatIdRetained": 309158,
          "level3Condition": expected_names[3] + "通关", "nextLevel4Condition": expected_names[4] + "通关",
          "taskSourceSha256": hashlib.sha256((root / "config/propTask.xlsx").read_bytes()).hexdigest(),
          "unityOperated": False, "sourceWorkbookWritten": False}
if args.output:
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps(result, ensure_ascii=True))
