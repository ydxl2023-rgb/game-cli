"""Project original 720-wide FairyGUI geometry into the 1080-wide UGUI canvas.

Positions, scales, pivots, item gaps and native sprite padding come from source-ui.json.
The extra 40 viewport pixels follow the source's center and bottom relations.
"""
from pathlib import Path
import json
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
HERE = Path(__file__).resolve().parent
SOURCE = {c["name"]: c for c in json.loads((HERE/"source-ui.json").read_text(encoding="utf8"))["components"]}

def read(path):
    return json.loads(path.read_text(encoding="utf8"))

def save(path, data):
    seen=set()
    def prune(node):
        unique=[]
        for child in node.get("children",[]):
            if child["name"] in seen:
                continue
            seen.add(child["name"])
            prune(child)
            unique.append(child)
        node["children"]=unique
    if "nodes" in data:
        prune(data["nodes"][0])
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf8")

def nodes(document):
    result = {}
    def visit(node):
        result[node["name"]] = node
        for child in node.get("children", []):
            visit(child)
    visit(document["nodes"][0])
    return result

def children(name):
    return {n["name"]: n for n in SOURCE[name]["children"]}

def box(node, offset=(0, 0), default=None):
    width, height = node.get("size", node.get("sourceSize", default or [1, 1]))
    sx, sy = node.get("scale", [1, 1])
    px, py, anchor = node.get("pivot", [0, 0, False])
    x = node["x"] + offset[0] + width * px * (1-sx)
    y = node["y"] + offset[1] + height * py * (1-sy)
    if anchor:
        x -= width*px
        y -= height*py
    return x, y, width*sx, height*sy

def place(items, name, bounds):
    items[name]["rect"] = {k: round(v*1.5, 4) for k, v in zip(("x", "y", "width", "height"), bounds)}

def add(items, parent, name, kind, bounds, text=None, size=24, color="#F6E6C5"):
    if name not in items:
        items[name] = dict(id=name, name=name, element=kind, children=[], rect={})
        parent["children"].append(items[name])
    place(items, name, bounds)
    if text is not None:
        items[name]["text"] = dict(content=text, fontSize=round(size*1.5), color=color, alignment="center")
    return items[name]

def art(manifest, name, source, targets, prefix):
    for row in manifest["assets"]:
        row["usedBy"] = [n for n in row["usedBy"] if n not in targets]
    row = next((r for r in manifest["assets"] if r["id"] == name), None)
    shared = {"Common/images/common_icon_4.png", "Common/images/hub_button_14_0.png",
              "Common/images/common_bg_24.png", "CommonIcon/big_whistle.png"}
    destination = "Assets/Data/Widgets/" + ("Common/Icons/" if source in shared else "BattleEntry/Images/")
    value = dict(id=name, file=prefix+"extracted-resources/fairygui/"+source,
                 path=destination+Path(source).name, usedBy=targets)
    if row is None:
        manifest["assets"].append(value)
    else:
        row.update(value)

# Boss list: retain live VM fields and true buttons while replacing estimated bounds.
path=ROOT/"tools/recruit/UIBattleEntry.json"
document=read(path)
items=nodes(document)
manifest=read(path.with_name("UIBattleEntry.materials.json"))
stage=items["StageVisible"]
src=children("BossListPage")
panel=src["Panel"]
place(items,"Panel",(panel["x"],panel["y"]+20,676,1180))
place(items,"DetailTitle",(230,231,260,49))
place(items,"StageBackClick",(320,1404,80,85))
for target,key in (("DescriptionPanel","n44"),("Description","LevelDesc"),
                   ("DescriptionSource","LevelDescNPC"),("ListPanel","n15"),
                   ("Power","n27"),("RecommendPowerIcon","n28"),("PowerNumber","CombatPower")):
    place(items,target,box(src[key],(0,20)))
items["Description"]["text"]["fontSize"]=30
items["DescriptionSource"]["text"]["fontSize"]=30
place(items,"DescriptionSource",(250,394,383,29))
items["DescriptionSource"]["text"]["alignment"]="right"
items["Power"]["text"]["fontSize"]=30
items["PowerNumber"]["text"]["fontSize"]=30
place(items,"GatherClick",(188,1207,343,124))
place(items,"GatherLabel",(283,1237,148,49))
items["GatherLabel"]["text"]["fontSize"]=54
row=children("BossListCom")
for i in range(5):
    offset=(73,484+i*108)
    if i==0:
        place(items,"SelectBacking",box(row["n22"],offset))
        place(items,"SelectClick",box(row["n23"],offset))
        place(items,"StageName",(250,514,190,49))
        items["StageName"]["text"]["fontSize"]=54
        place(items,"NewStageVisible",(457,519,54,54))
    else:
        place(items,"LockedStage"+str(i),box(row["n20"],offset))
        place(items,"LockedName"+str(i),(250,514+i*108,220,49))
        items["LockedName"+str(i)]["text"]["fontSize"]=54
        place(items,"StageLock"+str(i),(468,520+i*108,32,38))
place(items,"FirstClearBadge",(123,1075,84,84))
place(items,"FirstClearCaption",(141,1086,48,53))
items["FirstClearCaption"]["text"]["fontSize"]=33
place(items,"FirstClearCaption",(138,1082,54,68))
place(items,"AreaLandscape",(0,1100,720,165))
place(items,"DispatchBar",(0,1260,720,340))
place(items,"PreviewFrame",(218,1071,87,87))
place(items,"RewardPreview",(225,1078,73,73))
place(items,"RewardCount",(275,1130,25,25))
add(items,stage,"FourthStageDrop","Image",(73,484+3*108+20,75,75))
add(items,stage,"FourthStageDropFrame","Image",(73,484+3*108+20,75,75))
drop_frame=items["FourthStageDropFrame"]
stage["children"].remove(drop_frame)
stage["children"].insert(stage["children"].index(items["FourthStageDrop"]),drop_frame)
place(items,"FourthStageDrop",(79,484+3*108+26,63,63))
art(manifest,"exact_fourth_frame","Common/images/common_bg_24.png",["FourthStageDropFrame"],"../../")
art(manifest,"exact_fourth_drop","CommonIcon/big_cert_1.png",["FourthStageDrop"],"../../")
art(manifest,"exact_first_clear","Common/images/common_bg_11_4.png",["FirstClearBadge"],"../../")
art(manifest,"exact_locked_stage","Level/images/tansuo_liebiap_bg_2.png",
    ["LockedStage"+str(i) for i in range(1,5)],"../../")
add(items,items["MapVisible"],"MapResourceBacking","Image",(43,185,135,43))
add(items,items["MapVisible"],"MapResourceIcon","Image",(30,181,42,42))
add(items,items["MapVisible"],"MapResourcePlus","Image",(55,206,22,22))
add(items,items["MapVisible"],"MapResource","Text",(77,185,90,43),"",26,"#FFFFFF")
art(manifest,"exact_map_resource_back","Common/images/common_bg_10_0.png",["MapResourceBacking"],"../../")
art(manifest,"exact_map_resource_icon","CommonIcon/big_horn.png",["MapResourceIcon"],"../../")
art(manifest,"exact_map_resource_plus","Common/images/common_icon_5_4.png",["MapResourcePlus"],"../../")
items["FourthStageDrop"]["element"]="Button"
tip=add(items,stage,"DropTipVisible","Container",(80,600,560,300))
add(items,tip,"DropTipBacking","Image",(80,600,560,300))
add(items,tip,"DropTipTitle","Text",(110,620,500,60),"新生之证",36)
add(items,tip,"DropTipDescription","Text",(120,700,480,160),
    "开拓新生平原的证明，通关霍尔山集结获取。用于提升新生平原地图的探索等级，提升地图出现稀有副本的概率",24)
add(items,tip,"DropTipClose","Button",(586,620,44,44))
art(manifest,"exact_drop_tip","Common/images/common_bg_9_5.png",["DropTipBacking"],"../../")
art(manifest,"exact_drop_tip_close","Common/images/common_button_1.png",["DropTipClose"],"../../")
save(path,document)
save(path.with_name("UIBattleEntry.materials.json"),manifest)

# Deployment panel: all source children are bottom-related by 40 pixels.
path=ROOT/"tools/first-battle/fidelity/BattlePassage.json"
document=read(path)
items=nodes(document)
manifest=read(path.with_name("BattlePassage.materials.json"))
gather=items["GatherPanel"]
result=items["OutcomeDetails"]
place(items,"GatherPanel",(0,1022,720,578))
place(items,"GatherBacking",(0,1022,720,578))
place(items,"GatherStatus",(186,1047,360,34))
place(items,"GatherBack",(20,1464,116,96))
place(items,"DepartClick",(188,1393,343,176))
team=children("GatherTeam")
for i,x in enumerate((22,253,483)):
    base=(x,1091)
    for target,key in (("GatherCard","n0"),("GatherHeader","n1"),("GatherTeam","teamTitle"),
                       ("GatherRoles","tradeList"),("GatherPower","powerTxt"),("GatherPowerIcon","n49")):
        place(items,target+str(i),box(team[key],base))
    items["GatherTeam"+str(i)]["text"]["fontSize"]=45
    items["GatherRoles"+str(i)]["text"]["fontSize"]=33
    items["GatherPower"+str(i)]["text"]["fontSize"]=45
    for j in range(5):
        b=box(team["hero"+str(j)],base)
        place(items,"Slot"+str(i)+"_"+str(j),(b[0]+4,b[1]+4,57,57))
        if j==0:
            place(items,"Member"+str(i),b)
            add(items,gather,"GatherLevel"+str(i),"Text",(b[0]+33,b[1]+36,36,24),"1",16,"#FFFFFF")
    for j in range(3):
        place(items,"GatherProfessionCell"+str(i)+"_"+str(j),(x+j*74,1301,70,33))
    add(items,gather,"GatherPowerGlow"+str(i),"Image",(x-25,1326,270,65))
art(manifest,"exact_gather_glow","Building/images/expl_bg_66.png",["GatherPowerGlow"+str(i) for i in range(3)],"../../../")
for i,(x,y) in enumerate(((465,1008),(242,1175),(635,1175)),1):
    place(items,"Circle"+str(i),(x/1.5-125,y/1.5-65,250,130))
    old=items.pop("GatherHP"+str(i),None)
    if old in items["Gather"]["children"]:
        items["Gather"]["children"].remove(old)
manifest["assets"]=[a for a in manifest["assets"] if a["id"]!="exact_gather_hp"]
place(items,"Portal",(390,408,354,410))
place(items,"PortalName",(502,413,128,40))
add(items,items["Gather"],"PortalNameBacking","Image",(502,413,128,40))
back=items["PortalNameBacking"]
items["Gather"]["children"].remove(back)
items["Gather"]["children"].insert(items["Gather"]["children"].index(items["PortalName"]),back)
art(manifest,"exact_portal_name","Common/images/common_title_25_0.png",["PortalNameBacking"],"../../../")

# Result composition and team cards are center-related to the 1600 viewport (+20).
src=children("GroupBattleOverviewPage")
team=children("OverviewTeamCom")
for target,key in (("TitleRibbon","n71"),("GroupSeal","n111"),("ResultStage","MapName"),
                   ("RewardBacking","n98"),("RewardCaption","n99")):
    place(items,target,box(src[key],(0,20)))
native_result=read(HERE/"result-native-source.json")
native_overview=next(c for c in native_result["components"] if c["name"]=="GroupBattleOverviewPage")
reward_list=next(n for n in native_overview["children"] if n["name"]=="Rewards")
reward_x=reward_list["x"]+reward_list["listInsets"]["margin"]["left"]*reward_list["scale"][0]
reward_y=reward_list["y"]+20+reward_list["listInsets"]["margin"]["top"]*reward_list["scale"][1]
place(items,"RewardItem",(reward_x,reward_y,154*.6,157*.6))
place(items,"Whistle",(reward_x,reward_y,154*.6,157*.6))
place(items,"RewardQuantity",(reward_x+16*.6,reward_y+103*.6,122*.6,42*.6))
items["RewardQuantity"]["text"].update(fontSize=27,color="#FFFFFF",alignment="right")
add(items,result,"RewardDivider","Image",box(src["n97"],(0,20)))
art(manifest,"native_reward_divider","GroupBattle/Imgs/fight_line_1.png",["RewardDivider"],"../../../")
art(manifest,"native_reward_backing","Common/images/common_bg_6.png",["RewardBacking"],"../../../")
items["RewardCaption"]["text"]["fontSize"]=33
items["ResultStage"]["text"]["fontSize"]=36
for i,x in enumerate((15,246,477)):
    base=(x,571)
    for target,key in (("CardSeal","n92"),("ResultTeam","TeamName"),("StatsClick","DetailBtn"),
                       ("ResultRoles","TradeList"),("Power","Power"),("ResultPowerIcon","n85")):
        place(items,target+str(i),box(team[key],base))
    items["ResultTeam"+str(i)]["text"]["fontSize"]=45
    items["ResultRoles"+str(i)]["text"]["fontSize"]=33
    items["Power"+str(i)]["text"]["fontSize"]=45
    for j in range(5):
        b=box(team["Hero"+str(j)],base)
        place(items,"ResultSlot"+str(i)+"_"+str(j),b)
        if j==0:
            place(items,"ResultMember"+str(i),(b[0],b[1],64,64))
            add(items,result,"ResultLevel"+str(i),"Text",(b[0]+33,b[1]+35,36,24),"1",16,"#FFFFFF")
    for j in range(3):
        place(items,"ResultProfessionCell"+str(i)+"_"+str(j),(x+4+j*74,861,70,34))
    add(items,result,"ResultPowerGlow"+str(i),"Image",(x-20,900,270,65))
art(manifest,"exact_result_glow","GroupBattle/Imgs/expl_bg_66.png",["ResultPowerGlow"+str(i) for i in range(3)],"../../../")

# Group each native team so the original popup scale transition affects its whole card.
for i,x in enumerate((22,253,483)):
    group=add(items,gather,"GatherTeamGroup"+str(i),"Container",(x,1091,219,296))
    names={prefix+str(i) for prefix in ("GatherCard","GatherHeader","GatherTeam","GatherRoles",
        "GatherPower","GatherPowerIcon","GatherPowerGlow","Member","GatherLevel")}
    names.update("Slot"+str(i)+"_"+str(j) for j in range(6))
    names.update("GatherProfessionCell"+str(i)+"_"+str(j) for j in range(3))
    for child in list(gather["children"]):
        if child["name"] in names:
            gather["children"].remove(child)
            if child not in group["children"]:
                group["children"].append(child)

for i in range(3):
    for prefix,parent,member in (("Gather",gather,"Member"),("Result",result,"ResultMember")):
        bounds=items[member+str(i)]["rect"]
        x,y,w,h=[bounds[k]/1.5 for k in ("x","y","width","height")]
        frame=add(items,parent,prefix+"HeadFrame"+str(i),"Image",(x,y,64,64))
        if frame in parent["children"]:parent["children"].remove(frame)
        actual_parent=items["GatherTeamGroup"+str(i)] if prefix=="Gather" else parent
        frame_parent=items.get("GatherHeadIcon"+str(i),actual_parent) if prefix=="Gather" else actual_parent
        if frame in frame_parent["children"]:frame_parent["children"].remove(frame)
        frame_parent["children"].insert(frame_parent["children"].index(items[member+str(i)]),frame)
        shield=add(items,parent,prefix+"LevelShield"+str(i),"Image",
            (x+(39 if prefix=="Gather" else 38),y+(38 if prefix=="Gather" else 37),23,23))
        if shield in parent["children"]:parent["children"].remove(shield)
        if shield in actual_parent["children"]:actual_parent["children"].remove(shield)
        if prefix=="Gather":
            actual_parent["children"].insert(actual_parent["children"].index(items[prefix+"Level"+str(i)]),shield)
        else:
            parent["children"].insert(parent["children"].index(items[prefix+"Level"+str(i)]),shield)
# HeroHead keeps the native 160-square backing and the masked 226-square icon
# translated by (-33,-34), rather than stretching each trimmed head rectangle.
def native_sprite(relative):
    source=ROOT/"extracted-resources/fairygui"/relative
    metadata=read(source.with_suffix(".json"))["sprite"]
    image=Image.open(source.with_suffix(".png")).convert("RGBA")
    canvas=Image.new("RGBA",tuple(metadata["original_size"]))
    canvas.alpha_composite(image,tuple(metadata["offset"]))
    return canvas

frame=native_sprite("Common/images/common_bg_4_0")
frame.save(HERE/"hero_head_frame_native.png")
for model in (20025,20029,20033):
    from PIL import ImageChops
    head=native_sprite(f"CharacterIcon/HeroHead/hero_head_{model}")
    mask=native_sprite("Common/images/hero_head_01")
    head.putalpha(ImageChops.multiply(head.getchannel("A"),mask.getchannel("A")))
    icon=Image.new("RGBA",(160,160))
    icon.alpha_composite(head,(-33,-34))
    icon.save(HERE/f"hero_head_{model}_native.png")
    name=f"hero_head_{model}_native"
    row=next((a for a in manifest["assets"] if a["id"]==name),None)
    if row is None:
        row=dict(id=name,usedBy=[])
        manifest["assets"].append(row)
    row.update(file=f"exact/{name}.png",path=f"Assets/Data/Widgets/BattleEntry/Images/{name}.png")
art(manifest,"exact_head_frame","Common/images/common_bg_4_0.png",
    [prefix+"HeadFrame"+str(i) for prefix in ("Gather","Result") for i in range(3)],"../../../")
row=next(a for a in manifest["assets"] if a["id"]=="exact_head_frame")
row.update(file="exact/hero_head_frame_native.png",path="Assets/Data/Widgets/BattleEntry/Images/hero_head_frame_native.png")
art(manifest,"exact_level_shield","Building/images/jijie_icon_6.png",
    [prefix+"LevelShield"+str(i) for prefix in ("Gather","Result") for i in range(3)],"../../../")

# Native profession controls each own their text, background and selected state.
for i in range(3):
    for prefix in ("Gather","Result"):
        for trade,caption in enumerate(("坦克","输出","治疗")):
            cell=items[prefix+"ProfessionCell"+str(i)+"_"+str(trade)]
            b=cell["rect"]
            add(items,cell,prefix+"ProfessionText"+str(i)+"_"+str(trade),"Text",
                tuple(b[k]/1.5 for k in ("x","y","width","height")),caption,20,"#602706")
            if prefix=="Gather":
                cell["element"]="Button"

for i in range(3):
    parent=items["GatherTeamGroup"+str(i)]
    member=items["Member"+str(i)]
    bounds=member["rect"]
    icon=add(items,parent,"GatherHeadIcon"+str(i),"Container",
        tuple(bounds[k]/1.5 for k in ("x","y","width","height")))
    # The native level badge and caption draw above the entering hero icon.
    parent["children"].remove(icon)
    parent["children"].insert(parent["children"].index(items["GatherLevelShield"+str(i)]),icon)
    for node in (items["GatherHeadFrame"+str(i)],member):
        if node in parent["children"]:
            parent["children"].remove(node)
        if node not in icon["children"]:
            icon["children"].append(node)

art(manifest,"exact_result_profession","Common/images/common_bg_6_6.png",
    ["ResultProfessionCell"+str(i)+"_"+str(j) for i in range(3) for j in range(3)],"../../../")
for i,x in enumerate((15,246,477)):
    for j in range(3):
        place(items,"ResultProfessionCell"+str(i)+"_"+str(j),(x+12+j*69,861,66,33))
        place(items,"ResultProfessionText"+str(i)+"_"+str(j),(x+16+j*69,863,57,29))
        items["ResultProfessionText"+str(i)+"_"+str(j)]["text"]["fontSize"]=30

# Preserve trimmed atlas offsets and original loader dimensions for the MVP BodyIcons.
for model in (20025,20029,20033):
    source=ROOT/f"extracted-resources/fairygui/CharacterIcon/Hero/hero_{model}"
    data=read(source.with_suffix(".json"))
    sprite=data["sprite"]
    original=Image.open(source.with_suffix(".png")).convert("RGBA")
    padded=Image.new("RGBA",tuple(sprite["original_size"]))
    padded.alpha_composite(original,tuple(sprite["offset"]))
    padded.save(HERE/f"hero_{model}_padded.png")
    name=f"hero_{model}_body"
    if not any(a["id"]==name for a in manifest["assets"]):
        manifest["assets"].append(dict(id=name,file=f"strict/../exact/hero_{model}_padded.png",
            path=f"Assets/Data/Widgets/BattleEntry/Images/{name}.png",usedBy=[]))
for parent in (gather,result,*(items["GatherTeamGroup"+str(i)] for i in range(3))):
    glow_nodes=[n for n in parent["children"] if n["name"].endswith(("Glow0","Glow1","Glow2"))]
    for n in glow_nodes:
        parent["children"].remove(n)
        power_name="GatherPowerIcon" if parent["name"].startswith("GatherTeamGroup") else "ResultPowerIcon"
        power_index=next((i for i,child in enumerate(parent["children"])
            if child["name"].startswith(power_name)),len(parent["children"]))
        parent["children"].insert(power_index,n)
tip_source=children("TaskFinishTips")
place(items,"Scroll",box(tip_source["n0"],(0,20)))
place(items,"ClearTask",box(tip_source["title"],(0,20)))
place(items,"LoadingLabel",(172,1276,375,159))
items["LoadingLabel"]["text"].update(fontSize=60,color="#FFFFFF")
add(items,result,"QuestBadge","Image",box(tip_source["n1"],(0,20)))
add(items,result,"QuestIcon","Image",box(tip_source["n2"],(0,20)))
add(items,result,"QuestCheck","Image",box(tip_source["n3"],(0,20)))
badge=items["QuestBadge"]
result["children"].remove(badge)
result["children"].insert(result["children"].index(items["QuestIcon"]),badge)
art(manifest,"exact_quest_badge","Common/images/common_bg_11_4.png",["QuestBadge"],"../../../")
add(items,items["ReturnLoading"],"LoadingBlack","Image",(0,0,720,1600))
items["ReturnLoading"]["children"].remove(items["LoadingBlack"])
items["ReturnLoading"]["children"].insert(0,items["LoadingBlack"])
art(manifest,"exact_quest_check","Common/images/common_icon_4_0.png",["QuestCheck"],"../../../")
art(manifest,"exact_quest_icon","Common/images/hub_button_14.png",["QuestIcon"],"../../../")

# Source hero operation plate. Values come from the local frozen participant, never invented server stats.
operation=add(items,items["Gather"],"HeroOperation","Container",(0,0,720,1600))
add(items,operation,"HeroOperationClose","Button",(0,0,720,1600))
detail=children("HeroDetailCom")
base=(20,451)
operation_art={}
for key in ("n0","n5","n4"):
    node=detail[key]
    name="HeroOperation_"+key
    add(items,operation,name,"Image",box(node,base))
    source=node['sourceName']
    operation_art.setdefault(source,[]).append(name)
for source,targets in operation_art.items():
    package="Common" if (ROOT/"extracted-resources/fairygui/Common/images"/(source+".png")).exists() else "Building"
    art(manifest,"operate_"+source,package+"/images/"+source+".png",targets,"../../../")
add(items,operation,"OperatedPortrait","Image",box(detail["heroIcon"],base))
for name,key in (("OperatedName","heroName"),("OperatedPower","heroPower")):
    n=detail[key]
    add(items,operation,name,"Text",box(n,base),"",n['textFormat']['size'],"#FFFFFF")
add(items,operation,"OperatedLevel","Text",(133,504,70,70),"",16,"#FFFFFF")
add(items,operation,"OperatedHealth","Text",box(detail['attrList1'],base),"",24,"#E3D7B6")
operation_texts=read(ROOT/'client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes')['data']
operation_language=read(ROOT/'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes')['data']
for name,key,text_id in (("HeroSwap","swapBtn",319202),("HeroReplace","kickBtn",319203)):
    b=box(detail[key],base)
    button=add(items,operation,name,"Button",b)
    art(manifest,"operate_button_"+name,"Common/images/common_button_2.png",[name],"../../../")
    add(items,button,name+"Label","Text",(b[0]+20,b[1]+10,b[2]-40,b[3]-20),
        operation_language[operation_texts[str(text_id)]['Context']],40,"#FFFFFF")
items['GatherStatus']['text']['fontSize']=36
items['GatherStatus']['text']['color']='#221004'
save(path,document)
save(path.with_name("BattlePassage.materials.json"),manifest)

# Preserve original scale-nine grids for newly introduced operation assets as well.
import sys
sys.path.insert(0,str(ROOT/'tools'))
from fairy_catalog import Reader
slice_path=HERE.parent/'strict/slice-borders.json'
borders=read(slice_path)
used={Path(asset['file']).stem:asset['path'] for asset in manifest['assets'] if asset['id'].startswith('operate_')}
for package in ('common','building'):
    reader=Reader((ROOT/f'extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes').read_bytes())
    reader.read('I');reader.read('I');reader.read('B');reader.string();reader.string()
    reader.pos+=20
    start=reader.pos
    reader.seek(start,4)
    reader.strings=[reader.string() for _ in range(reader.read('I'))]
    if reader.seek(start,5):
        for _ in range(reader.read('I')):
            index=reader.read('H');length=reader.read('I');reader.strings[index]=reader.string(length)
    reader.seek(start,1)
    for _ in range(reader.read('H')):
        length=reader.read('I');end=reader.pos+length
        kind=reader.read('B');reader.s();name=reader.s();reader.s();reader.s();reader.read('B')
        width=reader.read('i');height=reader.read('i')
        if kind==0 and reader.read('B')==1:
            x,y,cw,ch=[reader.read('i') for _ in range(4)]
            if name in used:
                borders=[row for row in borders if row['path']!=used[name]]
                borders.append(dict(path=used[name],border=[x,height-y-ch,width-x-cw,y]))
        reader.pos=end
save(slice_path,borders)

path=ROOT/"tools/first-battle/UIFight.json"
document=read(path)
items=nodes(document)
place(items,"ResultPanel",(0,350,720,913))
place(items,"PanelHead",(0,346,720,283))
place(items,"Heading",(1.5,20,717,298))
for i,x in enumerate((15,246,477),1):
    place(items,"Card"+str(i),(x,576,228,476))
    # Filled at runtime with each source BodyIcon's natural size, .8 scale and bottom alignment.
    place(items,"Portrait"+str(i),(x+20.4,459.8,187.2,214.4))
for i in range(1,4):
    portrait=items["Portrait"+str(i)]
    card=items["Card"+str(i)]
    parent=items["Overview"]
    parent["children"].remove(portrait)
    parent["children"].insert(parent["children"].index(card),portrait)
save(path,document)
print("Projected source geometry, pivots, native atlas padding and relation offsets.")
