"""Produce formal UGUI inputs; native bindings are installed by MiniwowOpeningSetup."""
from pathlib import Path
import json, shutil, hashlib
root=Path(__file__).resolve().parents[2]
def node(name, kind, x,y,w,h, children=None, text=None):
    n=dict(id=name,name=name,element=kind,rect=dict(x=x,y=y,width=w,height=h),children=children or [])
    if text is not None:n['text']=dict(content=text,fontSize=34,alignment='center',color='#F4E6C7')
    return n
def label(name,x,y,w,h):return node(name,'Text',x,y,w,h,text='')
def button(name,labelname,x,y,w=320,h=90):return node(name,'Button',x,y,w,h,[label(labelname,x,y,w,h)])
movie=node('MovieVisible','Image',0,0,1080,1920,[node('VideoScreen','Image',0,0,1080,1920),button('SkipClick','SkipLabel',730,75,290,80),node('ErrorVisible','Image',140,750,800,350,[label('ErrorText',170,780,740,140),button('RetryClick','RetryLabel',380,970)])])
objective=node('ObjectiveVisible','Container',0,0,121.2,133.2,[node('ResourceBackground','Image',40.8,13.2,117.6,120),node('ResourceClick','Button',0,0,121.2,133.2,[node('WaterIcon','Image',14.4,12,92.4,94.2),label('WaterCount',33.6,82.8,51.6,38.4)]),label('Objective',0,0,0,0)])
rescue=node('RescueVisible','Container',0,0,235.5,159,[node('RescueClick','Button',0,0,235.5,159,[label('RescueLabel',69,9,96,63),node('RescueWater','Image',57,69,69.3,70.65),label('RescueCost',115.5,76.5,64.5,48)])])
claim=node('ClaimVisible','Container',260,1280,560,100,[button('ClaimClick','ClaimLabel',260,1280,560)])
dialogue=node('DialogueVisible','Container',0,0,1080,1920,[node('ContinueClick','Button',0,0,1080,1920,[label('ContinueLabel',0,0,0,0)]),node('Portrait','Image',-15,943.5,525,450),node('DialoguePanel','Image',9,1360.5,1062,505.5),node('NamePanel','Image',0,1341,475.5,99),label('Speaker',60,1353,294,66),node('DialogueLine','Image',34.5,1453.5,988.5,33),label('Dialogue',90,1503,912,283.5),node('DialogueArrow','Image',900,1699.5,37.5,34.5),node('DialogueSkipVisible','Container',822,310.5,249,79.5,[node('DialogueSkipClick','Button',822,310.5,249,79.5)])])
confirm=node('ConfirmVisible','Image',0,0,1080,1920,[node('ConfirmPanel','Image',100,680,880,500,[label('ConfirmText',150,750,780,150),button('ConfirmClick','ConfirmLabel',150,1000),button('CancelClick','CancelLabel',600,1000)])])
flights=[node('ResourceFly'+str(i),'Image',0,0,75,75) for i in range(5)]
countdown=node('CountdownVisible','Container',0,0,220.5,33,[node('CountdownBackground','Image',0,0,220.5,33),node('CountdownFill','Image',0,0,220.5,33),label('CountdownLabel',40,-9,140,48)])
design=dict(schemaVersion='1',uiName='UIHomeOpening',referenceResolution=dict(width=1080,height=1920),nodes=[node('UIHomeOpening','Container',0,0,1080,1920,[objective,rescue,claim,countdown,*flights,dialogue,movie,confirm])])
(root/'tools/opening/ui.json').write_text(json.dumps(design,ensure_ascii=False,indent=2),encoding='utf-8')
assets=[]
for name,source,destination in [('WaterIcon','fairygui/CommonIcon/big_water.png','Assets/Data/Widgets/Common/Icons/big_water.png'),('Portrait','fairygui/CharacterIcon/NPC/Conversation_priest.png','Assets/Data/Widgets/Common/Icons/Conversation_priest.png')]:
    used=[name,'RescueWater',*['ResourceFly'+str(i) for i in range(5)]] if name=='WaterIcon' else [name]
    assets.append(dict(id=name,file='../../extracted-resources/'+source,path=destination,usedBy=used))
assets.extend([
    dict(id='DialogueVisible',file='../../extracted-resources/fairygui/Guide/Images/hub_bg_19.png',path='Assets/Data/Widgets/Opening/Opening/dialogue.png',usedBy=['DialoguePanel','ConfirmPanel']),
    dict(id='OpeningActionButton',file='../../extracted-resources/fairygui/Guide/Images/hub_bg_23.png',path='Assets/Data/Widgets/Opening/Opening/button.png',usedBy=['ClaimClick','ConfirmClick','CancelClick','RetryClick','SkipClick'])
])
for name,source in [('ResourceBackground','Building/images/hub_bg_4.png'),('DialogueSkipClick','Guide/Images/hub_bg_20.png'),('RescueClick','Building/images/hub_bg_4_1.png'),('NamePanel','Guide/Images/hub_title_1.png'),('DialogueLine','Guide/Images/hub_line_2.png'),('DialogueArrow','Common/images/common_icon_5_1.png'),('CountdownBackground','Building/images/guild_icon_3_1.png'),('CountdownFill','Building/images/guild_icon_3_2.png')]:
    assets.append(dict(id=name,file='../../extracted-resources/fairygui/'+source,path='Assets/Data/Widgets/Opening/Opening/'+Path(source).name,usedBy=[name]))
(root/'tools/opening/materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeOpening',assets=assets),indent=2),encoding='utf-8')
resources=[('videos/startVideo_a4476169985aaf668ab78b7e6f711507.mp4','Assets/Data/Widgets/Opening/Opening/startVideo.mp4','Original opening movie'),('assets/data/effects/textures/ef_tex_fire_sequence_4x4_05.png','Assets/Data/Scenes/Home/Opening/fire.png','Recovered fire texture for native particle adaptation'),('fairygui/CharacterIcon/NPC/Conversation_auction.png','Assets/Data/Widgets/Common/Icons/Conversation_auction.png','Merchant portrait')]
records=[]
for source,destination,use in resources:
    src=root/'extracted-resources'/source;dst=root/'client'/destination;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(src,dst)
    records.append(dict(source=source,destination=destination,use=use,sha256=hashlib.sha256(src.read_bytes()).hexdigest()))
(root/'tools/opening/resources.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
