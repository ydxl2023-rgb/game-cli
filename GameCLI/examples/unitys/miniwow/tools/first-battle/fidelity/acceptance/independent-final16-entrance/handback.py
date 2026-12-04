"""Readonly final boundary checks before returning exclusive runtime ownership."""
from pathlib import Path
import hashlib,json,subprocess,sys,ctypes
from ctypes import wintypes
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4];CLIENT=ROOT/'client'
manifest=ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final16.json'
candidate=json.loads(manifest.read_text(encoding='utf8'))
changed=[r['path'] for r in candidate['files'] if not (ROOT/r['path']).is_file() or hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()!=r['sha256']]
(BASE/'candidate-after.json').write_text(json.dumps({'files':len(candidate['files']),'sha256':hashlib.sha256(manifest.read_bytes()).hexdigest(),'changed':changed},indent=2)+'\n',encoding='utf8');assert not changed,changed
run=subprocess.run([str(CLIENT/'Library/UnityCLI/UnityCLI.exe'),'--project',str(CLIENT),'--format','json','run','status'],capture_output=True,encoding='utf8')
(BASE/'play-after.json').write_text(json.dumps({'command':'UnityCLI --project client --format json run status','exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8')
assert json.loads(run.stdout)['data']['isPlaying'] is False
command=[sys.executable,str(ROOT/'tools/first-battle/fidelity/exact/native_prefs_guard.py'),'verify',str(CLIENT/'Library/MW024Guard/native-d4b-final4-20261201.json'),str(ROOT/'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),'--expected-sha','53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635']
run=subprocess.run(command,capture_output=True,encoding='utf8');(BASE/'native-after.json').write_text(json.dumps({'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8');assert run.returncode==0
u=ctypes.windll.user32;hwnd=3018960
rect=wintypes.RECT();u.GetWindowRect(hwnd,ctypes.byref(rect));pid=wintypes.DWORD();u.GetWindowThreadProcessId(hwnd,ctypes.byref(pid))
window={'hwnd':hwnd,'pid':pid.value,'visible':bool(u.IsWindowVisible(hwnd)),'isIconic':bool(u.IsIconic(hwnd)),'foreground':u.GetForegroundWindow()==hwnd,'bounds':[rect.left,rect.top,rect.right,rect.bottom],'readOnlyObservation':True}
(BASE/'window-after.json').write_text(json.dumps(window,indent=2)+'\n',encoding='utf8');assert window['visible'] and not window['isIconic']
print(json.dumps({'candidateChanged':changed,'play':False,'nativeGuard':'passed','window':window},indent=2))
