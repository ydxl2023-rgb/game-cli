"""Compile single-factor and combined release players with frozen Bee arguments. Run from miniwow."""
from protect import *
import subprocess as sp
w=Path('D:/mwb23w')
client=w/'client'
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
original=json.loads((r/'projectbefore.json').read_bytes())
revision={'A6':'Y6','M6':'YD','B6':'YL','V6':'YV','V1':'TA','W1':'YW','M2':'YN','A3':'Y3','A2':'Y2'}
def build(mode,updated=False,dense=False,probe_file=None,film_stage=None):
 assert mode in ('W1','A6','M2','M1','M6','V1','V6','B6','A2','A3')
 stage=revision[mode] if updated else mode
 if dense:
  assert updated and mode in ('V6','V1')
  stage=film_stage or ('FG' if revision['A6']=='G6' else 'FY') if mode=='V6' else 'FA'
 target=w/stage
 assert not target.exists()
 assert 'MWB23w' in (w/'A1/Audit_Data/app.info').read_text()
 assert 'player-connection' not in (w/'A1/Audit_Data/boot.config').read_text().lower()
 src=w/((revision['A6'] if updated else 'A6') if mode in ('M6','V6','B6','A2','A3') else 'A1')
 if mode=='M2':src=w/'YW'
 shutil.copytree(src,target,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt','*.pdb','*.rsp','*.cs','*.log','changes'))
 bee=next((client/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp')).parent
 out=target/'Audit_Data/Managed'
 inventory={}
 def compile_dll(name):
  lines=[]
  for line in (bee/(name+'.rsp')).read_text(encoding='utf-8-sig').splitlines():
   if line.startswith(('-out:','-refout:')):continue
   assert 'DEVELOPMENT_BUILD' not in line
   if line.startswith('-r:') and 'Oathx.Widget' in line:
    line='-r:'+str(out/(Path(line.strip('"')).name.replace('.ref.dll','.dll')))
   if line.startswith('"') and line.endswith('.cs"'):
    k=line.strip('"')
    if k in original and (k.startswith('Assets/Scripts/') or k.startswith('LocalPackages/com.oathx.widget')):
     f=m/'client'/k
     if mode.endswith('1') and (mode!='W1' or k.endswith('/GamePlugin.cs')):f=r/'mirror/project'/k
     if k.endswith('/MiniwowStore.cs') or (mode=='M2' and k.endswith('/GamePlugin.cs')):f=client/k
     inventory[k]=sha(f)
     if sha(client/k)!=inventory[k]:
      destination=target/'changes'/k
      destination.parent.mkdir(exist_ok=True,parents=True)
      shutil.copyfile(f,destination)
      line='"'+str(destination)+'"'
   lines.append(line)
  if name=='Assembly-CSharp':
   probe=(b/'AuditProbe.cs').read_text()
   if mode.startswith('V'):
    ffmpeg=Path('../../../.codex/skills/analyze-video/bin/ffmpeg.exe').resolve(strict=True)
    record=(a/'PlayerRecording.cs.inc').read_text().replace('FFMPEG_PATH',ffmpeg.as_posix())
    if dense:
     record=record.replace('due = Math.Max(now, due + 1d / 12);','due = now;').replace('-framerate 12','-framerate 60').replace('now > 90','step >= 58')
    probe=probe.replace('    private void Act(string cmd)',record+'\n    private void Act(string cmd)').replace('next = start;', 'next = start; StartCoroutine(RecordGame());').replace('            case "filters":',(a/'scroll.cs.inc').read_text()+'            case "filters":')
   if mode.startswith('M'):
    shutil.copy(w/'AuditAlloc.dll',target)
    lines.append('-define:AUDIT_ALLOC')
    probe=probe.replace('    private void Act(string cmd)',(a/'NPC/QueryMicro.cs.inc').read_text()+'\n    private void Act(string cmd)').replace('case "wait":return;', 'case "micro":RunQueryMicro();return; case "wait":return;')
   if mode=='B6':
    probe=probe.replace('            case "upgrade":',(a/'Upgrade.cs.inc').read_text()+'            case "upgrade":')
   if mode=='A3':
    snippet=(probe_file or b/'widget_probe.inc').read_text()
    probe=probe.replace('    private void Act(string cmd)',snippet+'\n    private void Act(string cmd)').replace('case "wait":return;', 'case "widget": StartCoroutine(CheckWidgetOwners()); return; case "widgeterror": StartCoroutine(CheckWidgetError()); return; case "wait":return;')
   if mode=='A2':
    probe=probe.replace('var all=Resources.FindObjectsOfTypeAll<Object>();',(b/'bundles.inc').read_text()+'\n        var all=Resources.FindObjectsOfTypeAll<Object>();')
   (target/'probe.cs').write_text(probe)
   lines[lines.index('"Assets/Scripts/AuditProbe.cs"')]=str(target/'probe.cs')
  rsp=target/(name+'.rsp')
  rsp.write_text('\n'.join(lines+[f'-out:{out}/{name}.dll']))
  with (target/(name+'.log')).open('x') as log:sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=client,stdout=log,stderr=sp.STDOUT,check=True)
  inventory[name+'.dll']=sha(out/(name+'.dll'))
 if mode in ('W1','A6'):
  for name in ('Oathx.Widget','Oathx.Widget.Extension'):compile_dll(name)
 compile_dll('Assembly-CSharp')
 save(stage+'-inputs.json',inventory)
 print(mode,inventory['Assembly-CSharp.dll'],flush=True)
if __name__=='__main__':
 for arg in sys.argv[1:]:build(arg)
