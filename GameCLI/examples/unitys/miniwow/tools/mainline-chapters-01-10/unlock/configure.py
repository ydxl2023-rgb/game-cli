"""MW-017 feature notifications restricted to implemented services."""
import json, sys, datetime
from pathlib import Path
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT/'tools/explore-system/configuration'))
from prepare_regions import apply_plan, read_sheet, read_source
features=[]
texts=[]
def label(key,number,text):
    texts.append(dict(ID='TEXT_HOME_UNLOCK_'+key,NumID=number,Context=text))
    return number

label('TITLE',17000001,'成功解锁')
label('DISMISS',17000002,'点击任意位置关闭')
for r in read_source('tbfeatureunlock'):
    fid=r['ID']['value']
    if fid not in {1005,1006,1008,1014,1028,1030}: continue
    cond,=r['UnlockNeedCondition']
    assert cond['Type']['name']=='ChapterTask' and r['ShowPopup'] and not r['UnlockGuideID']
    name=r['Icon'].split('/')[-1]+'.png'
    assert (ROOT/'extracted-resources/fairygui/FunctionIcon/FunctionIcon'/name).is_file()
    features.append(dict(ID=fid,RequiredTaskID=cond['Value'],NameTextID=label(r['ID']['name'].upper(),17000000+fid,r['Name']),
                         IconPath='Assets/Data/Widgets/Home/Unlock/'+name))
assert len(features)==6
plan={'sheets':[dict(file='propHomeBuilding.xlsx',sheet='HomeFeature',fields=[(k,'string' if k=='IconPath' else 'int') for k in features[0]],rows=features),
                 dict(file='propCommonText.xlsx',sheet='CommonText',fields=[],rows=texts)]}
for old in read_sheet('propCommonText.xlsx','CommonText'):
    for row in texts:
        if old['ID']==row['ID'] or old['NumID']==row['NumID']: assert old==row
(HERE/'features.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
if sys.argv[1:]==['--apply']:
    dest=ROOT/'client/Library/GameCLI/MW054'/datetime.datetime.now().strftime('feature-%H%M%S')
    dest.mkdir()
    apply_plan(plan,dest)
