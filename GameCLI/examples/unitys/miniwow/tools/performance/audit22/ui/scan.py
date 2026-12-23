"""Read-only Unity source inventory. Needs Python 3.11+ and Pillow. Never starts Unity."""
from pathlib import Path
from collections import Counter,defaultdict
import os,csv,re,json,hashlib,sys
from PIL import Image
dest=Path(__file__).resolve().parent
root=dest.parents[3]/"client"
if len(sys.argv)>1: dest=Path(sys.argv[1]).resolve()
dest.mkdir(parents=True,exist_ok=True)
os.chdir(root)
def write(name,rows):
    with (dest/(name+'.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        writer=csv.DictWriter(f,list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
def get(text,pattern,default=''):
    m=re.search(pattern,text,re.M)
    return m[1].strip() if m else default
def val(text,k):
    return get(text,r'^\s*'+k+r':\s*(-?\d+)$')
def digest(p):
    with p.open('rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()
def read(p):
    return p.read_text('utf-8-sig',errors='replace')
summary={}
guid={}
labels={}
tex=[]
files=[]
info={}
links={}
pages={}
calls=[]
patterns=dict(update=r'\b(?:LateUpdate|Update|FixedUpdate)\s*\(',instantiate=r'\bInstantiate(?:<[^>]+>)?\s*\(',destroy=r'\bDestroy\s*\(',load=r'\bLoadAsync(?:<[^>]+>)?\s*\(',unload=r'\bUnload\s*\(',text=r'\.text\s*=(?!=)',sprite=r'\.sprite\s*=(?!=)',material=r'\.material\b|new Material\(',layout=r'\b(?:LayoutRebuilder|ForceUpdateCanvases|ForceMeshUpdate)\b',subscribe=r'\b(?:AddListener|RemoveListener|Subscribe|UnsubscribeAll)\b',renderTexture=r'\bnew RenderTexture\(|\.Release\(')
for p in sorted(Path('Assets').rglob('*')):
    if not p.is_file() or 'StreamingAssets' in p.parts: continue
    if p.suffix=='.meta':
        meta=read(p)
        path=p.with_suffix('').as_posix()
        g=get(meta,r'^guid: (\w+)')
        if g: guid[g]=path
        label=get(meta,r'^  assetBundleName: (\w+)')
        if label: labels[path]=label
        if '\nTextureImporter:' in meta:
            t=Path(path)
            w=h=0
            if t.suffix.lower()!='.exr':
                with Image.open(t) as i: w,h=i.size
            row=dict(path=path,width=w,height=h,sourcePixels=w*h,sourceBytes=t.stat().st_size,sha256=digest(t))
            for k in ('isReadable','enableMipMap','streamingMipmaps','spriteMode','textureType','nPOTScale'):
                row[k]=val(meta,k)
            platforms={s.splitlines()[0].strip():s for s in meta.split('    buildTarget: ')[1:]}
            for target in ('DefaultTexturePlatform','Standalone','Android'):
                for k in ('overridden','textureFormat','textureCompression','maxTextureSize','crunchedCompression'):
                    row[target+'_'+k]=val(platforms.get(target,''),k)
            tex.append(row)
        continue
    a=p.as_posix()
    files.append(p)
    if p.suffix in ('.mat','.asset','.anim','.controller','.unity','.prefab'):
        with p.open('rb') as f:
            if not f.read(5)==b'%YAML': continue
        raw=read(p)
        links[a]=set(re.findall(r'guid: ([0-9a-f]{32})',raw))
        if p.suffix in ('.unity','.prefab'):
            count=Counter(re.findall(r'^--- !u!(\d+) ',raw,re.M))
            scripts=re.findall(r'^  m_Script: .*?guid: ([0-9a-f]{32})',raw,re.M)
            parents=dict(re.findall(r'^--- !u!(?:224|4) &(-?\d+)\n(?:(?!^--- ).)*?^  m_Father: \{fileID: (-?\d+)\}',raw,re.M|re.S))
            depth=0
            for node in parents:
                seen=set()
                while node in parents and node not in seen:
                    seen.add(node)
                    node=parents[node]
                depth=max(depth,len(seen))
            info[a]=[count,scripts,depth,raw.count('  m_RaycastTarget: 1\n'),digest(p)]
    if p.suffix=='.cs' and a.startswith('Assets/Scripts/'):
        raw=read(p)
        for m in re.finditer(r'\[Config\(\s*"([^"]+\.prefab)"(.*?)\)\]',raw,re.S):
            pages[m[1]]=(a,raw.count('\n',0,m.start())+1,'false' if 'cacheWidget: false' in m[2] else 'default/other')
        for n,line in enumerate(raw.splitlines(),1):
            if line.strip().startswith('//'):continue
            for category,pattern in patterns.items():
                if re.search(pattern,line):calls.append(dict(file=a,line=n,category=category,expression=line.strip()))
write('source-sites',calls)
for d in ('com.unity.ugui@*','com.unity.textmeshpro@*'):
    dirs=sorted(Path('Library/PackageCache').glob(d))
    assert len(dirs)==1,dirs
    for p in dirs[0].rglob('*.cs.meta'):
        guid[get(read(p),r'^guid: (\w+)')]=p.with_suffix('').as_posix()
def bundle(a):
    for s in [Path(a),*Path(a).parents]:
        if s.as_posix() in labels:return labels[s.as_posix()]
    return ''
sheet=json.loads(read(Path('Assets/Resources/xbundlesheet.bytes')))
index={}
bundles=[]
for e in sheet['entrys']:
    if not e['name'].startswith('miniwow_'):continue
    for f in e['files']: index[f['file'].lower()]=e['name']
    p=Path('Assets/StreamingAssets')/e['name']
    bundles.append(dict(name=e['name'],indexSize=e['size'],fileBytes=p.stat().st_size if p.is_file() else 0,files=len(e['files']),dependencies='|'.join(e['dependencies'] or []),sha256=digest(p) if p.is_file() else ''))
write('old-bundles',bundles)
summary['sheetSha256']=digest(Path('Assets/Resources/xbundlesheet.bytes'))
summary['mismatchedSize']=sum(r['indexSize']!=r['fileBytes'] for r in bundles)
ts={r['path']:r for r in tex}
rows=[]
owners=defaultdict(list)
for a,(count,scripts,depth,ray,sha) in info.items():
    page,line,cache=pages.get(a,('','',''))
    used=set()
    todo=[a]
    while todo:
        item=todo.pop()
        if item in used: continue
        used.add(item)
        todo.extend(guid[g] for g in links.get(item,()) if g in guid and not guid[g].endswith('.cs'))
    images=sorted(used & ts.keys())
    if page or a.endswith('.unity'):
        for path in images:owners[path].append(a)
    scripts=Counter(Path(guid.get(g,'')).stem for g in scripts)
    row=dict(path=a,file=page,line=line,cache=cache,label=bundle(a),oldIndex=index.get(a.lower(),''),GameObject=count['1'],depth=depth,Canvas=count['223'],CanvasRenderer=count['222'],raycastTrue=ray,Animator=count['95'],ParticleSystem=count['198'],PrefabInstance=count['1001'],textureSourceCount=len(images),textureSourcePixels=sum(ts[t]['sourcePixels'] for t in images),matPaths=sum(t.endswith('.mat') for t in used),videoPaths=sum(t.endswith('.mp4') for t in used),audioPaths=sum(t.endswith('.wav') for t in used),sha256=sha)
    for key in 'Image RawImage Text TextMeshProUGUI Button ScrollRect Mask RectMask2D VerticalLayoutGroup HorizontalLayoutGroup GridLayoutGroup ContentSizeFitter LayoutElement GraphicRaycaster SkeletonGraphic SkeletonAnimation'.split():
        row[key]=scripts[key]
    rows.append(row)
write('prefabs',sorted(rows,key=lambda r:-r['GameObject']))
write('pages',sorted([r for r in rows if r['file']],key=lambda r:-r['textureSourcePixels']))
for t in tex:
    t['label']=bundle(t['path'])
    t['referencedBy']='|'.join(sorted(owners[t['path']]))
write('textures',sorted(tex,key=lambda t:-t['sourcePixels']))
dups=Counter(t['sha256'] for t in tex)
summary['duplicateGroups']=sum(n>1 for n in dups.values())
summary['unresolvedPages']=sorted(set(pages)-info.keys())
summary['unindexedPages']=sorted(p for p in pages if p.lower() not in index)
summary['unlabeledPages']=sorted(p for p in pages if not bundle(p))
summary['pageCaches']=dict(Counter(t[-1] for t in pages.values()))
summary['assetExtensions']=dict(Counter(p.suffix for p in files))
summary['pageTotals']={k:sum(r[k] for r in rows if r['file']) for k in rows[0] if type(rows[0][k])==int and k not in ('line','depth','textureSourcePixels','textureSourceCount','matPaths')}
summary['textureSettings']={k:dict(Counter(r[k] for r in tex)) for k in list(tex[0])[6:-2]}
summary['largestDuplicates']=[dict(paths=[r['path'] for r in tex if r['sha256']==s],pixels=p) for p,s in sorted({(r['sourcePixels'],r['sha256']) for r in tex if dups[r['sha256']]>1},reverse=True)[:10]]
summary['noMetaDimensions']=[t['path'] for t in tex if not t['width']]
summary['uiSites']=dict(Counter(r['category'] for r in calls if '/UI/' in r['file']))
(dest/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),'utf-8')
print(len(rows),len(pages),len(tex),len(files),summary['mismatchedSize'])

# Persist actual GUID paths for the heaviest authoring assets per root, with evidence line numbers.
def path_to(start):
    prev={start:None}
    queue=[start]
    for q in queue:
        for edge in sorted(links.get(q,())):
            neighbor=guid.get(edge)
            if neighbor and neighbor not in prev and not neighbor.endswith('.cs'):
                prev[neighbor]=(q,edge)
                queue.append(neighbor)
    return prev
lines={}
def link_line(src,edge):
    if src not in lines:
        raw=read(Path(src))
        lines[src]={}
        for n,line in enumerate(raw.splitlines(),1):
            if 'guid: ' in line:
                for g in re.findall('guid: ([0-9a-f]{32})',line):lines[src].setdefault(g,n)
    return lines[src][edge]
chains=[]
for start in sorted(set(pages)|{r for r in info if r.endswith('.unity')}):
    prev=path_to(start)
    targets=sorted(set(prev)&set(ts),key=lambda t:(-ts[t]['sourcePixels'],t))
    for target in targets[:5]:
        route=[target]
        item=target
        while prev[item]:
            source,g=prev[item]
            route.append(source+':'+str(link_line(source,g)))
            item=source
        chains.append(dict(root=start,target=target,sourcePixels=ts[target]['sourcePixels'],hops=len(route)-1,sourcePath=' -> '.join(reversed(route))))
write('texture-paths',chains)
cfg=Path('Assets/Data/Jsons/Excels/HeroAbilityConfig.bytes')
hero=Path('Assets/Data/Widgets/Hero/UIHero.prefab')
abilities=json.loads(read(cfg))['data']
icons=[r['Icon'] for r in abilities.values()]
other=[]
for key in ('trades','qualities','backgrounds'):
    match=re.search(r'^  '+key+r':\n((?:  - [^\n]+\n)+)',read(hero),re.M)
    other.extend(t[4:] for t in match[1].splitlines())
preload=sorted(set(icons+other))
write('hero-requests',[dict(path=t,fromConfig=icons.count(t),fromPrefab=other.count(t),fileExists=Path(t).is_file()) for t in preload])
summary['heroBind']=dict(configHash=digest(cfg),skills=len(icons),icons=len(set(icons)),totalInputs=len(icons+other),distinct=len(preload),missingFiles=sum(not Path(t).is_file() for t in preload))
summary['duplicateExtraFiles']=sum(c-1 for c in dups.values())
summary['pageCount']=len(pages)
summary['directWidgets']=len([p for p in info if p.startswith('Assets/Data/Widgets/')])
summary['vmBindings']=dict(Counter(m for p in Path('Assets/Scripts').rglob('*.cs') for m in re.findall(r'\[Binding\(typeof\((Sync\w+)\)\)',read(p))))
summary['textureCount']=len(tex)
summary['countByOwnerClass']={}
for a in ('Assets/Data/Widgets/','Assets/Data/Scenes/','Assets/TextMesh Pro/','Assets/'):
    group=[r for r in tex if r['path'].startswith(a)]
    summary['countByOwnerClass'][a]=dict(count=len(group),noCompression=sum(r['DefaultTexturePlatform_textureCompression']=='0' for r in group),mips=sum(r['enableMipMap']=='1' for r in group),large=sum(r['sourcePixels']>=1024**2 for r in group),largeNoCompression=sum(r['sourcePixels']>=1024**2 and r['DefaultTexturePlatform_textureCompression']=='0' for r in group))
summary['shaderPragmas']=dict(Counter(m for p in Path('Assets').rglob('*.shader') for m in re.findall(r'^\s*#pragma\s+((?:shader_feature|multi_compile)\w*)',read(p),re.M)))
(dest/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),'utf-8')
print(summary['heroBind'],summary['vmBindings'],summary['countByOwnerClass'],summary['shaderPragmas'])
