from pathlib import Path
import json,hashlib,csv
q=Path(__file__).resolve().parent
p=Path('client/Assets/Data/Jsons/Excels')
def measure(o):
    if isinstance(o,list):return (0,1,len(o))
    return (1,0,len(o))
rows=[]
names=set()
for f in sorted(p.glob('*.bytes')):
    blob=f.read_bytes()
    x=json.loads(blob)
    assert x['name'] not in names
    names.add(x['name'])
    d=x['data']
    assert isinstance(d,dict)
    nd=na=items=0
    stack=[d]
    while stack:
        obj=stack.pop()
        a,b,c=measure(obj)
        nd+=a
        na+=b
        items+=c
        stack.extend(v for v in (obj.values() if a else obj) if isinstance(v,(dict,list)))
    rows.append([f.stem,x['name'],len(blob),len(d),nd,na,items,hashlib.sha256(blob).hexdigest()])
with (q/'inputs.csv').open('x',newline='') as fp:
    w=csv.writer(fp)
    w.writerow('table field bytes rows dicts arrays members sha256'.split())
    w.writerows(rows)
print('tables',len(rows),'totals',list(map(sum,zip(*(r[2:7] for r in rows)))))
for r in sorted(rows,key=lambda r:-r[6])[:8]:print(*r[:7])
