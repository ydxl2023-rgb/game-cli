"""Select only outstanding R6 presentation gaps, one Play session per isolated source."""
import ctypes,sys,traceback
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from repair import Repair,groups,execute,source,root,read,BACKUP

assert __debug__ and not BACKUP.exists()
inputs={}
for k in (62002,62108,62105):
    run,=(root/f'MW055-R12-{k}').iterdir()
    end=read(run/'restoration.json')
    assert end['exactNamespace'] and end['exactTyped'] and not end.get('errors') and not end.get('recordingPids')
    log=(run/'transactions.jsonl').read_text(encoding='utf8')
    for i in groups[k]:
        if 'claimed-'+str(i) in log:continue
        inputs[i]=source(i)
        assert not (root/f'MW055-R12-{i}').exists()
print('unresolved only',list(inputs),flush=True)
if len(sys.argv)==1: sys.exit()
assert sys.argv[1:]==['--execute']
state=ctypes.windll.kernel32.SetThreadExecutionState
try:
    state(0x80000003)
    for i,args in inputs.items():
        case=f'MW055-R12-{i}'
        assert not BACKUP.exists()
        Repair.samples=[i]
        try:
            execute(Repair,case,'PlunderMW055KNew',*args)
        except Exception:
            traceback.print_exc()
        folder,=(root/case).iterdir()
        end=read(folder/'restoration.json')
        assert end['exactNamespace'] and end['exactTyped'] and not end['backupActive']
        assert not end['recordingPids'] and not end.get('errors') and not BACKUP.exists()
        assert not read(folder/'final-console.json')['totalCount']
        if not (folder/'completed.json').exists():
            assert (folder/'checkpoints/00001.json').exists()
            print('Incomplete isolated branch',i,flush=True)
finally:
    state(0x80000000)
