from pathlib import Path
import json,hashlib,sys,datetime
r=Path('client/Library/GameCLI/Joint4282')
out=r/(sys.argv[1]+'.json')
def paths():
 for folder in ['client/Assets/Scripts','client/Assets/Data/Widgets/Recruit','client/Assets/Data/Widgets/Arena','client/Assets/Data/Jsons/Excels','tools/joint4282']:
  for p in Path(folder).rglob('*'):
   if p.is_file() and '__pycache__' not in p.parts and not p.name.startswith(('ACCEPTANCE','DELIVERY','ROUNDS')):yield p
 for d in sorted(r.glob('17*-*')):
  if (d/'manifest.json').exists():
   yield from d.glob('*.json')
   yield d/'unity.jsonl'
   yield d/'capture/capture.mp4'
   yield d/'capture/video-timestamps.tsv'
 for f in ('protected/verified.json','stopped.json','source.json','items-source.json','architecture.json','symbols.json','verify3.log','index.log','baseline.json','original.json'):yield r/f
def digest(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
a={str(p):digest(p) for p in paths()}
if out.exists():
 b=json.loads(out.read_bytes())
 assert a==b,[k for k in a.keys()|b.keys() if a.get(k)!=b.get(k)]
else:
 with out.open('x') as f:json.dump(a,f,indent=1)
print(datetime.datetime.now(),len(a),digest(out))
