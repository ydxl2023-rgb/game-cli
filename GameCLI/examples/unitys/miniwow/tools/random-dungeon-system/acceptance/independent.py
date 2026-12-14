"""Read-only audit for the supplied random dungeon snapshot. Emits JSON on stdout."""
from collections import Counter
from functools import cache
from hashlib import sha256
from pathlib import Path
import argparse
import json
import math
import os
import re
import struct
import subprocess
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / 'client'
REPO = ROOT.parents[2]
AUDIT = {'scope': 'static only; no Unity, native input, timing, visible playback or runtime signoff',
         'evidence': {}, 'errors': {}, 'incomplete': {}}
GROUP = ''
counts = Counter()


def check(actual, expected, owner):
    counts[GROUP] += 1
    if actual != expected:
        errors = AUDIT['errors'].setdefault(GROUP, {'count': 0, 'examples': []})
        errors['count'] += 1
        if len(errors['examples']) < 16:
            errors['examples'].append(dict(owner=owner, expected=expected, actual=actual))


def run(name, method, *args):
    global GROUP
    GROUP = name
    start = time.monotonic()
    try:
        AUDIT['evidence'][name] = method(*args)
    except Exception:
        AUDIT['incomplete'][name] = traceback.format_exc()
    AUDIT.setdefault('elapsedSeconds', {})[name] = round(time.monotonic() - start, 4)


def raw(name):
    return json.loads((ROOT / f'research/config-study/tables/tb{name}.json').read_bytes())


@cache
def indexed(name):
    return {r.get('ID', r.get('Id')): r for r in raw(name)}


@cache
def data(name):
    return {int(k): v for k, v in json.loads(
        (CLIENT / f'Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data'].items()}


def fields(name, key, **expected):
    row = data(name).get(key)
    if not row:
        check(False, True, [name, key, 'record'])
        return
    for field, value in expected.items():
        check(row.get(field, '<missing>'), value, [name, key, field])


def pairs(items):
    return [r['Id'] for r in items], [r['Num'] for r in items]


def region():
    settings = raw('global')[0]
    cost = settings['AdventureEventRefreshNeedItem']
    hours = [r['Hour'] for r in settings['AdventureRandomEventRefreshStage']]
    check(hours, [0, 8, 10, 12, 14, 16, 18, 20, 22], 'Beijing')
    check(settings['AdventureRandomEventRefreshNum'], settings['AdventureRandomEventShowNum'], 'capacity')
    fields('ExploreSearch', 1, TicketID=cost['Id'], Cost=cost['Num'], Hours=hours,
           Capacity=settings['AdventureRandomEventShowNum'], AliveSeconds=settings['AdventureRandomEventAliveTime'])
    check(len(data('ExploreArea')), 20, 'areas')
    check(len(data('ExploreLevel')), 193, 'levels')
    for a in raw('battlearea'):
        loc = a['RandomEventLocation']
        fields('ExploreArea', a['ID'], RandomX=[v['X'] for v in loc], RandomY=[v['Y'] for v in loc])
        check(len({(v['X'], v['Y']) for v in loc}) >= 3, True, ['slots', a['ID']])
    by_quality = Counter((r['AreaID'], r['Quality']) for r in data('ExploreRandomEvent').values())
    for level in raw('adventurerandomeventlevel'):
        fields('ExploreLevel', level['ID'], AreaID=level['AreaId'], Level=level['Level'],
               QualityWeights=[v['Num'] for v in level['Weight']])
        for q, weight in enumerate(level['Weight']):
            check(weight['Id'], q, ['quality order', level['ID']])
            if weight['Num']:
                check(by_quality[level['AreaId'], q] > 0, True, ['candidate', level['ID'], q])
    return {'areas': len(data('ExploreArea')), 'levels': len(data('ExploreLevel')), 'schedule': hours}


def event_battles():
    for e in raw('adventurerandomevent'):
        yield e, indexed('battle')[e['TypeEffect']['BattleId']]


def encounters():
    ids, models, groups, scenes, rules, items = set(), set(), set(), set(), set(), set()
    for e, b in event_battles():
        key = b['ID']
        ids.add(key)
        scenes.add(b['Scene'])
        cost = b['BattleGroupCost']
        materials = [i for i in b['RewardPreview'] if i['Num'] > 0 and indexed('item')[i['Id']]['ItemType']['name'] == 'Material']
        mids, weights = pairs(materials)
        items.update(mids)
        check(bool(materials), True, [key, 'pool'])
        rids, amounts = pairs(e['Reward'])
        fields('ExploreRandomEvent', e['ID'], BattleID=key, AreaID=e['AreaId'], Quality=e['Quality'],
               CostItemID=cost['Id'], CostAmount=cost['Num'], MaterialItemIDs=mids, MaterialWeights=weights,
               BonusDraws=b['BattleDrop']['Num'], DropID=b['BattleDrop']['DropID'],
               RewardItemIDs=rids, RewardAmounts=amounts)
        fields('BattleEntry', key, Mode=1, AreaID=e['AreaId'], RecommendPower=b['RecommendPower'])
        fields('FightSettlement', key, AreaID=e['AreaId'])
        fields('FightRule', key, WinsNeeded=2)
        check(Path(data('FightRule')[key]['RoomPath']).stem, b['Scene'], ['room', key])
        check(sorted(r['Lane'] for r in data('FightLane').values() if r['StageID']==key), [1,2,3], [key, 'lanes'])
        params = {}
        for kind in ('Normal', 'Elite'):
            group_ids = b[kind+'MonsterGroup']
            groups.update(group_ids)
            members = [r for g in group_ids for r in indexed('monstergroup')[g]['Monster']]
            params[kind+'Monsters'], params[kind+'Weights'] = pairs(members)
            models.update(params[kind+'Monsters'])
        check(len(b['WaveRule']), 5, [key, 'wave count'])
        for wave in b['WaveRule']:
            rules.add(wave['Rule']['name'])
            fields('FightWave', key*100+wave['Wave'], StageID=key, Wave=wave['Wave'],
                   MinCount=wave['Num']['Min'], MaxCount=wave['Num']['Max'], WaveRule=wave['Rule']['value'], **params)
    counts = [len(data('ExploreRandomEvent')),len(ids),len(groups),len(models),len(scenes),len(rules)]
    check(counts, [223,223,446,1561,23,3], 'closure')
    for item in items | {83009}:
        source = indexed('item')[item]
        fields('HomeBuildingItem', item, IconSource=source['Icon'], Quality=source['Quality']['value'])
        target = CLIENT / data('HomeBuildingItem')[item]['IconPath']
        frame = CLIENT / data('HomeBuildingItem')[item]['QualityFramePath']
        check(frame.is_file(),True,['quality frame',item])
        original = ROOT / 'extracted-resources/fairygui/CommonIcon' / ('material' if item != 83009 else '') / (source['Icon'].split('/')[-1]+'.png')
        check(target.is_file() and original.is_file() and target.read_bytes()==original.read_bytes(),True,['icon',item])
        meta = Path(str(target)+'.meta')
        check(meta.is_file() and 'textureType: 8' in meta.read_text(),True,['sprite',item])
    return dict(counts=counts, materialCount=len(items), waveRules=sorted(rules))


def members(b):
    return [r['Id'] for key in b['NormalMonsterGroup'] + b['EliteMonsterGroup']
            for r in indexed('monstergroup')[key]['Monster']]


def playback():
    models = {i for _, b in event_battles() for i in members(b)}
    attacks = set()
    for model in sorted(models):
        m = indexed('monster')[model]
        attacks.add(m['AttackPlayId'])
        stats = {r['AttributeID']:r['Min'] for r in m['BaseAttributeRange']}
        fields('FightModel', model, AttackPlayID=m['AttackPlayId'], Level=m['MonsterLevel'], Gold=m['Gold'],
               IsElite=m['MonsterQuality']['name']=='Elite', IsBoss=m['MonsterQuality']['name']=='Boss',
               EnemyAttack=stats[4100], EnemyHealth=stats[4101], EnemyArmor=stats[4107], Column=m['Column'])
        check(m['Skill'], [], ['new skill requires effect, target and buff review',model])
        fields('FightModelSkill', model, SkillIDs=m['Skill'], InitialBuffIDs=[])
    bullets = Counter()
    for k in sorted(attacks):
        play = indexed('skillplay')[k]
        fields('FightPlay', k, AnimationClips=[a['Name'] for a in play['Animations']],
               CastParticleKeys=[p['Name'] for p in play['Particles']], SoundKeys=[s['Name'] for s in play['Sounds']],
               Projectile=int(play['FireBullet']))
        dst = data('FightPlay')[k]
        for field, values in [('AnimationDurations',[a['Time'] for a in play['Animations']]),
                              ('CastDelays',[v['Delay'] for v in play['Particles']]),('HitTimes',play['HitTimes'])]:
            actual = dst[field] or []
            check(len(actual)==len(values) and all(math.isclose(a,b,abs_tol=1e-5) for a,b in zip(actual,values)), True, ['play',k,field])
        if play['FireBullet']:
            bullets[play['BulletParam']['$type']] += 1
            fields('FightProjectile',k,HitPoint=play['HitPoint']['value'],HitPosition=play['HitPosition']['value'])
    return dict(models=len(models), attacks=len(attacks), bulletTypes=bullets, monsterSkills=sum(bool(indexed('monster')[k]['Skill']) for k in models))


def task_sources():
    chapters = {key for r in raw('chaptertask') for key in r['TaskId']}
    target = {'AssembleRandomBossTimes':17,'TaxTime':4,'AssembleAreaQualityRandomBoss':4,'CumulativeExpeditionRefreshTimes':1}
    found = {}
    for r in raw('task'):
        t = r['FinishConditionType']
        if t['name'] not in target or r['TaskID'] not in chapters:
            continue
        params = r['FinishConditionValues']
        fields('Task', r['TaskID'], SourceConditionType=t['value'], FinishValue=r['FinishValue'],
               Param1=params.get('Param1',0), Param2=params.get('Param2',0))
        found[r['TaskID']] = t['name']
    check(dict(Counter(found.values())),target,'mainline tasks')
    for row in raw('guildlevel'):
        fields('HomeSettlement',row['ID'],Tax=row['Tax'])
    return dict(taskIDs=found,taxRates=len(raw('guildlevel')))


def array(text, name, width=4):
    match = re.search(r'^  '+name+r':([^\n]*)\n((?:  - [^\n]*\n)*)',text,re.M)
    if not match:
        raise ValueError('Missing serialized array '+name)
    scalar, rows = match.groups()
    if rows:
        return [r[4:] for r in rows.splitlines()]
    if scalar.strip() == '[]':
        return []
    blob = bytes.fromhex(scalar.strip())
    return list(blob) if width == 1 else [i[0] for i in struct.iter_unpack('<i',blob)]


def guid(path):
    return re.search(r'^guid: (\w+)',Path(str(path)+'.meta').read_text(),re.M).group(1)


def assets():
    hud = (CLIENT/'Assets/Data/Widgets/Battle/UIFight.prefab').read_text()
    entry = (CLIENT/'Assets/Data/Widgets/Battle/UIBattleEntry.prefab').read_text()
    paths, refs = array(hud,'roomPaths'),array(hud,'stageRooms')
    roster = {key for key,row in data('HeroResource').items() if row['BattleReady'] and row['WorldReady']}
    for k in roster:
        hero = data('BlacksmithHero')[k]
        check(all((CLIENT / hero[field]).is_file() for field in ('HeadIconPath','HeadFramePath')),
              True,[k,'settlement portrait'])
        village = data('VillageSetting')[1]
        actor = village if k==village['HeroID'] else data('RecruitHero')[k]
        check(actor['ActorID']>0,True,[k,'tax delivery actor'])
    check(sorted(roster-set(array(hud,'heroIds'))),[], 'HUD hero IDs')
    check(sorted(roster-set(array(entry,'heroIds'))),[], 'entry hero IDs')
    check(len(array(entry,'heroIds')),len(array(entry,'heroModels')), 'hero model refs')
    comps=entry.split('--- !u!')
    cells=[c for c in comps if '\n  eventIcons:' in c and '\n  qualityMarkers:' in c]
    panels=[c for c in comps if '\n  markers:' in c and '\n  beams:' in c]
    check(len(cells),3,'map slots')
    check(len(panels),1,'search components')
    for c in panels:
        for field in ('icons','motion','markers','beams'):
            check(len(array(c,field)),3,['preview',field])
    for i,c in enumerate(cells + panels):
        is_cell=i<len(cells)
        keys=array(c,'iconPaths' if is_cell else 'paths')
        icons=array(c,'eventIcons' if is_cell else 'sprites')
        check(len(keys),len(icons),['icon catalog',i])
        check(len(array(c,'qualityMarkers' if is_cell else 'qualities'))>=5,True,['quality catalog',i])
        for path in sorted({a['IconPath'] for a in data('ExploreRandomEvent').values()}):
            check(path in keys and guid(CLIENT/path) in icons[keys.index(path)], True,['event icon',i,path])
    check(len(paths),len(refs),'HUD room refs')
    stages, previews = array(entry,'previewStageIds'),array(entry,'qualityPreviews')
    check(len(stages),len(previews),'preview refs')
    installed = []
    for event, b in event_battles():
        if not data('ExploreRandomEvent')[event['ID']]['ConsumerAvailable']:
            continue
        stage = b['ID']
        installed.append(stage)
        check(stage in stages,True,[stage,'preview stage'])
        if stage in stages:
            obj = re.search(r'fileID: (-?\d+)',previews[stages.index(stage)])
            check(bool(obj) and f'--- !u!1 &{obj[1]}\n' in entry,True,[stage,'preview object'])
        room = data('FightRule')[stage]['RoomPath']
        check(room in paths and (CLIENT / room).is_file(),True,[stage,'room'])
        if room not in paths or not (CLIENT / room).is_file():
            continue
        check(guid(CLIENT/room) in refs[paths.index(room)],True,[stage,'room reference'])
        text = (CLIENT/room).read_text()
        keys = array(text,'sourceEffectKeys')
        effects = {k:array(text,k) for k in ('sourceCastEffects','sourceHitEffects','sourceProjectileEffects')}
        for name, values in effects.items():
            check(len(values),len(keys),[stage,name,'length'])
        for play_id in {indexed('monster')[j]['AttackPlayId'] for j in members(b)}:
            play = indexed('skillplay')[play_id]
            targets = (play['Particles'], (play['HitParticle'] or {}).get('Name'), (play['BulletParam'] or {}).get('Particle'))
            for ref,expected in zip(effects,targets):
                if expected:
                    check(play_id in keys and 'guid:' in effects[ref][keys.index(play_id)], True, [stage,play_id,ref])
        ids = array(text,'monsterIds')
        models = array(text,'monsterModels')
        check(len(ids),len(models),[stage,'models'])
        for key,fields_ in [('textModelIds',['textPoints','buffPoints','upPoints','footPoints']),
                            ('nativeModelIds',['nativeMeshPositions','nativeMeshScales','nativeMeshRotations',
                                               'nativeMeshOrders','legacyColumns','legacyElites','legacyBosses'])]:
            indices = array(text,key)
            check(sorted(roster-set(indices)),[],[stage,key,'hero mounts'])
            check(len(indices),len(set(indices)),[stage,key,'uniqueness'])
            check(sorted(set(members(b))-set(indices)),[],[stage,key,'missing'])
            for field in fields_:
                field_values = array(text,field,1 if field in ('legacyElites','legacyBosses') else 4)
                check(len(field_values),len(indices),[stage,key,field])
        for monster in members(b):
            if monster not in ids:
                check(False,True,[stage,monster,'visible model'])
                continue
            asset = models[ids.index(monster)]
            expected = indexed('monster')[monster]['Model'][0].split('/')[0]
            paths_ = list((CLIENT/'Assets/Data').glob('**/'+expected+'/Skeleton.asset'))
            check(any(guid(path) in asset for path in paths_),True,[stage,monster,expected,'binding'])
            check(data('FightModel')[monster]['DisplayHeight']>0,True,[stage,monster,'height'])
    check({201001,201002,201003}<=set(installed),True,'first region')
    check(any(indexed('battle')[k]['AreaId']!=1 for k in installed),True,'second region')
    return dict(enabled=installed)


def code(output):
    binary = REPO / 'clis/code-verify/bin/Release/net8.0/CodeVerify.dll'
    if binary.with_name('rules.json').read_bytes() != (REPO/'clis/code-verify/rules.json').read_bytes():
        raise ValueError('Verifier rules have changed.')
    files = [{'path':p.relative_to(CLIENT).as_posix(),'content':p.read_text(encoding='utf-8-sig')}
             for p in sorted((CLIENT/'Assets/Scripts').rglob('*.cs')) if 'Config' not in p.parts]
    results = {}
    for mode in [None,'architecture','naming']:
        if mode=='naming':
            files = [{'path':p.relative_to(CLIENT).as_posix(),'content':p.read_text(encoding='utf-8-sig')}
                     for p in (CLIENT/'Assets').rglob('*') if p.suffix in {'.cs','.shader'}]
        name = mode or 'code'
        proc = subprocess.run(['dotnet',str(binary)], input=json.dumps(dict(files=files,mode=mode)),
            timeout=120, env=dict(os.environ,DOTNET_ROLL_FORWARD='Major'),capture_output=True,text=True,encoding='utf8')
        (output/(name+'.json')).write_text(proc.stdout,encoding='utf8')
        (output/(name+'.stderr')).write_text(proc.stderr,encoding='utf8')
        proc.check_returncode()
        issues = json.loads(proc.stdout)['issues']
        results[name]=dict(files=len(files),severity=Counter(i['severity'] for i in issues))
        check([i for i in issues if i['severity']=='error'],[],name)
    return {'toolSha256':sha256(binary.read_bytes()).hexdigest(),'results':results}


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--candidate',required=True)
    args=parser.parse_args()
    if not re.fullmatch('[a-zA-Z0-9_-]+',args.candidate):
        parser.error('invalid candidate')
    out=CLIENT/'Library/GameCLI/RandomDungeon/independent'/args.candidate
    out.mkdir(parents=True,exist_ok=False)
    for method in (region,encounters,playback,task_sources,assets):
        run(method.__name__,method)
    run('code',code,out)
    AUDIT['checks']=counts
    AUDIT['candidate']=args.candidate
    (out/'source-audit.json').write_text(json.dumps(AUDIT,ensure_ascii=False,indent=2),encoding='utf8')
    print(json.dumps(AUDIT,ensure_ascii=False))
    raise SystemExit(int(bool(AUDIT['errors'] or AUDIT['incomplete'])))

