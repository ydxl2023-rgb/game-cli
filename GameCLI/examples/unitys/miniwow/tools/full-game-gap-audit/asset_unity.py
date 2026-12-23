from asset_sources import *
def table(n):
 return list(csv.DictReader((O/('asset-'+n+'.csv')).open(encoding='utf-8-sig')))
def owner(p):
 a=p.parts
 if a[2]=='Data':
  if a[3]=='Scenes':return {'Town':'Actor','FirstBattle':'Battle'}.get(a[4],a[4])
  if a[3]=='Widgets':return a[4]
  return a[3]
 return 'Shared'
def kind(p):
 if p.name.endswith(('.skel.bytes','.atlas.txt')):return 'Spine'
 return {'.png':'图片','.jpg':'图片','.asset':'原生资产','.mat':'材质','.shader':'Shader','.prefab':'预制','.controller':'控制器','.anim':'动画','.unity':'场景','.wav':'音效音乐','.mp3':'音效音乐','.ogg':'音效音乐','.ttf':'字体','.otf':'字体','.mesh':'网格','.fbx':'模型','.bytes':'数据'}.get(p.suffix.lower(),p.suffix)
if __name__=='__main__':
 import UnityPy
 paths=rg(['client/Assets/Data','client/Assets/Shaders','client/Assets/Scenes','client/Assets/TextMesh Pro','client/Assets/Plugins/Spine'],['!*.*meta','!*.cs','!*.dll','!*.asmdef','!*.md'])
 guids={};refs=defaultdict(set);hashes={};meta={};inbundle=set()
 for m in P('client/Assets/StreamingAssets').glob('*.manifest'):
  inbundle.update(re.findall(r'^- (Assets/.*)$',m.read_text(encoding='utf8',errors='replace'),re.M))
 for p in paths:
  x=P(str(p)+'.meta')
  if not x.exists():continue
  g=re.search(rb'^guid: ([0-9a-f]{32})',x.read_bytes()[:256],re.M)
  if not g:continue
  u=g[1].decode()
  guids[u]=p;meta[p]=u;data=p.read_bytes();hashes[p]=hashlib.sha256(data).hexdigest()
  if data.startswith(b'%YAML'):
   for t in set(re.findall(rb'guid: ([a-f0-9]{32})',data)):
    if t.decode()!=u:refs[t.decode()].add(p)
 sha=defaultdict(set)
 for row in json.loads(P('extracted-resources/path-manifest.json').read_text(encoding='utf-8'))['files']:
  if row.get('asset_id'):sha[row['sha256']].add(row['asset_id'])
 for x in json.loads((O/'asset-index.json').read_text(encoding='utf8'))['main']:
  p=P(x['path'])
  if p.parts[0]=='Assets':p=P('client')/p
  if p in hashes:sha[hashes[p]].add('索引:'+x['source_asset_id'])
 source=defaultdict(set);typ=Counter();objects=[];bones={}
 for b in table('bundles'):
  if b['verified']!='1':continue
  env=UnityPy.load(P(b['path']).read_bytes())
  c=Counter()
  for z in env.objects:
   k=z.type.name;c[k]+=1;typ[k]+=1
   if k=='TextAsset' and b['group']=='spines':
    o=z.read();raw=o.m_Script;buf=raw.encode('utf8','surrogateescape') if isinstance(raw,str) else bytes(raw)
    s=hashlib.sha256(buf).hexdigest();sha[s].add(b['bundle']+':'+str(z.path_id))
    if 'skel' in o.m_Name.lower() or b'.png' not in buf[:256]:bones[b['bundle']]=s
  objects.extend([[b['bundle'],k,n] for k,n in sorted(c.items())])
 write('asset-objects','bundle type count',objects)
 rows=[];buckets=defaultdict(list)
 for u,p in guids.items():
  ps=sorted(refs[u]);s=hashes[p];core=p.relative_to('client').as_posix() in inbundle
  rows.append([u,owner(p),kind(p),p.as_posix(),len(ps),';'.join(sorted(set(owner(q) for q in ps))),ps[0].as_posix() if ps else '',int(core),s,';'.join(sorted(sha[s]))])
  buckets[owner(p),kind(p)].append(rows[-1])
 write('asset-unity','guid system type path inbound consumer exampleReference packaged sha256 origin',rows)
 ss={hashes[p] for p in meta if p.name.endswith('.skel.bytes')}
 write('asset-spines','bundle sha256 exactMatch',([b,h,int(h in ss)] for b,h in sorted(bones.items())))
 print(len(rows),sum(bool(x[4]) for x in rows),len(ss),len(bones),sum(s in ss for s in bones.values()),typ.most_common(18))
