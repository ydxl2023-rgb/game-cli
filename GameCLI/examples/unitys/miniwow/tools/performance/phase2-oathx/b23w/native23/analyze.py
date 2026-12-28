"""Read only the isolated NAT23 telemetry. Keep numeric IDs, never Unity object handles."""
from pathlib import Path
from collections import Counter
import csv,hashlib,json,sys
here=Path(__file__).resolve().parent
b=here.parent
live=Path('C:/MWB23w/native23')
def read(f): return json.loads(f.read_text(encoding='utf-8-sig'))
def rows(f): return list(csv.reader(f.read_text(encoding='utf-8-sig').splitlines(),delimiter='\t',quoting=csv.QUOTE_NONE))
def digest(f): return hashlib.sha256(f.read_bytes()).hexdigest()
def save(name,data):
    with (here/name).open('w',encoding='utf-8',newline='') as dest:
        writer=csv.DictWriter(dest,fieldnames=data[0],lineterminator='\n')
        writer.writeheader()
        writer.writerows(data)
def get(key,i):return rows(live/f'{key}{i}.tsv')
def ids(kind,i):
    return {r[1]:r for r in get('native',i) if r[0]==kind}
def cache(i):return {r[0]:r for r in get('cache',i)}
def sprites(i):return {r[3] for r in cache(i).values() if r[2]=='Sprite'}
def inspect(i):
    pages=ids('hero',i)
    c=cache(i)
    roots=ids('root',i)
    loaded=get('bundles',i)
    hero=next(r for r in loaded if r[0]=='miniwow_ui_hero')
    counts={r[1]:int(r[2]) for r in get('objects',i) if r[0]=='COUNT'}
    art=ids('sprite',i)
    tex=ids('texture',i)
    warm={r[0] for r in get('warm',i)}
    assert all(k in c for k in warm)
    assert len(pages)==counts.get('UIHero',0) and len(art)==counts['UnityEngine.Sprite'] and len(tex)==counts['UnityEngine.Texture2D']
    assert sprites(i)<=art.keys() and all(art[s][2] in tex for s in sprites(i))
    held=next((r[3] for path,r in c.items() if path.endswith('/uihero.prefab')),'')
    if held:assert held in roots and held in pages
    return dict(step=i,time=hero[1],bundles=sum(r[4]=='True' for r in loaded),loading=sum(r[5]=='True' for r in loaded),
        heroBundle=hero[4],threshold=hero[3],heroRef=hero[6],templateHeld=held,
        templates='|'.join(k for k,r in pages.items() if r[3]=='False'),
        instances='|'.join(k for k,r in pages.items() if r[3]=='True'),
        keys=len(c),refs=sum(int(r[1]) for r in c.values()),warm=len(warm),
        go=counts['UnityEngine.GameObject'],sprite=len(art),texture=len(tex),
        cachedSprites=len(sprites(i)))
def comparison(a,b):
    for kind in ['root','sprite','texture']:
        before=ids(kind,a);after=ids(kind,b)
        for op,one,two in [('new',after,before),('gone',before,after)]:
            diff=one.keys()-two.keys()
            repeat=Counter(one[k][-1] for k in diff)&Counter(r[-1] for r in two.values())
            item=dict(start=a,end=b,kind=kind,op=op,ids=len(diff),repeatNames=sum(repeat.values()),items='')
            if kind=='root':item['items']='|'.join(f'{one[k][-1]}({one[k][2]})' for k in sorted(diff))
            yield item
if __name__=='__main__':
    steps=sorted(int(p.stem[6:]) for p in live.glob('native*.tsv'))
    table=[inspect(i) for i in steps]
    for r in table: print(*r.values())
    if '--partial' in sys.argv:sys.exit()
    assert steps==[13,16,19,22,25,26,29,32,33,35,38,41,44,47]
    logs=rows(live/'notes.tsv')
    assert [r[3] for r in logs if r[:1]==['check'] and r[2]=='check Hero']==['True','False']*5
    assert sum(r[0]=='unused-end' for r in logs)==1
    assert all(r[2]=='0' for r in logs if r[0]=='pending')
    assert all(cache(i)==cache(19) for i in [25,26,32,33,35,41,47])
    assert all(r['bundles']==r['loading']==0 for r in table if r['step'] in [26,33,35])
    assert read(live/'verified.json')['integrity']=='ok' and read(live/'verified.json')['isolated']
    assert all(read(b/'raw'/('native23'+s+'.json'))['match'] for s in ('before','after'))
    assert 'Exception:' not in (live/'game.log').read_text(errors='replace')
    save('census.csv',table)
    save('changes.csv',[c for a,z in [(13,19),(19,25),(25,26),(26,32),(32,33),(33,35),(35,41),(41,47)] for c in comparison(a,z)])
    evidence=[dict(file=p.name,bytes=p.stat().st_size,sha256=digest(p)) for p in sorted(live.iterdir()) if p.suffix in {'.log','.tsv','.bin','.csv'} or p.name in {'verified.json','launch.json','provenance.json'}]
    save('evidence.csv',evidence)
    import struct
    from statistics import median
    frames=struct.Struct('<iiddii28qdd')
    groups={}
    last=-1
    for frame in frames.iter_unpack((live/'frames.bin').read_bytes()):
        assert last==-1 or last+1==frame[0]
        last=frame[0]
        groups.setdefault(frame[1],[]).append(frame)
    metrics=[]
    for i in steps+[34]:
        data=groups[i]
        end=data[-min(len(data),15):]
        metrics.append(dict(step=i,frames=len(data),maxFrameMs=round(max(r[3] for r in data),3),
            medianFrameMs=round(median(r[3] for r in data),3),
            usedMiB=round(median(r[9] for r in end)/1048576,3),
            reservedMiB=round(median(r[10] for r in end)/1048576,3),
            managedMiB=round(median(r[7] for r in end)/1048576,3)))
    save('frames.csv',sorted(metrics,key=lambda r:r['step']))
    # Match by instance ID. Names are a grouping hint, never an ownership key.
    classified=[]
    for kind in ['sprite','texture','root']:
        first=ids(kind,26)
        second=ids(kind,33)
        after=ids(kind,35)
        preload=sprites(26)
        if kind=='texture':preload={ids('sprite',26)[k][2] for k in preload}
        if kind=='root':preload={r[3] for r in cache(26).values() if r[2]=='GameObject'}
        for label,keys in [('first',first.keys() & second.keys()),('added',second.keys()-first.keys())]:
            classified.append(dict(kind=kind,cohort=label,before=len(keys),kept=len(keys & after.keys()),
                gone=len(keys-after.keys()),cached=len(keys & preload),cachedKept=len(keys & preload & after.keys())))
    save('retained.csv',classified)
