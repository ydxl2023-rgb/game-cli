from pathlib import Path
import hashlib, json, sys
ROOT=Path(__file__).resolve().parents[3]
areas=['client/Assets/Scripts','client/Assets/Editor','client/Assets/Data/Widgets/Task','client/Assets/Data/Widgets/Home/UIHome.prefab','client/Assets/Data/Widgets/Recruit/UIRecruit.prefab','client/Assets/Data/Jsons/Excels','config','tools/task-dialogue-guide-foundation/acceptance','tools/task-dialogue-guide-foundation/mw076_preflight.py']
if int(sys.argv[1])>1:
 areas=[a for a in areas if not a.startswith('client/Assets/Data/Widgets/')]+['client/Assets/Data/Widgets']
if int(sys.argv[1])>=4: areas.append('tools/task-dialogue-guide-foundation/checks')
files=[]
for area in areas:
 p=ROOT/area
 files.extend([p] if p.is_file() else p.glob('*.xlsx') if area=='config' else (x for x in p.rglob('*') if x.is_file() and x.suffix not in ('.pyc','.dll')))
data={x.relative_to(ROOT).as_posix():hashlib.sha256(x.read_bytes()).hexdigest() for x in sorted(files)}
dst=ROOT/'tools/task-dialogue-guide-foundation/evidence'/('candidate'+sys.argv[1]+'.json')
if dst.exists():
 old=json.loads(dst.read_bytes())
 assert old==data,[x for x in set(old)|set(data) if old.get(x)!=data.get(x)]
else:
 with dst.open('x',encoding='utf8') as f:json.dump(data,f,indent=2)
print(len(data),hashlib.sha256(dst.read_bytes()).hexdigest())
