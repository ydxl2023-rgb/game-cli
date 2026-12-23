from protect import *
w=Path('D:/mwb23w')
assert json.loads((b/'snapshot.json').read_bytes())=={'count':20620,'delta':[]}
assert json.loads((r/'before.json').read_bytes())['match']
assert not (w/'A1').exists()
shutil.copyfile('D:/mwp123a/AuditAlloc.dll',w/'AuditAlloc.dll')
for name in 'AuditBuild.cs AuditProbe.cs build.ps1 run.py threadnames.py extra.json report.py long/build.py long/analyze.py long/record.py long/thread.ps1 long/LongTrace.cs Rewrite.cs rewrite.csproj'.split():
 f=b/name;f.parent.mkdir(exist_ok=True)
 s=(a/name).read_text(encoding='utf-8-sig').replace('MWPhase123a','MWB23w').replace('mwp123a','mwb23w').replace('MWP123a','MWB23w')
 if name=='run.py':
  s=s.replace("mode in ['B1'", "mode in ['S1','W1','B1'").replace("Path(__file__).with_name(scenario+'.tsv')","((Path(__file__).parent/'sql' if scenario.startswith('sql') else Path(__file__).parent if Path(__file__).with_name(scenario+'.tsv').exists() else Path(__file__).resolve().parents[2]/'phase1-game/p123a')/(scenario+'.tsv'))")
  s=s.replace('    user.EnumWindows(check,0)','    user.EnumWindows(check,0)\n    return bool(status and status[0])').replace('    @ctypes','    status=[]\n    @ctypes').replace('                r=wt.RECT()', '                status.append(user.IsWindowVisible(hwnd) and not user.IsIconic(hwnd))\n                r=wt.RECT()').replace("db foreground'","db foreground visible written'").replace('fg.value])','fg.value,int(viewport(p.pid)),proc.io_counters().write_bytes])')
 if name=='long/record.py':
  s=s.replace("writeTime foreground'","writeTime foreground visible'").replace('fg.value])','fg.value,int(run.viewport(p.pid))])').replace("'Oathx.Entity','LongTrace'","'Oathx.Entity','Oathx.Widget','Oathx.Widget.Extension','LongTrace'")
 if name=='long/build.py':s=s.replace("client/'Library/Bee/artifacts/1900b0aP.dag'","next((client/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp')).parent")
 with f.open('x',encoding='utf8') as out:out.write(s)
