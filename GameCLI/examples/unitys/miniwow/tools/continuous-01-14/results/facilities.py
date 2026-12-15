"""Reconcile each inn and hospital upgrade independently of the live driver."""
from pathlib import Path
import sys,csv
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from reconcile import BASE,roundtrip,config,digest,read
from report import lines
data=[]
for folder in sorted((BASE/'Continuous/assisted').glob('20261215-*')):
    if folder.name<'20261215-071941':continue
    src=read(folder/'source.json')
    last=Path(src['path'])
    _,old=roundtrip(read(last))
    for entry in lines(folder/'transactions.jsonl'):
        assert digest(last)==entry['parent']
        last=Path(entry['path'])
        assert digest(last)==entry['sha256']
        t,new=roundtrip(read(last))
        for key,service,task in [('60017','inn',61429),('60018','hospital',61430)]:
            n=new['buildings'][key]
            if old['buildings'][key]==n:continue
            assert n==old['buildings'][key]+1
            price,=[r['Amount'] for r in config('HomeBuildingCost').values()
                    if r['LevelID']==int(key)*1000+n and r['ItemID']==70001]
            previous=set(old[service]['collectionReceipts'])
            now=set(new[service]['collectionReceipts'])
            assert previous<=now and len(now-previous)<=1
            cash=old[service+'Revenue'] if now-previous else 0
            delta=new['items']['70001']-old['items']['70001']
            row=next(r for r in t['tasks'] if r['id']==task)
            assert delta==cash-price and row['progress']==n,(n,price,cash,delta,row)
            data.append([folder.name,last.stem,task,key,n,price,cash,delta])
        old=new
with Path(__file__).with_suffix('.csv').open('w',encoding='utf-8-sig',newline='') as out:
    w=csv.writer(out)
    w.writerow(['运行','检查点','任务','建筑','目标等级','升级支出','独立收款','净额'])
    w.writerows(data)
print(len(data),sum(d[-3] for d in data),sum(d[-2] for d in data))
