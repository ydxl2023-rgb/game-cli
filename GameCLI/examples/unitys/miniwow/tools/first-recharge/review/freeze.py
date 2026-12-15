from pathlib import Path
import hashlib, json, sys
ROOT=Path(__file__).resolve().parents[3]
areas=['client/Assets','client/ProjectSettings','client/Packages','client/LocalPackages','config',
       'tools/first-recharge/review','tools/first-recharge/visual/layout.json','tools/first-recharge/visual/resources.csv',
       'tools/first-recharge/configure.py','tools/town/export-scene-config.ps1']
files=[]
for area in areas:
 p=ROOT/area
 files.extend([p] if p.is_file() else p.glob('*.xlsx') if area=='config' else (x for x in p.rglob('*') if x.is_file() and x.suffix not in ('.pyc','.dll','.md') and not set(x.parts)&{'.svn','.git','node_modules','obj','bin'}))
data={x.relative_to(ROOT).as_posix():hashlib.sha256(x.read_bytes()).hexdigest() for x in sorted(files)}
dst=ROOT/'client/Library/GameCLI/MW036'/('candidate'+sys.argv[1]+'.json')
if dst.exists():
 old=json.loads(dst.read_bytes())
 assert old==data,[x for x in set(old)|set(data) if old.get(x)!=data.get(x)]
else:
 with dst.open('x',encoding='utf8') as f:json.dump(data,f,indent=2)
print(len(data),hashlib.sha256(dst.read_bytes()).hexdigest())
