from pathlib import Path
from collections import defaultdict
import json
BASE=Path(__file__).resolve().parent
def load(p):return json.loads(p.read_text(encoding='utf8'))
result={}
for case in ['strong','boundary','boss-window']:
    group=defaultdict(list)
    for row in load(BASE/case/'independent-lifetimes.json'):
        if row['style'] in ['SkillName','BattleText_Buff'] and 'lifetime'in row and not row.get('censored') and row['firstSpeed']==row['lastSpeed']:
            group[(row['style'],row['firstSpeed'])].append(row['lifetime'])
    times=defaultdict(list);before=[]
    for row in load(BASE/case/'independent-title-action-projection.json'):
        times[(row['value'],row['speed'])].append(row['observedActionToBorn'])
        if row['style']=='SkillName' and row['castDelayBattleSeconds']>0:
            before.append(row['observedActionToBorn'] < row['castDelayBattleSeconds']/row['speed'])
    assert all(before)
    result[case]={'lifetimes':{str(k):{'n':len(v),'min':min(v),'max':max(v)} for k,v in group.items()},'actionToBorn':{str(k):{'n':len(v),'min':min(v),'max':max(v)} for k,v in times.items()},'allPositiveCastDelayLabelsBornBeforeDelay':all(before),'positiveCastDelayCases':len(before)}
strong=BASE/'strong'
check=load(strong/'strong-synthetic-facing-projection.json')
life=next(x for x in load(strong/'independent-lifetimes.json') if x['value']=='-777')
error=max(abs(a-b) for a,b in zip(check['expectedScreen'],life['initialWorld']))
assert error<.002
result['syntheticFacingScreenError']=error
pool=load(strong/'strong-independent-pool.json')
expected=pool['expectedFifoIds'];start=pool['reuseStartFrame'];samples=pool['samples']
last=samples[-1]['instances'];reuse=sorted([x for x in last if x['value'] in ['+11','+22','+33']],key=lambda a:int(a['value'][1:]))
assert [x['id'] for x in reuse]==expected
assert len([x for x in last if x['value']=='+44'])==1
result['pool']={'expectedFifo':expected,'actualReuse':[x['id'] for x in reuse],'fourthCreated':next(x for x in last if x['value']=='+44')['id'],'reuseStartFrame':start}
(BASE/'metrics.json').write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
print(json.dumps(result,indent=2,ensure_ascii=True))
