"""Reconcile natural evidence only. Historical branches remain separate."""
from pathlib import Path
from collections import Counter
import csv,json,hashlib
HERE=Path(__file__).resolve().parent
BASE=HERE.parents[2]/'client/Library/GameCLI'
WORK=BASE/'MW078'
read=lambda f:json.loads(f.read_bytes())
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
rel=lambda p:p.relative_to(BASE).as_posix()
load=lambda p:list(csv.DictReader(p.open(encoding='utf-8-sig')))
def emit(name,rows):
    with (HERE/name).open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
rows=load(HERE.parent/'matrix/tasks.csv')
previous=load(HERE.parents[1]/'mainline-chapters-01-10/results/delivery-63.csv')
tasks=[int(r['任务']) for r in rows]
assert len(tasks)==len(set(tasks))==96 and tasks[:63]==[int(r['任务']) for r in previous]
assert tasks[63:]==read(WORK/'MW-078.json')['original_task_ids']
initial=BASE/'MW054/natural-r2/20261214-105502/interrupted-natural-preferences.json'
last=initial
def archive(path):
    doc=read(path)
    return json.loads(doc['task.taskcollectionentity.chapterid']),json.loads(doc['home.homeentity.village'])
marks={}
checkpoints=[]
for run in sorted((WORK/'natural').glob('*/lineage.json')):
    src=read(run)
    assert sha(last)==src['inputHash'] and Path(src['source'])==last
    d=run.parent
    if not (d/'restoration.json').exists():continue
    for file in sorted(d.glob('*-natural-preferences.json'),key=lambda x:x.stat().st_mtime_ns):
        meta=read(file.with_name(file.name.replace('-natural-preferences.json','-origin.json')))
        assert meta['sha256']==sha(file) and meta['candidate']==src['candidate'] and not meta['syntheticFields']
        a,b=archive(file)
        claimed=[t['id'] for t in a['tasks'] if t['status']==2 and t['id'] in tasks]
        assert all(claimed.count(i)==1 and b['receipts'].count(i)==int(bool(json.loads(rows[tasks.index(i)]['奖励']))) for i in claimed)
        assert marks.keys()<=set(claimed)
        for i in claimed:marks.setdefault(i,rel(file))
        checkpoints.append(dict(原档=rel(last),快照=rel(file),SHA256=sha(file),候选=src['candidate'],章节=a['chapterId'],主线已领=len(claimed),村金=b['items'].get('70001',0),哨子=b['items'].get('81001',0),号角=b['items'].get('83008',0),常规招募=b['recruit']['regularCount'],英雄人数=len(set(b['recruit']['heroes'])|{b['heroId']})))
        last=file
emit('checkpoints.csv',checkpoints)
claims={}
for file in sorted((WORK/'natural').glob('*/claims.jsonl')):
    for line in file.read_bytes().splitlines():
        x=json.loads(line)
        if x['task'] not in tasks:continue
        assert x['receiptCount']==1 and x['task'] not in claims
        if x['expected']!=x['observed']:
            assert x['task']==60753 and x['expected']=={'70001':10,'30138':1} and x['observed']=={'70001':10,'30138':0}
            received,=file.parent.glob('*-collected-60753.json')
            before,=file.parent.glob('*-pending-60753.json')
            assert 138 not in read(before)['save']['recruit']['heroes']
            assert read(received)['save']['recruit']['heroes'].count(138)==1
        claims[x['task']]=x
deltas={}
reloads={}
for run in (WORK/'natural').glob('*/restoration.json'):
    for f in run.parent.glob('*-claim-deltas.json'):
        x=read(f)
        assert x['task'] in marks and x['task'] not in deltas
        deltas[x['task']]=rel(f)
    for f in run.parent.glob('*-reloaded.json'):
        reloads[int(f.name.split('-')[-2])]=rel(f)
    for f in run.parent.glob('*-restart-*-natural-preferences.json'):
        reloads[int(f.name.split('-')[-3])]=rel(f)
special={
61195:'034039-late 常规招募达到9次，手领并重启保留',
61198:'034039-late 常规招募达到15次，手领并重启保留，实际英雄9名',
61201:'042511-late 手动、重开、重启待领、手领10金，缺呈现前取消和错页',
61197:'042511-late MapClick 未派发，101006 集结未验',
61100:'101007 集结未验'}
for n,row in enumerate(rows):
    i=tasks[n]
    old=previous[n] if n<63 else {}
    row['上批状态']=old.get('验收边界','第二批')
    row['上批旧档专项']=old.get('旧档专项','')
    row['上批缺口']=old.get('已知缺口','')
    row['当前证据']='未验'
    if n<12:
        row['自然运行']=old['自然运行']
        row['当前证据']='原自然档，已领并重载'
    elif i in marks:
        row['自然运行']=marks[i]
        row['当前证据']='已领，逐项收据和奖励相符' if i in claims else '已领，收据已核，经济另审'
    if i==60753 and i in claims:row['当前证据']='手领，10 金，30138 自动使用后新增 138，唯一收据'
    if i in claims:assert claims[i]['automatic']==(i in (60114,60218))
    row['经济核对']=deltas.get(i,'claims.jsonl' if i in claims else '见前批' if n<12 else '')
    if i in deltas:row['当前证据']='手领，唯一收据，逐物品净增符合'
    row['重启恢复']=reloads.get(i,'原档重载沿用' if n<12 else '无单项重启结论')
    if i==61194:row['风险']='旧版止于10，本批改接11，旧版末档迁移通过'
    if n>=63:
        row['旧档专项']=special.get(i,'章界未达，未验')
        row['风险']='见旧档专项，自然未达'
    else:row['旧档专项']=row['上批旧档专项']
emit('delivery-96.csv',rows)
emit('carry-63.csv',rows[:63])
emit('comparison-33.csv',rows[63:])
print(len(marks),len(claims),rel(last))
