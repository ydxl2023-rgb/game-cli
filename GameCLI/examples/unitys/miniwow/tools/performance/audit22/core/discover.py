import json,hashlib
from pathlib import Path
from collections import Counter
path=Path('client/Library/GameCLI/Continuous')
files=[]
for journal in path.glob('*/*/transactions.jsonl'):
    last=None
    for line in journal.read_text(encoding='utf-8-sig').splitlines():
        try:r=json.loads(line)
        except ValueError:continue
        p=Path(r.get('path',''))
        if p.exists() and last and r.get('parent')==last.get('sha256') and p.suffix=='.json':
            files.append((r,journal,last))
        last=r
print('pairs',len(files))
def load(r):
    data=Path(r['path']).read_bytes()
    if hashlib.sha256(data).hexdigest()!=r['sha256']:raise Exception('hash')
    obj=json.loads(data)
    return [json.loads(obj.get(k) or '{}') for k in ['home.homeentity.village','task.taskcollectionentity.chapterid']]
cases={}
for r,j,prev in files:
    k=None
    if r.get('label')=='claimed-61422' and prev.get('label')=='progress-61422':
        k='beforeTrial'
        r=prev
    elif j.parts[-3]=='Joint057-R3end' and r['label']=='end':k='history'
    if k:
        v,t=load(r)
        assert t['chapterId']==r['chapter']
        print(k,r['chapter'],r['label'],v.get('growthTrial',{}).get('period') if v.get('growthTrial') else None,len((v.get('arena') or {}).get('records',[])),str(r.get('newReceipts'))[:60])
        cases[k]=[str(Path(r['path']).relative_to(Path.cwd())),r['sha256']]
Path(__file__).with_name('extra.json').write_text(json.dumps(cases,indent=2))
