"""Decode authored UI geometry, relations and transitions for the first-stage restoration.

Field order follows the saved FairyGUI reader sources beside this script.
This reads original packages only; it does not generate Unity assets.
"""
from pathlib import Path
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / "tools"))
from fairy_catalog import Reader

PACKAGES = {}
ITEMS = {}

def relations(reader):
    values = []
    for _ in range(reader.read("B")):
        target = reader.read("h")
        kinds = [(reader.read("B"), bool(reader.read("B")))
                 for _ in range(reader.read("B"))]
        values.append(dict(target=target, kinds=kinds))
    return values

def value(reader, kind, version):
    if kind in (0, 1, 3, 13):
        result = dict(xEnabled=bool(reader.read("B")), yEnabled=bool(reader.read("B")),
                      x=reader.read("f"), y=reader.read("f"))
        if kind == 0 and version >= 2:
            result["percent"] = bool(reader.read("B"))
        return result
    if kind in (4, 5):
        return reader.read("f")
    if kind == 2:
        return [reader.read("f"), reader.read("f")]
    if kind == 6:
        return [reader.read("B") for _ in range(4)]
    if kind == 7:
        result = dict(playing=bool(reader.read("B")), frame=reader.read("i"))
        if version >= 6:
            result.update(animation=reader.s(), skin=reader.s())
        return result
    if kind == 8:
        return bool(reader.read("B"))
    if kind == 9:
        return dict(sound=reader.s(), volume=reader.read("f"))
    if kind == 10:
        return dict(transition=reader.s(), times=reader.read("i"))
    if kind == 11:
        return dict(amplitude=reader.read("f"), duration=reader.read("f"))
    if kind == 12:
        return [reader.read("f") for _ in range(4)]
    if kind in (14, 15):
        return reader.s()
    return None

def transition(reader, version, children):
    result = dict(name=reader.s(), options=reader.read("i"),
                  auto=bool(reader.read("B")), times=reader.read("i"),
                  delay=reader.read("f"), items=[])
    for _ in range(reader.read("h")):
        size = reader.read("h")
        start = reader.pos
        reader.seek(start, 0)
        kind = reader.read("B")
        time = reader.read("f")
        target = reader.read("h")
        item = dict(kind=kind, time=time, target=target,
                    name=children[target]["name"] if target >= 0 else "<root>",
                    label=reader.s())
        tween = bool(reader.read("B"))
        if tween:
            reader.seek(start, 1)
            item.update(duration=reader.read("f"), ease=reader.read("B"),
                        repeat=reader.read("i"), yoyo=bool(reader.read("B")), endLabel=reader.s())
        reader.seek(start, 2)
        item["from" if tween else "value"] = value(reader, kind, version)
        if tween:
            reader.seek(start, 3)
            item["to"] = value(reader, kind, version)
            if version >= 2:
                item['path'] = read_path(reader)
            if version >= 4 and item['ease'] == 31:
                item['customEase'] = read_path(reader)
        result["items"].append(item)
        reader.pos = start + size
    return result


def read_path(reader):
    result=[]
    for _ in range(reader.read('i')):
        curve=reader.read('B')
        row=dict(curve=curve,point=[reader.read('f'),reader.read('f')])
        if curve in (1,2):row['control1']=[reader.read('f'),reader.read('f')]
        if curve==2:row['control2']=[reader.read('f'),reader.read('f')]
        result.append(row)
    return result

def component(row):
    r = Reader(row["raw"])
    r.strings = row["strings"]
    result = {k: row[k] for k in ("package", "id", "name", "width", "height", "extension")}
    result.update(children=[], controllers=[], transitions=[])
    if r.seek(0, 1):
        for _ in range(r.read("h")):
            size = r.read("H")
            start = r.pos
            r.seek(start, 0)
            controller = dict(name=r.s(), autoRadio=bool(r.read("B")))
            r.seek(start, 1)
            controller["pages"] = [(r.s(), r.s()) for _ in range(r.read("h"))]
            result["controllers"].append(controller)
            r.pos = start + size
    if r.seek(0, 2):
        for _ in range(r.read("h")):
            size = r.read("H")
            start = r.pos
            r.seek(start, 0)
            kind = r.read("B")
            source = r.s()
            package = r.s() or row["package"]
            node = dict(kind=kind, source=source, package=package, id=r.s(), name=r.s(),
                        x=r.read("i"), y=r.read("i"))
            if source in ITEMS.get(package, {}):
                item = ITEMS[package][source]
                node.update(sourceName=item["name"], sourceSize=[item["width"], item["height"]])
            for name, fmt, count in (("size", "i", 2), ("limits", "i", 4),
                                     ("scale", "f", 2), ("skew", "f", 2)):
                if r.read("B"):
                    node[name] = [r.read(fmt) for _ in range(count)]
            if r.read("B"):
                node["pivot"] = [r.read("f"), r.read("f"), bool(r.read("B"))]
            node.update(alpha=r.read("f"), rotation=r.read("f"), visible=bool(r.read("B")),
                        touchable=bool(r.read("B")), gray=bool(r.read("B")))
            if r.seek(start, 3):
                node["relations"] = relations(r)
            if kind == 0 and r.seek(start, 5):
                if r.read("B"):
                    node["imageColor"] = [r.read("B") for _ in range(4)]
                node["flip"] = r.read("B")
            if kind in (6, 7, 8) and r.seek(start, 5):
                node["textFormat"] = dict(font=r.s(), size=r.read("h"),
                    color=[r.read("B") for _ in range(4)], align=r.read("B"), vertical=r.read("B"),
                    lineSpacing=r.read("h"), letterSpacing=r.read("h"), ubb=bool(r.read("B")),
                    auto=r.read("B"), underline=bool(r.read("B")), italic=bool(r.read("B")),
                    bold=bool(r.read("B")), single=bool(r.read("B")))
                if r.read("B"):
                    node["textFormat"]["outline"] = [[r.read("B") for _ in range(4)], r.read("f")]
                if r.seek(start, 6):
                    node["text"] = r.s()
            if kind == 4 and r.seek(start, 5):
                node["loader"] = dict(url=r.s(), align=r.read("B"), vertical=r.read("B"),
                                      fill=r.read("B"), shrink=bool(r.read("B")), auto=bool(r.read("B")))
            if kind == 10 and r.seek(start, 5):
                node["listLayout"] = dict(layout=r.read("B"), selection=r.read("B"),
                    align=r.read("B"), vertical=r.read("B"), lineGap=r.read("h"),
                    columnGap=r.read("h"), lineCount=r.read("h"), columnCount=r.read("h"),
                    autoResize=bool(r.read("B")))
            if kind == 10 and r.seek(start, 8):
                node["template"] = r.s()
                node["listItems"] = []
                for _ in range(r.read("h")):
                    length = r.read("H")
                    end = r.pos + length
                    node["listItems"].append(dict(zip(
                        ("url", "title", "selectedTitle", "icon", "selectedIcon", "name"),
                        [r.s() for _ in range(6)])))
                    r.pos = end
            node["gears"] = []
            if r.seek(start, 2):
                for _ in range(r.read("h")):
                    length = r.read("H")
                    end = r.pos + length
                    gear = dict(kind=r.read("B"), controller=r.read("h"))
                    if gear["kind"] == 0:
                        gear["pages"] = [r.s() for _ in range(r.read("h"))]
                    if gear["kind"] == 7:
                        gear["values"] = {}
                        for _ in range(r.read("h")):
                            page = r.s()
                            if page is not None:
                                gear["values"][page] = r.s()
                        gear["default"] = r.s() if r.read("B") else None
                    if gear["kind"] == 4:
                        # GearColor.AddStatus reads the fill and stroke colors for each page.
                        gear["values"] = {}
                        for _ in range(r.read("h")):
                            page = r.s()
                            if page is not None:
                                gear["values"][page] = [[r.read("B") for _ in range(4)] for _ in range(2)]
                        gear["default"] = [[r.read("B") for _ in range(4)] for _ in range(2)] if r.read("B") else None
                    node["gears"].append(gear)
                    r.pos = end
            result["children"].append(node)
            r.pos = start + size
    if r.seek(0, 3):
        result["relations"] = relations(r)
    if r.seek(0, 5):
        for _ in range(r.read("h")):
            size = r.read("H")
            end = r.pos + size
            result["transitions"].append(transition(r, row["version"], result["children"]))
            r.pos = end
    return result

def load_package(package):
    path = ROOT / f"extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes"
    r = Reader(path.read_bytes())
    assert r.read("I") == 0x46475549
    version = r.read("I")
    assert not r.read("B")
    pid = r.string()
    name = r.string()
    r.pos += 20
    start = r.pos
    r.seek(start, 4)
    r.strings = [r.string() for _ in range(r.read("I"))]
    if r.seek(start, 5):
        for _ in range(r.read("I")):
            index = r.read("H")
            r.strings[index] = r.string(r.read("I"))
    PACKAGES[pid] = dict(name=name, sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    ITEMS[pid] = {}
    r.seek(start, 1)
    for _ in range(r.read("H")):
        size = r.read("I")
        end = r.pos + size
        kind = r.read("B")
        row = dict(kind=kind, id=r.s(), name=r.s(), source=r.s(), file=r.s(), exported=bool(r.read("B")),
                   width=r.read("i"), height=r.read("i"), version=version, package=pid)
        if kind == 3:
            row["extension"] = r.read("B")
            count = r.read("I")
            row.update(raw=r.data[r.pos:r.pos+count], strings=r.strings)
        ITEMS[pid][row["id"]] = row
        r.pos = end

    return pid

def main():
    for package in ("common", "level", "building", "groupbattle", "main"):
        load_package(package)
    targets = {"BossListPage", "BossListCom", "ExploreMapPage", "ExploreEntranceCom", "ExploreEventDetailCom",
               "GatherHeroPage", "GatherTeam", "GatherHead", "GatherTradeButton", "EnterDungeonButton",
               "GroupBattleOverviewPage", "OverviewTeamCom", "OverviewHeroHead", "OverviewTradeCom", "TaskFinishTips", "ScreenFocusPage", "CommonPopupBig", "BossListGatherButton", "CommonButtonBig", "CommonItem", "HeroHead", "HeroHeadMask", "GatherOperatePage", "HeroDetailCom"}
    targets.update({"DispatchButton", "HeroHeadPro", "HeroTrade", "HeroLevel", "ScenePanel", "SceneObj", "ScreenShot"})
    output = dict(packages=PACKAGES, components=[])
    for rows in ITEMS.values():
        for row in rows.values():
            if row["kind"] == 3 and row["name"] in targets:
                output["components"].append(component(row))
    Path(__file__).with_name("source-ui.json").write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps(dict(components=[r["name"] for r in output["components"]])))


if __name__ == "__main__":
    main()
