from pathlib import Path as P
import json,hashlib,collections
w=P('client/Library/GameCLI/Fixed174/review')
def raw(k):return {x['ID']:x for x in json.loads(P('research/config-study/tables/tb'+k+'.json').read_bytes())}
A=raw('battlearea');B=raw('battle');M=raw('monster');K=raw('heroskill')
ids=[i for a in range(6,11) for i in A[a]['Boss'][16 if a==6 else 0:]]
W=json.loads(P('client/Assets/Data/Jsons/Excels/FightWaveConfig.bytes').read_bytes())['data']
lines=[json.loads(s) for s in (w/'logic.jsonl').read_text(encoding='utf-8-sig').splitlines()]
assert len(lines)==174 and [s['id'] for s in lines]==ids
assert not [s for s in lines if s['error']]
dll=hashlib.sha256(P('client/Library/ScriptAssemblies/Assembly-CSharp.dll').read_bytes()).hexdigest()
summary=collections.Counter()
plays=set()
out=[]
for item in lines:
 i=item['id']; b=B[i];a=b['AreaId']
 assert item['input']=='d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd' and item['dll']==dll
 assert item['region']==a and item['stageId']==i and item['roomPath']=='Assets/Data/Scenes/Battle/'+b['Scene']+'.prefab'
 assert (item['ruleVersion'],item['orderVersion'],item['formatVersion'])==(4,5,6)
 assert item['lanes']==3 and [r['number'] for r in item['roads']]==[1,2,3]
 assert item['wins']==sum(r['won'] for r in item['roads'])
 assert item['won']==(item['wins']>=b['PassedNeedWinTeamNum'])
 assert [(r['itemId'],r['amount']) for r in item['firstClearRewards']]==[(x['Id'],x['Num']) for x in b['Reward']]
 assert not item['grantedRewards'] and not item['regularRewards']
 summary['stages']+=1;summary['wins']+=item['won'];summary['region'+str(a)+'wins']+=item['won']
 for lane in item['roads']:
  n=lane['number']
  assert lane['id']==i*100+n
  assert lane['heroes']==lines[0]['roads'][n-1]['heroes']
  assert 1<=len(lane['waves'])<=3 and (not lane['won'] or len(lane['waves'])==3)
  summary['lanes']+=1;summary['wonLanes']+=lane['won']
  for ix,wave in enumerate(lane['waves'],1):
   assert wave['waveId']==i*100+ix and wave['enemies']==W[str(i*100+ix)][['Monsters','MiddleMonsters','LowerMonsters'][n-1]]
   assert wave['rounds']>0 and wave['actions']>0
   valid={M[m]['AttackPlayId'] for m in wave['enemies']}|{K[h]['PlayId'] for m in wave['enemies'] for h in M[m]['Skill']}
   assert set(wave['enemyPlays'])<=valid,(i,n,wave['enemyPlays'],valid)
   plays.update(wave['enemyPlays'])
   for k in ['rounds','actions']:summary[k]+=wave[k]
   summary['waves']+=1
 out.append([i,a,item['won'],item['wins']])
report=dict(summary=summary,plays=sorted(plays),errors=0,sha256=hashlib.sha256((w/'logic.jsonl').read_bytes()).hexdigest())
print(report)
(w/'logic-check.json').write_text(json.dumps(report,indent=1))
