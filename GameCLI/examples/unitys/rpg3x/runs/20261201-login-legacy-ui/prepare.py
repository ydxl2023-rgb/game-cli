from pathlib import Path
import json,hashlib,shutil,urllib.request
run=Path('GameCLI/examples/unitys/rpg3x/runs/20261201-login-legacy-ui'); images=run/'images';images.mkdir(exist_ok=True)
old=Path('D:/Works/rpg3x/master/v0/client/client/Assets')
assets={}
for key,rel in {'background':'Art/UI/Widgets/Login/login_background.png','logo':'Art/UI/Widgets/Login/login_logo.png','enter':'Art/UI/Widgets/Common/common_button_green.png','dropdown':'Art/UI/Widgets/Login/login_drowbox.png','item':'Art/UI/Widgets/Login/login_down_item.png'}.items():
 data=(old/rel).read_bytes(); h=hashlib.sha256(data).hexdigest(); (images/(h+'.png')).write_bytes(data);assets[key]={'id':h,'path':str(old/rel)}
root='T1T1Login0';nodes=[]
def node(id,parent,name,type,x,y,w,h,**kw):
 n=dict(id=id,parent=parent,name=name,type=type,x=x,y=y,width=w,height=h,color='#ffffff',text='',fontSize=30,active=True,**kw);nodes.append(n);return n
node(root,None,'Login','Container',0,0,1920,1080,surface='transparent')
node('LegacyBackground',root,'Background','Image',0,0,1920,1080,image=assets['background']['id'],imageFit='cover')
node('LegacyLogo',root,'Logo','Image',615,55,690,194,image=assets['logo']['id'],imageFit='contain')
label=node('ServerTitle',root,'ServerTitle','Text',650,712,170,64);label.update(text='服务器',color='#74ff00',textAlign='right',verticalAlign='center',fontSize=32)
node('ServerDropdown',root,'ServerDropdown','Image',850,712,420,64,image=assets['dropdown']['id'],imageFit='100% 100%')
label=node('ServerCaption','ServerDropdown','Label','Text',14,0,348,64);label.update(text='选择服务器',textAlign='center',verticalAlign='center',fontSize=30)
label=node('ServerArrow','ServerDropdown','Arrow','Text',370,4,42,56);label.update(text='▼',textAlign='center',verticalAlign='center',fontSize=24)
template=node('ServerTemplate','ServerDropdown','Template','Container',0,-308,420,300,surface='transparent');template['active']=False;template['rectTransform']={'anchorMin':{'x':0,'y':1},'anchorMax':{'x':1,'y':1},'pivot':{'x':.5,'y':0},'anchoredPosition':{'x':0,'y':8},'sizeDelta':{'x':0,'y':300}}
node('ServerViewport','ServerTemplate','Viewport','Container',0,0,420,300,surface='transparent')
node('ServerContent','ServerViewport','Content','Container',0,0,420,50,surface='transparent')
node('ServerItem','ServerContent','Item','Container',0,0,420,50,surface='transparent')
node('ServerItemBg','ServerItem','ItemBackground','Image',0,0,420,50,image=assets['item']['id'],imageFit='100% 100%')
label=node('ServerItemText','ServerItem','ItemLabel','Text',12,0,396,50);label.update(text='服务器',textAlign='center',verticalAlign='center',fontSize=28)
node('LegacyEnter',root,'Enter','Button',790,842,340,110,image=assets['enter']['id'],imageFit='100% 100%')
label=node('LegacyEnterText','LegacyEnter','Text','Text',0,0,340,110);label.update(text='登录',textAlign='center',verticalAlign='center',fontSize=38)
label=node('LoginMessage',root,'Message','Text',300,1002,1320,40);label.update(text='',textAlign='center',verticalAlign='center',fontSize=24)
logo=next(n for n in nodes if n['id']=='LegacyLogo')
logo['rectTransform']={'anchorMin':{'x':0,'y':1},'anchorMax':{'x':0,'y':1},'pivot':{'x':.5,'y':.5},'anchoredPosition':{'x':960,'y':-152},'sizeDelta':{'x':690,'y':194}}
by={n['id']:n for n in nodes}
def rt(a,b,p,s):
 return {'anchorMin':{'x':a[0],'y':a[1]},'anchorMax':{'x':b[0],'y':b[1]},'pivot':{'x':p[0],'y':p[1]},'anchoredPosition':{'x':0,'y':0},'sizeDelta':{'x':s[0],'y':s[1]}}
by[root]['rectTransform']=rt([0,0],[1,1],[.5,.5],[0,0])
by['LegacyBackground']['uvRect']={'x':0,'y':.341796875,'width':1,'height':.31640625}
by['ServerCaption']['text']=''
by['ServerContent']['rectTransform']=rt([0,1],[1,1],[.5,1],[0,50])
by['ServerItem']['rectTransform']=rt([0,.5],[1,.5],[0,1],[0,50])
by['LegacyEnterText']['rectTransform']=rt([0,1],[0,1],[0,1],[340,110])
payload={'root':root,'design':{'schemaVersion':1,'rootId':'Canvas','name':'Rpg3x Legacy Login Landscape','width':1920,'height':1080,'nodes':nodes}}
(run/'input.json').write_text(json.dumps(payload,ensure_ascii=False,indent=2),encoding='utf8');(run/'assets.json').write_text(json.dumps(assets,indent=2),encoding='utf8')
snap=json.load(urllib.request.urlopen('http://localhost:18091/api/studio/projects/p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9'))
(run/'studio-before.json').write_text(json.dumps(snap,ensure_ascii=False,indent=2),encoding='utf8')
print('Prepared',len(nodes),'nodes and',len(assets),'original images; snapshot revision',snap.get('revision'))


