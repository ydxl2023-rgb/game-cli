"""Read-only MW-073 source, exported Excel and serialized reference audit.

Run with the product Python environment. Only writes the adjacent audit reports.
Exit 1 for inconsistencies, 2 for outstanding coverage, 0 for complete static coverage.
"""
import csv
import hashlib
import json
import math
import re
import struct
import sys
from collections import Counter, defaultdict
from functools import cache
from pathlib import Path

import openpyxl

out = Path(__file__).resolve().parent
root = out.parents[1]
sys.path[:0] = [str(root / 'tools' / x) for x in ('hero-system/completion', 'random-dungeon-system')]
from prepare_playback_config import monster_speed, play_fields, projectile
from verify_area2 import client, read, guid, lines, keys

data = client / 'Assets/Data'
issues = []
hashes = {}
counts = {}
unverified = 'not tested by static audit'


def source_bytes(path):
    raw = path.read_bytes()
    hashes[path.relative_to(root).as_posix()] = hashlib.sha256(raw).hexdigest()
    return raw


def expect(condition, label):
    if not condition:
        issues.append(str(label))


@cache
def source(name):
    rows = json.loads(source_bytes(root / 'research/config-study/tables' / f'tb{name}.json'))
    index = {r.get('ID', r.get('Id')): r for r in rows}
    expect(len(index) == len(rows) and None not in index, name + ' duplicate or null source key')
    return index


def unique(pairs):
    result = dict(pairs)
    expect(len(result) == len(pairs), 'duplicate JSON key in export')
    return result


@cache
def cfg(name):
    path = data / 'Jsons/Excels' / (name + 'Config.bytes')
    raw = json.loads(source_bytes(path), object_pairs_hook=unique)
    return {int(k): v for k, v in raw['data'].items()}


def matches(actual, expected):
    if isinstance(actual, list):
        return isinstance(expected, list) and len(actual) == len(expected) and all(
            matches(a, b) for a, b in zip(actual, expected))
    if isinstance(actual, float) and expected is not None:
        return math.isclose(actual, float(expected), rel_tol=1e-6, abs_tol=1e-8)
    return actual == expected


def verify(name, key, **fields):
    row = cfg(name).get(key)
    if row is None:
        issues.append(f'{name}[{key}] missing')
        return
    for field, value in fields.items():
        if field not in row or not matches(row[field], value):
            issues.append(f'{name}[{key}].{field}: {row.get(field)!r} != {value!r}')


def audit_book(book, names):
    path = root / 'config' / f'prop{book}.xlsx'
    source_bytes(path)
    workbook = openpyxl.load_workbook(path, read_only=True)
    for name in names.split():
        sheet = workbook[name]
        sheet.reset_dimensions()
        rows = iter(sheet.values)
        next(rows)
        headers, types = next(rows), next(rows)
        seen = set()
        for row in rows:
            if not row or row[0] is None:
                continue
            key = int(row[1] if 'NumID' in headers else row[0])
            expect(key not in seen, f'{name}[{key}] duplicate Excel key')
            seen.add(key)
            fields = {}
            for field, kind, cell in zip(headers, types, row):
                if not field:
                    continue
                if field == 'ID' and 'NumID' in headers:
                    cell = key
                if cell is None:
                    current = cfg(name).get(key, {}).get(field)
                    if current in (None, 0, '', []):
                        continue
                elif kind.startswith('List<'):
                    convert = {'int': int, 'float': float, 'string': str, 'long': int}[kind[5:-1]]
                    inner = str(cell).strip('{}')
                    cell = [convert(s) for s in inner.split(',')] if inner else []
                fields[field] = cell
            verify(name, key, **fields)
        counts[name] = len(seen)
        expect(seen == set(cfg(name)), f'{name} Excel / export key difference')
    workbook.close()


def join(xs):
    return '|'.join(map(str, xs))


def pairs(xs):
    return join(f"{x['Id']}x{x['Num']}" for x in xs)


def write(name, rows):
    with (out / (name + '.csv')).open('w', newline='', encoding='utf-8-sig') as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)


def binding(path):
    return guid(path) if path.is_file() and Path(str(path) + '.meta').exists() else ''


def parallel(text, id_field, columns):
    ids = keys(text, id_field)
    result = {i: {} for i in ids}
    for key in columns.split():
        if key == 'nativeMeshOrders':
            raw = re.search(r'^  nativeMeshOrders: ([0-9a-f]+)$', text, re.M)[1]
            values = [v[0] for v in struct.iter_unpack('<i', bytes.fromhex(raw))]
        else:
            values = lines(text, key)
        expect(len(ids) == len(values), f'{id_field}/{key} length')
        for i, val in zip(ids, values):
            result[i][key] = val.removeprefix('  - ') if isinstance(val, str) else val
    return result


@cache
def room(path):
    target = client / path
    if not binding(target):
        return False, {}, {}
    text = source_bytes(target).decode('utf8')
    bound = binding(target) in room_refs.get(path, '')
    models = parallel(text, 'monsterIds', 'monsterModels')
    for field, cols in [('textModelIds', 'textPoints buffPoints footPoints upPoints'),
                        ('nativeModelIds', 'nativeMeshPositions nativeMeshRotations nativeMeshScales nativeMeshOrders')]:
        for key, values in parallel(text, field, cols).items():
            models.setdefault(key, {}).update(values)
    effects = parallel(text, 'sourceEffectKeys', 'sourceCastEffects sourceHitEffects sourceProjectileEffects')
    names = [v.removeprefix('  - ') for v in lines(text, 'sourceParticleKeys')]
    particles = lines(text, 'sourceParticlePrefabs')
    expect(len(set(names)) == len(names) == len(particles), f'{path} particle keys')
    timeline = dict(zip(names, particles))
    for i, record in effects.items():
        if i in source('skillplay'):
            casts = source('skillplay')[i]['Particles']
            if casts:
                record['timeline'] = timeline.get(casts[0]['Name'], '')
    return bound, models, effects


@cache
def spine(model):
    name = model.split('/')[0]
    directory = data / 'Scenes/FirstBattle' / name
    skel = directory / 'Skeleton.asset'
    expected = scales[name]
    for candidate in (skel, directory / 'MysticSkeleton.asset'):
        if candidate.exists() and matches(float(re.search(r'^  scale: (.+)$', read(candidate), re.M)[1]), expected):
            skel = candidate
            break
    else:
        issues.append(f'{name} missing skeleton at original scale {expected}')
    atlas = directory / 'Atlas.asset'
    mat = directory / 'Skeleton.mat'
    texture = directory / (name + '.png')
    valid = True
    for owner, children in [(skel, [atlas, directory / (name + '.skel.bytes')]),
                            (atlas, [mat, directory / (name + '.atlas.txt')]), (mat, [texture])]:
        for dependency in children:
            ref = binding(dependency)
            if not (owner.exists() and ref and ref in read(owner)):
                issues.append(f'{owner.name} missing {dependency.name} for {model}')
                valid = False
    return dict(sourceScale=expected, skeleton=skel.relative_to(client).as_posix(), skeletonGUID=binding(skel),
                skeletonScale=re.search(r'^  scale: (.+)$', read(skel), re.M)[1] if skel.exists() else '',
                atlasGUID=binding(atlas), textureGUID=binding(texture), materialGUID=binding(mat),
                spineReferences=valid)


def preview(stage, show):
    row = previews.get(stage, {}).get('qualityPreviews', '')
    if not row:
        return False
    obj = objects.get(re.search(r'fileID: (\d+)', row)[1], '')
    skel = spine(monsters[show]['Model'][0])['skeletonGUID']
    return bool(skel and f'  m_Name: PreviewMonster{show}\n' in obj and any(
        skel in objects.get(i, '') for i in re.findall(r'component: {fileID: (\d+)}', obj)))


@cache
def attack(key):
    row = source('skillplay')[key]
    verify('FightPlay', key, **play_fields(row), HitTimes=row['HitTimes'], DamageDelay=row['DamageTimes'],
           AdditionalTime=row['AdditionalTime'], Projectile=int(row['FireBullet']))
    if row['FireBullet']:
        verify('FightProjectile', key, **projectile(row))
    expect(len(row['Particles']) <= 1, f'{key} multiple casts')
    values = [(row['Particles'] or [{}])[0].get('Name', ''), (row['HitParticle'] or {}).get('Name', ''),
              (row['BulletParam'] or {}).get('Particle', '')]
    refs = {}
    for field, value in zip(['sourceCastEffects', 'sourceHitEffects', 'sourceProjectileEffects'], values):
        ref = binding(data / 'Widgets/Battle/RecoveredSkills' / (value.split('/')[-1] + '.prefab')) if value else 'fileID: 0'
        expect(bool(ref), f'{key} missing {value}')
        # The previous chapter builder explicitly resolves native FirstBattle hits.
        if value and field == 'sourceHitEffects':
            native = binding(data / 'Scenes/FirstBattle/Effects' / (value + '.prefab'))
            if native:
                ref = join([ref, native])
        refs[field] = ref
    return row, values, refs


def check_monster(key, stage, event, group, path):
    m = monsters[key]
    model, = m['Model']
    attack_id = m['AttackPlayId']
    play, fx, refs = attack(attack_id)
    stats = {v['AttributeID']: v['Min'] for v in m['BaseAttributeRange']}
    verify('FightModel', key, ID=key, AttackPlayID=attack_id, Level=m['MonsterLevel'], Column=m['Column'],
           EnemyAttack=stats[4100], EnemyArmor=stats[4107], EnemyHealth=stats[4101],
           IsElite=m['MonsterQuality']['name'] == 'Elite', IsBoss=False, Gold=m['Gold'],
           Speed=monster_speed(m, source('attribute')), SkillID=0, SkillPlayID=0)
    verify('FightModelSkill', key, SkillIDs=m['Skill'], InitialBuffIDs=[], BasicSkillID=0)
    row = cfg('FightModel').get(key, {})
    assets = spine(model)
    _, bindings, effects = room(path)
    native = bindings.get(key, {})
    attached = len(native) == 9 and bool(assets['skeletonGUID']) and assets['skeletonGUID'] in native.get('monsterModels', '')
    fx_ok = all(any(token and token in effects.get(attack_id, {}).get(field, '') for token in ref.split('|')) for field, ref in refs.items())
    if fx[0]:
        fx_ok = fx_ok and refs['sourceCastEffects'] in effects.get(attack_id, {}).get('timeline', '')
    result = dict(eventID=event, battleID=stage, groupID=group, monsterID=key, fightModelID=row.get('ID'),
                  model=model, head=m['Head'], **assets, column=m['Column'], level=m['MonsterLevel'],
                  quality=m['MonsterQuality']['name'], hp=stats[4101], armor=stats[4107], attack=stats[4100],
                  speed=row.get('Speed'), gold=m['Gold'], displayHeight=row.get('DisplayHeight', 0),
                  attackPlayID=attack_id, skillIDs=join(m['Skill']), soundID=m['SoundID'],
                  clips=join(a['Name'] for a in play['Animations']), hits=join(play['HitTimes']),
                  room=path, actualFxReferences=json.dumps(effects.get(attack_id, {}), separators=(',', ':')), roomBinding=attached, effectsBound=fx_ok, runtime=unverified)
    for field in 'nativeMeshScales nativeMeshRotations nativeMeshPositions nativeMeshOrders textPoints footPoints buffPoints upPoints'.split():
        result[field] = native.get(field, '')
    name = model.split('/')[0]
    measurement = bounds.get(name)
    result['measuredHeight'] = ''
    result['measuredClips'] = ''
    if measurement and attached:
        scale = float(re.search(r'y: ([^,}]+)', native['nativeMeshScales'])[1])
        result['measuredHeight'] = measurement['bounds'][3] * scale
        result['measuredClips'] = join(x['name'] for x in measurement['clips'])
        expect(matches(float(measurement['scale']), assets['sourceScale']), f'{name} measurement scale')
        expect(all(x['Name'] in result['measuredClips'].split('|') for x in play['Animations']), f'{name} attack clip')
        if result['displayHeight']:
            expect(matches(float(result['displayHeight']), result['measuredHeight']), f'{key} measured height')
    return result


def check_event(key, event):
    stage = event['TypeEffect']['BattleId']
    b = source('battle')[stage]
    area, quality = event['AreaId'], event['Quality']
    region = cfg('ExploreArea')[area]
    cost, drop = b['BattleGroupCost'], b['BattleDrop']
    materials = [x for x in b['RewardPreview'] if x['Num'] > 0 and source('item')[x['Id']]['ItemType']['name'] == 'Material']
    row = cfg('ExploreRandomEvent')[key]
    verify('ExploreRandomEvent', key, BattleID=stage, AreaID=area, Quality=quality, CostItemID=cost['Id'],
           CostAmount=cost['Num'], RewardItemIDs=[x['Id'] for x in event['Reward']],
           RewardAmounts=[x['Num'] for x in event['Reward']], MaterialItemIDs=[x['Id'] for x in materials],
           MaterialWeights=[x['Num'] for x in materials], BonusDraws=drop['Num'], DropID=drop['DropID'])
    verify('BattleEntry', stage, AreaID=area, Mode=1, RecommendPower=b['RecommendPower'])
    verify('FightSettlement', stage, AreaID=area, FinalBossID=region['BossIDs'][-1], FailTipIDs=b['FailTips'])
    for name in ['BattleEntry', 'FightSettlement']:
        for field, text_id in cfg(name)[stage].items():
            if field.endswith('TextID') and text_id:
                context = cfg('CommonText').get(text_id, {}).get('Context')
                expect(context and cfg('Language').get(int(context)), f'{stage} missing {name}.{field}')
    expect(b['AreaId'] == area, f'{stage} source area')
    expect(region['BossIDs'] == source('battlearea')[area]['Boss'], f'{stage} area bosses')
    for lane in range(1, 4):
        verify('FightLane', stage * 100 + lane, StageID=stage, Lane=lane)
    scene = b['Scene']
    path = cfg('FightRule')[stage]['RoomPath']
    expect(Path(path).stem == scene, f'{stage} room path')
    groups, fields, records = [], {}, []
    for kind in ('Normal', 'Elite'):
        group, = b[kind + 'MonsterGroup']
        groups.append(group)
        entries = source('monstergroup')[group]['Monster']
        fields[kind + 'Monsters'] = [v['Id'] for v in entries]
        fields[kind + 'Weights'] = [v['Num'] for v in entries]
        records.extend(check_monster(v['Id'], stage, key, group, path) for v in entries)
    for wave in b['WaveRule']:
        verify('FightWave', stage * 100 + wave['Wave'], StageID=stage, Wave=wave['Wave'],
               MinCount=wave['Num']['Min'], MaxCount=wave['Num']['Max'], WaveRule=wave['Rule']['value'], **fields)
    weights = {i: x['Weight'][quality]['Num'] for i, x in levels.items() if x['AreaId'] == area}
    requirements = dict(room=room(path)[0], preview=preview(stage, b['MonsterShow']),
                        icon=bool(binding(client / row['IconPath'])),
                        heights=all(x['displayHeight'] > 0 for x in records),
                        models=all(x['roomBinding'] and x['spineReferences'] for x in records),
                        fx=all(x['effectsBound'] for x in records))
    gaps = join(k for k, v in requirements.items() if not v)
    expect(not gaps or not row['ConsumerAvailable'], f'{stage} enabled with gaps {gaps}')
    item = dict(eventID=key, areaID=area, quality=quality, battleID=stage, scene=scene, roomPath=path,
                roomGUID=binding(client / path), requiredTaskID=row['RequiredTaskID'],
                requiredBossIDs=join(region['RequiredBossIDs']), serverDay=region['RequiredServerDay'],
                levelIDWeights=join(f'{i}:{w}' for i, w in weights.items()), firstPositive=next(i for i,w in weights.items() if w),
                cost=pairs([cost]), reward=pairs(event['Reward']), dropID=drop['DropID'], bonusDraws=drop['Num'],
                previewItems=pairs(b['RewardPreview']), materials=pairs(materials), monsterShow=b['MonsterShow'],
                previewModel=monsters[b['MonsterShow']]['Model'][0], iconPath=row['IconPath'], iconGUID=binding(client / row['IconPath']),
                groups=join(groups), monsterIDs=join(r['monsterID'] for r in records),
                modelsOrdered=join(r['model'] for r in records), attackPlayIDs=join(r['attackPlayID'] for r in records),
                skillIDs=join(s for r in records for s in monsters[r['monsterID']]['Skill']),
                soundIDs=join(sorted({r['soundID'] for r in records})), **requirements,
                ConsumerAvailable=row['ConsumerAvailable'], gaps=gaps, runtime=unverified)
    return item, records


def check_consumers():
    tables = root / 'research/config-study/tables'
    context = {}
    for name in ('adventureevent adventurepoint adventureyield explorationpack explorationpage battlestage '
                 'battletask heroskill heroskillbuff heroskilleffect buffplay buffshow global task featureunlock language').split():
        context[name] = json.loads(source_bytes(tables / f'tb{name}.json'))
    settings, = context['global']
    ticket = settings['AdventureEventRefreshNeedItem']
    horn = settings['AdventureRandomEventStamina']
    features = {r['ID']['value']: r['UnlockNeedCondition'][0]['Value'] for r in context['featureunlock']
                if r['ID']['value'] in (1014, 1029)}
    for feature, task_id in features.items():
        verify('HomeFeature', feature, RequiredTaskID=task_id)
    verify('ExploreSearch', 1, Cost=ticket['Num'], TicketID=ticket['Id'], FeatureID=1029,
           RequiredTaskID=features[1014], AliveSeconds=settings['AdventureRandomEventAliveTime'],
           Hours=[x['Hour'] for x in settings['AdventureRandomEventRefreshStage']],
           Capacity=settings['AdventureRandomEventShowNum'])
    verify('ExploreHornSetting', 1, ItemID=horn['ItemID'], Capacity=horn['Limit'],
           RefreshSeconds=horn['RefreshTime'], RefreshAmount=horn['RefreshNum'], CostItemID=horn['CostItemID'],
           CostAmount=horn['CostItemNum'], DayBuyLimit=horn['DayBuyLimit'], OnceBuyNum=horn['OnceBuyNum'])
    for event in cfg('ExploreRandomEvent').values():
        verify('ExploreRandomEvent', event['ID'], CostItemID=horn['ItemID'], RequiredTaskID=features[1014])
        for item in event['MaterialItemIDs']:
            asset = cfg('HomeBuildingItem').get(item, {}).get('IconPath', '')
            expect(bool(asset and binding(client / asset)), f'{item} missing material icon')
    verify('BlacksmithMaterial', 76043, JumpIDs=[x['Id'] for x in source('item')[76043]['Jump']])
    verify('TaskGuide', 1000017, ActionExpression='OpenUI("ExploreMapPage")')
    verify('TaskChapter', 40, NextChapterID=0)
    expect(cfg('TaskChapter')[40]['TaskIDs'][-1] == 63825, 'chapter 40 boundary')
    fixed = sorted(i for i, r in cfg('BattleEntry').items() if r['Mode'] == 0)
    expect(fixed[-8:] == list(range(106009, 106017)), 'D-FIX boundary')
    tasks = {r['TaskID']: r for r in context['task']}
    for task_id, values in [(63827, (93, 6, None, 4)), (63830, (93, 6, None, 5)), (64221, (112, 20, 0, 3))]:
        task = tasks[task_id]
        params = task['FinishConditionValues']
        expect((task['FinishConditionType']['value'], params['Param1'], params.get('Param2'), task['FinishValue'])
               == values, f'{task_id} reference condition')
    return {name: len(rows) for name, rows in context.items()}


def report():
    context = check_consumers()
    for name, sheets in [('Explore', 'ExploreRandomEvent ExploreArea ExploreSearch ExploreLevel ExploreHornSetting'),
                         ('ExploreDispatch', 'ExploreDispatchSetting ExploreDispatchHero ExploreDispatchEvent'),
                         ('Recruit', 'BattleEntry'), ('Actor', 'Actor'),
                         ('Fight', 'FightLane FightWave FightModel FightModelSkill FightRule FightSettlement FightPlay FightProjectile FightSkill FightSkillEffect FightBuff FightBuffPlay FightBuffShow')]:
        audit_book(name, sheets)
    path = root / 'config/propLanguage.xlsx'
    source_bytes(path)
    language = openpyxl.load_workbook(path, read_only=True)
    translations = {}
    for row in language['Language'].iter_rows(min_row=4, values_only=True):
        if row[1] is not None:
            expect(row[1] not in translations, f'Language duplicate key {row[1]}')
            translations[row[1]] = row[3]
    language.close()
    expect(translations == cfg('Language'), 'Language CN export mismatch')
    counts['Language'] = len(translations)
    for i, level in levels.items():
        verify('ExploreLevel', i, AreaID=level['AreaId'], Level=level['Level'],
               QualityWeights=[w['Num'] for w in level['Weight']])
    events, models = [], []
    users = defaultdict(list)
    for i, event in source('adventurerandomevent').items():
        row, records = check_event(i, event)
        events.append(row)
        models.extend(records)
        for r in records:
            users[r['attackPlayID']].append(r)
    skills, effects, sounds = [], set(), set()
    for key, rows in sorted(users.items()):
        play, fx, refs = attack(key)
        effects.update(x for x in fx if x)
        ids = sorted({r['soundID'] for r in rows})
        audio = {i: source('monstersound')[i] for i in ids}
        sounds.update(v for x in audio.values() for k in x if k.endswith('Sound') for v in x[k])
        skills.append(dict(attackPlayID=key, models=join(sorted({r['model'] for r in rows})),
                           monsterIDs=join(r['monsterID'] for r in rows), battleIDs=join(r['battleID'] for r in rows),
                           skillIDs=join(sorted({s for r in rows for s in monsters[r['monsterID']]['Skill']})),
                           initialBuffIDs=join(sorted({s for r in rows for s in cfg('FightModelSkill')[r['monsterID']]['InitialBuffIDs']})),
                           clips=join(x['Name'] for x in play['Animations']), durations=join(x['Time'] for x in play['Animations']),
                           hitTimes=join(play['HitTimes']), damageTimes=play['DamageTimes'], projectile=play['FireBullet'],
                           bullet=json.dumps(play['BulletParam'], separators=(',', ':')), cast=fx[0], hit=fx[1], bulletFX=fx[2],
                           **refs, soundIDs=join(ids), playSounds=join(x['Name'] for x in play['Sounds']),
                           monsterSounds=json.dumps(audio, separators=(',', ':')),
                           boundUses=sum(r['effectsBound'] for r in rows), uses=len(rows), runtime=unverified))
    write('events', events)
    write('monsters', models)
    write('skills', skills)
    total = dict(events=len(events), areas=len({r['areaID'] for r in events}), qualities=len({r['quality'] for r in events}),
                 battles=len({r['battleID'] for r in events}), scenes=len({r['scene'] for r in events}),
                 groups=len({v for r in events for v in r['groups'].split('|')}), monsters=len({r['monsterID'] for r in models}))
    expect(list(total.values()) == [223, 20, 5, 223, 23, 446, 1561], 'original scope changed')
    expect(len(models) == total['monsters'], 'duplicate monster')
    expect(set(cfg('ExploreRandomEvent')) == set(source('adventurerandomevent')), 'event key mismatch')
    total.update(models=len({r['model'] for r in models}), skeletons=len({r['skeletonGUID'] for r in models if r['skeletonGUID']}),
                 monsterShows=len({r['monsterShow'] for r in events}), attackPlays=len(skills),
                 skills=len({s for r in models for s in monsters[r['monsterID']]['Skill']}),
                 projectiles=sum(r['projectile'] for r in skills), effectAssets=len(effects), monsterSoundKeys=len(sounds),
                 enabled=sum(r['ConsumerAvailable'] for r in events), area20Enabled=sum(r['ConsumerAvailable'] for r in events if r['areaID']==20),
                 sceneBindings=len({r['scene'] for r in events if r['room']}), previews=sum(r['preview'] for r in events),
                 positiveHeights=sum(r['displayHeight'] > 0 for r in models), boundModels=sum(r['roomBinding'] for r in models),
                 boundEffectUses=sum(r['effectsBound'] for r in models), gapCounts=Counter(r['gaps'] or 'none' for r in events))
    result = dict(scope='Static selected workbook, source, serialized GUID and parallel array checks only',
                  totals=total, workbookRows=counts, contextSourceRows=context, issues=issues, sha256=hashes)
    (out / 'validation.json').write_text(json.dumps(result, indent=2, ensure_ascii=False) + '\n', encoding='utf8')
    print(total, len(issues), issues[:5])
    return 1 if issues else 2 if total['enabled'] < total['events'] else 0


if __name__ == '__main__':
    workspace = client / 'Library/GameCLI/MW073'
    inventory = source_bytes(out / 'resources.csv').decode('utf-8-sig').splitlines()
    scales = {r['name']: float(re.search(r'sourceScale=([0-9.]+)', r['detail'])[1])
              for r in csv.DictReader(inventory) if r['kind'] == 'spine'}
    expect(len(scales) == 126, 'missing original scale mapping')
    bounds = {x['model']: x for x in json.loads(source_bytes(workspace / 'bounds.json'))['models']}
    levels = source('adventurerandomeventlevel')
    monsters = source('monster')
    hud = source_bytes(data / 'Widgets/Battle/UIFight.prefab').decode('utf8')
    paths, rooms = lines(hud, 'roomPaths'), lines(hud, 'stageRooms')
    expect(len(set(paths)) == len(paths) == len(rooms), 'room identity array')
    room_refs = dict(zip((s[4:] for s in paths), rooms))
    ui = source_bytes(data / 'Widgets/Battle/UIBattleEntry.prefab').decode('utf8')
    objects = dict(re.findall(r'^--- !u!\d+ &(\d+)\n(.*?)(?=^--- |\Z)', ui, re.M | re.S))
    previews = parallel(ui, 'previewStageIds', 'qualityPreviews')
    sys.exit(report())

