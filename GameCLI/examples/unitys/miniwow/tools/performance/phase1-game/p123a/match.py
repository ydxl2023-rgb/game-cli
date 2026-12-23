"""Match on predeclared launch state only. Never filter on measured timing."""
import run,summary,itertools,json,csv,sys,hashlib
from pathlib import Path
root=Path('C:/MWP123a')
base=Path(__file__).parent
def key(tag):
    p=root/tag
    notes=(p/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()
    setup=next(x for x in notes if x.startswith('setup'))
    check=[r for r in notes if r.startswith('check\t')]
    assert 'FAIL' not in '\n'.join(notes) and check[-2].endswith('Hero\tTrue') and check[-1].endswith('BattleDeployment\tTrue')
    popup=any(r.startswith('popup ') for r in notes)
    cache=next(x for x in notes if x.startswith('cache\t13'))
    data=summary.report.read(p)[0]
    focus=tuple(sorted(data[data.step.between(14,23)].focus.unique().tolist()))
    launch=json.loads((p/'launch.json').read_text())
    os=summary.report.read(p)[1]
    front=any(os.foreground.iloc[12:]==launch[3])
    checkpoint=json.loads((p/'provenance.json').read_text())['source_sha256']
    return setup,checkpoint,hashlib.sha256((p/'steps.tsv').read_bytes()).hexdigest(),popup,cache,focus,front
def pair(a,b):
    right=list(b)
    result=[]
    for x in a:
        for y in right:
            if keys[x]==keys[y]:
                result.append((x,y))
                right.remove(y)
                break
    return result
keys={}
for kind,(left,right) in enumerate([('pre','post'),('diag','postdiag')]):
    a=[left+str(i) for i in range(1,4)]
    b=[right+str(i) for i in range(1,4)]
    for s in a+b:keys[s]=key(s)
    for n in range(1,9):
        pairs=pair(a,b)
        if len(pairs)>=3:break
        # Sample whichever side lacks matching inputs. Ties alternate between builds.
        old=len(a)<=len(b)
        tag='extra'+str(kind)+'p'+str(n)
        if not (root/tag/'verified.json').exists():
            run.run(tag,('M' if kind else 'A')+('1' if old else '6'),'chapter-113','paired')
        keys[tag]=key(tag)
        (a if old else b).append(tag)
    pairs=pair(a,b)
    print(kind,pairs,flush=True)
    (base/f'matched{kind}.json').write_text(json.dumps(dict(pairs=pairs,keys={s:keys[s] for s in a+b}),indent=2))
    summary.pd.DataFrame([r for tag in a+b for r in summary.read(tag)]).to_csv(base/f'all{kind}.csv',index=False)
