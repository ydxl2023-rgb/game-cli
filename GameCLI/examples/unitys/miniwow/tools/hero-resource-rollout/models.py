"""MW-071 model identity and offline Spine runtime probe. Never starts or drives Unity."""
import csv
import hashlib
import json
from pathlib import Path
import re
import struct
import subprocess
import sys
import zlib
from collections import defaultdict

import UnityPy
from PIL import Image

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path[:0] = [str(ROOT/'tools'/d) for d in ('random-dungeon-system', 'hero-system/completion')]
from verify_area2 import keys, lines, guid, digest, client, read
from prepare_playback_config import original, exported

if not __debug__:
    raise RuntimeError('Checks require assertions')
heroes = original('hero')
assert len(heroes) == len(json.loads((ROOT/'research/config-study/tables/tbhero.json').read_bytes())) == 57
manifest = (ROOT/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes').read_bytes()
systems = client/'Assets/Data'
issues = defaultdict(list)
models, animations, resources = [], [], {}
def sha(data):
    return hashlib.sha256(data).hexdigest()

def save(name, rows):
    with (OUT/name).open('w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0]))
        w.writeheader()
        w.writerows(rows)

def bundle(name):
    # Same YooAsset manifest structure as prebattle-fidelity/recover-assets.py.
    stem = 'assets_data_spines_'+name if name else 'unityshaders'
    key = (stem+'.bundle').encode()
    index = manifest.index(struct.pack('<H',len(key))+key) + 2 + len(key) + 4
    values=[]
    for _ in range(2):
        size = struct.unpack_from('<H',manifest,index)[0]
        index += 2
        values.append(manifest[index:index+size].decode())
        index += size
    md5,crc = values
    p=client/f'Library/GameCLI/Continuous/cache106/{stem}_{md5}.bundle'
    raw=p.read_bytes()
    assert hashlib.md5(raw).hexdigest()==md5 and len(raw)==struct.unpack_from('<q',manifest,index)[0]
    assert struct.pack('<I',zlib.crc32(raw)).hex()==crc
    env=UnityPy.load(raw)
    env.path=''
    return p.relative_to(ROOT).as_posix(),sha(raw),env

def xyz(d):
    return tuple(round(x,6) for x in d.values())

def decode(env, prefab):
    objs = {o.path_id:o for o in env.objects}
    root, = [entry['asset']['m_PathID'] for obj in env.objects if obj.type.name=='AssetBundle'
             for path,entry in obj.read_typetree()['m_Container'] if path=='assets/data/spines/'+prefab+'.prefab'
             and objs[entry['asset']['m_PathID']].type.name=='GameObject']
    def components(go):
        return {obj.type.name:obj.read_typetree() for c in objs[go].read_typetree()['m_Component']
                for obj in [objs[c['component']['m_PathID']]]}
    tree=components(root)['Transform']
    positions={}
    for child in tree['m_Children']:
        t=objs[child['m_PathID']].read_typetree()
        go=t['m_GameObject']['m_PathID']
        name=objs[go].read_typetree()['m_Name']
        c=components(go)
        if 'MeshRenderer' in c:
            mb=c['MonoBehaviour']
            meta=dict(rootScale=xyz(tree['m_LocalScale']), scale=xyz(t['m_LocalScale']),
                      origin=xyz(t['m_LocalPosition']), rotation=xyz(t['m_LocalRotation']),
                      layer=c['MeshRenderer']['m_SortingOrder'], skin=mb['initialSkinName'] or 'default',
                      flip=(mb['initialFlipX'],mb['initialFlipY']), clip=mb['_animationName'],
                      asset=mb['skeletonDataAsset']['m_PathID'])
        else:
            positions[name]=xyz(t['m_LocalPosition'])
    return meta,positions

# Invoke the product's spine-csharp.dll outside Unity. Atlas pages supply their own size.
# No texture upload, no Editor automation and no file writes in Assets or Library.
probe = r"""
$ErrorActionPreference='Stop'
$p=(Resolve-Path client/Library/ScriptAssemblies/spine-csharp.dll).Path
[void][Reflection.Assembly]::LoadFrom($p)
Add-Type -ReferencedAssemblies $p -TypeDefinition 'public class TextureProbe: Spine.TextureLoader{public void Load(Spine.AtlasPage p,string s){} public void Unload(object x){}}'
$rows = foreach($item in ([Console]::In.ReadToEnd() | ConvertFrom-Json)) {
    $atlas=[Spine.Atlas]::new([IO.StringReader]::new([IO.File]::ReadAllText($item.atlas)),"",[TextureProbe]::new())
    $b=[Spine.SkeletonBinary]::new([Spine.Atlas[]](,$atlas))
    $b.Scale=$item.scale
    $inputFile = [IO.File]::OpenRead($item.skel)
    try {$s=$b.ReadSkeletonData($inputFile)} finally {$inputFile.Dispose()}
    $actor=[Spine.Skeleton]::new($s)
    $actor.SetToSetupPose()
    $actor.UpdateWorldTransform([Spine.Skeleton+Physics]::None)
    [single]$x=0;[single]$y=0;[single]$w=0;[single]$h=0;[single[]]$v=$null
    $actor.GetBounds([ref]$x,[ref]$y,[ref]$w,[ref]$h,[ref]$v,$null)
    $clips=foreach($a in $s.Animations) {
        $events=[Spine.ExposedList[Spine.Event]]::new()
        $actor.SetToSetupPose()
        $previous=-1
        foreach ($point in 0,0.25,0.5,0.75,1) {
            $time=$a.Duration*$point
            $a.Apply($actor,$previous,$time,$false,$events,1,[Spine.MixBlend]::Replace,[Spine.MixDirection]::In)
            $actor.UpdateWorldTransform([Spine.Skeleton+Physics]::None)
            foreach($bone in $actor.Bones) {
                if(![single]::IsFinite($bone.WorldX) -or ![single]::IsFinite($bone.WorldY)){throw $item.skel}
            }
            $previous=$time
        }
        $fired=@(foreach($e in $events){@{name=$e.Data.Name;time=$e.Time;audio=$e.Data.AudioPath;int=$e.Int;float=$e.Float;text=$e.String}})
        @{clip=$a.Name;duration=$a.Duration;events=$fired}
    }
    @{id=$item.id;bounds=@($x,$y,$w,$h);skins=@($s.Skins | ForEach-Object Name);default=$s.DefaultSkin.Name;clips=@($clips);eventDefs=@($s.Events | ForEach-Object Name)}
}
ConvertTo-Json -InputObject @($rows) -Depth 8 -Compress
"""
paths = {}
for p in systems.rglob('Skeleton.asset'):
    if p.parent.name.startswith('hero_'):
        g=guid(p)
        assert g not in paths
        paths[g]=p
widgets=systems/'Widgets'
def catalog(p, key, arr):
    raw=read(widgets/(p+'.prefab'))
    records=[r for r in raw.split('--- !u!') if '\n  '+key+':' in r and '\n  '+arr+':\n' in r]
    assert len(records)==1,(p,key,arr,len(records))
    ids = keys(records[0],key)
    vals=lines(records[0],arr)
    assert len(ids)==len(vals)
    return {k:re.search('guid: (\\w+)',v)[1] for k,v in zip(ids,vals) if k in heroes}

bindings={}
for page in ('Hero/UIHero','Recruit/UIRecruitCall','Arena/UIArena','Tower/UITower'):
    bindings[page.split('/')[1]]=catalog(page,'modelIds','models')
for page in ('Battle/UIFight','Arena/UIArena','Tower/UITower'):
    bindings[page.split('/')[1]+'Playback']=catalog(page,'heroIds','heroes')
bindings['ExploreEventDetail']=catalog('Battle/UIBattleEntry','heroIds','heroModels')
bindings['UIHeroReward']=catalog('Recruit/UIHeroReward','heroIds','skeletons')
scene=read(client/'Assets/Scenes/Home.unity')
objects={int(m[1]):m[2] for m in re.finditer(r'^--- !u!\d+ &(-?\d+)\n(.*?)(?=^--- !u!|\Z)',scene,re.M|re.S)}
transforms={int(x):objects[int(k)] for k,x in re.findall(r'^--- !u!4 &(-?\d+)\nTransform:\n(?:  .*?\n)*?  m_GameObject: \{fileID: (\d+)\}',scene,re.M)}
actors={int(k):(int(c),int(v)) for k,c,v in re.findall(r'  - actorId: (\d+)\n    configId: (\d+)\n(?:    .*?\n)*?    shape: \{fileID: (\d+)\}',scene)}
village=exported('VillageSetting')[1]
recruit=exported('RecruitHero')
def field(s,k):
    return re.search(r'^  '+k+r': (.*)$',s,re.M)[1]
def ref(s,k):
    return int(re.search(r'fileID: (\d+)',field(s,k))[1])
bindings['Home']={}
home={}
for i,h in heroes.items():
    a=village['ActorID'] if i==village['HeroID'] else recruit[i]['ActorID']
    c,shape=actors[a]
    raw=objects[shape]
    view=objects[ref(raw,'animationView')]
    g=re.search(r'guid: (\w+)',field(view,'skeletonDataAsset'))[1]
    bindings['Home'][i]=g
    if i!=village['HeroID'] and (c!=i or client/recruit[i]['SkeletonPath']!=paths[g] or recruit[i]['Model']!=paths[g].parent.name):
        issues[i].append('RecruitHero/Home mismatch')
    visual=transforms[ref(view,'m_GameObject')]
    home[i]=dict(scale=field(visual,'m_LocalScale'),rotation=field(visual,'m_LocalRotation'),
                 position=field(visual,'m_LocalPosition'),actor=a,config=c,walk=field(raw,'walkAnimation'),idle=field(raw,'idleAnimation'),
                 skin=field(view,'initialSkinName') or 'default',flip=field(view,'initialFlipX'))
rooms={}
for p in sorted(list((systems/'Scenes').glob('*/map_*.prefab'))+[widgets/'Arena/ArenaBattleScene.prefab',widgets/'Tower/BossBattleScene.prefab']):
    raw=read(p)
    if 'nativeModelIds:' not in raw:
        continue
    vals=defaultdict(dict)
    for key,names in [('monsterIds',['monsterModels']),('nativeModelIds',['nativeMeshScales','nativeMeshPositions','nativeMeshRotations','nativeMeshOrders']),('textModelIds',['textPoints','buffPoints','footPoints','upPoints'])]:
        ids=keys(raw,key)
        for name in names:
            if name=='nativeMeshOrders':
                v=[x[0] for x in struct.iter_unpack('<i',bytes.fromhex(field(raw,name)))]
            else:
                v=lines(raw,name)
            assert len(ids)==len(v),(p,name,len(v),len(ids))
            for i,x in zip(ids,v):
                if i not in heroes:
                    continue
                vals[i][name]=(x if isinstance(x,int) else re.search(r'guid: (\w+)',x)[1] if name=='monsterModels' else tuple(round(float(k),6) for k in re.findall(r': ([-+.\deE]+)',x)))
    rooms[p.stem]=vals
assert rooms
print('rooms',len(rooms),'catalogs',{k:len(v) for k,v in bindings.items()})

def compact(value):
    return json.dumps(value,separators=(',',':'),ensure_ascii=False)
def check(i, ok, note):
    if not ok and note not in issues[i]:
        issues[i].append(note)
def raw_text(pointer):
    return pointer.read().m_Script.encode('utf8','surrogateescape')
def pixels(img):
    return struct.pack('<II',*img.size)+img.convert('RGBA').tobytes()

shaders={guid(p):p for p in (client/'Assets/Plugins/Spine').rglob('*.shader')}
shaderSource,shaderHash,shaderEnv=bundle(None)
shaderObjects={o.path_id:o for o in shaderEnv.objects if o.type.name=='Shader'}
probeInput=[]
fight=exported('FightModel')
for i,h in heroes.items():
    name=Path(h['FightModel'][0]).name
    assert h['Model']==[name+'/'+name+'_v'] and h['FightModel']==[name+'/'+name]
    source,sourcehash,env=bundle(name)
    base='assets/data/spines/'+name+'/'+name
    world,wp=decode(env,h['Model'][0])
    battle,bp=decode(env,h['FightModel'][0])
    c=env.container
    assert world['asset']==battle['asset']==c[base+'_skeletondata.asset'].path_id
    sd=c[base+'_skeletondata.asset'].read_typetree()
    atlas=c[base+'_atlas.asset'].read_typetree()
    mat=c[base+'_material.mat'].read_typetree()
    assert sd['atlasAssets'][0]['m_PathID']==c[base+'_atlas.asset'].path_id
    assert sd['skeletonJSON']['m_PathID']==c[base+'.skel.bytes'].path_id
    assert atlas['atlasFile']['m_PathID']==c[base+'.atlas.txt'].path_id
    assert atlas['materials'][0]['m_PathID']==c[base+'_material.mat'].path_id
    assert dict(mat['m_SavedProperties']['m_TexEnvs'])['_MainTex']['m_Texture']['m_PathID']==c[base+'.png'].path_id
    sourceShader=shaderObjects[mat['m_Shader']['m_PathID']]
    ext=c[base+'_material.mat'].deref().assets_file.externals[mat['m_Shader']['m_FileID']-1]
    assert ext.path.endswith('/'+sourceShader.assets_file.name)
    shaderName=sourceShader.read_typetree()['m_ParsedForm']['m_Name']
    game={k:v.get(i,'') for k,v in bindings.items()}
    layout=dict(nativeMeshScales=battle['scale'],nativeMeshPositions=battle['origin'],
                nativeMeshRotations=battle['rotation'],nativeMeshOrders=battle['layer'],
                textPoints=bp['Text'],buffPoints=bp['hit_2'],footPoints=bp['hit_1'],upPoints=bp['hit_3'])
    for page,g in game.items():
        check(i,g in paths and paths[g].parent.name==name,page+' missing or wrong GUID')
    roomGuids=set()
    checked=0
    for room,vals in rooms.items():
        g=vals[i].get('monsterModels')
        if g:roomGuids.add(g)
        check(i,g in paths and paths[g].parent.name==name,room+' missing or wrong GUID')
        mismatch=[k for k,x in layout.items() if vals[i].get(k)!=x]
        check(i,not mismatch,room+' '+','.join(mismatch))
        if not mismatch and g in paths and paths[g].parent.name==name:checked+=1
    sub={'.skel.bytes':raw_text(c[base+'.skel.bytes']),'.atlas.txt':raw_text(c[base+'.atlas.txt']).replace(b'\r\n',b'\n'),
         '.png':pixels(c[base+'.png'].read().image)}
    if i!=village['HeroID']:
        check(i,paths[game['Home']].parent.name==recruit[i]['Model'],'Town path')
    check(i,home[i]['skin']==world['skin'] and int(home[i]['flip'])==world['flip'][0],'Home initial pose')
    for g in sorted((set(game.values())|roomGuids)-{''}):
        p=paths[g]
        d=p.parent
        refs={'_skeletondata.asset':p,'_atlas.asset':d/'Atlas.asset','_material.mat':d/'Skeleton.mat'}
        refs.update({s:d/(name+s) for s in sub})
        shader=shaders[re.search(r'm_Shader: .*guid: (\w+)',read(refs['_material.mat']))[1]]
        refs['shader']=shader
        assert 'Shader "'+shaderName+'"' in read(shader)
        scale=float(field(read(p),'scale'))
        check(i,abs(scale-sd['scale'])<1e-7,'Spine scale')
        for parent,targets in [('_skeletondata.asset',['_atlas.asset','.skel.bytes']),('_atlas.asset',['_material.mat','.atlas.txt']),('_material.mat',['.png','shader'])]:
            for t in targets:
                check(i,'guid: '+guid(refs[t]) in read(refs[parent]),'unlinked '+t)
        for suffix,f in refs.items():
            same='native'
            if suffix in sub:
                dst=pixels(Image.open(f)) if suffix=='.png' else f.read_bytes().replace(b'\r\n',b'\n') if suffix=='.atlas.txt' else f.read_bytes()
                same='equal' if dst==sub[suffix] else 'different'
                check(i,same=='equal','content '+suffix+' '+g)
            locator=base+suffix if suffix!='shader' else ''
            key=guid(f)
            if key not in resources:
                resources[key]=dict(kind='spine'+suffix,key=f.name,heroes=set(),bundle=Path(source).name if locator else '',
                    source=source if locator else '',md5=Path(source).stem[-32:] if locator else '',sourceSHA256=sourcehash if locator else '',
                    locator=locator,pathId=c[locator].path_id if locator else '',payloadSHA256=sha(sub[suffix]) if suffix in sub else '',
                    asset=f.relative_to(ROOT).as_posix(),guid=key,sha256=digest(f),status=same,consumers=set())
            r=resources[key]
            if suffix=='shader':
                r.update(bundle=Path(shaderSource).name,source=shaderSource,md5=Path(shaderSource).stem[-32:],
                         sourceSHA256=shaderHash,locator=sourceShader.assets_file.name+'/'+shaderName,
                         pathId=sourceShader.path_id,status='shader-name-match')
            assert r['asset']==f.relative_to(ROOT).as_posix()
            r['heroes'].add(i)
            r['consumers'].update(k for k,v in game.items() if v==g)
            if g in roomGuids:r['consumers'].add('rooms')
    f=paths[game['UIFightPlayback']].parent
    probeInput.append(dict(id=i,skel=str(f/(name+'.skel.bytes')),atlas=str(f/(name+'.atlas.txt')),scale=float(field(read(f/'Skeleton.asset'),'scale'))))
    models.append(dict(heroId=i,name=h['Name'],model=h['Model'][0],fightModel=h['FightModel'][0],source=source,bundleSHA256=sourcehash,
                       sourceShader=compact(mat['m_Shader']),sourceWorld=compact(world),sourceBattle=compact(battle),
                       worldMounts=compact(wp),battleMounts=compact(bp),sourceScale=sd['scale'],homeBinding=compact(home[i]),
                       displayHeight=fight[i]['DisplayHeight'],facing='party +X / defender yaw 180',**game,
                       rooms=checked,roomGuids='|'.join(sorted(roomGuids))))
print('source identity checks',len(models),list(issues.items())[:2],flush=True)
output=subprocess.run(['pwsh.exe','-NoProfile','-NonInteractive','-Command',probe],input=compact(probeInput),encoding='utf8',cwd=ROOT,stdout=subprocess.PIPE,check=True)
measured={r['id']:r for r in json.loads(output.stdout)}
assert measured.keys()==heroes.keys()


maps,skills,play=original('herostarmaptoskilllist'),original('heroskill'),exported('FightPlay')
editorPath=client/'Library/GameCLI/HeroRollout/apply.json'
editor={x['id']:x for x in json.loads(editorPath.read_bytes())} if editorPath.exists() else {}
for m in models:
    i=m['heroId']
    r=measured[i]
    h=heroes[i]
    plays={h['AttackPlayId'],h['RebirthPlayId']}
    unvisited={s for row in maps[i]['StarMapToSkillList'].values() for s in row}
    visited=set()
    while unvisited:
        s=unvisited.pop()
        visited.add(s)
        plays.add(skills[s]['PlayId'])
        t=skills[s]['Target']
        if t['Type']['value']==20:
            unvisited.update(set(t['Ids'])-visited)
    actions=defaultdict(dict)
    for p in sorted(plays-{0}):
        row=play[p]
        assert len(row['AnimationClips'])==len(row['AnimationDurations'])
        for clip,t in zip(row['AnimationClips'],row['AnimationDurations']):
            actions[clip][p]=dict(seconds=t,hits=row['HitTimes'])
    names=[a['clip'] for a in r['clips']]
    assert len(names)==len(set(names))
    check(i,r['bounds'][3]>0 and abs(m['displayHeight']-r['bounds'][3]*json.loads(m['sourceBattle'])['scale'][1])<0.00001,'setup height')
    check(i,r['default']==json.loads(m['sourceBattle'])['skin'],'skin mismatch')
    consumers=defaultdict(set)
    for who,required in [('ActorShape',[home[i]['idle'],home[i]['walk']]),('UIHero',['idle']),('UIHeroReward',['idle']),('UIRecruitCall',['idle']),
                         ('BattleLaneView',['battle_idle','hit','evade','death','run','jump',*actions]),
                         ('BattleGatheringView',['run','jump','idle']),
                         ('ExploreEventDetailView',['walk','jump','death','collect','mining','fishing_1','fishing_2','fishing_3'])]:
        for clip in required:
            if clip:
                consumers[clip].add(who)
                check(i,clip in names,who+' missing '+clip)
    verified=False
    if i in editor:
        e=editor[i]
        verified=bool(sorted(e['actions'])==sorted(names) and e['cleared'] and e['events']==r['eventDefs']
                      and (client/e['asset']).parent.name==paths[m['UIFightPlayback']].parent.name)
        check(i,verified,'editor evidence mismatch')
    m.update(setupBounds=compact(r['bounds']),skins='|'.join(r['skins']),defaultSkin=r['default'],
             clips=len(names),eventDefs=compact(r['eventDefs']),editorReadback=verified,issues='|'.join(issues.get(i,[])))
    for a in r['clips']:
        clip=a['clip']
        animations.append(dict(heroId=i,model=h['FightModel'][0],clip=clip,seconds=a['duration'],
            events=compact(a['events']),fightPlay=compact(actions.get(clip,{})),
            consumers='|'.join(sorted(consumers[clip])) or '未定位直接调用',spineCpuSamples=5,
            editorReadback=verified,business='未逐动作实战'))
for r in resources.values():
    for col in ['heroes','consumers']:
        r[col]='|'.join(map(str,sorted(r[col])))
save('models.csv',models)
save('animations.csv',animations)
save('model-resources.csv',list(resources.values()))
report=dict(heroes=len(heroes),manifestSHA256=sha(manifest),spineRuntimeSHA256=digest(client/'Library/ScriptAssemblies/spine-csharp.dll'),
            bundles=len(set(m['source'] for m in models)),nativeAssets=len(resources),bindings={k:len(v) for k,v in bindings.items()},
            rooms=sorted(rooms),matchedRoomModels=sum(m['rooms'] for m in models),
            editorSHA256=digest(editorPath) if editor else None,editorMatches=sum(m['editorReadback'] for m in models),
            actions=len(animations),timelineEvents=sum(len(json.loads(a['events'])) for a in animations),
            eventDefinitions=sum(len(v['eventDefs']) for v in measured.values()),
            cpuSamples=5*len(animations),issues=issues)
(OUT/'model-validation.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(compact(report))
if issues:
    raise SystemExit('Unresolved model requirements. See model-validation.json')
