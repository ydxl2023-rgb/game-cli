"""Independent validation of UI lifecycle checks. No Unity invocation or save file reads."""
from pathlib import Path
from statistics import mean,median,quantiles
import csv,struct,json,hashlib

here=Path(__file__).resolve().parent
core=here.parent/'core'

def read(file):
    with file.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))

def verify(row,expected,eps=.000501):
    for k,v in expected.items():
        assert abs(float(row[k])-v)<=eps,(k,row[k],v)

def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()

def p95(values):
    return quantiles(values,n=100,method='inclusive')[94]

def run(tag):
    root=Path('C:/MWPerf22')/tag
    tables=core/'data'/tag
    launch=json.loads((root/'launch.json').read_bytes())
    verified=json.loads((root/'verified.json').read_bytes())
    source=json.loads((root/'provenance.json').read_bytes())
    assert Path(source['MINIWOW_SAVE_DIR']).resolve()==root.resolve() and verified['isolated'] and verified['integrity']=='ok'
    if tag=='pages113':
        manifest=here.parents[3]/'outputs/save-db-20261222/chaptersA/manifest.jsonl'
        expected_hash=next(r['sha256'] for line in manifest.read_bytes().splitlines() if (r:=json.loads(line))['case']==launch[1])
    else:
        manifest=core/'extra.json'
        expected_hash=json.loads(manifest.read_bytes())[launch[1]][1]
    assert source['source_sha256']==expected_hash
    osdata=read(root/'system.csv')
    notes=[x.split('\t') for x in (root/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()]
    frames=list(struct.iter_unpack('<iiddii28qdd',(root/'frames.bin').read_bytes()))
    assert all(f[0]==i and f[6]>=frames[i-2][6] for i,f in enumerate(frames,1) if i>1)
    assert not any(x[0].startswith('FAIL') for x in notes)
    actions={int(r[1]):r[4] for r in notes if r[0]=='action'}
    actions_frame={int(r[1]):int(r[3]) for r in notes if r[0]=='action'}
    steps=[line.split('\t')[1] for line in (root/'steps.tsv').read_text(encoding='utf-8-sig').splitlines()]
    assert steps==list(actions.values()) and steps[-1]=='exit'
    for step,number in actions_frame.items():
        assert frames[number-1][1]==step-1
    checked={int(r[1]):r[3] for r in notes if r[0]=='check'}
    assert set(checked)=={step for step,cmd in actions.items() if cmd.startswith('check ')}
    assert all(actions[int(r[1])]==r[2] for r in notes if r[0]=='check')
    counts={}
    for r in notes:
        if r[0] in ['objects','cache','active']:
            keys={'objects':['objects','components','ids'],'cache':['cache','refs'],'active':['active']}[r[0]]
            counts.setdefault(int(r[1]),{}).update(zip(keys,map(int,r[2:])))
    type_counts={}
    files=[root/f for f in ['steps.tsv','notes.tsv','frames.bin','launch.json','provenance.json','verified.json']]
    files.extend([root/'system.csv',manifest])
    for step in counts:
        file=root/f'objects{step}.tsv'
        files.append(file)
        type_counts[step]={r[1]:int(r[2]) for x in file.read_text(encoding='utf-8-sig',errors='replace').splitlines() if (r:=x.split('\t'))[0]=='COUNT'}
        assert sum(type_counts[step].values())==counts[step]['objects']
        for k in 'GameObject Texture2D Material AssetBundle Mesh AudioClip Animator Shader RenderTexture Sprite'.split():
            counts[step][k]=type_counts[step].get('UnityEngine.'+k,0)
    exams=[step for step in checked if step>12 and actions[step]!='check Login']
    assert len(exams)%2==0
    grouped={}
    focus=[]
    for a,b in zip(exams[::2],exams[1::2]):
        assert actions[a]==actions[b] and actions[a-1]!='count' and actions[b-1]!='count'
        page=actions[a][6:]
        first=actions_frame[a-1]
        last=actions_frame[b]
        group=frames[first:last]
        focus.extend(f[4] for f in group)
        assert all(a-1<=f[1]<b for f in group)
        span=frames[last-1][2]-frames[first-1][2]
        result=dict(step=a-1,n=len(group),elapsed=span,bytes=frames[last-1][6]-frames[first-1][6],
           openMax=max(f[3] for f in group if f[1]==a-1),closeMax=max(f[3] for f in group if f[1]==b-1),
           max=max(f[3] for f in group),gc=frames[last-1][5]-frames[first-1][5])
        grouped.setdefault(page,[]).append((a,b,checked[a]=='True',checked[b]=='False',result))
    def sample(step):
        return {**counts[step],'step':step,'pageComponents':{p:type_counts[step].get("UI"+p,0) for p in grouped}}
    report=dict(focus=sum(focus),frames=len(focus),alloc_test=next(r[0] for r in notes if r[0].startswith('allocTest')),
        pid=launch[3],case=launch[1],source_hash=expected_hash,os_samples=len(osdata),os_fg=sum(int(r['foreground'])==launch[3] for r in osdata),
        pages=[],counts={k:sample(k) for k in counts})
    report['spikes']=[dict(frame=f[0],elapsed=f[2],cmd=actions[f[1]],since_action=f[0]-actions_frame[f[1]],ms=f[3],
                           gc=f[5]-frames[f[0]-2][5],next_main=frames[f[0]][11]/1e6,next_collect=frames[f[0]][26]/1e6)
                      for f in frames[actions_frame[exams[0]-1]:actions_frame[exams[-1]]] if f[3]>1000]
    summary=tables/'pages.csv'
    if summary.is_file():
        files.extend([summary,tables/'cycles.csv',core/'details.py'])
        master={r["page"]:r for r in read(summary)}
        cycles={int(r["step"]):r for r in read(tables/'cycles.csv')}
        assert set(master)==set(grouped) and len(cycles)==len(exams)//2
    for page,pairs in grouped.items():
        assert len(pairs)==30
        first=pairs[0][0]
        close=[pairs[j-1][1]+1 for j in [1,10,20,30]]
        assert all(k in counts for k in close)
        selected=[x[4] for x in pairs if x[2] and x[3]]
        if summary.is_file():
            values=dict(attempts=len(pairs),opened=sum(x[2] for x in pairs),closed=sum(x[3] for x in pairs),passed=len(selected),
               openP50=median(x['openMax'] for x in selected),openP95=p95([x['openMax'] for x in selected]),
               closeP95=p95([x['closeMax'] for x in selected]),max=max(x['max'] for x in selected),
               avgBytes=mean(x['bytes'] for x in selected),gc=sum(x['gc'] for x in selected))
            for index,suffix in [(0,'1'),(-1,'N')]:
                values.update({k+suffix:v for k,v in counts[close[index]].items()})
            verify(master[page],values)
            for a,b,opened,closed,expected in pairs:
                row=cycles[a-1]
                assert row['page']==page and row['opened']==str(opened) and row['closed']==str(closed)
                verify(row,expected,.000051)
        ref=[counts[k]['refs'] for k in close]
        start,end=type_counts[close[0]],type_counts[close[-1]]
        diff={k:end.get(k,0)-start.get(k,0) for k in sorted(start.keys()|end.keys()) if end.get(k,0)!=start.get(k,0)}
        report['pages'].append(dict(page=page,passed=len(selected),first=first,last=pairs[-1][1],open=actions[first-1],close=actions[pairs[0][1]-1],
              type_delta=diff,
              clear=close,refs=ref,delta=ref[-1]-ref[0],cache=[counts[k]['cache'] for k in close],objects=[counts[k]['objects'] for k in close],
              active=[counts[k]['active'] for k in close],components=[type_counts[k].get('UI'+page,0) for k in [first+1,*close,max(counts)]],
              firstBytes=selected[0]['bytes'],repeatBytes=mean(x['bytes'] for x in selected[1:])))
    report['hashes']={p.name:digest(p) for p in files}
    report['summary_checked']=summary.is_file()
    (here/f'pages_check_{tag}.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(tag,'verified summary',report['summary_checked'],'focus',sum(focus),len(focus))
    for r in report['pages']:
        print(r['page'],r['passed'],r['refs'],r['delta'],r['components'],r['objects'][3]-r['objects'][0],r['cache'][0],r['active'][0])
for tag in ['pages113','trial14']:
    run(tag)
