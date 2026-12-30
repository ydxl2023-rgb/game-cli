"""Compare real side claims, restart states and independently owned accounting."""
from pathlib import Path
import json,hashlib
root=Path('client/Library/GameCLI/Side81')
def read(path):return json.loads(path.read_bytes())
def load(session,label):
    data=read(next(root.glob(session+'-*/ledger-'+label+'.json')))
    return json.loads(data['task.taskcollectionentity.chapterid']),json.loads(data['home.homeentity.village'])
rules=read(Path('research/config-study/tables/tbtaskunlock.json'))
side={x['TaskId'] for x in rules}
ready={r['TaskID']:r for r in read(Path('research/config-study/tables/tbtask.json')) if r['TaskID'] in side and r['FinishConditionType']['name'] in ('RelicDrawTimes','EquipmentEnhancementCount','ShopTypeBuyCumulativeTimes')}
def rows(t):return {x['id']:(x['progress'],x['status']) for x in t['tasks'] if x['id'] in side}
def main(t):return [r for r in t['tasks'] if r['id'] not in side]
def claim(session):
    a,x=load(session,'start')
    b,y=load(session,'claimed')
    key,=set(y['receipts'])-set(x['receipts'])
    assert len(y['receipts'])==len(x['receipts'])+1
    assert rows(a)[key]==(ready[key]['FinishValue'],1) and rows(b)[key]==(ready[key]['FinishValue'],2)
    assert main(a)==main(b) and a['chapterId']==b['chapterId']
    for r in ready[key]['Reward']:
        item=str(r['Id'])
        assert y['items'][item]-x['items'].get(item,0)==r['Num']
        print(session,key,item,x['items'].get(item,0),y['items'][item])
    return key
assert {claim(s) for s in ('213918','214017','214356')}==set(ready)
for s in ('212850','213752'):claim(s)
for a,b in [('212955','213727'),('214031','214322'),('214356','214444')]:
    t,v=load(a,'end')
    u,w=load(b,'home')
    assert rows(t)==rows(u) and set(v['receipts'])==set(w['receipts'])
    for item in ('70008','190004','76101','76104','76107','76110'):
        assert v['items'].get(item)==w['items'].get(item)
    assert v.get('relicDraw')==w.get('relicDraw')
    print(a,b,rows(u))
t,v=load('213851','home')
assert set(rows(t))==set(ready) and all(x==(0,0) for x in rows(t).values())
for s in ('212806','212825','213947','214031'):
    a,v=load(s,'start')
    b,w=load(s,'end')
    assert rows(a)==rows(b)
    print(s,'no credit')
assert read(root/'terminal.json')['sha256']==hashlib.sha256(Path(read(root/'terminal.json')['source']).read_bytes()).hexdigest()
for s in ('214444',):
    a,v=load('214356','end')
    b,w=load(s,'home')
    assert rows(a)==rows(b) and set(v['receipts'])==set(w['receipts']) and v['items']==w['items']
    print('all three claimed after restart',s,rows(b))
a,v=load('214540','before')
b,w=load('214540','after')
assert v['items']['70001']==39766 and w['items']==v['items'] and v['shop']==w['shop'] and rows(a)==rows(b)
for session,mainId in [('214639',61431),('212902',63213)]:
    a,v=load(session,'before')
    b,w=load(session,'paid')
    q=next(x for x in rules if any(g['Type']['name']=='ChapterTask' and g['Value']==mainId for g in x['UnlockCondition']))
    assert mainId not in v['receipts'] and mainId in w['receipts']
    assert q['TaskId'] not in rows(a) and rows(b)[q['TaskId']]==(0,0)
    for reward in q['TriggerReward']:
        item=str(reward['Id'])
        assert w['items'][item]-v['items'].get(item,0)==reward['Num']
        print('dispatch',session,mainId,q['TaskId'],item,reward['Num'])
a,v=load('214731','home')
b,w=load('214830','home')
assert a==b and a['chapterId']==114 and set(v['receipts'])==set(w['receipts']) and v['items']==w['items']
assert len(v['receipts'])==751 and set(rows(a))==set(ready)
assert all(x==(0,0) for x in rows(a).values())
chapter=read(Path('client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes'))['data']['114']
assert chapter['NextChapterID']==0 and len(chapter['TaskIDs'])==7
assert [r['id'] for r in main(a) if r['id'] in chapter['TaskIDs'] and r['status']==2]==chapter['TaskIDs']
print('terminal',a['chapterId'],len(v['receipts']),rows(a))
assert {claim(s) for s in ('215621','215655','215732')}==set(ready)
claim('215844')
