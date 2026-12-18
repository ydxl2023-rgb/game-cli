"""Reconcile original identities, native links, e2cs output and protected run evidence."""
from pathlib import Path
from collections import defaultdict, Counter
from functools import lru_cache
import csv, json, hashlib, re, os, struct
from PIL import Image, ImageChops

out = Path(__file__).resolve().parent
os.chdir(out.parents[1])
work = Path('client/Library/GameCLI/HeroRollout')
cont = work.parent/'Continuous'
data = Path('client/Assets/Data/Jsons/Excels')
read = lambda p: json.loads(Path(p).read_bytes())
rows = lambda p: list(csv.DictReader(open(p,encoding='utf-8-sig')))
join = lambda a:'|'.join(map(str,a))
@lru_cache(None)
def digest(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def write(name, items):
    with (out/name).open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,list(dict.fromkeys(k for row in items for k in row)))
        writer.writeheader()
        writer.writerows(items)
def dump(name,x):
    (out/name).write_text(json.dumps(x,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def cfg(name):
    return read(data/(name+'Config.bytes'))['data']
def guid(p):
    return re.search(r'^guid: (\w+)',Path(str(p)+'.meta').read_text(),re.M)[1]
def arr(s,k):
    return [v[4:] for v in re.search('^  '+k+r':\n((?:  - .*\n)+)',s,re.M)[1].splitlines()]
def keys(s,k):
    v=bytes.fromhex(re.search('^  '+k+r': (\w+)',s,re.M)[1])
    return list(struct.unpack('<'+'i'*(len(v)//4),v))

assert __debug__
orig=read('research/config-study/tables/tbhero.json')
ids=[r['ID'] for r in orig]
assert len(set(ids))==len(ids)==57
mods={int(r['heroId']):r for r in rows(out/'models.csv')}
modelcheck=read(out/'model-validation.json')
skillcheck=read(out/'skill-validation.json')
assert not skillcheck['errors'] and modelcheck['editorMatches']==len(ids)
assert len(rows(out/'models.csv'))==len(ids) and set(mods)==set(ids) and len(rows(out/'animations.csv'))==modelcheck['actions']
export={}
for p in data.glob('*.bytes'):
    if p.stem.startswith(('Hero','Fight','Recruit','BlacksmithHero','ExploreDispatchHero','Actor','Language')):
        q=work/'output/json'/p.name
        assert digest(p)==digest(q),p
        export[p.name]=digest(p)
assert len(export)==35
tables={k:cfg(k) for k in ['HeroGrowth','HeroResource','RecruitHero','BlacksmithHero','ExploreDispatchHero','FightModel']}
for name,table in tables.items():
    if name!='FightModel':
        assert set(map(int,table))==set(ids),name
pool={r['HeroID']:r for r in cfg('RecruitCallPool').values()}
assert len(pool)==len(cfg('RecruitCallPool'))==len(ids)
levels=list(cfg('RecruitCallLevel').values())
voices=read(out/'voices-verified.json')
assert len(voices['files'])==22 and len(voices['actors'])==57
assets={}
for p in ['model-resources.csv','skill-resources.csv']:
    for a in rows(out/p):
        if a.get('roles') in ('DieSound','FleeSound','ClickSound') and a['key'] in voices['files']:
            key=a['key']
            room=key in ('death','flee')
            a.update(asset='client/Assets/Data/Widgets/Battle/Sounds/'+key+'.wav',guid=voices['guid'][key],
                sha256=voices['files'][key],rooms=41 if room else 0,
                roomList=join(sorted(Path(room).stem for room in voices['rooms'])) if room else '',
                status='explicit flee only' if key=='flee' else 'hero death' if room else 'town click')
        if a['asset']:
            assert guid(a['asset'])==a['guid'] and digest(a['asset'])==a['sha256'],a['asset']
        key=a['guid'] or (a['kind'],a['key'])
        assert key not in assets,key
        assets[key]=a
bundles={r['bundle']:r for r in rows('tools/full-game-gap-audit/asset-bundles.csv')}
atlas=bundles['assets_data_ui_atlas_charactericon.bundle']
assert hashlib.md5(Path(atlas['path']).read_bytes()).hexdigest()==atlas['md5_1278']
def image(path):
    im=Image.open(path).convert('RGBA')
    sprite=read(path.with_suffix('.json'))['sprite']
    canvas=Image.new('RGBA',sprite['original_size'])
    canvas.alpha_composite(im,tuple(sprite['offset']))
    return canvas
def portrait(i,kind,folder,uri,path):
    src=Path('extracted-resources/fairygui/CharacterIcon')/folder/(uri.split('/')[-1]+'.png')
    p=Path('client')/path
    original=image(src)
    if p.name=='hero_head_20038_native.png':
        mask=image(Path('extracted-resources/fairygui/Common/images/hero_head_01.png'))
        original.putalpha(ImageChops.multiply(original.getchannel('A'),mask.getchannel('A')))
        original=original.crop((33,34,193,194))
    actual=Image.open(p).convert('RGBA')
    assert actual.size==original.size and actual.convert('RGBa').tobytes()==original.convert('RGBa').tobytes(),(i,p)
    a=dict(kind=kind,key=uri,heroes=str(i),bundle=atlas['bundle'],source=atlas['path'],md5=atlas['md5_1278'],
        sourceSHA256=digest(atlas['path']),locator=src.as_posix(),payloadSHA256=digest(src),asset=p.as_posix(),
        guid=guid(p),sha256=digest(p),status='visible pixels verified',size=join(actual.size),bounds=join(actual.getbbox()))
    assets[a['guid']]=a

widgets=Path('client/Assets/Data/Widgets')
deploy=(widgets/'Battle/UIBattleDeployment.prefab').read_text(encoding='utf8')
order=keys(deploy,'appearanceIds')
assert sorted(order)==sorted(ids)
dep={k:arr(deploy,k) for k in ('bodyPaths','halfPaths','cardFramePaths','nameBackingPaths')}
assert all(len(v)==len(ids) for v in dep.values())
entry=(widgets/'Battle/UIBattleEntry.prefab').read_text(encoding='utf8')
native={r['guid']:r['asset'] for r in assets.values() if r['guid']}
for i,v in zip(keys(entry,'heroIds'),arr(entry,'heroModels'),strict=True):
    assert native[re.search(r'guid: (\w+)',v)[1]].split('/')[-2]==mods[i]['fightModel'].split('/')[0]

history=defaultdict(list)
for id,scope in [(129,'070 升级部署'),(145,'070 医院旅店铁匠'),(152,'070 死亡与声音'),(157,'070 委托'),(146,'049 内存招募'),(158,'049 内存招募')]:
    history[id].append(scope)
details=defaultdict(list)
links=[]
runs={}
skills=defaultdict(list)
for row in rows(out/'skills.csv'):
    skills[int(row['heroId'])].append(row)
def lines(path):
    return [json.loads(x) for x in path.read_bytes().splitlines()] if path.exists() else []
for location in sorted(cont.glob('Hero*/**/restoration.json')):
    d=location.parent
    label=d.parent.name
    if label!='HeroCheckA' and not label.startswith('HeroBatch'):continue
    rec=read(location)
    assert rec['exactNamespace'] and rec['exactTyped'] and not rec['backupActive'] and not rec['recordingPids']
    assert not rec['editor']['isPlaying'] and not rec['editor']['isPaused']
    index=read(d/'recordings-000001/video-index.json')
    runs[label]=dict(path=d.as_posix(),restoration=digest(location),exact=True,errors=rec['errors'],
        console=read(d/'final-console.json')['totalCount'],clips=[dict(file=Path(c['video']).relative_to(d.resolve()).as_posix(),
        sha256=c['sha256'],pts=c['ptsSha256'],frames=c['frames']) for c in index['clips']])
    assert not rec['errors'] and runs[label]['console']==0
    for clip in index['clips']:
        assert digest(clip['video'])==clip['sha256']
    for transaction in lines(d/'transactions.jsonl'):
        assert digest(transaction['path'])==transaction['sha256']
    for event in index['events']:
        if event['label'] in ['dispatch','native','ready','checkpoint']:continue
        for seg in event['intervals']:
            links.append(dict(run=label,node=event['label'],clip=seg['clip'],start=seg['startPts'],end=seg['endPts']))
    for r in lines(d/'details.jsonl'):
        i=r['id']
        assert r['active'] and r['animation']=='idle' and r['visible']==1
        assert 'client/'+r['asset']==native[mods[i]['UIHero']]
        details[i].append(label)
        for c in index['clips']:
            if c['first']<=r['unix']<=c['last']:
                links.append(dict(run=label,node='detail',hero=i,clip=Path(c['video']).parents[1].name,
                    start=round(r['unix']-c['origin'],3),animation=r['animation'],instance=r['instance']))
p=Path(runs['HeroCheckA']['path'])/'checkpoints/00005.json'
battle=json.loads(read(p)['home.homeentity.village'])['lastFight']
assert battle['stageId']==106016
players={}
actions=[]
for lane in battle['formation']:
    party={m['instanceId']:m['ownedHeroId'] for m in lane['members']}
    for m in lane['members']:players[m['ownedHeroId']]=m['skillIds']
    for encounter in lane['encounters']:
        for turn in encounter['rounds']:
            for a in turn['actions']:
                if a['casterId'] not in party or not a['playId']:continue
                hero=party[a['casterId']]
                possible=[s['skillId'] or s['role'] for s in skills[hero] if s['playId']==str(a['playId']) and
                    (not s['skillId'] or int(s['skillId']) in players[hero] or s['parent'])]
                actions.append(dict(hero=hero,wave=encounter['waveId'],round=turn['number'],play=a['playId'],
                    skillCandidates=join(possible),clip=a['playback']['Clip'],evidence='HeroCheckA fixed-106016 战报，非逐帧签收'))
for a in actions:
    a.update(run='HeroCheckA',clipId='clip-000003',segment='fixed-106016',preciseHitPTS='未定位')
def village(run,n):
    return json.loads(read(Path(runs[run]['path'])/f'checkpoints/{n:05}.json')['home.homeentity.village'])
before,paid,restored=village('HeroBatch2Arena',1),village('HeroBatch2Arena',2),village('HeroBatch3',3)
assert [v['arena']['pending'] for v in (before,paid,restored)]==[0,8,0]
assert [v['items']['70041'] for v in (before,paid,restored)]==[10,9,9]
assert paid['arena']['records']==restored['arena']['records']
assert paid['arena']['attack']==[160,166]
draw=village('HeroBatch1Draw',3)
assert draw['recruit']['callResults']==village('HeroBatch1Draw',5)['recruit']['callResults']
receipt=read(next(Path(runs['HeroBatch1Draw']['path']).glob('*independent-call-ledger.json')))
assert receipt['hero']==129 and not receipt['new'] and receipt['fragments']==10
write('battle.csv',actions)
write('media.csv',links)
heroes=[]
for h in orig:
    i=h['ID']
    g,r,t,b,e,f=[table[str(i)] for table in tables.values()]
    assert all(g[k]==h[k] for k in ['ChipID','UnlockChip','TranslateChip','InitStar','MaxStar','StarGroup','LevelGroup','MaxLevel','GeneralFragment','Sort'])
    assert h['TradeType']['value']==b['Trade']==f['TradeType'] and g['Quality']==h['HeroQuality']['value']
    m=mods[i]
    assert m['model']==h['Model'][0] and m['fightModel']==h['FightModel'][0]
    if i!=cfg('VillageSetting')['1']['HeroID']:
        assert t['ActorID']==e['ActorID'] and t['Model']==h['Model'][0].split('/')[0]
        assert guid('client/'+t['SkeletonPath'])==m['Home']
    assert r['WorldReady'] and r['BattleReady']
    for kind,folder,dst in [('HeadIcon','HeroHead',b['HeadIconPath']),('BodyIcon','Hero',g['BodyPortrait']),
                            ('BodyIcon','Hero',b['BodyIconPath']),('HalfIcon','HeroGallery',g['Portrait'])]:
        portrait(i,kind,folder,h[kind],dst)
    if i==138:portrait(i,'HeadIcon','HeroHead',h['HeadIcon'],'Assets/Data/Widgets/Common/Icons/RawHead138.png')
    for k,v in dep.items():
        path=v[order.index(i)]
        assert Path('client',path).is_file()
        if k in ['bodyPaths','halfPaths']:
            kind='BodyIcon' if k=='bodyPaths' else 'HalfIcon'
            portrait(i,kind,'Hero' if kind=='BodyIcon' else 'HeroGallery',h[kind],path)
    pid=pool[i]['PoolID']
    minimum=min(l['ID'] for l in levels if pid in l['PoolIDs'] and l['Weights'][l['PoolIDs'].index(pid)]>0)
    heroes.append(dict(heroId=i,name=h['Name'],quality=h['HeroQuality']['name'],profession=h['TradeType']['name'],
        column=h['Column'],model=m['model'],fightModel=m['fightModel'],head=h['HeadIcon'],half=h['HalfIcon'],body=h['BodyIcon'],
        portrait=g['Portrait'],bodyPortrait=g['BodyPortrait'],headPath=b['HeadIconPath'],frame=b['HeadFramePath'],
        bodyPath=b['BodyIconPath'],chip=g['ChipID'],chipIcon=g['ChipIcon'],starGroup=g['StarGroup'],levelGroup=g['LevelGroup'],
        initStar=g['InitStar'],maxStar=g['MaxStar'],pool=pid,minCallLevel=minimum,weight=pool[i]['Probability'],
        arena='第8场参战' if i in paid['arena']['attack'] else '布阵及回放绑定',draw='重复转片' if i==receipt['hero'] else '本次未抽中',actor=e['ActorID'],homeGuid=m['Home'],detailGuid=m['UIHero'],fightGuid=m['UIFightPlayback'],worldReady=r['WorldReady'],
        battleReady=r['BattleReady'],source='原包核验',imported='原生',display='详情实载' if details[i] else '静态绑定',
        town='场景绑定',fight='106016 参战' if i in players else '房间绑定',clips=m['clips'],events=m['eventDefs'],
        attack=h['AttackPlayId'],sound=h['SoundID'],plays=join(sorted(set(s['playId'] for s in skills[i] if s['playId']))),
        skills='已绑定，战报有记录' if any(a['hero']==i for a in actions) else '已绑定，未逐技能实测',
        consumers='英雄详情|招募|主城|探索|部署|战斗|竞技场|圣印塔|旅店|医院|墓地|装备|领地',
        isolated='Unity Spine 通过' if m['editorReadback']=='True' else '未验',history=join(history[i]),detailRuns=join(details[i]),
        approval='品质3背景' if g['Quality']==3 else '',verdict='局部已验，整体验收未过',
        gap=('逃跑事件待接|' if h['SoundID']!=4 else '')+'动态未全验'+('|自制采矿待实机' if i==158 else ''),**{k:v[order.index(i)] for k,v in dep.items()}))
write('heroes.csv',heroes)
write('resources.csv',list(assets.values()))
summary=dict(heroes=len(heroes),uniqueIds=len(set(ids)),ready=sum(h['worldReady'] and h['battleReady'] for h in heroes),
    pools=dict(Counter(h['pool'] for h in heroes)),export=export,modelChecks=modelcheck,
    skills=skillcheck['counts'],roomPlays=skillcheck['roomPlays'],audio=dict(Counter(a['status'] for a in assets.values() if a['kind']=='audio')),additionalVoices=len(voices['files']),customMining=[158],
    resources=len(assets),nativeGUIDs=sum(bool(a['guid']) for a in assets.values()),details=len(details),
    detailsMissing=sorted(set(ids)-set(details)),battle=sorted(players),battleWon=battle['won'],reportActions=len(actions),
    arena=paid['arena']['attack'],draw=receipt,isolated=modelcheck['editorMatches'],fullyAccepted=0,notFullyAccepted=len(heroes),runs=runs)
dump('validation.json',summary)
template=(out/'overview.tpl').read_text(encoding='utf8')
(out/'index.html').write_text(template.replace('@@DATA@@',json.dumps(heroes,ensure_ascii=False).replace('</','<\\/')),encoding='utf8')
print({k:v for k,v in summary.items() if k not in ['export','runs','modelChecks']})
