"""Compare generated xbundlesheet transitive edges to direct .manifest edges and source GUIDs."""
from pathlib import Path
import json,hashlib,re,csv,sys,collections
out=Path(sys.argv[2]).resolve()
out.mkdir(parents=True,exist_ok=True)
client=Path(sys.argv[1]).resolve()
sheet=client/'Assets/Resources/xbundlesheet.bytes'
stream=client/'Assets/StreamingAssets'
entries={e['name']:e for e in json.loads(sheet.read_bytes())['entrys'] if e['name'].startswith('miniwow_')}
direct={}
hashes={}
by_path={}
by_guid={}
for name in sorted(entries):
    manifest=stream/(name+'.manifest')
    data=manifest.read_bytes()
    hashes[name]=hashlib.sha256(data).hexdigest()
    assets,deps=data.decode('utf-8-sig').split('\nDependencies:')
    direct[name]=sorted(Path(s[2:]).name for s in deps.splitlines() if s.startswith('- '))
    for s in assets.splitlines():
        if s.startswith('- Assets/'):
            path=s[2:]
            assert path not in by_path
            by_path[path]=name
            g=re.search(r'^guid: (\w+)',(client/(path+'.meta')).read_text('utf-8-sig'),re.M)[1]
            by_guid[g]=path
def all_reached(src):
    todo=[src]
    seen={src}
    for n in todo:
        for dest in direct[n]:
            if dest not in seen:
                todo.append(dest)
                seen.add(dest)
    return seen-{src}
diff={n:sorted(all_reached(n)^set(entries[n]['dependencies'] or [])) for n in direct}
edges=collections.defaultdict(list)
for path,name in sorted(by_path.items()):
    p=client/path
    if p.suffix.lower() not in ('.mat','.asset','.prefab','.anim','.controller','.unity'):continue
    with p.open('rb') as fp:
        if fp.read(5)!=b'%YAML':continue
    for no,line in enumerate(p.read_text('utf-8-sig').splitlines(),1):
        if 'guid: ' not in line: continue
        for g in re.findall(r'guid: ([a-f0-9]{32})',line):
            if g not in by_guid:continue
            target=by_guid[g]
            owner=by_path[target]
            if owner==name:continue
            edges[name,owner].append(dict(sourceBundle=name,targetBundle=owner,source=path,line=no,target=target,field=line.strip().split(':')[0],inManifest=owner in direct[name]))
with (out/'cross-guid.csv').open('w',newline='',encoding='utf-8-sig') as fp:
    writer=csv.DictWriter(fp,list(next(iter(edges.values()))[0])+['references'])
    writer.writeheader()
    for edge in sorted(edges):
        seen={}
        for row in edges[edge]:
            key=(row['source'],row['target'],row['field'])
            seen.setdefault(key,dict(row,references=0))['references']+=1
        writer.writerows(seen.values())
record=dict(sheetSha256=hashlib.sha256(sheet.read_bytes()).hexdigest(),manifestHashes=hashes,direct=direct,
            pairs=sum(len(v) for v in direct.values()),bidirectional=[[k,d] for k in direct for d in direct[k] if k<d and k in direct[d]],
            differs={k:v for k,v in diff.items() if v},missingYamlEvidence=[[k,d] for k in direct for d in direct[k] if (k,d) not in edges])
(out/'direct-win.json').write_text(json.dumps(record,indent=2),'utf-8')
print(record['pairs'],len(record['bidirectional']),len(record['differs']),len(record['missingYamlEvidence']))
for e in sorted(edges):
    if e[0].endswith(('ui_login','ui_common')):
        print(e[1],len(edges[e]),edges[e][0]['source'],edges[e][0]['target'])
