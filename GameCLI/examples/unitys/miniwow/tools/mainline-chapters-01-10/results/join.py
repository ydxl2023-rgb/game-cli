"""Join immutable configuration rows to separated real-chain and historical evidence."""
import json,csv
from pathlib import Path
here=Path(__file__).resolve().parent
base=here.parents[2]/'client/Library/GameCLI'
read=lambda p:json.loads(p.read_bytes())
rows=list(csv.DictReader((here.parent/'matrix/tasks.csv').open(encoding='utf-8-sig')))
d=base/'MW054'
fresh=[d/'natural-r2'/name for name in ['20261214-104119','20261214-105502']]
legacy=[d/name for name in ['20261214-102322-late','20261214-104409-late','20261214-105718-late']]
def rel(p):return p.relative_to(base).as_posix()
def link(f,pattern):return rel(next(f.glob(pattern)))
def tasks(file):
    data=read(file)
    return json.loads(data['task.taskcollectionentity.chapterid'])['tasks'],json.loads(data['home.homeentity.village'])
saved,ledger=tasks(fresh[-1]/'interrupted-natural-preferences.json')
done={a['id'] for a in saved if a['status']==2}
assert done=={int(x['任务']) for x in rows[:12]}
terminal,account=tasks(legacy[-1]/'0975-terminal-natural-preferences.json')
assert len(rows)==63
for idx,row in enumerate(rows):
    i=int(row['任务'])
    assert sum(x['id']==i and x['status']==2 for x in terminal)==1
    ispaid=bool(json.loads(row['奖励']))
    assert account['receipts'].count(i)==int(ispaid)
    row['旧档专项']='无本批独立操作凭据'
    row['验收边界']='连续未验'
    if i in done:
        f=fresh[int(idx>=6)]
        claim=next(a for a in map(json.loads,(f/'claims.jsonl').read_text().splitlines()) if a['task']==i)
        assert claim['expected']==claim['observed'] and claim['receiptCount']==ledger['receipts'].count(i)==int(ispaid)
        assert claim['automatic']==(i in (60003,60004,60112,60113))
        row['自然运行']=link(f,f'*-collected-{i}.json')
        row['重启恢复']='R3 同档载入 005，保留领取' if idx<6 else '同档 60113 领取后检查点留存，未再重启'
        row['验收边界']='自然链已领，原无物品奖励' if not ispaid else '自然链已领且逐笔等额，唯一收据'
    if i==60114:
        row['自然运行']=link(fresh[-1],'069-*.json')
        row['验收边界']='工具中断，068 指针空，未领，尚未获得 133'
    if i==60432:
        row['旧档专项']='MW076/20261214-102054-MW054-talk，交谈中断、待领重启、双击、领取与重启'
    if i==60756:
        row['旧档专项']='MW076/20261214-101935-MW054-unlock，待领至第七章并重启'
    if i in [60757,60860,60861,60862,60758]:
        row['旧档专项']='MW076/20261214-101820-MW054-old-format，既存代表承接，保留字段和收据'
    for folder in legacy:
        for p in folder.glob(f'*-claim-{i}-claim-deltas.json'):
            assert read(p)['task']==i
            row['旧档专项']=rel(p)
    if idx>=41:
        row['重启恢复']='旧档专项 0975-terminal 全领后重启记录，不能替代自然链'
    row['已知缺口']={60114:'招募对话前景切换，工具断言',60869:'强制选择白装多打五场，绿装替代路径只完成静态核算',60975:'141 奖励与招募页重叠',61087:'成交气泡遮字',61093:'成交气泡遮字'}.get(i,'')
with (here/'delivery-63.csv').open('w',encoding='utf-8-sig',newline='') as out:
    writer=csv.DictWriter(out,fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
print('63 rows, fresh',len(done),'terminal',len(terminal),'economic receipts',len(account['receipts']))
