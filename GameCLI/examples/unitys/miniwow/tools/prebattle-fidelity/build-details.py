import json,math
from pathlib import Path
O=Path(__file__).parent
source=json.loads((O/'TaskFinishTips-animation-source.json').read_text(encoding='utf8'))
def n(name,kind,x,y,w,h):return dict(id=name,name=name,element=kind,rect=dict(x=x,y=y,width=w,height=h),children=[])
nodes=[n('ScrollBackground','Image',89.475,146.8875,919.05,208.725),n('Badge','Image',135,178.875,147,141.75),n('TaskIcon','Image',142.5,184.5,129,138),n('Check','Image',880.5,222,70.5,58.5),n('Title','Text',277.5,184.5,525,123)]
nodes[-1]['text']=dict(content='',fontSize=36,alignment='center',color='#FFF5E4')
scroll=n('Scroll','Container',0,0,1080,1920);scroll['children']=nodes
root=n('UITaskFinish','Container',0,0,1080,1920);root['children']=[scroll]
(O/'toast-ui.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UITaskFinish',referenceResolution=dict(width=1080,height=1920),nodes=[root])))
assets=[]
for node,asset in [('ScrollBackground','common_bg_9_4'),('Badge','common_bg_11_4'),('TaskIcon','hub_button_14'),('Check','common_icon_4_0')]:
 assets.append(dict(id=node,file=f'../../extracted-resources/fairygui/Common/images/{asset}.png',path=f'Assets/Data/Widgets/Task/Finish/{asset}.png',usedBy=[node]))
(O/'toast-materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UITaskFinish',assets=assets)))
items=source['transitions'][0]['items'];times=[i/240 for i in range(601)];curves=[]
def ease(k,t):
 if k==5:return 1-(1-t)**2
 if k==26:return 1+(2.70158*(t-1)+1.70158)*(t-1)**2
 if k==25:return t*t*(2.70158*t-1.70158)
 raise ValueError(k)
for target,name in enumerate(['ScrollBackground','Badge','TaskIcon','Check','Title']):
 for kind in [2,4]:
  subset=[x for x in items if x['target']==target and x['kind']==kind]
  if not subset:continue
  for axis in (range(2) if kind==2 else [0]):
   values=[]
   for t in times:
    candidates=[x for x in subset if x['time']<=t+1e-7];it=max(candidates,key=lambda x:x['time'])
    a=it['start'][axis] if kind==2 else it['start'];v=a
    if 'duration' in it:
     b=it['end'][axis] if kind==2 else it['end'];v=a+(b-a)*ease(it['ease'],min(1,(t-it['time'])/it['duration']))
    if kind==2 and target==0:v/=.55
    values.append(v)
   keys=[]
   for i,(t,v) in enumerate(zip(times,values)):
    keys.append(dict(time=t,value=v,inSlope=(v-values[i-1])*240 if i else 0,outSlope=(values[i+1]-v)*240 if i<600 else 0,inWeight=0,outWeight=0,weightedMode=0,tangentMode=0))
   curves.append(dict(path=name,component='RectTransform' if kind==2 else 'UnityEngine.UI.Text' if target==4 else 'UnityEngine.UI.Image',property='m_LocalScale.'+'xy'[axis] if kind==2 else 'm_Color.a',preWrapMode=1,postWrapMode=1,keys=keys))
(O/'toast-animation.json').write_text(json.dumps(dict(schemaVersion='animation-clip/1',frameRate=60,loop=False,curves=curves)))
# Additional authored story and hospital nodes, installed without replacing existing pages.
story=n('UIHomeStory','Container',0,0,1080,1920)
recruit=n('RecruitButton','Container',0,0,117,124.5)
button=n('RecruitClick','Button',0,0,117,115.5)
label=n('RecruitCaption','Text',22.5,31.5,72,48);label['text']=dict(content='',fontSize=33,alignment='center',color='#FFFFFF')
button['children']=[label];recruit['children']=[button,n('RecruitArrow','RawImage',-42,-201,192,240)]
presentation=n('RecruitPresentation','Image',0,0,1080,1920)
presentation['children']=[n('RecruitCloseClick','Button',0,0,1080,1920),n('RecruitEffect','RawImage',0,0,1080,1920),n('RecruitHero','Container',465,1030,150,220)]
narration=n('NarrationBackground','Image',0,0,1080,1920)
caption=n('NarrationText','Text',150,865,780,160);caption['text']=dict(content='',fontSize=54,alignment='center',color='#E3D7B6');narration['children']=[caption]
patient=n('PatientBubble','Image',0,0,390,80)
caption=n('PatientText','Text',15,10,360,60);caption['text']=dict(content='',fontSize=28,alignment='center',color='#FFFFFF');patient['children']=[caption,n('PatientTail','Image',21,75,48,27)]
construction=n('Construction','Container',0,0,220.5,33)
construction['children']=[n('ConstructionBackground','Image',0,0,220.5,33),n('ConstructionFill','Image',0,0,220.5,33),n('ConstructionTime','Text',30,0,160,33)]
construction['children'][-1]['text']=dict(content='',fontSize=30,alignment='center',color='#FFFFFF')
story['children']=[recruit,presentation,narration,patient,construction,n('TaskCompleted','Image',87,18,510,93)]
(O/'story-ui.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeStory',referenceResolution=dict(width=1080,height=1920),nodes=[story])))
assets=[]
for node,path in [('RecruitClick','Building/images/hub_button_15_1.png'),('RecruitPresentation','Hero/Imgs/zhaomu_bg_1.png'),('PatientBubble','Common/images/common_bg_13.png'),('PatientTail','Common/images/common_bg_13_1.png'),('ConstructionBackground','Building/images/guild_icon_3_1.png'),('ConstructionFill','Building/images/guild_icon_3_2.png'),('TaskCompleted','Main/Images/hub_bg_5_1.png')]:
 assets.append(dict(id=node,file='../../extracted-resources/fairygui/'+path,path='Assets/Data/Widgets/Opening/Story/'+Path(path).name,usedBy=[node]))
(O/'story-materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeStory',assets=assets)))

# Original Hero/NewHeroPage information layer; preserve source pixel ratios.
scale=1920/1560; offset=(1080-720*scale)/2
bindings=[]
def hero_image(name,path,x,y,w,h):
 node=n(name,'Image',offset+x*scale,y*scale,w*scale,h*scale);presentation['children'].append(node)
 assets.append(dict(id=name,file='../../extracted-resources/fairygui/'+path,path='Assets/Data/Widgets/Opening/Story/Hero/'+Path(path).name,usedBy=[name]))
 return node
def hero_text(name,id,x,y,w,h,size,color):
 node=n(name,'Text',offset+x*scale,y*scale,w*scale,h*scale);node['text']=dict(content='',fontSize=round(size*scale),alignment='center',color=color);presentation['children'].append(node);bindings.append(dict(name=name,id=id))
hero_image('HeroNameBanner','Common/images/common_title_14.png',0,175,720,125)
hero_text('HeroName',30045,210,191,300,54,40,'#1F180D')
hero_image('HeroQuality','Hero/Imgs/card_2_0.png',242,282,236,94)
hero_image('HeroStar','Common/images/common_icon_10.png',340,355,40,40)
hero_image('HeroProfessionIcon','CommonIcon/zhiye_01.png',302,408,46,46)
hero_text('HeroProfession',30046,350,408,90,49,28,'#FFF5E4')
hero_text('HeroCloseHint',30047,180,1330,360,34,24,'#B7B2A7')
for i in range(3):
 x=100+i*190; y=1033
 hero_image('SkillFrame'+str(i),'Common/images/skill_bg_2.png',x,y,136,136)
 if i==0:hero_image('SkillIcon0','SkillIcon/Hero/10016.png',x+6.4,y+6.4,123.2,125.6)
 else:
  hero_image('SkillShade'+str(i),'Common/images/skill_bg_0_1.png',x,y,136,136)
  hero_image('SkillLock'+str(i),'Common/images/common_icon_16.png',x+40.8,y+28,53.6,78.4)
 hero_image('SkillLevelBanner'+str(i),'Common/images/common_title_20.png',x+18.4,y+110.8,99.2,36.8)
 hero_text('SkillLevel'+str(i),30051+i,x+12,y+108,112,34,22,'#E3D7B6')
 hero_text('SkillName'+str(i),30048+i,x-12,y+164,160,34,24,'#FFFFFF')
(O/'hero-text-bindings.json').write_text(json.dumps(bindings))
(O/'story-ui.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeStory',referenceResolution=dict(width=1080,height=1920),nodes=[story])))
(O/'story-materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeStory',assets=assets)))

rewards=n('TaskRewards','Container',0,0,1080,1920)
icon=n('RewardIcon','Image',0,0,69,70.5)
caption=n('RewardCaption','Text',0,0,480,51);caption['text']=dict(content='',fontSize=36,alignment='center',color='#FFF5E4')
rewards['children']=[icon,caption];story['children'].append(rewards)
(O/'story-ui.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeStory',referenceResolution=dict(width=1080,height=1920),nodes=[story])))
