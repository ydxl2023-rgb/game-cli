from pathlib import Path
import sys,shutil,subprocess as sp,hashlib
from NPC import micro
from A5 import taskprobe
b=Path(__file__).resolve().parent
stage=sys.argv[1]
d=Path('D:/mwp123a')
p=d/'client'
target=d/('M'+stage[1:])
assert stage in ('A1','A2','A3','A4','A5','A6')
if not target.exists():
    shutil.copytree(d/stage,target,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt'))
    shutil.copy(d/'AuditAlloc.dll',target)
assert not (target/'locked').exists()
bee=next((p/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
dll=target/'Audit_Data/Managed/Assembly-CSharp.dll'
probe=target/'probe.cs'
probe.write_text(taskprobe.patch(micro.patch((b/'AuditProbe.cs').read_text()),stage in ('A5','A6')))
lines=[line for line in bee.read_text(encoding='utf-8-sig').splitlines() if not line.startswith(('-out:','-refout:'))]
assert '"Assets/Scripts/AuditProbe.cs"' in lines
lines[lines.index('"Assets/Scripts/AuditProbe.cs"')]=str(probe)
taskprobe.trace(lines,p,target)
rsp=target/'diag.rsp'
rsp.write_text('\n'.join(lines+['-define:AUDIT_ALLOC',f'-out:{dll}']))
with (b/(stage+'-diag.log')).open('w') as log:
    sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=p,stdout=log,stderr=sp.STDOUT,check=True)
(target/'locked').write_text(hashlib.sha256(dll.read_bytes()).hexdigest())
