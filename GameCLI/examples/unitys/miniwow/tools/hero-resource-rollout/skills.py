"""MW-071. Read source, workbooks and serialized native bindings. No Unity or save writes."""
import csv
import imageio_ffmpeg
import wave
import hashlib
import json
import math
import re
import subprocess
import sys
from collections import defaultdict, Counter
from pathlib import Path

import openpyxl
import UnityPy

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path[:0] = [str(ROOT/'tools'/d) for d in ['hero-system', 'hero-system/completion', 'random-dungeon-system']]
from build_battle_growth import skill, effect, buff
from study_mechanism_types import buff_refs
from prepare_playback_config import exported, play_fields, new_play, projectile
from verify_area2 import keys, lines, guid, digest, client

assert __debug__
errors = []
used = defaultdict(set)
hashes = {}
resources = defaultdict(lambda: defaultdict(set))
rows = []
audio_gaps = defaultdict(set)

def source(name):
    path = ROOT/f'research/config-study/tables/tb{name}.json'
    hashes[path.name] = digest(path)
    data = json.loads(path.read_bytes())
    index = {r.get('ID',r.get('Id')):r for r in data}
    assert len(data) == len(index), name
    return index

def write(name, data):
    with (OUT/name).open('w', newline='', encoding='utf-8-sig') as f:
        w = csv.DictWriter(f, list(data[0]))
        w.writeheader()
        w.writerows(data)

def join(values):
    return '|'.join(map(str, values))

def check(ok,*details):
    if not ok:
        errors.append(details)

def same(a,b):
    if isinstance(b,list):
        if isinstance(a,str):
            a = a.strip('{}').split(',') if a.strip('{}') else []
        return len(a or [])==len(b) and all(same(x,y) for x,y in zip(a or [],b))
    if isinstance(b,str):
        return str(a or '')==b
    if isinstance(b,(int,float)):
        return math.isclose(float(a or 0),b,rel_tol=1e-6,abs_tol=1e-6)
    return a==b

def compare(table,k,values):
    used[table].add(k)
    row = config[table][k]
    for field, value in values.items():
        check(same(value,row[field]),table,k,field,value,row[field])

def use(kind,name,role,hero,play=None):
    if not name:
        return
    refs = resources[kind,name]
    refs['hero'].add(hero)
    refs['role'].add(role)
    if play:
        refs['play'].add(play)

H,M,S,E,B,P,BP,BS,A = map(source, 'hero herostarmaptoskilllist heroskill heroskilleffect heroskillbuff skillplay buffplay buffshow herosound'.split())
assert len(H)==57 and H.keys()==M.keys()
tables = 'HeroSkillMap HeroAbility FightModel FightModelSkill FightPlay FightSkill FightSkillEffect FightBuff FightBuffPlay FightBuffShow FightProjectile'.split()
config = {n:exported(n) for n in tables}
for n in tables:
    path = client/f'Assets/Data/Jsons/Excels/{n}Config.bytes'
    hashes[path.name] = digest(path)
    assert len(re.findall(rb'"ID"\s*:',path.read_bytes()))==len(config[n]),n
direct = set()
for h,hero in H.items():
    mapping = M[h]['StarMapToSkillList']
    learned = mapping[str(hero['InitStar'])]
    active, = [s for s in learned if S[s]['SkillType']['value']==1]
    compare('FightModel',h,dict(ID=h,AttackPlayID=hero['AttackPlayId'],RebirthPlayID=hero['RebirthPlayId'],
        SkillID=active, SkillPlayID=S[active]['PlayId'], SkillRounds=S[active]['CD'],InitialSkillRound=S[active]['InitCD']))
    compare('FightModelSkill',h,dict(SkillIDs=learned, BasicSkillID=0, InitialBuffIDs=[]))
    profile = A[hero['SoundID']]
    for field, names in profile.items():
        if field.endswith('Sound'):
            for name in names:
                use('audio',name,field,h)
                if field in ('DieSound','FleeSound','ClickSound'):
                    audio_gaps[field].add(name)
    origins = defaultdict(list)
    for star, selected in mapping.items():
        compare('HeroSkillMap',h*1000+int(star),dict(HeroID=h,Star=int(star),Skills=selected))
        for slot,s in enumerate(selected):
            direct.add(s)
            origins[s,0].append(int(star))
            compare('HeroAbility',s,dict(Slot=slot,Level=S[s]['Level'],Order=S[s]['Order'],Quality=S[s]['Quality']['value']))
            icon = config['HeroAbility'][s]['Icon']
            check(Path(icon).stem==Path(S[s]['Icon']).name,'icon',s,icon,S[s]['Icon'])
            use('skillIcon',icon,'HeroAbility',h)
    pending = list(origins)
    while pending:
        s,parent = pending.pop()
        target = S[s]['Target']
        if target['Type']['value']==20:
            for child in target['Ids']:
                if (child,s) not in origins:
                    pending.append((child,s))
                origins[child,s].extend(origins[s,parent])
    actions = [('Attack',0,0,[],hero['AttackPlayId'])]
    if hero['RebirthPlayId']:
        actions.append(('Rebirth',0,0,[],hero['RebirthPlayId']))
    actions.extend((S[s]['SkillType']['name'],s,parent,stars,S[s]['PlayId']) for (s,parent),stars in origins.items())
    for role,s,parent,stars,p in actions:
        info = S.get(s,{})
        effects = info.get('Effects',[])
        states = set()
        pending = [E[e] for e in effects]
        while pending:
            for b in buff_refs(pending.pop()):
                if b not in states:
                    states.add(b)
                    pending.append(B[b])
        for n,refs in [('FightSkill',[s] if s else []),('FightSkillEffect',effects),('FightBuff',states)]:
            used[n].update(refs)
        plays = sorted({B[b]['PlayId'] for b in states}-{0})
        shows = sorted({B[b]['ShowId'] for b in states}-{0})
        for i in plays:
            r = BP[i]
            compare('FightBuffPlay',i,dict(Particle=r['Particle'], Point=r['Point']['value'],PlayType=r['Type']['value'],
                Delay=r['Delay'],**{'Offset'+a:(r['Offset'] or {}).get(a,0) for a in 'XYZ'}))
            use('particle',r['Particle'],'Buff',h,i)
        for i in shows:
            r = BS[i]
            compare('FightBuffShow',i,{f:r[f] for f in ['Color','Size','ShowSort','ShowStack']})
            icon = config['FightBuffShow'][i]['IconPath']
            check(Path(icon).stem==Path(r['Icon']).name,'BuffIcon',i,icon,r['Icon'])
            use('buffIcon',icon,'FightBuffShow',h,i)
        play = P.get(p,{})
        bullet = play.get('BulletParam') or {}
        hit = (play.get('HitParticle') or {}).get('Name','')
        if p:
            fields = new_play(play,config['FightSkill'])
            for f in ['CastDelay','NameTextID']:
                fields.pop(f)
            compare('FightPlay',p,dict(**fields,**play_fields(play)))
            if bullet:
                compare('FightProjectile',p,projectile(play))
            use('particle',hit,'Hit',h,p)
            use('particle',bullet.get('Particle'),'Bullet',h,p)
            for a in play['Particles']:
                use('particle',a['Name'],'Cast',h,p)
            for a in play['Sounds']:
                use('audio',a['Name'],'Timeline',h,p)
        rows.append(dict(heroId=h,fightModel=join(hero['FightModel']),role=role,skillId=s or '',parent=parent or '',
            stars=join(sorted(set(stars))),name=info.get('Name',''),level=info.get('Level',''),nextSkill=info.get('NextLevelId',''),
            target=info['Target']['Type']['name'] if s else '',effects=join(effects),effectTypes=join(E[e]['EffectType']['name'] for e in effects),
            buffs=join(sorted(states)),buffPlays=join(plays),buffParticles=join(BP[b]['Particle'] for b in plays),buffShows=join(shows),
            playId=p or '',clips=join(a['Name'] for a in play.get('Animations',[])),hits=join(play.get('HitTimes',[])),
            cast=join(a['Name'] for a in play.get('Particles',[])),hit=hit,bullet=bullet.get('Particle',''),
            timeline=json.dumps(play.get('Sounds',[]),separators=(',',':')),soundID=profile['ID'],
            runtime='未逐技能验收'))
for name in tables:
    assert used[name] <= config[name].keys()
language = json.loads((client/'Assets/Data/Jsons/Excels/LanguageConfig.bytes').read_bytes())['data']
for file in ['Hero','Fight']:
    path = ROOT/f'config/prop{file}.xlsx'
    hashes[path.name] = digest(path)
    w = openpyxl.load_workbook(path,read_only=True,data_only=True)
    for n in tables:
        if not n.startswith(file):
            continue
        it = iter(w[n].values)
        next(it)
        header = next(it)
        next(it)
        seen = set()
        for row in it:
            k = row[0]
            if k not in used[n]:
                continue
            check(k not in seen,'duplicate',n,k)
            seen.add(k)
            values = dict(zip(header,row))
            if n=='HeroAbility':
                for f in ['Name','Description']:
                    check(values.pop(f)==language[config[n][k][f]], 'Language', k, f)
            compare(n,k,values)
            expected = {'FightSkill':lambda:skill(S[k],row[11]),'FightSkillEffect':lambda:effect(E[k]),'FightBuff':lambda:buff(B[k])}
            if n in expected:
                compare(n,k,dict(zip(header,expected[n](),strict=True)))
        assert seen==used[n], n
    w.close()
print({k:len(v) for k,v in used.items()},len(errors),errors[:6])


room_script = guid(client/'Assets/Scripts/Systems/Battle/BattleLaneEffects.cs')
rooms = sorted(subprocess.check_output(['rg','-l',room_script,'Assets','-g','*.prefab','-g','*.unity'],cwd=client).decode().replace(chr(92),'/').splitlines())
assert len(rooms)==41
assets = client/'Assets/Data'
bindings = defaultdict(lambda:defaultdict(set))

def bind(kind,name,line):
    if not name:
        check('fileID: 0' in line,room,'unexpected FX',line)
        return
    match = re.search('guid: (\\w+)',line)
    check(bool(match),room,kind,name,line)
    if match:
        bindings[kind,name][match[1]].add(room)

for room in rooms:
    raw, = [section for section in (client/room).read_text(encoding='utf8').split('--- !u!') if room_script in section]
    ids = keys(raw,'sourceEffectKeys')
    casts,hits,bullets = [lines(raw,n) for n in ['sourceCastEffects','sourceHitEffects','sourceProjectileEffects']]
    assert len(ids)==len(casts)==len(hits)==len(bullets)
    for p in used['FightPlay']:
        if p not in ids:
            errors.append((room,'missing play',p))
            continue
        i = ids.index(p)
        play = P[p]
        bind('particle', play['Particles'][0]['Name'] if play['Particles'] else None, casts[i])
        bind('particle', (play['HitParticle'] or {}).get('Name'), hits[i])
        bind('particle', (play['BulletParam'] or {}).get('Particle'), bullets[i])
    for ks,vs,role in [('sourceParticleKeys','sourceParticlePrefabs','Cast'), ('buffParticleKeys','buffParticlePrefabs','Buff'),('soundKeys','soundClips','Timeline')]:
        names = [x[4:].strip('"') for x in lines(raw,ks)]
        links = lines(raw,vs)
        assert len(names)==len(links)==len(set(names))
        for (kind,name), refs in resources.items():
            if role in refs['role'] and name not in names:
                errors.append((room,'missing',role,name))
            elif role in refs['role']:
                bind(kind,name,links[names.index(name)])
    assert '  reactionVolume: 0.5\n' in raw and re.search(r'battleAudio: {fileID: -?[1-9]',raw)
    for field,role in [('blockSounds','Block'),('criticalSounds','Crit'),('missSounds','Evade'),('missSounds','Miss')]:
        names, = {tuple(A[h['SoundID']][role+'Sound']) for h in H.values()}
        assert all(A[h['SoundID']][role+'Volume']==0.5 for h in H.values())
        for name,line in zip(names,lines(raw,field),strict=True):
            bind('audio',name,line)

with (ROOT/'tools/full-game-gap-audit/asset-bundles.csv').open(encoding='utf-8-sig') as f:
    packages = {r['bundle']:r for r in csv.DictReader(f)}
cache = {}
def package(name):
    if name not in cache:
        r = packages[name]
        path = ROOT/r['path']
        data = path.read_bytes()
        assert hashlib.md5(data).hexdigest()==r['md5_1278']
        env = UnityPy.load(data)
        cache[name] = (r,hashlib.sha256(data).hexdigest(),[key for o in env.objects if o.type.name=='AssetBundle' for key,_ in o.read().m_Container])
    return cache[name]

media = []
for (kind,name),refs in sorted(resources.items()):
    if kind=='particle':
        bundle = 'assets_data_effects_prefabs_'+name.lower().replace('/','_').replace(' ','_')+'.bundle'
        paths = [assets/d/(Path(name).name+'.prefab') for d in ['Scenes/FirstBattle/Effects','Widgets/Battle/RecoveredSkills']]
    elif kind=='audio':
        bundle = 'assets_data_audios_sound.bundle'
        paths = [assets/'Widgets/Battle/Sounds'/(name+'.wav')]
    else:
        bundle = 'assets_data_ui_atlas_'+kind.lower()+'.bundle'
        paths = [client/name]
    r,sha,container = package(bundle)
    if kind=='particle':
        locator = 'assets/data/effects/prefabs/'+name.lower()+'.prefab'
        check(locator in container,'package',bundle,locator)
    elif kind=='audio':
        locator = join(k for k in container if Path(k).stem.lower()==name.lower())
        check(bool(locator),'audio',name)
    else:
        locator = 'ui://'+kind[0].upper()+kind[1:]+'/'+Path(name).stem
    bound = bindings[kind,name]
    matches = {guid(p):p for p in paths if p.is_file()}
    check(bound.keys()<=matches.keys(),kind,name,'unexpected GUID',sorted(bound.keys()-matches.keys()))
    if kind.endswith('Icon'):
        assert matches,name
    if not bound and not kind.endswith('Icon'):
        check(refs['role'] <= {'AttackSound','ClickSound','DieSound','FleeSound'}, 'unbound',name)
    for g in sorted(bound or matches or ['']):
        path = matches.get(g)
        status = ('room' if bound else 'config' if kind.endswith('Icon') else
                  'no-trigger-evidence' if refs['role']=={'AttackSound'} else 'missing-dispatch')
        media.append(dict(kind=kind,key=name,roles=join(sorted(refs['role'])),heroes=join(sorted(refs['hero'])),playOrBuffPlay=join(sorted(refs['play'])),
            bundle=bundle,source=r['path'],md5=r['md5_1278'],sourceSHA256=sha,locator=locator,
            asset=path.relative_to(ROOT).as_posix() if path else '',guid=g,sha256=digest(path) if path else '',
            rooms=len(bound.get(g,[])),roomList=join(sorted(Path(rm).stem for rm in bound.get(g,[]))),status=status))
audio = {}
sound = packages['assets_data_audios_sound.bundle']
for obj in UnityPy.load(str(ROOT/sound['path'])).objects:
    if obj.type.name!='AudioClip':
        continue
    clip = obj.read()
    key = clip.m_Name
    if ('audio',key) not in resources:
        continue
    encoded, = clip.samples.values()
    audio[key] = dict(encodedSHA256=hashlib.sha256(encoded).hexdigest())
    if not bindings['audio',key]:
        continue
    raw = subprocess.check_output([imageio_ffmpeg.get_ffmpeg_exe(),'-loglevel','error','-i','pipe:0','-f','s16le','pipe:1'],input=encoded)
    with wave.open(str(assets/'Widgets/Battle/Sounds'/(key+'.wav'))) as stream:
        pcm = stream.readframes(stream.getnframes())
        extra = pcm[len(raw):]
        check(pcm.startswith(raw) and (not extra or key=='A_Sfx_Tree_Impact_01' and extra==bytes(2)), 'PCM',key)
        audio[key].update(decodedSHA256=hashlib.sha256(raw).hexdigest(),pcmSHA256=hashlib.sha256(pcm).hexdigest(),
                          trailingZeroBytes=len(extra),rate=stream.getframerate(),channels=stream.getnchannels())
assert set(audio)=={name for kind,name in resources if kind=='audio'}
groups = {}
records = {}
labels = iter(['skillType','skillTrigger','target','effect','buffEffect','buffTrigger','buffCondition','buffFinish','buffAdd','buffState'])
for table,source_rows,fields in [('FightSkill',S,['SkillType','Trigger.Type','Target.Type']),
                                 ('FightSkillEffect',E,['EffectType']),
                                 ('FightBuff',B,['EffectType','TriggerType.Type','TriggerType.Condition','Finish.Type','AddType','Buffstate'])]:
    for field in fields:
        label = next(labels)
        values = set()
        for k in used[table]:
            v = source_rows[k]
            for key in field.split('.'):
                v = v[key]
            value = (v or {}).get('value',0)
            values.add(value)
            records.setdefault((label,value),set()).add(k)
        groups[table+'.'+field]=sorted(values)
for k in used['FightBuff']:
    attr = (B[k]['Effect'] or {}).get('Id')
    if B[k]['EffectType']['name'] in {'AttributeChange','BeAttackedByBuffOwnerAttrChange','AttackBuffOwnerAttrChange','AttrAuras','DynamicStackBonus'}:
        records.setdefault(('modifierAttribute',attr['value']),set()).add(k)
groups['modifierAttribute'] = sorted(k for group,k in records if group=='modifierAttribute')
history = json.loads((ROOT/'tools/hero-system/completion/MECHANISM-COVERAGE-TOTAL06.json').read_bytes())
prior = {(r['group'],int(r['originalType'].split(':')[0])):set(r['originalIds']) for r in history['types']}
check(records.keys()==prior.keys(),'type mismatch')
for k in prior:
    check(prior[k]==records[k],'type members',k)
write('skills.csv',rows)
write('skill-resources.csv',media)
report = dict(scope='source + workbook + exported JSON + room references only',counts={n:len(v) for n,v in used.items()},
    direct=len(direct),delegated=len(used['FightSkill']-direct),mechanismTypes=sum(map(len,groups.values())),groups=groups,
    rooms=rooms,roomPlays=len(rooms)*len(used['FightPlay']),resourceKeys=Counter(k for k,name in resources),bindings=Counter(x['status'] for x in media),
    verifiedBundles=len(cache),audio=audio,audioDispatchGaps={k:sorted(v) for k,v in audio_gaps.items()},errors=errors,hashes=hashes)
(OUT/'skill-validation.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(report['mechanismTypes'],report['resourceKeys'],report['bindings'],len(errors),errors[:5])
assert not errors
