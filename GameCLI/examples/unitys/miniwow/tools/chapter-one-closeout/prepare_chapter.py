"""Declare the authorized local first-to-second chapter boundary without adding later gameplay."""
import json
from pathlib import Path
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
path = ROOT / "config/propTask.xlsx"
book = load_workbook(path)
sheet = book["TaskChapter"]
headers = [cell.value for cell in sheet[2]]
column = 4
if "NextChapterID" in headers and headers.index("NextChapterID") + 1 != column:
    previous = headers.index("NextChapterID") + 1
    for row in range(1, sheet.max_row + 1):
        sheet.cell(row, previous).value = None
sheet.cell(1, column, "Local next chapter (0 stops)")
sheet.cell(2, column, "NextChapterID")
sheet.cell(3, column, "int")
for row in range(4, sheet.max_row + 1):
    sheet.cell(row, column, 2 if sheet.cell(row, 1).value == 1 else 0)
book.save(path)
manifest_path = ROOT / "tools/task-config/manifest.json"
manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
chapter = next(item for item in manifest["sheets"] if item["name"] == "TaskChapter")
if not any(item[0] == "NextChapterID" for item in chapter["columns"]):
    chapter["columns"].append(["NextChapterID", "int"])
manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print("Declared only first-chapter local successor 2; later successors remain disabled.")
