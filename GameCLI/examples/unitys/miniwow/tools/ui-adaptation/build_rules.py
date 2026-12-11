"""Build explicit native RectTransform edits from the frozen Editor hierarchy audit."""
import copy
import argparse
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--asset", help="Regenerate only this prefab stem while preserving other installed rules.")
arguments = parser.parse_args()
audit = json.loads((HERE / "native-audit.json").read_text(encoding="utf-8-sig"))
rules = []


def point(row, anchor, parent=(1080, 1920)):
    result = copy.deepcopy(row)
    result["position"] = [row["position"][i] + parent[i] * (
        row["anchorMin"][i] + (row["anchorMax"][i] - row["anchorMin"][i]) * row["pivot"][i]
        - anchor[i]) for i in range(2)]
    result["size"] = [row["size"][i] + parent[i] * (
        row["anchorMax"][i] - row["anchorMin"][i]) for i in range(2)]
    result["anchorMin"] = list(anchor)
    result["anchorMax"] = list(anchor)
    return result


for source_asset in audit:
    # Map the immutable original hierarchy audit to the renamed current hospital asset.
    asset = copy.deepcopy(source_asset)
    asset["asset"] = asset["asset"].replace("/Hospital/UIHomeHospital.prefab", "/Hospital/UIHospital.prefab")
    name = Path(asset["asset"]).stem
    if name in {"Dialog", "HomeEnvironment"}:
        continue
    nodes = {row["path"]: row for row in asset["nodes"]}
    edits = {}
    covers = []
    safe = []
    sections = []
    aspects = {}
    full_screen = []
    separate = []
    disabled = []
    bottom_bleed = []
    label_parents = []

    def edit(path):
        if path not in edits:
            edits[path] = copy.deepcopy(nodes[path])
        return edits[path]

    def stretch(path):
        r = edit(path)
        r.update(anchorMin=[0, 0], anchorMax=[1, 1], pivot=[.5, .5], position=[0, 0], size=[0, 0])

    def anchor(path, value, parent=(1080, 1920)):
        edits[path] = point(nodes[path], value, parent)

    def cover(path):
        if path in nodes:
            stretch(path)
            covers.append(path)

    def safe_region(*paths):
        safe.extend(p for p in paths if p in nodes)

    if name in {"Launch", "UILogin", "UIHome", "UIHomeOpening", "UIHomeSettlement", "UIHospital",
                "UIInn", "UIRecruit", "UIBlacksmith", "UIBlacksmithConfirm", "UIShop", "UIShopPurchase",
                "UITaskFinish", "UIBattleEntry", "UIFight", "UIBattlePassage", "UIActorJoystick",
                "UIHomeHospitalEntry", "UIHomeRecruitEntry", "UITaskGuideFinger", "UIClearOperation",
                "UIHomeStory", "UIHomeTaskBar"}:
        stretch("")

    if name == "Launch":
        cover("Artwork")
        edit("Artwork")["pivot"][1] = 1
        for parent in ["Loading", "Update"]:
            stretch(parent)
            for path in nodes:
                if path.startswith(parent + "/") and path.count("/") == 1:
                    anchor(path, (0, 0))
        safe_region("Loading", "Update")
    elif name == "UILogin":
        cover("Background")
        aspects["Background"] = 720 / 1560  # Source logical artwork ratio, not its packed 512x2048 storage.
        safe_region("EntryPanel")
    elif name in {"UIInn", "UIHospital", "UIShop"}:
        cover("PageBackground" if name != "UIShop" else "Background")
        if "Information" in nodes:
            stretch("Information")
            stretch("Information/InfoShade")
            for path in nodes:
                if path.startswith("Information/") and path.count("/") == 1 and path != "Information/InfoShade":
                    anchor(path, (.5, .5))
            safe_region(*[p for p in nodes if p.startswith("Information/") and p.count("/") == 1
                          and p != "Information/InfoShade"])
        if name != "UIShop":
            prefix = "BusinessVisible/" if name == "UIInn" else ""
            product = edit(prefix + "ProductPanel")
            product.update(anchorMin=[0, 0], anchorMax=[0, .648], size=[1020, -878])
            r = edit("ProductDetails")
            r.update(anchorMin=[.5, .648], anchorMax=[.5, .648], position=[-2.5, -512])
            if name == "UIHospital":
                r.update(anchorMin=[.5, 0], anchorMax=[.5, 0], position=[-2.5, 252])
            if name == "UIInn":
                # Keep the complete inn catalog above its details and bottom material strip.
                edit(prefix + "BonusPanel")["size"][1] = 190
                for path in nodes:
                    if path.startswith(prefix + "BonusPanel/") and path.count("/") == 2:
                        child = edit(path)
                        if path.endswith("UpgradeHint"):
                            child["position"][1] = 38
                        else:
                            child["position"][1] += 36
                product.update(position=[27, -302], size=[1020, -922])
                r = edit(prefix + "ProductPanel/ProductsVisible")
                r.update(anchorMin=[.5, 1], anchorMax=[.5, 1], position=[0, -182])
                r = edit("RestVisible")
                r.update(path="Header/RestVisible", anchorMin=[0, 1], anchorMax=[0, 1],
                         pivot=[0, 1], position=[345, -8], size=[300, 64])
                r = edit("ProductDetails")
                r.update(path=prefix + "ProductPanel/ProductDetails", anchorMin=[0, 0], anchorMax=[1, 0],
                         pivot=[0, 1], position=[0, -15], size=[0, 175])
        safe_region(*[p for p in nodes if "/" not in p and p not in {
            "", "PageBackground", "Background", "PageBase", "Room", "Information", "FlyingMaterial"}])
        if name == "UIShop":
            r = edit("Offers")
            r.update(anchorMin=[0, 0], anchorMax=[0, .648], size=[800, -680.16])
    elif name == "UIBlacksmith":
        safe_region("Background")
        bottom_bleed.append("Background")
        separate.append("Footer")
        safe.append("Footer/BackdropViewport")
        bottom_bleed.append("Footer/BackdropViewport")
        for parent, top, width, x, old_height in [
            ("CatalogVisible", 964, 1080, 0, 791),
            ("HeroVisible", 1043.5, 1012.5, 34.5, 711.5),
        ]:
            r = edit(parent)
            r.update(anchorMin=[0, 0], anchorMax=[0, 1], pivot=[0, 1],
                     position=[x, -top], size=[width, -top - 210])
            for path, child in nodes.items():
                if not path.startswith(parent + "/") or path.count("/") != 1:
                    continue
                if "ScrollRect" in child["components"] or child["size"][1] >= old_height * .75:
                    new = point(child, (child["anchorMin"][0], 1), (width, old_height))
                    new["anchorMin"][1] = 0
                    new["size"][1] -= old_height
                    edits[path] = new
        # Child geometry is relative to CatalogVisible, not to the full-screen page a second time.
        for path, position, size in [
            ("CatalogVisible/CatalogPanel", [.75, -39.75], [1012.5, -79.5]),
            ("CatalogVisible/Entries", [4.5, -41.5], [984, -106]),
        ]:
            edit(path).update(anchorMin=[.5, 0], anchorMax=[.5, 1], pivot=[.5, .5],
                              position=position, size=size)
        stretch("CatalogVisible/Entries/Viewport")
        safe_region(*[p for p in nodes if "/" not in p and p not in {"", "InputBlock", "Background"}])
    elif name in {"UIHomeOpening", "UIRecruit", "UIHomeStory"}:
        for path in ["DialogueVisible", "MovieVisible", "MovieVisible/MovieScreen",
                     "MovieVisible/RetryVisible", "DialogueVisible/ContinueClick",
                     "RecruitPresentation/RecruitCloseClick", "RecruitPresentation"]:
            if path in nodes:
                stretch(path)
        if "DialogueVisible/Portrait" in nodes:
            anchor("DialogueVisible/Portrait", (0, 0))
        safe_region(*[p for p in nodes if "/" not in p and p not in {
            "", "NarrationBackground", "MovieVisible", "ResourceFly0", "ResourceFly1", "ResourceFly2"}])
        if name == "UIHomeOpening":
            separate.append("RecruitPresentation")
            full_screen.append("RecruitPresentation/BackdropViewport")
            covers.append("RecruitPresentation/BackdropViewport/Artwork")
            aspects["RecruitPresentation/BackdropViewport/Artwork"] = 720 / 1560
    elif name in {"UIHomeSettlement", "UIShopPurchase", "UIBlacksmithConfirm"}:
        if "Shade" in nodes:
            stretch("Shade")
        safe_region("PopupContent")
        if name == "UIHomeSettlement":
            safe_region("PopupContent/CloseClick")
            edit("PopupContent/CloseClick")["position"][1] = 75
            edit("PopupContent/Feedback")["position"][1] = 185
            edit("PopupContent/UpgradeClick")["position"][1] = 340
        if name == "UIBlacksmithConfirm":
            safe_region(*[p for p in nodes if "/" not in p and p not in {"", "Shade", "InputBlock"}])
            formula = {"Arrow", "MaterialTitle", "Materials", "PaperFrame", "PaperIcon"}
            safe = ["ForgeVisible/" + path if path in formula
                    else "SaleVisible/Cost" if path == "Cost" else path for path in safe]
            for group in ["ForgeVisible", "SaleVisible"]:
                edits[group] = dict(path=group, anchorMin=[0, 0], anchorMax=[1, 1], pivot=[.5, .5],
                                    position=[0, 0], size=[0, 0])
    elif name == "UITaskFinish":
        stretch("Scroll")
        safe_region("Scroll")
    elif name == "UIActorJoystick":
        safe_region("Stick")
    elif name == "UIHomeTaskBar":
        safe_region("TaskClick")
    elif name == "UIBattleEntry":
        stretch("MapVisible")
        stretch("StageVisible")
        cover("MapVisible/MapBackground")
        stretch("MapVisible/MapControlsVisible")
        for path in nodes:
            if path.startswith("StageVisible/") and path.count("/") == 1:
                anchor(path, (.5, .5), (1080, 2400))
        stretch("StageVisible/DetailDim")
        # Keep the bottom close control clear at the shortest supported safe height.
        edit("StageVisible/Panel")["size"][1] = 1650
        edit("StageVisible/Panel")["position"][1] += 60
        edit("StageVisible/ListPanel")["size"][1] -= 120
        edit("StageVisible/ListPanel")["position"][1] += 60
        edit("StageVisible/GatherClick")["position"][1] += 80
        for path in ["Power", "PowerNumber", "RecommendPowerIcon"]:
            edit("StageVisible/" + path)["position"][1] += 80
        for path in ["PreviewFrame", "RewardPreview", "FirstClearBadge", "FirstClearCaption"]:
            edit("StageVisible/" + path)["position"][1] += 32
        r = edit("StageVisible/StageBackClick")
        r.update(anchorMin=[.5, 0], anchorMax=[.5, 0], position=[0, 76])
        r = edit("MapVisible/MapMotion_TaskCom")
        r["anchorMin"][1] = r["anchorMax"][1] = 0
        r["pivot"][1] -= 1
        r = edit("MapVisible/MapControlsVisible/MapMotion_DispatchList")
        r["anchorMin"][1] = r["anchorMax"][1] = 0
        r["pivot"][1] -= 1
        r = edit("MapVisible/MapControlsVisible/MapMotion_EventCom")
        r["anchorMin"][1] = r["anchorMax"][1] = 0
        r["pivot"][1] -= 1
        safe_region("StageVisible", "MapVisible/MapControlsVisible", "MapVisible/MapTitleBacking",
                    "MapVisible/Title", "MapVisible/MapMotion_ResList", "Feedback")
    elif name in {"UIBattlePassage", "UIFight"}:
        prefix = "UIBattlePassage/" if name == "UIFight" else ""
        for parent in ["Gather", "LaneOverlays", "OutcomeDetails", "Statistics", "ReturnLoading"]:
            stretch(prefix + parent)
        for path in [prefix + "Gather/HeroOperation"]:
            if path in nodes:
                stretch(path)
        for index, x, y in [(1, 350, 1230), (2, 242, 990), (3, 635, 990)]:
            circle = prefix + f"Gather/Circle{index}"
            r = edit(circle)
            r.update(anchorMin=[0, 0], anchorMax=[0, 0], position=[x, y])
            label_parents.append({"label": prefix + f"Gather/CircleLabel{index}", "parent": circle})
        r = edit(prefix + "Gather/Portal")
        r.update(anchorMin=[1, 1], anchorMax=[1, 1], position=[-240, -320])
        for path in [prefix + "Gather/PortalName", prefix + "Gather/PortalNameBacking"]:
            edit(path)["position"] = [-240, -50]
        for path in nodes:
            if path.startswith(prefix + "Statistics/") and path.count("/") == prefix.count("/") + 1:
                anchor(path, (.5, .5), (1080, 2400))
        for path in nodes:
            if path.startswith(prefix + "ReturnLoading/") and path.count("/") == prefix.count("/") + 1:
                if "Label" in path:
                    anchor(path, (0, 0), (1080, 2400))
                elif "Image" in nodes[path]["components"]:
                    cover(path)
                    if path.endswith("ReturnArt"):
                        aspects[path] = 720 / 1560
        result = prefix + "OutcomeDetails/"
        content_sections = []
        for path, child in nodes.items():
            if not path.startswith(result) or path.count("/") != result.count("/"):
                continue
            short = path[len(result):]
            if short in {"TitleRibbon", "GroupSeal", "ResultStage"}:
                item = point(child, (child["anchorMin"][0], 1), (1080, 2400))
                item["position"][1] = {"TitleRibbon": -350, "GroupSeal": -324.5,
                                      "ResultStage": -420}[short]
                content_sections.append({"path": path, "section": "HeaderLayout", "rectangle": item})
            elif short in {"RewardBacking", "RewardCaption", "RewardDivider", "RewardItem"}:
                item = point(child, (child["anchorMin"][0], 1), (1080, 2400))
                item["position"][1] += 1618.5
                content_sections.append({"path": path, "section": "RewardsLayout", "rectangle": item})
            elif short not in {"Scroll", "ClearTask", "QuestBadge", "QuestIcon", "QuestCheck"}:
                item = point(child, (child["anchorMin"][0], 1), (1080, 2400))
                item["position"][1] += 690
                content_sections.append({"path": path, "section": "TeamsLayout", "rectangle": item})
            anchor(path, (child["anchorMin"][0], 1), (1080, 2400))
            if short in {"TitleRibbon", "GroupSeal", "ResultStage"}:
                edit(path)["position"][1] += 88
            elif short in {"RewardBacking", "RewardCaption", "RewardDivider", "RewardItem"}:
                anchor(path, (child["anchorMin"][0], 0), (1080, 2400))
                edit(path)["position"][1] -= 417.25
            elif short not in {"Scroll", "ClearTask", "QuestBadge", "QuestIcon", "QuestCheck"}:
                edit(path)["position"][1] += 190
        sections.append({"parent": prefix + "OutcomeDetails", "members": content_sections})
        if name == "UIBattlePassage":
            safe_region("Gather", "OutcomeDetails", "Statistics")
        if name == "UIFight":
            stretch("Backdrop")
            stretch("Overview")
            stretch("Overview/SummaryBacking")
            r = edit("Overview/ResultPanel")
            r.update(anchorMin=[0, 0], anchorMax=[1, 1], position=[0, -90], size=[0, -540])
            overview_sections = []
            for path, child in nodes.items():
                if not path.startswith("Overview/") or path.count("/") != 1:
                    continue
                short = path.split("/")[1]
                if short in {"SummaryBacking", "ResultPanel"}:
                    continue
                if short.startswith(("Portrait", "Card", "Outcome")):
                    item = point(child, (child["anchorMin"][0], 1), (1080, 2400))
                    item["position"][1] += 690
                    overview_sections.append({"path": path, "section": "TeamsLayout", "rectangle": item})
                elif short == "Heading":
                    item = point(child, (.5, 1), (1080, 2400))
                    item["position"] = [0, -185.625]
                    item["size"] = [806.625, 335.25]
                    overview_sections.append({"path": path, "section": "HeaderLayout", "rectangle": item})
                anchor(path, (child["anchorMin"][0], 1), (1080, 2400))
                if short.startswith("Portrait"):
                    edit(path)["position"][1] += 150
                elif short not in {"Heading", "SummaryTitle"}:
                    edit(path)["position"][1] += 190
            edit("Overview/Heading")["position"][1] = -247.5
            r = edit("Overview/PanelHead")
            stretch("Overview/ResultPanel")
            full_screen.extend(["Overview/SummaryBacking", "Overview/ResultPanel"])
            disabled.append("Overview/PanelHead")
            sections.append({"parent": "Overview", "members": overview_sections})
            r = edit("Report")
            r["position"][1] = 170
            r = edit("ContinueClick")
            r["position"][1] = 83
            safe_region("Overview")

    if name == "UIInn":
        # These now inherit their parent's safe-area mapping instead of applying it twice.
        safe = [path for path in safe if path not in {"ProductDetails", "RestVisible"}]
        safe.append("HeroesVisible/HeroPanel")

    rules.append({"asset": asset["asset"], "rectangles": [
        {k: row[k] for k in ["path", "anchorMin", "anchorMax", "pivot", "position", "size"]}
        for row in edits.values()], "coverImages": covers, "safeRegions": sorted(set(safe)),
        "sectionLayouts": sections})
    rules[-1].update(coverAspectRatios=aspects, fullScreenRegions=full_screen, separateBackdrops=separate,
                     disabledGraphics=disabled, bottomBleedRegions=bottom_bleed, labelParents=label_parents)

if arguments.asset:
    existing = json.loads((HERE / "layout-rules.json").read_text(encoding="utf-8"))
    for rule in existing:
        rule["asset"] = rule["asset"].replace("/Hospital/UIHomeHospital.prefab", "/Hospital/UIHospital.prefab")
    selected = [rule for rule in rules if Path(rule["asset"]).stem == arguments.asset]
    if len(selected) != 1:
        raise ValueError("Expected exactly one existing prefab stem: " + arguments.asset)
    rules = [selected[0] if rule["asset"] == selected[0]["asset"] else rule for rule in existing]

(HERE / "layout-rules.json").write_text(json.dumps(rules, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"assets": len(rules), "rectangles": sum(len(r["rectangles"]) for r in rules),
                  "safeRegions": sum(len(r["safeRegions"]) for r in rules)}))
