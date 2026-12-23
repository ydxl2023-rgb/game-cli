"""Replay existing asset checks into isolated evidence. Run from miniwow with python -B."""
from pathlib import Path
import concurrent.futures, hashlib, json, shutil, subprocess, sys
import csv, re, openpyxl

here=Path(__file__).resolve().parent
root=here.parents[1]
out=here/'raw/b'
hero=root/'tools/hero-resource-rollout'
random=root/'tools/random-dungeon-resource-rollout'
data=root/'client/Assets/Data/Jsons/Excels'
def read(p):
    return json.loads(p.read_bytes())
def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def run(source,folder,args=(),changes=()):
    folder.mkdir(parents=True,exist_ok=True)
    script=folder/source.name
    code=source.read_text(encoding='utf-8-sig')
    for a,b in changes:
        assert code.count(a)==1,a
        code=code.replace(a,b)
    script.write_text(code,encoding='utf8')
    result=subprocess.run([sys.executable,'-B','-X','utf8',str(script),*args],cwd=root,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
    script.with_suffix('.log').write_bytes(result.stdout)
    print(source.name,result.returncode,result.stdout.decode('utf8')[-450:],flush=True)
    return result.returncode
def heroes():
    dst=out/'heroes'
    dst.mkdir(parents=True,exist_ok=True)
    for name in ['overview.tpl']:
        shutil.copyfile(hero/name,dst/name)
    base=('ROOT = OUT.parents[1]','ROOT = Path.cwd()')
    result={}
    result['models']=run(hero/'models.py',dst,changes=[base])
    mining=subprocess.run(['pwsh.exe','-NoProfile','-File',str(hero/'mining-check.ps1')],cwd=root,capture_output=True)
    (dst/'mining.log').write_bytes(mining.stdout+mining.stderr)
    model=read(dst/'model-validation.json')
    assert result['models']==1 and model['issues']=={'158':['ExploreEventDetailView missing mining']}
    assert mining.returncode==0 and b'PASS 121 samples' in mining.stdout
    result['mining']=mining.returncode
    result['skills']=run(hero/'skills.py',dst,changes=[base,('assert len(rooms)==41','assert len(rooms)==44')])
    result['voices']=run(hero/'voices.py',dst,['--verify'],[
        ('root = out.parents[1]','root = Path.cwd()'),
        ("work = client/'Library/GameCLI/HeroRollout'","work = out"),
        ("work.parent/'MW073/reactions.json'","out/'skill-validation.json'"),('==41','==44')])
    result['verify']=run(hero/'verify.py',dst,changes=[
        ('os.chdir(out.parents[1])','os.chdir(Path.cwd())'),
        ("q=work/'output/json'/p.name","q=Path('client/Library/SceneConfigExport/output/json')/p.name"),("rooms=41 if room","rooms=44 if room")])
    result['approvedOriginalGap']=result.pop('models')
    return result
def dungeons():
    dst=out/'dungeons'
    dst.mkdir(parents=True,exist_ok=True)
    base=('root = out.parents[1]','root = Path.cwd()')
    resource=run(random/'resource_audit.py',dst,changes=[base])
    audit=run(random/'audit.py',dst,changes=[base,("verify('TaskChapter', 40, NextChapterID=0)","verify('TaskChapter', 40, NextChapterID=41)\n    verify('TaskChapter', 113, NextChapterID=0)"),("fixed[-8:] == list(range(106009, 106017))","len(fixed)==804 and set(range(106009,106017)) <= set(fixed)")])
    reactions=run(random/'reactions.py',dst,changes=[
        ('root=Path(__file__).resolve().parents[2]','root=Path.cwd()'),
        ('len(rooms)==41','len(rooms)==44'),
        ("assert plan==json.loads((work/'reactions.json').read_bytes())","old=json.loads((work/'reactions.json').read_bytes())\n    assert old['groups']==groups and old['volume']==volume and set(old['rooms'])<=set(rooms)"),
        ('assert guid(path)==original[r][0]',"assert guid(path)==original[r][0] if r in original else len(guid(path))==32")])
    return dict(resource=resource,audit=audit,reactions=reactions)
def arena():
    dst=out/'arena'
    result=run(root/'tools/arena-system/config/arena.py',dst,['--verify',str(root/'client/Assets')],[
        ('ROOT = Path(__file__).resolve().parents[3]','ROOT = Path.cwd()'),
        ("output / 'json'","output / 'Data/Jsons/Excels'"),
        ("output / 'csharp/client'","output / 'Scripts/Config/client'")])
    book=openpyxl.load_workbook(root/'config/propArena.xlsx',read_only=True)
    counts={}
    for ws in book:
        real=read(data/(ws.title+'Config.bytes'))['data']
        language=read(data/'LanguageConfig.bytes')['data']
        rows=ws.values
        next(rows)
        headers=next(rows)
        next(rows)
        n=0
        for row in rows:
            found=real[str(row[0])]
            for field,expected in zip(headers,row):
                val=found[field]
                if isinstance(val,list):
                    expected=json.loads(expected.replace('{','[').replace('}',']'))
                elif isinstance(expected,str) and re.search('[一-龥]',expected):
                    val=language[val]
                assert val==expected,(ws.title,n,field,val,expected)
            n+=1
        assert n==len(real)
        counts[ws.title]=n
    book.close()
    assert len(counts)==8
    return dict(arena=result,rows=counts)

def evidence():
    base=root/'client/Library/GameCLI'
    continuous=base/'Continuous'
    files={}
    def track(path):
        files[path.relative_to(root).as_posix()]=sha(path)
        return path
    def session(name):
        path,=(continuous/name).iterdir()
        return path
    def archive(name,number):
        path=session(name)
        value=read(track(path/(f'checkpoints/{number:05}.json' if isinstance(number,int) else f'snapshot-{number}.json')))
        return json.loads(value['home.homeentity.village'])
    for path,expected in read(root/'tools/mainline-history-closure/search/archives.json').items():
        assert sha(track(base/path))==expected
    for name,numbers in [('MW055-R9',[3,4]),('JointArena-R2-guide',[1,2,3]),('MW073R3',[1,3,5]),('MW055-R12-62107',[1])]:
        folder=session(name)
        restore=read(track(folder/'restoration.json'))
        assert restore['exactTyped'] and restore['exactNamespace'] and not restore['backupActive']
        for number in numbers:
            path=folder/f'recordings-000001/clip-{number:06}/window-video'
            track(path/'capture.mp4')
            track(path/'capture-timestamps.tsv')
    n='MW055-R12-62107'
    source=read(track(session(n)/'source.json'))
    assert sha(Path(source['path']))==source['sha256']
    before=archive('MW055-R6',63)
    after=archive(n,1)
    assert before['arena']['day']==739965 and before['arena']['periods']=={}
    assert after['arena']['day']==739966 and after['arena']['periods']=={'401009':739966}
    assert after['arena']['revision']==before['arena']['revision']+1
    assert after['arena']['rank']==before['arena']['rank']==209
    assert before['arena']['records']==after['arena']['records']==archive(n,3)['arena']['records']
    assert [v['items']['70042'] for v in (before,after)]==[130,430]
    assert [v['items']['70041'] for v in (before,after)]==[3,10]
    arena=[archive('JointArena-R2-guide',k) for k in ['eligible','submitted','acknowledged','restored','cancelled']]
    assert [v['arena']['participation'] for v in arena]==[0,1,1,1,1]
    assert [v['arena']['pending'] for v in arena]==[0,1,0,0,0]
    assert [v['items']['70041'] for v in arena]==[10,9,9,9,9]
    assert all(v['arena']['records']==arena[1]['arena']['records'] for v in arena[1:])
    def purchases(v):
        return v['explore']['search']['purchases']
    for name,num,tickets,count in [('MW055-R6',58,87,3),('MW055-R9',74,91,4)]:
        old,new,closed=[archive(name,num+i) for i in range(3)]
        assert [len(purchases(v)) for v in (old,new,closed)]==[count,count+1,count+1]
        assert [v['items']['83009'] for v in (old,new,closed)]==[tickets,tickets-1,tickets-1]
        assert purchases(new)==purchases(closed)
    assert purchases(archive('MW055-R10',34))==purchases(archive('MW055-R9',75))
    wins={}
    for name,num,stage in [('MW055-R6',58,202004),('MW055-R9',80,202003),('MW073R3',4,206003)]:
        v=archive(name,num)
        f=v['lastFight']
        assert f['won'] and f['stageId']==stage and v['fightReceipts'].count(f['attemptId'])==1
        wins[stage]=f['attemptId']
    assert archive('MW073R3',7)['fightReceipts']==archive('MW073R3',4)['fightReceipts']
    checks=read(track(session('MW073R3')/'reaction-checks.json'))
    assert len(checks)==41
    bullets=set()
    for result in checks.values():
        assert result['stopped'] and not result['old']['playing'] and not result['zero']['playing']
        for key in ['block','evade','miss','critical','priority','missBeforeCrit']:
            assert result[key]['playing'] and result[key]['samples']>0
        for key,item in result['bullets'].items():
            assert item['moved']>0 and item['remaining']==0
            bullets.add(key)
    assert len(bullets)==40
    changes={}
    for manifest in [random/'R3.json',base/'HeroRollout/freeze3.json',root/'tools/fixed-battle-expansion/area11-20-500/R1.json']:
        hashes=read(track(manifest))
        scope={k:v for k,v in hashes.items() if k.startswith(('client/Assets/','config/'))}
        diff=[k for k,v in scope.items() if not (root/k).exists() or sha(root/k)!=v]
        changes[manifest.relative_to(root).as_posix()]={'files':len(scope),'changed':diff}
    events=list(csv.DictReader((out/'dungeons/events.csv').open(encoding='utf-8-sig')))
    stages={int(e['battleID']):e for e in events}
    assert all(stages[206003][k]==stages[206005][k] for k in ['roomGUID','modelsOrdered','attackPlayIDs','skillIDs','soundIDs'])
    assert all(not e['gaps'] and e['ConsumerAvailable']=='True' for e in events)
    shared=set()
    for path in (root/'tools/fixed-battle-expansion').glob('*/monsters.csv'):
        for r in csv.DictReader(path.open(encoding='utf-8-sig')):
            if 'attackPlay' in r:
                shared.add((r['model'],r['attackPlay']))
    late={(m,a) for e in events if int(e['areaID'])>=7 for m,a in zip(e['modelsOrdered'].split('|'),e['attackPlayIDs'].split('|'),strict=True)}
    print('late pairs',len(late),len(late & shared))
    result=dict(wins=wins,day=dict(rank=209,before=739965,after=739966,receipt=401009,tickets=[3,10],tokens=[130,430]),
        archivedReactionRooms=len(checks),projectiles=len(bullets),samePresentation=[206003,206005],
        latePairs=len(late),sharedWithFixed=len(late&shared),differences=changes,sha256=files)
    (out/'history.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    return {k:v for k,v in result.items() if k not in ['differences','sha256']}

if __name__=='__main__':
    assert __debug__
    with concurrent.futures.ThreadPoolExecutor(3) as pool:
        jobs={fn.__name__:pool.submit(fn) for fn in [heroes,dungeons,arena] if len(sys.argv)==1 or fn.__name__ in sys.argv}
        summary={name:job.result() for name,job in jobs.items()}
    if len(sys.argv)==1 or 'evidence' in sys.argv:
        summary['evidence']=evidence()
    print(summary)
    for name,results in summary.items():
        if name!='evidence':
            assert all(code==0 for key,code in results.items() if key not in ['rows','approvedOriginalGap'])
    if len(sys.argv)==1:
        (out/'summary.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
