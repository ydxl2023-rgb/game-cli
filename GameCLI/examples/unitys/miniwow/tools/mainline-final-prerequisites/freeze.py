from pathlib import Path
import json,hashlib,sys,datetime,subprocess,csv
here=Path(__file__).resolve().parent
root=here.parents[1]
raw=here/'raw'
def read(p):return json.loads(p.read_bytes())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def check():
    f=root/'tools/daily-tasks/configure.py'
    scope={'__file__':str(f)}
    exec(f.read_text(encoding='utf8').split('def add(page')[0],scope)
    cfg=lambda k:read(root/f'client/Assets/Data/Jsons/Excels/{k}Config.bytes')['data']
    for page in scope['book']:
        data=cfg(page.title)
        assert len(data)==page.max_row-3
        for row in list(page.values)[3:]:
            a=data[str(row[0])]
            for key,value in zip(next(page.values),row):
                actual=a[key]
                if type(actual)==list:
                    actual=scope['rewards'](actual) if key=='Rewards' else scope['ids'](actual)
                assert actual==value,(key,actual,value)
    guide=cfg('TaskGuide')
    tasks=cfg('Task')
    seen=set()
    for i in range(80001,80012):
        t=tasks[str(i)]
        src=scope['source'][i]
        assert t['FinishValue']==1 and t['Rewards']==[{k:x[k] for k in ('Id','Num')} for x in src['Reward']] and t['GuideID']==src['JumpType']
        assert t['SourceConditionType']==src['FinishConditionType']['value']
        for k in ('Param1','Param2','Param3'):assert t[k]==src['FinishConditionValues'].get(k,0)
        n=t['GuideID']
        local=set()
        while n>0:
            assert n not in local
            local.add(n)
            n=guide[str(n)]['NextID']
        seen.update(local)
    folder=root/'client/Assets/Data/Jsons/Excels'
    files=list(folder.glob('*.bytes'))
    for p in files:assert sha(p)==sha(root/'client/Library/SceneConfigExport/output/json'/p.name),p
    c=cfg('TaskChapter')
    assert len(c)==114 and c['113']['NextChapterID']==0 and sum(len(c[str(n)]['TaskIDs']) for n in range(1,114))==747
    print('daily 11 guides',len(seen),'pools 2 stages 3 exported',len(files),'chapter 113 positions 747')
def freeze(label):
    files=set()
    for pattern in ['client/Assets/Scripts/**/*.cs','client/Assets/Editor/Miniwow*Setup*.cs','client/Assets/Data/Jsons/Excels/*.bytes','client/Assets/Data/Widgets/**/*.prefab','config/*.xlsx','client/Library/ScriptAssemblies/Assembly-CSharp*.dll','tools/continuous-01-14/*.py']:
        files.update(root.glob(pattern))
    for x in ['a/hashes.json','a/history.json','a/check.json','b/material.json','b/history.json','b/summary.json','observer.json','targets-False.json','periods-final.log','symbols.json','export.log','console.json','compile.json']:
        files.add(raw/x)
    for folder in ('b/heroes','b/dungeons'):files.update((raw/folder).glob('*.json'))
    for name in ['live.py','observer.py','HeroVoiceProbe.cs','check_a.py','check_b.py','ArenaPeriods.cs','periods.ps1','freeze.py']:files.add(here/name)
    for run in (root/'client/Library/GameCLI/Continuous').glob('Joint057-*/20*'):
        for ext in ['*.mp4','*.jsonl','*.json']:files.update(run.rglob(ext))
    files.update(root/k for k in read(raw/'a/hashes.json'))
    data=dict(time=datetime.datetime.now().astimezone().isoformat(),head=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),files={p.relative_to(root).as_posix():sha(p) for p in sorted(files)})
    path=raw/(label+'.json')
    with path.open('x',encoding='utf8') as f: json.dump(data,f,indent=1)
    print(label,len(files),sha(path),data['time'])
if __name__=='__main__':
    check()
    if len(sys.argv)>1:
        if '--check' in sys.argv:
            delta=[k for k,h in read(raw/(sys.argv[1]+'.json'))['files'].items() if sha(root/k)!=h]
            print(delta)
            assert not delta
        else:freeze(sys.argv[1])
