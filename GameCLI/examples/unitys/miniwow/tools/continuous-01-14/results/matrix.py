"""Keep all original columns. Attribute progress only to the verified natural branch."""
import sys,json,csv
from pathlib import Path
from collections import Counter
D=Path(__file__).resolve().parent
sys.path.insert(0,str(D.parent))
from reconcile import BASE,IDS,RESULT,rows,read,roundtrip,LAST,digest,HASH,config
from report import lines
root=BASE/'Continuous'
old=rows(RESULT/'delivery-96.csv')
assert [int(x['任务']) for x in old]==IDS
assert old==rows(RESULT/'carry-63.csv')+rows(RESULT/'comparison-33.csv')
assert digest(LAST)==HASH
def claimed(t):
    return {r['id'] for r in t['tasks'] if r['status']==2 and r['id'] in IDS}
def impact(i):
    flags=[]
    if i in (60111,60329,60756,60981,61194,61197,61100,61206,61316,61420,61422,61427):
        flags.append('固定战结算与公告须重验')
    if i in (60219,60327,60753,60974,61195,61198,61419):
        flags.append('招募新英雄层与重启须重验')
    if i in (60101,60103,60104,60107,60109,60110,60212,61429,61430):
        flags.append('医院气泡与顶部、补货并存须重验')
    if i in (60434,60435,60540,60755,60861,60862,60980,60859,60869,60978,61087,61093,61203,61204,61205,61310,61312,61314,61424,61425,61426):
        flags.append('锻造缺料反馈须重验，购买穿戴另核')
    if i in (61082,61088,61084,61090):
        flags.append('两店重入、防重及恢复独验')
    return '；'.join(flags) or '原有独立事实沿用，未覆盖路径仍缺证'
t,s=roundtrip(read(LAST))
parent=HASH
source=LAST
proof={i:'原链 '+r['自然运行'] for i,r in zip(IDS,old) if i in claimed(t)}
history={}
assisted={}
assisted_state=None
last_fast=None
activation={}
ledger={}
for run in sorted(root.glob('*/*'),key=lambda x:(x.parent.name!='natural',str(x))):
    if not (run/'transactions.jsonl').exists():continue
    natural=run.parent.name=='natural'
    seed=read(run/'source.json')
    p=Path(seed['path'])
    if natural:assert p==source and seed['sha256']==parent
    assert digest(p)==seed['sha256']
    fast=run.parent.name=='assisted'
    prev,account=roundtrip(read(p))
    if fast:
        expected=last_fast or source
        if p!=expected:
            change=read(p.parent/'input.json')
            assert Path(change['source'])==expected and change['parent']==digest(expected)
            assert change['sha256']==digest(p) and change['natural'] is False
            a,b=roundtrip(read(expected))
            if 'wallets' in change:
                for k,v in change['wallets'].items():
                    assert b['heroGoldById'][k]==v['before']
                    b['heroGoldById'][k]+=v['add']
            else:
                for k,v in change['items'].items():
                    b['items'][k]=b['items'].get(k,0)+v
            assert (a,b)==(prev,account)
    before=claimed(prev)
    for entry in lines(run/'transactions.jsonl'):
        if run.name=='20261215-072530-61b3eb29' and entry['label']=='interrupted':
            # Failed historical dispatch assertion left two identical children of 054118/00005.
            # Neither is a fresh claim. Keep both raw records and the failed run classification.
            assert entry['parent']==seed['sha256']==digest(Path(seed['path']))
            assert entry['sha256']==digest(Path(entry['path']))==digest(p)=='2500b45e195fc2c8d4d2f615ce958f87153d8cafa609695ef6a7c9a9b30074eb'
            assert not entry['newReceipts']
            continue
        assert entry['parent']==digest(p)
        p=Path(entry['path'])
        assert digest(p)==entry['sha256']
        state,home=roundtrip(read(p))
        if fast:
            for r in state['tasks']:
                if r['id'] in IDS and r['id'] not in proof:
                    activation.setdefault(r['id'],f"{run.name}/{p.stem} {r['progress']} 状态{r['status']}")
            last_fast=p
        after=claimed(state)
        assert before<=after
        for i in after-before:
            key=f"{run.parent.name}/{run.name}/{p.name} {entry['label']}"
            if natural:proof[i]=key
            elif run.parent.name=='assisted':
                assert home['receipts'].count(i)==int(bool(config('Task')[str(i)]['Rewards']))
                assert i not in assisted and i not in proof
                rewards={str(x['Id']):x['Num'] for x in config('Task')[str(i)]['Rewards']}
                assert i not in account['receipts']
                assert all(home['items'].get(k,0)-account['items'].get(k,0)==v for k,v in rewards.items()),i
                ledger[i]=json.dumps(rewards,separators=(',',':'))
                assisted[i]=key
            else:history.setdefault(i,[]).append(key)
        if natural:
            source=p
            parent=digest(p)
            t,s=state,home
        if run.parent.name=='assisted':
            assisted_state=state
        before=after
        account=home
assert claimed(t)==set(proof)
counts=Counter()
for row in old:
    i=int(row['任务'])
    z=next((v for v in t['tasks'] if v['id']==i),{})
    status={2:'已领',1:'待领',0:'进行中'}.get(z.get('status'),'未发')
    if i in proof:counts[row['领取']]+=1
    n=s['receipts'].count(i)
    assert n==int(i in proof and bool(config('Task')[str(i)]['Rewards']))
    a=next((r for r in (assisted_state or {}).get('tasks',[]) if r['id']==i),{})
    row.update(辅助首见=activation.get(i,''),辅助奖励实差=ledger.get(i,''),辅助流程新增=assisted.get(i,''),辅助进度=a.get('progress','') if i not in proof else '')
    row.update(本轮影响=impact(i),自然状态=status,自然进度=z.get('progress',''),自然奖励回执=n,
               自然依据=proof.get(i,'没有领取证据'),本轮历史另列=' | '.join(history.get(i,[])) or '无新增领取')
with (D/'delivery-96.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=old[0])
    writer.writeheader()
    writer.writerows(old)
print(len(proof),counts,parent,'assisted new claims',len(assisted))
