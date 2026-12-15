import sys,csv
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'continuous-01-14'))
from report import read,BASE,digest
from preflight_chain import roundtrip
with (here/'tasks.csv').open(encoding='utf-8-sig') as f:
    rows=list(csv.DictReader(f))
for row in rows:
    p=BASE/row['file']
    assert digest(p)==row['sha256']
    doc=read(p)
    if 'tasks' in doc:
        tasks=doc
        home=doc.get('save',{})
    else:
        tasks,home=roundtrip(doc)
    i=int(row['id'])
    own=[t for t in tasks['tasks'] if t['id']==i]
    row['snapshotState']=str([t['status'] for t in own])
    row['receiptCount']=home.get('receipts',[]).count(i)
    if len(own)!=1 or own[0]['status'] not in ('Claimed',2):
        print(i,row['snapshotState'])
with (here/'claims.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=rows[0])
    writer.writeheader()
    writer.writerows(rows)
