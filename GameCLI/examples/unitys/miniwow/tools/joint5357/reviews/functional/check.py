from pathlib import Path
import hashlib,json,csv
base=Path('tools/joint5357')
out=base/'reviews/functional'
raw=Path('client/Library/GameCLI/Joint5357')
digest=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
files=json.loads((base/'R1.json').read_bytes())['files']
print('freeze',len(files),[f for f,h in files.items() if not Path(f).exists() or digest(f)!=h][:20])
src=lambda name:json.loads(Path('research/config-study/tables',name+'.json').read_bytes())
cf=lambda name:json.loads(Path('client/Assets/Data/Jsons/Excels',name+'Config.bytes').read_bytes())['data']
tasks=cf('Task')
for x in src('tbtask'):
 k=x['TaskID']
 if k not in range(64221,64228):continue
 r=tasks[str(k)]
 print(k,x['FinishConditionType'],x['FinishConditionValues'],x['JumpType'])
 assert x['FinishConditionType']['value']==r['SourceConditionType'] and x['JumpType']==r['GuideID'] and x['FinishValue']==r['FinishValue']==3 and [{i:q[i] for i in ('Id','Num')} for q in x['Reward']]==r['Rewards']==[dict(Id=70001,Num=10000)]
for x in src('tbchaptertask'):
 i=x['ID'];r=cf('TaskChapter')[str(i)]
 assert x['TaskId']==r['TaskIDs'] and r['NextChapterID']==(i+1 if i<114 else 0)
print('chapter',i)
rows=list(csv.DictReader((base/'ledger.csv').open(encoding='utf-8-sig')))
ids=range(64221,64228)
last=None
for row in rows:
 run=row['run']
 p=raw/run/row['file']
 assert digest(p)==row['sha256']
 j=json.loads(p.read_bytes())
 t,v=(json.loads(j[f]) for f in ['task.taskcollectionentity.chapterid','home.homeentity.village'])
 ts={q['id']:q for q in t['tasks']}
 assert len(ts)==len(t['tasks']) and len(set(v['receipts']))==len(v['receipts'])==int(row['receipts'])
 gold=v['items']['70001'];assert int(row['gold'])==gold
 if t['chapterId']==113:assert not set(ids)&ts.keys();continue
 for k in ids:
  a=ts[k];z=a['progress']
  assert z in range(4) and a['status']==int(z==3)+(k in v['receipts']) and row[str(k)]==f"{z}/{a['status']}"
  if k in [64222,64223,64224]:assert z==v['manor']['activeCounts'].get(str(k),0)
  if k==64225:assert z==v['taskCalls'].get(str(k),0)
  if k==64226:assert z==v['arena']['activeCounts'].get(str(k),0)
  if k==64227:assert z==min(3,sum(v['blacksmith']['forged'].values())-a['forgeBaseline']+a.get('forgeCarry',0))
 if '191115'<=run<'191941':continue
 if last:
  prev,pr,g=last
  assert set(pr)<=set(v['receipts'])
  for k in ids:
   assert 0<=ts[k]['progress']-prev[k]['progress']<=1
   if ts[k]!=prev[k]:print(run,p.name,k,ts[k]['progress'],ts[k]['status'],gold-gold if gold==g else gold-g)
  if pr!=v['receipts']:assert gold-g==10000*(len(v['receipts'])-len(pr))
 last=(ts,v['receipts'],gold)
print(len(rows))
