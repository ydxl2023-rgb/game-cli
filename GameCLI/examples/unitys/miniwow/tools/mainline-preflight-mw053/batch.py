"""One operator, existing protected executors. Never continue after uncertain restoration."""
import subprocess,sys,os,json
from pathlib import Path
from datetime import datetime
here=Path(__file__).resolve().parent
base=Path('client/Library/GameCLI/Continuous')
def read(p):return json.loads(p.read_bytes())
def now():return datetime.now().astimezone().isoformat()
n,arena,home,*cases=sys.argv[1:]
assert __debug__ and n in ('R1','R2','R3') and cases
assert read(here/(n+'.json'))['observers']==[arena,home]
def spec(case):
    if case in ('guide','account'):return 'JointArena-'+n+'-'+case,[here/'arena_live.py',case,arena,n]
    if case in ('both','draw','end','label'):return 'JointHome-'+n+'-'+case,[here/'home_live.py',case,home,n]
    if case=='cheer':
        group='Plunder-Joint'+n+'Cheer'
        return group,[here.parent/'manor-plunder-cheer/play.py',group,home]
    assert case in ('natural','quality','hospital','quote','plaque')
    return 'JointHistory-'+n+'-'+case,[here/'history_live.py',case,arena,'--execute',n]
def verify():
    subprocess.run([sys.executable,'-B',here/'freeze.py','verify',n],check=True)
verify()
for case in cases:
    group,cmd=spec(case)
    folder=base/group
    assert not folder.exists() and not Path('client/Library/MW024-player-backup.json').exists()
    print(now(),case,flush=True)
    start=now()
    with (here/'raw'/(n+'-'+case+'.log')).open('xb') as out:
        result=subprocess.run([sys.executable,'-u','-B','-X','utf8',*cmd],stdout=out,stderr=subprocess.STDOUT)
    run,=folder.iterdir()
    restore=read(run/'restoration.json')
    summary=dict(case=case,path=run.as_posix(),start=start,end=now(),exit=result.returncode,restoration=restore)
    with (here/'raw'/(n+'-runs.jsonl')).open('a',encoding='utf8') as out:print(json.dumps(summary),file=out)
    print(case,run,result.returncode,flush=True)
    assert restore['exactTyped'] and restore['exactNamespace'] and not restore['errors']
    assert not restore['backupActive'] and not restore['recordingPids']
    assert not restore['editor']['isPlaying'] and not restore['editor']['isPaused']
verify()
