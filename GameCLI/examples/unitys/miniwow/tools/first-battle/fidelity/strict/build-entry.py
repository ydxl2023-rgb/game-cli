"""Adapt the original first-stage page to the 9:20 reference viewport."""
from pathlib import Path
import json
ROOT = Path(__file__).resolve().parents[4]
LAYOUT = ROOT/"tools/recruit/UIBattleEntry.json"
MANIFEST = ROOT/"tools/recruit/UIBattleEntry.materials.json"
doc = json.loads(LAYOUT.read_text(encoding="utf8"))
items = {}
def visit(node):
    items[node["name"]] = node
    for child in node.get("children", []):
        visit(child)
visit(doc["nodes"][0])
def place(name, x, y, width, height):
    items[name]["rect"] = dict(x=x, y=y, width=width, height=height)
doc["referenceResolution"] = dict(width=1080, height=2400)
place("UIBattleEntry",0,0,1080,2400)
place("MapVisible",0,0,1080,2400)
place("StageVisible",0,0,1080,2400)
place("MapBackground",0,0,1080,2400)
place("Panel",40,390,1000,1720)
place("DetailTitle",340,410,400,80)
items["DetailTitle"]["text"]["color"]="#FFDC27"
items["DetailTitle"]["text"]["fontSize"]=48
place("DescriptionPanel",97,470,886,186)
place("Description",122,490,835,155)
items["Description"]["text"]["fontSize"]=30
place("ListPanel",93,705,887,1305)
place("SelectClick",190,730,700,175)
place("StageName",380,777,340,75)
items["StageName"]["text"]["fontSize"]=48
items["StageName"]["text"]["color"]="#7B3D16"
for i in range(1,5):
    place("LockedStage"+str(i),210,750+i*159,660,145)
    place("LockedName"+str(i),350,780+i*159,380,75)
    place("StageLock"+str(i),706,788+i*159,60,66)
place("RewardPreview",242,1742,110,110)
place("RewardCount",305,1810,55,42)
place("Power",420,1850,560,55)
place("GatherClick",282,1930,515,160)
place("GatherLabel",345,1970,390,75)
place("StageBackClick",490,2130,100,100)
place("Feedback",150,2300,780,55)
# Keep the footer grouped so the original map remains behind the darkened stage modal.
map_node=items["MapVisible"]
footer_names={"DispatchBar","FirstCompanion","SecondCompanion","RegionLabel","CloseClick"}
footer=dict(id="MapControlsVisible",name="MapControlsVisible",element="Container",
            rect=dict(x=0,y=0,width=1080,height=2400),children=[])
for child in list(map_node["children"]):
    if child["name"] in footer_names:
        map_node["children"].remove(child)
        footer["children"].append(child)
if "MapControlsVisible" not in items:
    map_node["children"].append(footer)
stage=items["StageVisible"]
if "DetailDim" not in items:
    stage["children"].insert(0,dict(id="DetailDim",name="DetailDim",element="Image",
        rect=dict(x=0,y=0,width=1080,height=2400),children=[]))
place("StageClick",760,850,210,183)
place("BossIcon",793,875,140,141)
place("MapName",780,1025,156,44)
place("PlayerMarker",500,1240,100,100)
place("DispatchBar",0,1990,1080,410)
place("FirstCompanion",220,2150,95,95)
place("SecondCompanion",325,2150,95,95)
place("RegionLabel",399,2260,282,90)
place("RegionText",410,2277,260,55)
place("CloseClick",3,2260,174,144)
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
manifest=json.loads(MANIFEST.read_text(encoding="utf8"))
for asset in manifest["assets"]:
    if "PlayerMarker" in asset["usedBy"]:
        asset["file"]="../../extracted-resources/fairygui/CharacterIcon/HeroHead/hero_head_20029.png"
        asset["path"]="Assets/Data/Widgets/BattleEntry/Images/hero_head_20029.png"
        asset["id"]="hero_head_20029-map"
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

def image(name, x, y, width, height, parent):
    if name not in items:
        node=dict(id=name,name=name,element="Image",rect=dict(x=x,y=y,width=width,height=height),children=[])
        parent["children"].append(node)
        items[name]=node
    return items[name]
frame=image("PreviewFrame",230,1730,135,135,stage)
stage["children"].remove(frame)
stage["children"].insert(next(i for i,n in enumerate(stage["children"]) if n["name"]=="RewardPreview"),frame)
if "NewStageVisible" not in items:
    image("NewStageVisible",695,780,70,70,items["SelectClick"])
place("NewStageVisible",695,780,70,70)
footer=items.get("MapControlsVisible",footer)
for i in range(5):
    x=220+i*110
    image("QueueCircle"+str(i),x-10,2140,100,100,footer)
    if i>=2:
        image("QueueEmpty"+str(i),x+5,2155,70,70,footer)
# Draw the frames behind the existing actual companions.
for name in ("FirstCompanion","SecondCompanion"):
    node=items[name]
    footer["children"].remove(node)
    footer["children"].append(node)
manifest=json.loads(MANIFEST.read_text(encoding="utf8"))
def add_asset(name, path, targets):
    if any(row["id"]==name for row in manifest["assets"]):
        return
    destination = "Assets/Data/Widgets/Common/Icons/" if Path(path).name == "common_bg_24.png" \
        else "Assets/Data/Widgets/BattleEntry/Images/"
    manifest["assets"].append(dict(id=name,file="../../extracted-resources/fairygui/"+path,
        path=destination+Path(path).name,usedBy=targets))
add_asset("common_bg_24","Common/images/common_bg_24.png",["PreviewFrame"])
add_asset("common_icon_7","Common/images/common_icon_7.png",["NewStageVisible"])
add_asset("map_queue_circle","Common/images/common_bg_4_0.png",["QueueCircle"+str(i) for i in range(5)])
add_asset("map_queue_empty","Common/images/jijie_icon_5.png",["QueueEmpty"+str(i) for i in range(2,5)])
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

for asset in manifest["assets"]:
    if "SelectClick" in asset["usedBy"]:
        asset["file"]="../../extracted-resources/fairygui/Level/images/expl_bg_4.png"
        asset["path"]="Assets/Data/Widgets/BattleEntry/Images/expl_bg_4.png"
        asset["id"]="expl_bg_4-selected"
    if "StageBackClick" in asset["usedBy"]:
        asset["file"]="../../extracted-resources/fairygui/Common/images/common_button_1.png"
        asset["path"]="Assets/Data/Widgets/BattleEntry/Images/common_button_1.png"
        asset["id"]="common_button_1-stage"
place("StageBackClick",485,2120,110,110)
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

back=image("SelectBacking",210,750,660,145,stage)
stage["children"].remove(back)
stage["children"].insert(next(i for i,n in enumerate(stage["children"]) if n["name"]=="SelectClick"),back)
add_asset("first_stage_backing","Level/images/expl_bg_2.png",["SelectBacking"])
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

# Original area scene, preview column and tracked quest.
footer = items["MapControlsVisible"]
landscape = image("AreaLandscape", 0, 1650, 1080, 350, footer)
footer["children"].remove(landscape)
footer["children"].insert(0, landscape)
place("DispatchBar",0,1920,1080,480)
place("RegionLabel",365,2215,350,130)
place("RegionText",375,2235,330,85)
items["RegionText"]["text"]["fontSize"] = 48
place("FirstCompanion",70,1980,130,130)
place("SecondCompanion",233,1980,130,130)
for i in range(6):
    x = 60 + i * 160
    image("QueueCircle"+str(i),x,1970,140,140,footer)
    place("QueueCircle"+str(i),x,1970,140,140)
    if i >= 2:
        image("QueueEmpty"+str(i),x+12,1982,116,116,footer)
        place("QueueEmpty"+str(i),x+12,1982,116,116)
image("RestBoard",360,1680,360,210,footer)
task = image("MapTaskBacking",33,1460,455,105,items["MapVisible"])
image("MapTaskIcon",47,1475,65,70,items["MapVisible"])
if "MapTaskText" not in items:
    text = dict(id="MapTaskText",name="MapTaskText",element="Text",children=[],
                rect=dict(x=116,y=1475,width=355,height=70),
                text=dict(content="",fontSize=28,color="#33291C",alignment="left"))
    items["MapVisible"]["children"].append(text)
    items["MapTaskText"] = text
image("MapGlow",390,900,285,180,items["MapVisible"])
glow = items["MapGlow"]
items["MapVisible"]["children"].remove(glow)
items["MapVisible"]["children"].insert(
    next(i for i,n in enumerate(items["MapVisible"]["children"]) if n["name"]=="PlayerMarker"),glow)
place("PlayerMarker",465,924,115,115)
# Match the original detail's reward and action positions.
place("PreviewFrame",325,1605,135,135)
place("RewardPreview",337,1617,110,110)
place("RewardCount",400,1685,55,42)
place("Power",340,1750,400,65)
place("GatherClick",282,1810,515,180)
place("GatherLabel",345,1850,390,75)
image("FirstClearBadge",182,1605,130,130,stage)
if "FirstClearCaption" not in items:
    stage["children"].append(dict(id="FirstClearCaption",name="FirstClearCaption",element="Text",children=[],
        rect=dict(x=202,y=1620,width=90,height=100),
        text=dict(content="首通\n奖励",fontSize=32,color="#F6E6C5",alignment="center")))
for asset in manifest["assets"]:
    if "RegionLabel" in asset["usedBy"] and asset["id"] != "map_region_button":
        asset["usedBy"].remove("RegionLabel")
    if "SelectBacking" in asset["usedBy"]:
        asset["file"]="../../extracted-resources/fairygui/Level/images/expl_bg_3.png"
        asset["path"]="Assets/Data/Widgets/BattleEntry/Images/expl_bg_3.png"
    if asset["id"]=="map_queue_circle":
        asset["usedBy"]=["QueueCircle"+str(i) for i in range(6)]
    if asset["id"]=="map_queue_empty":
        asset["usedBy"]=["QueueEmpty"+str(i) for i in range(2,6)]
add_asset("map_region_button","Common/images/common_button_4.png",["RegionLabel"])
add_asset("first_clear_badge","Common/images/common_bg_11_3.png",["FirstClearBadge"])
add_asset("map_rest_board","Level/images/expl_bg_57.png",["RestBoard"])
add_asset("map_task_backing","Common/images/common_bg_13_2.png",["MapTaskBacking"])
add_asset("map_task_icon","Common/images/hub_button_14.png",["MapTaskIcon"])
add_asset("map_marker_glow","Level/images/expl_bg_40.png",["MapGlow"])
if not any(a["id"]=="map_landscape" for a in manifest["assets"]):
    manifest["assets"].append(dict(id="map_landscape",
        file="../first-battle/fidelity/strict/AreaLandscape.png",
        path="Assets/Data/Widgets/BattleEntry/Images/AreaLandscape.png",usedBy=["AreaLandscape"]))
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

footer=items["MapControlsVisible"]
if "RestCaption" not in items:
    footer["children"].append(dict(id="RestCaption",name="RestCaption",element="Text",children=[],
        rect=dict(x=390,y=1730,width=300,height=85),
        text=dict(content="回城休息中...",fontSize=34,color="#F6E6C5",alignment="center")))
for i,name in enumerate(("FirstDrop","SecondDrop","ThirdDrop")):
    image("DropFrame"+str(i),15,700+i*95,85,85,items["MapVisible"])
    image(name,23,708+i*95,69,69,items["MapVisible"])
image("DropCaption",16,650,88,38,items["MapVisible"])
add_asset("area_drop_frame","Common/images/common_bg_21.png",["DropFrame"+str(i) for i in range(3)])
add_asset("area_drop_caption","Level/images/expl_bg_50.png",["DropCaption"])
for a in manifest["assets"]:
    if a["id"]=="map_queue_empty":
        a["file"]="../../extracted-resources/fairygui/Level/images/expl_bg_38.png"
        a["path"]="Assets/Data/Widgets/BattleEntry/Images/expl_bg_38.png"
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

# The source map is 1080 wide inside a 720 viewport: crop its sides, rather than squeeze the whole map.
place("MapBackground",-270,0,1620,2340)
place("StageClick",612,500,210,280)
place("BossIcon",645,502,140,141)
place("MapName",640,645,156,44)
image("MapTitleBacking",180,145,720,100,items["MapVisible"])
title_back=items["MapTitleBacking"]
items["MapVisible"]["children"].remove(title_back)
items["MapVisible"]["children"].insert(
    next(i for i,n in enumerate(items["MapVisible"]["children"]) if n["name"]=="Title"),title_back)
add_asset("map_title_backing","Common/images/common_title_25.png",["MapTitleBacking"])
for a in manifest["assets"]:
    if a["id"]=="map_region_button":
        a["usedBy"]=["RegionLabel"]
    if a["id"]=="map_queue_circle":
        a["usedBy"]=["QueueCircle0","QueueCircle1"]
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")

# The original order signature and power icon are independent controls.
if "DescriptionSource" not in items:
    stage["children"].append(dict(id="DescriptionSource",name="DescriptionSource",element="Text",children=[],
        rect=dict(x=605,y=600,width=355,height=50),
        text=dict(content="",fontSize=30,color="#3E2C1E",alignment="right")))
place("Power",385,1750,160,65)
if "PowerNumber" not in items:
    stage["children"].append(dict(id="PowerNumber",name="PowerNumber",element="Text",children=[],
        rect=dict(x=573,y=1750,width=100,height=65),
        text=dict(content="",fontSize=40,color="#F6E6C5",alignment="left")))
image("RecommendPowerIcon",530,1763,42,42,stage)
add_asset("recommend_power_icon","Common/images/common_icon_19.png",["RecommendPowerIcon"])
LAYOUT.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding="utf8")
MANIFEST.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf8")
