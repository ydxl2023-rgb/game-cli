from pathlib import Path
import json,sys,re,hashlib,collections,subprocess
root=Path('examples/unitys/miniwow')
client=root/'client'
out=Path(__file__).parent/sys.argv[1]
out.mkdir(exist_ok=True)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def load(p):return json.loads(p.read_bytes())
manifest=load(root/'tools/equipment-system/resources/manifest.json')
files=[]
for mode in (['diff','--name-only','--relative','--','Assets'],['ls-files','--others','--exclude-standard','--','Assets']):
 files.extend(subprocess.check_output(['git',*mode],cwd=client,stderr=subprocess.DEVNULL).decode().splitlines())
assets=[client/p for p in files if not p.endswith('.meta')]
issues=[];guidmap=collections.defaultdict(list);byPath={}
for meta in (m for folder in ('Assets','LocalPackages','Library/PackageCache') for m in (client/folder).rglob('*.meta')):
 guid=re.search('^guid: ([0-9a-f]{32})',meta.read_text('utf-8-sig',errors='ignore'),re.M)
 if guid:
  path=meta.with_suffix('').relative_to(client).as_posix()
  guidmap[guid[1]].append(path);byPath[path]=guid[1]
for f in assets:
 path=f.relative_to(client).as_posix()
 if not f.is_file():issues.append(('removed',path));continue
 if path not in byPath:issues.append(('missing meta',path));continue
 if len(guidmap[byPath[path]])!=1:issues.append(('duplicate',path))
 for folder in f.parents:
  if folder==client/'Assets': break
  if folder.relative_to(client).as_posix() not in byPath:issues.append(('missing folder meta',folder.as_posix()))
 if f.suffix in ['.prefab','.unity']:
  s=f.read_text('utf8')
  guids=set(re.findall(r'guid: ([0-9a-f]{32})',s))
  if 'm_Script: {fileID: 0}' in s:issues.append(('missing script',path))
  for g in guids:
   if g not in guidmap and not g.startswith('0000000000000000'):
    issues.append(('external guid',path,g))
for r in manifest['images']:
 path=r['destination'];f=client/path
 if path not in byPath:issues.append(('missing sprite',path));continue
 if r['action']=='staged-not-imported' and sha(f)!=r['prepared']['sha256']:issues.append(('sprite mismatch',path))
 if r['guid'] and r['guid']!=byPath[path]:issues.append(('guid changed',path))
 if 'textureType: 8' not in Path(str(f)+'.meta').read_text('utf8'):issues.append(('wrong type',path))
for t in ('BlacksmithRecipe','BlacksmithMaterial','BlacksmithHero'):
 rows=load(client/f'Assets/Data/Jsons/Excels/{t}Config.bytes')['data'].values()
 for r in rows:
  for k,v in r.items():
   if k.endswith('Path') and v and not (client/v).exists():issues.append(('unresolved',t,v))
summary=dict(changed=len(assets),named=len(byPath),images=len(manifest['images']),issues=issues)
print({k:v for k,v in summary.items() if k!='issues'},collections.Counter(i[0] for i in issues))
print(issues[:9])
(out/'native.json').write_text(json.dumps(summary,indent=2))
