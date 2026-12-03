"""Build the battle presentation overlay from recovered GroupBattle and Building art."""
from pathlib import Path
import json
import os

root = Path(__file__).resolve().parents[3]
out = Path(__file__).resolve().parent
art = root / 'extracted-resources'
fg = art / 'fairygui'
dest = 'Assets/Data/Widgets/BattleEntry/Images'
assets = {}
def node(name, kind, rect, parent=None, sprite=None, size=30, color='#FFEDC6'):
    x,y,w,h = rect
    item = dict(id=name, name=name, element=kind, rect=dict(x=x,y=y,width=w,height=h), children=[])
    if kind=='Text':
        item['text']=dict(content='',fontSize=size,color=color,alignment='center')
    if sprite:
        p=Path(sprite)
        shared = p.name in {'common_bg_24.png', 'big_whistle.png'}
        if p.name == 'big_whistle.png':
            p = out / 'exact/result-native-assets/big_whistle.png'
        if not p.is_file(): raise FileNotFoundError(p)
        target = 'Assets/Data/Widgets/Common/Icons' if shared else dest
        row=assets.setdefault(p.stem,dict(id=p.stem,file=os.path.relpath(p,out).replace('\\','/'),path=target+'/'+p.name,usedBy=[]))
        row['usedBy'].append(name)
    if parent:parent['children'].append(item)
    return item
def img(name,r,p,art):return node(name,'Image',r,p,art)
def txt(name,r,p,size=30):return node(name,'Text',r,p,size=size)
def group(name,r,p):return node(name,'Container',r,p)
common=fg/'Common/images'
groupart=fg/'GroupBattle/Imgs'
building=fg/'Building/images'
images=root/'client'/dest
stage=node('UIBattlePassage','Container',(0,0,1080,1920))
g=group('Gather',(0,0,1080,1920),stage)
for i,(x,y) in enumerate([(518,950),(350,1080),(700,1080)],1):
    img('Circle'+str(i),(x-125,y,250,76),g,art/'assets/data/effects/textures/expl_bg_35.png')
    img('CircleLabel'+str(i),(x-50,y+8,100,42),g,art/('assets/data/effects/textures/expl_bg_35_'+str(i)+'.png'))
    group('HeroAnchor'+str(i),(x-1,y+30,2,2),g)
img('Portal',(795,750,244,300),g,art/'assets/data/effects/textures/portal_ring_twisty.png')
portalName=txt('PortalName',(750,600,280,70),g,40)
portalName['text']['content']='传送门'
panel=group('GatherPanel',(0,1330,1080,590),g)
img('GatherBacking',(0,1330,1080,590),panel,common/'common_bg_9_0.png')
txt('GatherStatus',(80,1340,920,60),panel)
for i in range(3):
    x=15+350*i
    img('GatherCard'+str(i),(x,1405,342,348),panel,common/'common_bg_8.png')
    img('GatherHeader'+str(i),(x,1405,342,90),panel,common/'common_title_17.png')
    txt('GatherTeam'+str(i),(x,1410,342,65),panel,42)
    txt('GatherRoles'+str(i),(x,1665,342,50),panel,26)
    for k in range(6):
        xx=x+36+(k%3)*88; yy=1480+k//3*81
        img('Slot'+str(i)+'_'+str(k),(xx,yy,68,68),panel,groupart/'expl_bg_38.png')
    img('Member'+str(i),(x+38,1480,68,68),panel,fg/'CharacterIcon/HeroHead/hero_head_20025.png')
    img('GatherPowerIcon'+str(i),(x,1665,42,42),panel,common/'common_icon_19.png')
    txt('GatherPower'+str(i),(x,1665,342,70),panel)
node('DepartClick','Button',(412,1770,296,128),panel,building/'jijie_button_1.png')
node('GatherBack','Button',(35,1780,125,106),panel,common/'common_button_7.png')
overlay=group('LaneOverlays',(0,0,1080,1920),stage)
for i in range(3):
    y=140+i*516; idx=str(i)
    lane=group('LaneOverlay'+idx,(0,y,1080,510),overlay)
    boss=group('BossHud'+idx,(215,y+13,710,85),lane)
    img('BossTrack'+idx,(245,y+22,665,42),boss,groupart/'fight_bg_1.png')
    img('BossFill'+idx,(248,y+26,655,30),boss,groupart/'fight_bg_2.png')
    img('BossFace'+idx,(210,y-2,81,81),boss,groupart/'expl_bg_23.png')
    img('BossPortrait'+idx,(216,y+7,56,56),boss,fg/'CharacterIcon/MonsterHead/monster_head_3.png')
    txt('BossName'+idx,(288,y-8,350,43),boss,24)
    alert=group('Warning'+idx,(0,y+164,1080,162),lane)
    img('RedStrip'+idx,(0,y+164,1080,162),alert,common/'common_title_21.png')
    txt('WarningText'+idx,(100,y+175,880,128),alert,70)
    end=group('LaneEnd'+idx,(0,y,1080,510),lane)
    img('Shade'+idx,(0,y,1080,510),end,None)
    img('ResultSeal'+idx,(243,y+185,594,135),end,groupart/'expl_bg_69.png')
result=group('OutcomeDetails',(0,0,1080,1920),stage)
img('Scroll',(160,110,760,144),result,common/'common_bg_9_4.png')
txt('ClearTask',(178,123,724,104),result,36)
img('TitleRibbon',(68,320,944,150),result,common/'common_title_10.png')
img('GroupSeal',(298,348,484,92),result,common/'common_title_14_14.png')
for i in range(3):
    x=31+i*350
    img('CardSeal'+str(i),(x+48,765,223,78),result,groupart/'expl_bg_69.png')
    node('StatsClick'+str(i),'Button',(x+250,930,65,70),result,common/'common_button_10_7.png')
    txt('ResultTeam'+str(i),(x,845,319,77),result,40)
    txt('ResultRoles'+str(i),(x,1270,319,50),result,26)
    for k in range(5):
        xx=x+30+(k%3)*86;yy=1025+k//3*90
        img('ResultSlot'+str(i)+'_'+str(k),(xx,yy,72,72),result,groupart/'expl_bg_38.png')
    img('ResultMember'+str(i),(x+30,1025,72,72),result,fg/'CharacterIcon/HeroHead/hero_head_20025.png')
    img('ResultPowerIcon'+str(i),(x,1270,42,42),result,common/'common_icon_19.png')
    txt('Power'+str(i),(x,1270,319,68),result)
img('RewardBacking',(50,1620,980,205),result,common/'common_bg_8.png')
txt('ResultStage',(330,575,420,65),result,36)
txt('RewardCaption',(75,1475,250,88),result)
reward=img('RewardItem',(355,1478,105,105),result,common/'common_bg_24.png')
img('Whistle',(367,1488,83,83),reward,fg/'CommonIcon/big_whistle.png')
count=txt('RewardQuantity',(410,1540,55,48),reward,32)
count['text']['content']='3'
stats=group('Statistics',(0,0,1080,2400),stage)
img('StatsBacking',(160,700,760,900),stats,common/'common_bg_9.png')
txt('StatsText',(210,780,660,640),stats,42)
node('StatsClose','Button',(490,1620,100,100),stats,groupart/'n205.png')
extras=group('AlternativeSprites',(0,0,1,1),stage)
for i,p in enumerate([common/'common_title_14_15.png',common/'common_button_2.png']):
    img('Alternate'+str(i),(-3000,-3000,1,1),extras,p)
load=group('ReturnLoading',(0,0,1080,1920),stage)
img('ReturnArt',(0,0,1080,1920),load,art/'assets/data/ui/background/003.png')
txt('LoadingLabel',(270,1680,540,105),load,46)
img('Iris',(0,0,1080,1920),stage,None)
(out/'BattlePassage.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIBattlePassage',referenceResolution=dict(width=1080,height=1920),nodes=[stage]),ensure_ascii=False,indent=2),encoding='utf8')
(out/'BattlePassage.materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIBattlePassage',assets=list(assets.values())),ensure_ascii=False,indent=2),encoding='utf8')



