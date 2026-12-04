"""Place first-battle UGUI elements on the reference video's 1080 by 2400 canvas."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[4]
FOLDER = ROOT / "tools/first-battle"

def nodes(document):
    found = {}
    def visit(node):
        found[node["name"]] = node
        for child in node.get("children", []):
            visit(child)
    for root in document["nodes"]:
        visit(root)
    return found

def rect(items, name, x, y, width, height):
    items[name]["rect"] = dict(x=x, y=y, width=width, height=height)

def save(path, document):
    document["referenceResolution"] = dict(width=1080, height=2400)
    path.write_text(json.dumps(document, ensure_ascii=False, indent=2), encoding="utf8")

path = FOLDER / "UIFight.json"
document = json.loads(path.read_text(encoding="utf8"))
items = nodes(document)
for name in ("UIFight", "Backdrop", "Overview", "SummaryBacking"):
    rect(items, name, 0, 0, 1080, 2400)
for i in range(3):
    suffix = str(i + 1)
    y = 315 + i * 600
    rect(items, "Surface" + suffix, 0, y, 1080, 570)
    rect(items, "TeamPlate" + suffix, 0, y, 357, 60)
    rect(items, "Team" + suffix, 9, y, 65, 60)
    power_name = "CombatPower" + suffix
    if power_name not in items:
        power_node = dict(id=power_name, name=power_name, element="Text",
                          rect={}, children=[], text=dict(content="", fontSize=42, color="#FFCF49", alignment="left"))
        document["nodes"][0]["children"].append(power_node)
        items[power_name] = power_node
    rect(items, power_name, 130, y - 6, 150, 63)
    items["Team" + suffix]["text"]["alignment"] = "left"
    rect(items, "StagePlate" + suffix, 849, y, 231, 67)
    rect(items, "Stage" + suffix, 855, y + 6, 215, 48)
    for prefix in ("Track", "Progress"):
        rect(items, prefix + suffix, 227, y + 550, 197, 10)
    for segment, left in ((2, 442), (3, 657)):
        for prefix in ("Track", "Progress"):
            name = prefix + suffix + "Part" + str(segment)
            if name not in items:
                new = dict(id=name, name=name, element="Image", rect={}, children=[])
                document["nodes"][0]["children"].append(new)
                items[name] = new
            rect(items, name, left, y + 550, 197, 10)
    for prefix in ("Cleared", "Fallen"):
        rect(items, prefix + suffix, 251, y + 204, 579, 123)
    x = 28 + i * 350
    rect(items, "Card" + suffix, x, 850, 330, 725)
    rect(items, "Portrait" + suffix, x + 62, 695, 225, 195)
rect(items, "Report", 160, 2110, 760, 65)
rect(items, "ContinueClick", 875, 2180, 126, 123)
rect(items, "ContinueLabel", 875, 2200, 126, 65)
rect(items, "ResultPanel", 0, 320, 1080, 1560)
rect(items, "Heading", 0, 420, 1080, 175)
rect(items, "PanelHead", 0, 320, 1080, 320)
save(path, document)

path = FOLDER / "fidelity/BattlePassage.json"
document = json.loads(path.read_text(encoding="utf8"))
items = nodes(document)
for name in ("UIBattlePassage", "Gather", "LaneOverlays", "OutcomeDetails", "ReturnLoading", "Iris"):
    rect(items, name, 0, 0, 1080, 2400)
rect(items, "GatherPanel", 0, 1545, 1080, 855)
rect(items, "GatherBacking", 0, 1545, 1080, 855)
rect(items, "GatherStatus", 85, 1562, 910, 70)
for i, (x, y) in enumerate(((465, 1008), (242, 1175), (635, 1175)), 1):
    rect(items, "Circle" + str(i), x - 150, y - 70, 300, 165)
    rect(items, "CircleLabel" + str(i), x - 55, y - 5, 110, 45)
    rect(items, "HeroAnchor" + str(i), x - 72, y + 32, 2, 2)
rect(items, "Portal", 660, 580, 420, 600)
rect(items, "PortalName", 755, 605, 240, 70)
if "MageAnchor" not in items:
    anchor = dict(id="MageAnchor", name="MageAnchor", element="Container",
                  rect=dict(x=1070,y=940,width=2,height=2),children=[])
    items["Gather"]["children"].append(anchor)
    items["MageAnchor"] = anchor
rect(items, "DepartClick", 300, 2100, 480, 270)
rect(items, "GatherBack", 18, 2180, 200, 155)
for i in range(3):
    key = str(i)
    x = 30 + i * 350
    rect(items, "GatherCard" + key, x, 1677, 330, 270)
    rect(items, "GatherHeader" + key, x, 1638, 330, 93)
    rect(items, "GatherRoles" + key, x, 1953, 330, 50)
    rect(items, "GatherPowerIcon" + key, x + 80, 2021, 44, 44)
    rect(items, "GatherTeam" + key, x, 1645, 330, 75)
    rect(items, "GatherPower" + key, x + 125, 2007, 145, 65)
    items["GatherPower" + key]["text"]["fontSize"] = 42
    for k in range(6):
        xx = x + 25 + k % 3 * 92
        yy = 1745 + k // 3 * 96
        if k >= 3:
            xx = x + 70 + (k - 3) * 95
        rect(items, "Slot" + key + "_" + str(k), xx, yy, 85, 85)
        if k == 5:
            items["Slot" + key + "_" + str(k)]["rect"]["width"] = 0
            items["Slot" + key + "_" + str(k)]["rect"]["height"] = 0
    rect(items, "Member" + key, x + 25, 1745, 85, 85)
    y = 315 + i * 600
    for prefix in ("LaneOverlay", "LaneEnd", "Shade"):
        rect(items, prefix + key, 0, y, 1080, 570)
    rect(items, "BossHud" + key, 246, y + 31, 639, 114)
    rect(items, "BossTrack" + key, 337, y + 65, 548, 46)
    rect(items, "BossFill" + key, 340, y + 69, 540, 35)
    rect(items, "BossFace" + key, 246, y + 21, 102, 114)
    rect(items, "BossPortrait" + key, 254, y + 43, 78, 78)
    rect(items, "BossName" + key, 320, y + 23, 380, 40)
    rect(items, "Warning" + key, 0, y + 180, 1080, 210)
    rect(items, "ResultSeal" + key, 251, y + 204, 579, 123)
    rect(items, "CardSeal" + key, x - 15, 865, 370, 83)
    rect(items, "ResultTeam" + key, x + 30, 972, 270, 66)
    rect(items, "StatsClick" + key, x + 260, 945, 60, 65)
    for k in range(5):
        xx = x + 20 + (k % 3) * 95 if k < 3 else x + 65 + (k - 3) * 95
        yy = 1070 if k < 3 else 1168
        rect(items, "ResultSlot" + key + "_" + str(k), xx, yy, 88, 88)
    rect(items, "ResultMember" + key, x + 20, 1070, 88, 88)
    rect(items, "Power" + key, x + 125, 1375, 145, 70)
    items["Power" + key]["text"]["fontSize"] = 42
    rect(items, "ResultRoles" + key, x, 1296, 330, 52)
    rect(items, "ResultPowerIcon" + key, x + 80, 1389, 44, 44)
rect(items, "Scroll", 155, 195, 780, 177)
rect(items, "ResultStage", 330, 575, 420, 65)
rect(items, "ClearTask", 180, 220, 720, 95)
rect(items, "TitleRibbon", 0, 420, 1080, 175)
rect(items, "GroupSeal", 357, 465, 366, 83)
rect(items, "RewardCaption", 75, 1675, 100, 110)
rect(items, "RewardItem", 240, 1650, 135, 135)
rect(items, "Whistle", 250, 1662, 113, 113)
rect(items, "RewardQuantity", 310, 1730, 55, 48)
rect(items, "ReturnArt", 0, 0, 1080, 2400)
rect(items, "LoadingLabel", 270, 2100, 540, 105)
save(path, document)
print("Authored the 9:20 battle and deployment layouts.")

# Copy the original FGUI nine-slice borders for every selected common/background asset.
import sys
sys.path.insert(0, str(ROOT / "tools"))
from fairy_catalog import Reader
used = {}
for manifest in (FOLDER/"UIFight.materials.json", FOLDER/"fidelity/BattlePassage.materials.json"):
    for asset in json.loads(manifest.read_text(encoding="utf8"))["assets"]:
        used.setdefault(Path(asset["file"]).stem, set()).add(asset["path"])
borders = []
for package in ("common", "groupbattle", "building"):
    reader = Reader((ROOT/f"extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes").read_bytes())
    reader.read("I"); reader.read("I"); reader.read("B"); reader.string(); reader.string()
    reader.pos += 20
    start = reader.pos
    reader.seek(start, 4)
    reader.strings = [reader.string() for _ in range(reader.read("I"))]
    if reader.seek(start, 5):
        for _ in range(reader.read("I")):
            index = reader.read("H")
            length = reader.read("I")
            reader.strings[index] = reader.string(length)
    reader.seek(start, 1)
    for _ in range(reader.read("H")):
        length = reader.read("I")
        end = reader.pos + length
        kind = reader.read("B")
        reader.s()
        name = reader.s()
        reader.s(); reader.s(); reader.read("B")
        width = reader.read("i")
        height = reader.read("i")
        if kind == 0 and reader.read("B") == 1:
            x, y, center_width, center_height = [reader.read("i") for _ in range(4)]
            for path in used.get(name, []):
                borders.append(dict(path=path, border=[x, height-y-center_height, width-x-center_width, y]))
        reader.pos = end
Path(__file__).with_name("slice-borders.json").write_text(json.dumps(borders, indent=2), encoding="utf8")

manifest_path = FOLDER / "UIFight.materials.json"
manifest = json.loads(manifest_path.read_text(encoding="utf8"))
for asset in manifest["assets"]:
    if asset["id"] in ("fight_bg_6", "fight_bg_7"):
        prefix = "Track" if asset["id"] == "fight_bg_6" else "Progress"
        for route in range(1,4):
            for part in (2,3):
                name = prefix + str(route) + "Part" + str(part)
                if name not in asset["usedBy"]:
                    asset["usedBy"].append(name)
manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

# Match the native edge mask and readable three-column profession counts.
path = FOLDER/"UIFight.json"
document = json.loads(path.read_text(encoding="utf8"))
items = nodes(document)
root = document["nodes"][0]
for i in range(3):
    name = "LaneVignette"+str(i)
    if name not in items:
        node = dict(id=name,name=name,element="Image",children=[],
                    rect=dict(x=-132,y=315+i*600,width=1212,height=570))
        root["children"].insert(next(j for j,n in enumerate(root["children"])
                                   if n["name"]=="TeamPlate"+str(i+1)),node)
save(path,document)
manifest = json.loads((FOLDER/"UIFight.materials.json").read_text(encoding="utf8"))
if not any(a["id"]=="lane_edge_mask" for a in manifest["assets"]):
    manifest["assets"].append(dict(id="lane_edge_mask",
        file="../../extracted-resources/fairygui/GroupBattle/Imgs/fight_bg_23.png",
        path="Assets/Data/Widgets/BattleEntry/Images/fight_bg_23.png",
        usedBy=["LaneVignette"+str(i) for i in range(3)]))
(FOLDER/"UIFight.materials.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")
path=FOLDER/"fidelity/BattlePassage.json"
document=json.loads(path.read_text(encoding="utf8"))
items=nodes(document)
for i in range(3):
    items["GatherRoles"+str(i)]["text"]["fontSize"]=34
    items["ResultRoles"+str(i)]["text"]["fontSize"]=34
save(path,document)

# Original main-view hero details open for four seconds and remain available from the side drawer.
path=FOLDER/"fidelity/BattlePassage.json"
document=json.loads(path.read_text(encoding="utf8"))
items=nodes(document)
overlay=items["LaneOverlays"]
def new_node(name,element,box,parent,text=None):
    if name not in items:
        n=dict(id=name,name=name,element=element,rect=dict(zip(("x","y","width","height"),box)),children=[])
        if text is not None:
            n["text"]=dict(content=text,fontSize=26,color="#FFF0D6",alignment="left")
        parent["children"].append(n)
        items[name]=n
    return items[name]
for i in range(3):
    y=315+i*600
    detail=new_node("RouteDetail"+str(i),"Container",(0,y+58,260,90),overlay)
    new_node("RoutePortrait"+str(i),"Image",(12,y+60,74,74),detail)
    new_node("RouteName"+str(i),"Text",(90,y+58,170,32),detail,"")
    new_node("RouteHealthBack"+str(i),"Image",(90,y+98,150,20),detail)
    new_node("RouteHealth"+str(i),"Image",(93,y+101,144,14),detail)
    for prefix in ("Gather","Result"):
        label=items[prefix+"Roles"+str(i)]
        label["text"]["fontSize"]=30
        parent=items["GatherPanel"] if prefix=="Gather" else items["OutcomeDetails"]
        for k in range(3):
            name=prefix+"ProfessionCell"+str(i)+"_"+str(k)
            box=label["rect"]
            n=new_node(name,"Image",(30+i*350+k*110,box["y"],105,box["height"]),parent)
            if n in parent["children"]:parent["children"].remove(n)
            at=next((j for j,c in enumerate(parent["children"]) if c["name"]==label["name"]),len(parent["children"]))
            parent["children"].insert(at,n)
new_node("DetailToggle","Button",(-20,2040,90,100),overlay)
new_node("DetailArrow","Image",(0,2070,35,40),items["DetailToggle"])
save(path,document)
manifest_path=FOLDER/"fidelity/BattlePassage.materials.json"
manifest=json.loads(manifest_path.read_text(encoding="utf8"))
def asset(identity,source,names):
    if not any(a["id"]==identity for a in manifest["assets"]):
        manifest["assets"].append(dict(id=identity,
            file="../../../extracted-resources/fairygui/"+source,
            path="Assets/Data/Widgets/BattleEntry/Images/"+Path(source).name,usedBy=names))
asset("route_health_back","GroupBattle/Imgs/fight_bg_1.png",["RouteHealthBack"+str(i) for i in range(3)])
asset("route_health","Level/images/expl_bg_52.png",["RouteHealth"+str(i) for i in range(3)])
asset("detail_drawer","GroupBattle/Imgs/expl_bg_49.png",["DetailToggle"])
asset("detail_arrow","GroupBattle/Imgs/expl_bg_49_0.png",["DetailArrow"])
asset("profession_cell","Building/images/expl_bg_64.png",
      [prefix+"ProfessionCell"+str(i)+"_"+str(k) for prefix in ("Gather","Result") for i in range(3) for k in range(3)])
manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")
