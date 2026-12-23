"""Cross-check only performance counters and isolation metadata from two adjacent launches."""
import csv, json, struct, hashlib
from pathlib import Path
from collections import Counter
from statistics import median, quantiles, mean

here=Path(__file__).resolve().parent
core=here.parent/'core'
root=Path("C:/MWPerf22/advanced")
output={}
def read(path):
    with path.open(encoding='utf-8-sig',newline='') as file:
        return list(csv.DictReader(file))
def check(a,b):
    assert abs(float(a)-b)<.0000051,(a,b)
def j(path):
    return json.loads(path.read_bytes())
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
assert j(root/'previous/provenance.json')==j(root/'provenance.json')
assert j(root/'previous/provenance.json')['source_sha256']=='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
assert j(root/'previous/launch.json')[0]==j(root/'launch.json')[0]
assert (root/'previous/steps.tsv').read_bytes().splitlines()[:17]==(root/'steps.tsv').read_bytes().splitlines()[:17]
scale=read(core/'scale.csv') if (core/'scale.csv').exists() else []
for path in [root/'previous',root]:
    launch=j(path/'launch.json')
    assert j(path/'verified.json')['isolated'] and j(path/'verified.json')['integrity']=='ok'
    record=output[path.name]={"pid":launch[3],"case":launch[1]}
    notes=[ln.split('\t') for ln in (path/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()]
    assert not any(r[0].startswith('FAIL') for r in notes)
    actions={int(r[1]):r for r in notes if r[0]=='action'}
    checks={int(r[1]):r[3]=='True' for r in notes if r[0]=='check'}
    assert checks[2] and not checks[9] and not checks[11] and checks[12]
    frames=list(struct.iter_unpack('<iiddii28qdd',(path/'frames.bin').read_bytes()))
    assert all(i==f[0] and abs(f[2]-frames[i-2][2]-f[3]/1000)<1e-7 and f[6]>=frames[i-2][6] for i,f in enumerate(frames,1) if i>1)
    assert int(actions[max(actions)][3])==len(frames)
    osdata=read(path/'system.csv')
    record.update(os_fg=sum(int(r['foreground'])==launch[3] for r in osdata),os_samples=len(osdata),db_start=int(osdata[0]['db']),db_end=int(osdata[-1]['db']),
                  unity_fg=sum(f[4] for f in frames),frames=len(frames),accepted=int(actions[15][8]),rejected=int(actions[15][9]))
    table=core/'data'/path.name/'steps.csv'
    csvsteps={int(r['step']):r for r in read(table)}
    measured=record['measured']={}
    for step in sorted(actions)[:-1]:
        first,last=int(actions[step][3]),int(actions[step+1][3])
        g=frames[first:last]
        assert all(f[1]==step for f in g)
        peak=max(g,key=lambda f:f[3])
        elapsed=sum(f[3] for f in g)/1000
        alloc=[f[6]-frames[f[0]-2][6] for f in g]
        metrics=dict(n=len(g),elapsed=elapsed,fps=len(g)/elapsed,max=peak[3],p95=quantiles([f[3] for f in g],n=100,method='inclusive')[94],
            monoPeak=max(f[7] for f in g)/2**20,heapPeak=max(f[8] for f in g)/2**20,gc=g[-1][5]-frames[first-1][5],threadDelta=mean(alloc))
        for key,value in metrics.items():check(csvsteps[step][key],value)
        measured[step]=dict(**metrics,cmd=actions[step][4],medianB=median(alloc),p95B=quantiles(alloc,n=100,method='inclusive')[94],sumB=sum(alloc),
            peak_frame=peak[0],peak_frame_B=peak[6]-frames[peak[0]-2][6])
    comparison=[r for r in scale if r['tag']==path.name]
    if comparison:
        assert len(comparison)==3
        for step,row in enumerate(comparison,13):
            assert row['cmd']==actions[step][4]
            for key in ['n','elapsed','fps','max','p95','monoPeak','heapPeak','medianB','p95B','threadDelta','gc']:
                check(row[key],measured[step][key])
            check(row['loginMax'],measured[3]['max'])
            check(row['accepted'],record['accepted'])
    record['scale_rows']=len(comparison)
    cache={}
    for r in notes:
        if r[0]!='cache':continue
        i=int(r[1])
        lines=[x.split('\t') for x in (path/f'cache{i}.tsv').read_text(encoding='utf-8-sig').splitlines()]
        cache[i]={a:(int(b),c,int(d)) for a,b,c,d in lines}
        assert len(cache[i])==len(lines)==int(r[2]) and sum(v[0] for v in cache[i].values())==int(r[3])
    record['cache']={}
    for k,t in cache.items():
        census={r[0]:list(map(int,r[2:])) for r in notes if r[0] in ['objects','active'] and int(r[1])==k}
        data={r[1]:int(r[2]) for x in (path/f'objects{k}.tsv').read_text(encoding='utf-8-sig').splitlines() if (r:=x.split('\t'))[0]=='COUNT'}
        assert sum(data.values())==census['objects'][0]
        record['cache'][k]=dict(keys=len(t),refs=sum(x[0] for x in t.values()),objects=census['objects'][0],components=census['objects'][1],active=census['active'][0],
            Hero=data.get('UIHero',0),Home=data.get('UIHome',0),Login=data.get('UILogin',0),nulls=sum(v[2]==0 for v in t.values()),unique_ids=len({v[2] for v in t.values()}))
    files=[path/name for name in ['frames.bin','notes.tsv','steps.tsv','launch.json','verified.json','provenance.json','system.csv']]
    files.extend([*path.glob('cache*.tsv'),*path.glob('objects*.tsv'),table,core/'compare.py'])
    if comparison:files.append(core/'scale.csv')
    record["hashes"]={str(p.relative_to(path) if p.is_relative_to(path) else p.relative_to(core)):digest(p) for p in files}
    print(path.name,record['os_fg'],record['os_samples'],record['scale_rows'],record['db_start'],record['db_end'])
    for i in [1,3,13,14,18,21,24,27,30,33,36,39,45]:
        if i in measured:print(i,{k:round(measured[i][k],3) for k in ['n','fps','max','monoPeak','heapPeak','gc','sumB','medianB','peak_frame','peak_frame_B']})
for i in [20,26,32,38]:
    assert checks[i-1] and not checks[i+2] and cache[i]==cache[i+3]
assert checks[43]
base={k:v[1:] for k,v in cache[20].items()}
assert all({k:v[1:] for k,v in c.items()}==base for i,c in cache.items() if i>20)
def diff(a,b):
    return {k:v[0]-cache[a][k][0] for k,v in cache[b].items() if v[0]!=cache[a][k][0]}
delta=diff(23,29)
assert delta==diff(29,35)==diff(35,41)
record["growth"]={}
for label,d in [('one_reopen',delta),('login',diff(41,44)),('home',diff(44,47))]:
    bytype=Counter()
    for key,v in d.items():bytype[base[key][0]]+=v
    record['growth'][label]=dict(changed_keys=len(d),sum=sum(d.values()),by_type=dict(bytype),top=Counter(d).most_common(10))
print(record['growth'])
print(record['cache'])
(here/'advanced_check.json').write_text(json.dumps(output,indent=2),encoding='utf-8')
