"""Check Editor evidence and read-only asset preservation; never writes Unity assets."""
import hashlib
import json
import re
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parent.parent
CLIENT = PRODUCT / "client"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def blocks(text):
    return {key: header + body for header, key, body in re.findall(
        r"(--- !u!\d+ &(\d+)\n)(.*?)(?=--- !u!|\Z)", text, re.S)}


def guid(path):
    return re.search(r"guid: (\w+)", path.read_text(encoding="utf-8-sig")).group(1)


rules = read(HERE / "layout-rules.json")
metadata_guid = guid(CLIENT / "LocalPackages/com.oathx.widget/Runtime/Metadata/Metadata.cs.meta")
preservation = []
for rule in rules:
    relative = Path(rule["asset"])
    before = HERE / "before/client" / relative
    after = CLIENT / relative
    old = before.read_text(encoding="utf-8-sig")
    new = after.read_text(encoding="utf-8-sig")
    previous = blocks(old)
    current = blocks(new)
    metadata = [key for key, value in previous.items() if "guid: " + metadata_guid in value]
    row = {
        "asset": relative.as_posix(),
        "sameGuid": guid(before.with_suffix(".prefab.meta")) == guid(after.with_suffix(".prefab.meta")),
        "removedOriginalObjectIds": sorted(previous.keys() - current.keys()),
        "metadataCount": len(metadata),
        "unchangedMetadata": all(previous[key] == current.get(key) for key in metadata),
        "changed": old != new,
        "sha256": digest(after),
    }
    assert row["sameGuid"] and row["unchangedMetadata"] and not row["removedOriginalObjectIds"], row
    preservation.append(row)
(HERE / "asset-preservation.json").write_text(json.dumps(preservation, indent=2) + "\n", encoding="utf-8")

render_summary = []
for phase in ["after", "after-safe"]:
    rows = read(HERE / phase / "renders.json")
    for row in rows:
        assert row["rootSize"] == [1080, row["height"]], row["file"]
        for button in row["buttons"]:
            assert button["insideScreen"] and button["insideSafeArea"], (row["file"], button)
    variants = list(dict.fromkeys((row["asset"], row["variant"]) for row in rows))
    for asset, variant in variants:
        group = [row for row in rows if (row["asset"], row["variant"]) == (asset, variant)]
        assert [row["height"] for row in group] == [1920, 2160, 2340, 2400]
        sheet = Image.new("RGB", (1200, 710), "#333333")
        draw = ImageDraw.Draw(sheet)
        for index, row in enumerate(group):
            with Image.open(HERE / phase / row["file"]) as source:
                source.thumbnail((290, 660))
                sheet.paste(source, (index * 300 + (300 - source.width) // 2, 30))
            draw.text((index * 300 + 20, 8), str(row["height"]), fill="white")
        sheet.save(HERE / phase / (Path(asset).parent.name + "-" + Path(asset).stem
                                  + "-" + variant + "-contact.png"))
    render_summary.append({"phase": phase, "previews": len(rows), "variants": len(variants),
                           "buttonBounds": sum(len(row["buttons"]) for row in rows), "failures": 0})

native = read(HERE / "native-validation.json")
assert len(native["assets"]) == 32
for row in native["assets"]:
    assert row["missingScripts"] == row["invalidBindings"] == 0 and not row["missingReferences"], row
for row in native["isolatedRoomProjection"]:
    assert row["created"] and row["cameraBound"]
    assert abs(row["surfaceHeight"] - row["texture"][1]) <= .5
assert read(HERE / "verify-code-final.json")["passed"]
assert read(HERE / "verify-architecture-final.json")["passed"]
assert read(HERE / "idempotence.json")["passed"]
assert read(HERE / "editor-errors-final.json")["data"]["totalCount"] == 0
assert read(HERE / "play/console.json")["data"]["totalCount"] == 0
for height in [1920, 2160, 2340, 2400]:
    observation = read(HERE / f"play/opening-{height}.json")
    snapshot = json.loads(observation["data"]["returnSummary"])
    assert snapshot["screen"] == [1080, height]
    assert all(canvas["reference"] == [1080, 1920] and canvas["match"] == 0
               and canvas["mode"] == "MatchWidthOrHeight" for canvas in snapshot["canvases"])

sources = list(CLIENT.glob("Assets/Editor/MiniwowUiAdaptation*.cs")) + [
    CLIENT / "Assets/Scripts/Common/SafeAreaLayout.cs",
    CLIENT / "Assets/Scripts/Systems/BattleEntry/UI/UIFight.cs",
    CLIENT / "Assets/Scripts/Systems/BattleEntry/UI/UIBattleEntry.cs",
    CLIENT / "Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs",
    CLIENT / "Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs",
]
summary = {
    "scope": "Editor layout, references, isolated room resize, plus live login/opening observations",
    "assetsAudited": len(rules), "assetsChanged": sum(row["changed"] for row in preservation),
    "preservedMetadata": sum(row["metadataCount"] for row in preservation),
    "renders": render_summary, "sources": {str(path.relative_to(CLIENT)): digest(path) for path in sources},
    "businessBoundary": "No live battle/result flow verified; previews have no VM or business transactions",
}
(HERE / "validation-summary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
print(json.dumps({key: value for key, value in summary.items() if key != "sources"}, ensure_ascii=False))
