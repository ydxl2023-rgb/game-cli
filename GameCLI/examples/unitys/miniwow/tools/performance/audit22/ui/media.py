"""Source media import properties and default-state SkeletonGraphic paths. No Unity required."""
from pathlib import Path
import collections,csv,hashlib,os,re,sys
dest=Path(__file__).resolve().parent
root=dest.parents[3]/'client'
if len(sys.argv)>1:dest=Path(sys.argv[1]).resolve()
dest.mkdir(parents=True,exist_ok=True)
os.chdir(root)
def write(name,rows):
    with (dest/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,list(rows[0]))
        w.writeheader()
        w.writerows(rows)
def field(k,s):
    m=re.search(r'^ *'+k+r': *([^\n]*)$',s,re.M)
    return m[1].strip() if m else ''
def fid(k,s):
    return field(k,s).removeprefix('{fileID: ').split('}')[0]
media=[]
for ext in ('wav','mp4','obj','ttf'):
    for p in sorted(Path('Assets').rglob('*.'+ext)):
        meta=Path(str(p)+'.meta').read_text('utf-8-sig')
        with p.open('rb') as f:sha=hashlib.file_digest(f,'sha256').hexdigest()
        media.append(dict(path=p.as_posix(),bytes=p.stat().st_size,sha256=sha,**{k:field(k,meta) for k in 'loadType compressionFormat preloadAudioData platformSettingOverrides loadInBackground importAudio targetSettings isReadable meshCompression'.split()}))
write('media.csv',media)
for k in list(media[0])[3:]:print(k,collections.Counter(r[k] for r in media if r[k]))
sg=field('guid',Path('Assets/Plugins/Spine/Runtime/spine-unity/Components/SkeletonGraphic.cs.meta').read_text('utf-8-sig'))
rows=[]
for p in sorted(Path('Assets/Data/Widgets').rglob('*.prefab')):
    raw=p.read_text('utf-8-sig')
    if sg not in raw:continue
    gos={}
    parents={}
    transforms={}
    skeletons=[]
    for m in re.finditer(r'^--- !u!(\d+) &(-?\d+).*?\n(.*?)(?=^--- |\Z)',raw,re.M|re.S):
        c,num,s=m.groups()
        if c=='1':gos[num]=(field('m_Name',s),field('m_IsActive',s))
        elif c in ('4','224'):
            transforms[fid('m_GameObject',s)]=num
            parents[num]=(fid('m_GameObject',s),fid('m_Father',s))
        elif c=='114' and sg in field('m_Script',s):skeletons.append((num,s))
    for num,s in skeletons:
        chain=[]
        visible='1'
        t=transforms.get(fid('m_GameObject',s),'')
        while t in parents:
            go,t=parents[t]
            name,active=gos.get(go,('?',''))
            chain.append(name)
            if active=='0':visible='0'
            if len(chain)>100:raise RuntimeError('Cycle')
        if t!='0' or '?' in chain:visible='unknown'
        rows.append(dict(path=p.as_posix(),localId=num,defaultHierarchyActive=visible,element='/'.join(reversed(chain)),**{k:field(k,s) for k in 'm_Enabled freeze updateWhenInvisible startingAnimation allowMultipleCanvasRenderers'.split()}))
write('spine.csv',rows)
print(len(rows),collections.Counter((r['defaultHierarchyActive'],r['m_Enabled'],r['freeze'],r['updateWhenInvisible']) for r in rows if r['path'].endswith('UIBattleEntry.prefab')))
