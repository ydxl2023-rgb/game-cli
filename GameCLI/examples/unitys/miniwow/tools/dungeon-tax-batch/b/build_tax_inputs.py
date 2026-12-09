"""Prepare formal UGUI input from decoded original tax geometry; never writes Unity assets."""
from pathlib import Path
import hashlib
import json
import os

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
SOURCE = json.loads((OUT / "source-tax-ui.json").read_text(encoding="utf8"))
COMPONENTS = {row["name"]: row for row in SOURCE["components"]}
SCALE = 1.5
OFFSET = (1920 - 1560 * SCALE) / 2
IMPORTS = []
INSTALLED = {}
for path in (ROOT / "client/Assets/Data/Widgets").rglob("*.png"):
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    INSTALLED.setdefault(digest, []).append(path)


def node(name, kind, x, y, width, height, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x, y=y, width=width, height=height), children=children or [])


def source_node(component, original, name, kind=None):
    row = next(row for row in COMPONENTS[component]["children"] if row["name"] == original)
    width, height = row.get("size", row.get("sourceSize", [0, 0]))
    result = node(name, kind or "Image", row["x"] * SCALE, row["y"] * SCALE + OFFSET,
                  width * SCALE, height * SCALE)
    if "textFormat" in row:
        fmt = row["textFormat"]
        result["element"] = "Text"
        result["text"] = dict(content=row.get("text") or "", fontSize=round(fmt["size"] * SCALE),
                              alignment="center" if fmt["align"] == 1 else "left",
                              color="#" + "".join(f"{v:02X}" for v in fmt["color"][:3]))
    return result


def label(name, text, x, y, width, height, size, color="#FFD900"):
    result = node(name, "Text", x, y, width, height)
    result["text"] = dict(content=text, fontSize=size, alignment="center", color=color)
    return result


def asset(package, name, targets):
    folder = ROOT / "extracted-resources/fairygui" / package
    source = next(path for path in folder.rglob(name + ".png") if path.stem == name)
    metadata = json.loads(source.with_suffix(".json").read_text(encoding="utf8"))
    digest = hashlib.sha256(source.read_bytes()).hexdigest()
    candidates = INSTALLED.get(digest, [])
    candidates.sort(key=lambda path: ("Common" not in path.parts, len(str(path))))
    destination = (candidates[0].relative_to(ROOT / "client").as_posix() if candidates
                   else f"Assets/Data/Widgets/Common/Icons/{name}.png" if package == "Common"
                   else f"Assets/Data/Widgets/Home/Tax/Images/{name}.png")
    result = dict(id=name, file=os.path.relpath(source, OUT).replace("\\", "/"),
                  path=destination, usedBy=targets)
    IMPORTS.append(dict(source=source.relative_to(ROOT).as_posix(), sourceAssetID=metadata["id"],
                        destination=destination, sha256=digest, reuseExisting=bool(candidates), uses=targets))
    return result


def write(name, children, assets, width=1080, height=1920):
    result = dict(schemaVersion="1", uiName=name,
                  referenceResolution=dict(width=round(width), height=round(height)),
                  nodes=[node(name, "Container", 0, 0, width, height, children)])
    (OUT / (name + ".json")).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    manifest = dict(schemaVersion="1", uiName=name, assets=assets)
    (OUT / (name + ".materials.json")).write_text(json.dumps(manifest, indent=2), encoding="utf8")


def panel(component):
    result = source_node(component, "panel", "Panel")
    title = label("Title", "村庄收入" if component == "TaxMainPage" else "缴税记录",
                  183, 237, 714, 74, 54)
    close_y = ((280 if component == "TaxMainPage" else 282) + 900 + 127) * SCALE + OFFSET
    close = node("CloseClick", "Button", 481.5, close_y, 120, 127.5)
    return [node("Shade", "Image", 0, 0, 1080, 1920), result, title, close]


main = panel("TaxMainPage")
main.extend([source_node("TaxMainPage", "n23", "TaxBackground"),
             source_node("TaxMainPage", "n25", "TaxAmountBackground"),
             source_node("TaxMainPage", "n6", "RateLabel"),
             source_node("TaxMainPage", "rateTxt", "Rate"),
             source_node("TaxMainPage", "n9", "GoldIcon"),
             source_node("TaxMainPage", "goldTxt", "Balance"),
             source_node("TaxMainPage", "n20", "BalanceLabel"),
             source_node("TaxMainPage", "receiveBtn", "ReceiveButton", "Button"),
             label("ReceiveLabel", "领取", 324, 1353, 420, 166.5, 69, "#FFFFFF"),
             source_node("TaxMainPage", "reportBtn", "ReportClick", "Button")])
write("UIHomeTax", main, [asset("Common", "common_bg_9", ["Panel"]),
      asset("Common", "common_button_1", ["CloseClick"]),
      asset("Common", "common_button_2", ["ReceiveButton"]),
      asset("Common", "common_bg_26_3", ["TaxAmountBackground"]),
      asset("CommonIcon", "small_gold", ["GoldIcon"]),
      asset("Tax", "guaji_bg_4", ["TaxBackground"]),
      asset("Tax", "cons_button_1", ["ReportClick"])])

report = panel("TaxReportPage")
for original, name in [("n2", "TotalLineLeft"), ("n3", "TotalLineRight"), ("n4", "TotalLabel"),
                       ("n5", "TotalIcon"), ("goldTxt", "Total"), ("n7", "RecordsLineLeft"),
                       ("n8", "RecordsLineRight"), ("n9", "RecordsLabel"), ("n10", "RecordsBackground")]:
    report.append(source_node("TaxReportPage", original, name))
rows = source_node("TaxReportPage", "reportList", "Rows", "Container")
r = rows["rect"]
rows["children"] = [node("Viewport", "Image", **dict(x=r["x"], y=r["y"], width=r["width"], height=r["height"]),
                         children=[node("Content", "Container", r["x"], r["y"], r["width"], r["height"])])]
report.append(rows)
write("UIHomeTaxReport", report, [asset("Common", "common_bg_9", ["Panel"]),
      asset("Common", "common_button_1", ["CloseClick"]),
      asset("Common", "common_line_2", ["TotalLineLeft", "TotalLineRight", "RecordsLineLeft", "RecordsLineRight"]),
      asset("Common", "common_bg_8", ["RecordsBackground"]),
      asset("Tax", "cons_icon_1", ["TotalIcon"])])
write("UIHomeTaxRecord", [label("Text", "", 0, 0, 832.5, 112, 30, "#FFF5E4")], [], 832.5, 112)
(OUT / "imports.json").write_text(json.dumps(IMPORTS, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps(dict(pages=3, exactExistingReuse=sum(row["reuseExisting"] for row in IMPORTS), imports=len(IMPORTS))))
