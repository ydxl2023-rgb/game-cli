import json,hashlib
from pathlib import Path
root=Path("client/Library/GameCLI/Joint4282")
def read(p):return json.loads(p.read_bytes())
def village(p):return json.loads(read(p)['home.homeentity.village'])
def ledger(run,i):return village(next(root.glob(f'{run}-*/ledger-{i}.json')))
a=village(root/'original.json')
b=ledger(171330,2)
assert b['arena']==dict(a['arena'],revision=17,day=739979,periods={'401001':739979,'402001':739977})
assert b['items']==dict(a['items'],**{'70042':3825,'81001':109})
period=[]
for p in sorted(root.glob('171*/ledger-*.json')):
 v=village(p)
 assert v['arena']==b['arena']
 for k in ('70042','70041','81001'):assert v['items'][k]==b['items'][k]
 period.append(str(p.relative_to(root)))
assert len(period)==8
for run,indices in [(171533,[5,6,7,8]),(172257,[5,6,7,8])]:
 assert [read(next(root.glob(f'{run}-*/geometrypage-{i}.json')))['renderSize'] for i in indices]==[[1080,h] for h in [1920,2160,2340,2400]]
assert read(next(root.glob('171533-*/inset-2.json')))['count']==1
for x in read(next(root.glob('171533-*/Boundspage-2.json'))):
 if x['name'] in ('Challenge','RankExit'):assert 72<=x['y0']<x['y1']<=2304
start=ledger(172059,2)
before,claimed,closed=[ledger(172257,i) for i in (3,5,11)]
assert before['recruit']['regularCount']==6 and start['recruit']['regularCount']==3
assert 138 not in before['recruit']['heroes'] and 60753 not in before['receipts']
assert claimed['receipts']==before['receipts']+[60753]
assert claimed['items']['70001']==before['items']['70001']+10==24108
pending=claimed['recruit']['pendingRewards']
assert pending==[dict(taskId=60753,itemId=30138,heroId=138,newHero=True,fragments=0)]
for v in [claimed,closed,ledger(172348,2),ledger(172348,4)]:
 assert v['recruit']['heroes'].count(138)==1 and v['receipts'].count(60753)==1
 assert v['items'].get('30138',0)==0 and v['items']['70001']==24108
 exp=[x['credited'] for x in v['heroExperienceReceipts'].values() if x['heroId']==138]
 assert exp==([] if v is claimed or v is closed else [60,60])
 assert v['growth']['138']==dict(star=1,level=1,exp=sum(exp))
 if v is not claimed:assert not v['recruit']['pendingRewards']
m=read(root/'protected/verified.json')
assert all(m[k] for k in ['fields','mirrors','nativeBusiness']) and not m['changed']
assert not read(root/'stopped.json')['data']['isPlayingOrWillChangePlaymode']
assert len(read(root/'symbols.json')['profiles'])==5 and all(not x['issues'] for x in read(root/'symbols.json')['profiles'])
result=dict(arena=period,settled={k:b['arena'][k] for k in ['revision','points','rank','day','participation','periods']},exploration=exp,hero=pending,closure=closed['growth']['138'],restored=m)
Path(__file__).with_name('checks.json').write_text(json.dumps(result,indent=2))

