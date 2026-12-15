"""Merge only MW-040 rows into the existing e2cs and Home source books."""
from pathlib import Path
import hashlib, json, openpyxl, shutil
root = Path(__file__).resolve().parents[2]
def table(name):
    return json.loads((root/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())
def add(sheet,row,index=0):
    found=[v for v in sheet.values if v[index]==row[index]]
    if not found:
        sheet.append(row)
    else:
        assert found==[tuple(row)], (found,row)
books={n:openpyxl.load_workbook(root/'config'/(n+'.xlsx')) for n in
       ('Home','propCommonText','propHomeBuilding','propTask','propFunctionSystem')}
entry,=[r for r in books['Home']['Entries'] if r[6].value=='GrowthTrial']
entry[4].value=entry[5].value=False
feature,=[r for r in table('featureunlock') if r['ID']['name']=='TrialOfGrowth']
gate,=feature['UnlockNeedCondition']
assert gate['Type']['name']=='ChapterTask'
add(books['propFunctionSystem'].active,[10018,10018,'GrowthTrialSystem',0,1])
add(books['propHomeBuilding']['HomeFeature'],[feature['ID']['value'],gate['Value'],18400034,
    'Assets/Data/Widgets/Home/Unlock/'+feature['Icon'].split('/')[-1]+'.png'])
lang={r['ID']:r['SimpleChinese'] for r in table('language')}
cfg,=[r for r in table('taskorientedactivity') if r['ID']==5]
def text(alias,key,value):
    add(books['propCommonText']['CommonText'],['TEXT_GROWTH_TRIAL_'+alias,key,value],1)
text('TITLE',18400001,lang['TrialOfGrowth_Title'])
text('INFO',18400002,lang['TrialOfGrowth_Info'])
text('PROGRESS',18400003,cfg['ProgressBarDescription'])
for n,r in enumerate(table('trialofgrowth'),18400004):
    text(r['ID'].split('_',1)[1],n,r['SimpleChinese'])
labels=['活动','完成任务可获得','天数','本日可获取积分','奖励预览','活动第{0}日即可解锁当前任务','已领取',
        '领取','前往','任务目标尚未达成！','积分奖励','充值可获得更多的奖励（已充：<color=#ff2b2b>{0}元</color>）',
        '充值{0}元','积分{0}可领取 ({1}/{0})','活动已过期',feature['Name']]
for n,(alias,label) in enumerate(zip('EVENT OBTAIN DAYS TODAY PREVIEW LOCK RECEIVED GET GO INCOMPLETE SCORE RECHARGE PAY THRESHOLD EXPIRED FEATURE'.split(),labels),18400019):
    text(alias,n,label)
text('RECRUIT',18400056,'英雄招募')
text('SOURCE',18400057,'获取途径')
items={r['Id']:r for r in table('item')}
manifest=[]
for i,key in enumerate([70020,70062,83001,83028,83031,31145,31156,30156]):
    item=items[key]
    prefix='Assets/Data/Widgets/Common/Icons/'
    name=item['Icon'].split('/')[-1]+'.png'
    src,=(root/'extracted-resources/fairygui/CommonIcon').rglob(name)
    dst=root/'client'/prefix/name
    from PIL import Image
    packed=json.loads(src.with_suffix('.json').read_bytes())['sprite']
    assert not packed['rotated']
    original=Image.new('RGBA',packed['original_size'])
    original.paste(Image.open(src).convert('RGBA'),packed['offset'])
    if not dst.exists() or dst.read_bytes()==src.read_bytes(): original.save(dst)
    assert Image.open(dst).convert('RGBA').tobytes()==original.tobytes(), key
    manifest.append(dict(item=key,source=src.relative_to(root).as_posix(),id=json.loads(src.with_suffix('.json').read_bytes())['id'],
        target=prefix+name,sha256=hashlib.sha256(src.read_bytes()).hexdigest()))
    hero=item['UseEffect'].get('HeroId',0)
    stats={}
    if hero:
        h,=[r for r in table('hero') if r['ID']==hero]
        stats={v['AttributeID']:v['AttributeValue'] for v in h['MaxAttribute']}
    title=18400040+2*i
    text('ITEM_'+str(key),title,item['Name'])
    if item['Desc']: text('DESC_'+str(key),title+1,item['Desc'])
    add(books['propTask']['TaskRewardDisplay'],[key,prefix+name,prefix+'common_bg_'+str(21+item['Quality']['value'])+'.png',
        item['Tier'],item['Star'],item['ShowType']['value'],title,title+1 if item['Desc'] else 0,hero,
        stats.get(4100,0),stats.get(4107,0),stats.get(4101,0)])
Path(__file__).with_name('icons.json').write_text(json.dumps(manifest,indent=2),'utf8')
for k,w in books.items(): w.save(root/'config'/(k+'.xlsx'))
