"""Independent, read-only D-FIX audit of the shipped tables and serialized room references."""
import json
import hashlib
import math
import re
import struct
import subprocess
import sys
from functools import cache
from pathlib import Path

import openpyxl

root = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(root / 'tools/random-dungeon-system'))
from verify_area2 import client, guid, keys, lines, read

baseline = '01f4490dd18f68127136ec8dbfc9742738f27ba7'
assets = client / 'Assets/Data'
hud = read(assets / 'Widgets/Battle/UIFight.prefab')
fields = {
    'monsterIds': ['monsterModels'],
    'textModelIds': ['textPoints', 'buffPoints', 'footPoints', 'upPoints'],
    'nativeModelIds': ['nativeMeshPositions', 'nativeMeshRotations', 'nativeMeshScales', 'nativeMeshOrders'],
    'sourceEffectKeys': ['sourceCastEffects', 'sourceHitEffects', 'sourceProjectileEffects'],
}
problems = []


def previous(path):
    return subprocess.check_output(['git', 'show', baseline + ':./' + path.relative_to(root).as_posix()], cwd=root)


@cache
def source(name):
    rows = json.loads((root / 'research/config-study/tables' / ('tb' + name + '.json')).read_bytes())
    return {r.get('ID', r.get('Id')): r for r in rows}


@cache
def installed(name):
    path = assets / 'Jsons/Excels' / (name + 'Config.bytes')
    return {int(k): v for k, v in json.loads(path.read_bytes())['data'].items()}


def localized(key):
    return installed('Language')[int(installed('CommonText')[key]['Context'])]


def check(actual, expected, label):
    if actual != expected:
        problems.append(f'{label} expected {expected!r}, got {actual!r}')


def audit_book(book, sheets):
    excel = openpyxl.load_workbook(root / 'config' / ('prop' + book + '.xlsx'), read_only=True)
    for name in sheets:
        sheet = excel[name]
        sheet.reset_dimensions()
        rows = iter(sheet.values)
        next(rows)
        headers = next(rows)
        next(rows)
        entries = installed(name)
        path = assets / 'Jsons/Excels' / (name + 'Config.bytes')
        old = {int(k): v for k, v in json.loads(previous(path))['data'].items()}
        changed = [key for key, row in old.items() if entries.get(key) != row]
        check(changed, [], name + ' changed historical records')
        ids = []
        for cells in rows:
            if not cells or cells[0] is None:
                continue
            key = int(cells[1 if name == 'CommonText' else 0])
            ids.append(key)
            if key in old or key not in entries:
                continue
            if name == 'CommonText':
                check(localized(key), cells[2], (name, key))
                continue
            for field, cell in zip(headers, cells):
                value = entries[key][field]
                if isinstance(value, list):
                    decoded = str(cell or '{}').strip('{}')
                    parts = decoded.split(',') if decoded else []
                    cell = [type(value[0])(x) for x in parts] if value else parts
                if isinstance(value, float) and math.isclose(value, float(cell), rel_tol=1e-6):
                    continue
                check(cell, value, (name, key, field))
        check(len(ids), len(set(ids)), name + ' duplicate keys')
        check(set(ids) ^ set(entries), set(), name + ' workbook/installed key difference')
        print(name, 'before', len(old), 'now', len(entries), 'changed', len(changed))
    excel.close()


def room_indexes(text):
    indexed = {}
    for field, columns in fields.items():
        ids = keys(text, field)
        for col in columns:
            values = keys_with_repeats(text, col) if col == 'nativeMeshOrders' else lines(text, col)
            check(len(values), len(ids), col)
            indexed[col] = dict(zip(ids, values))
    return indexed


def keys_with_repeats(text, name):
    hex_string = re.search(r'^  ' + name + r': ([a-f0-9]+)$', text, re.M)[1]
    return [x for x, in struct.iter_unpack('<i', bytes.fromhex(hex_string))]


@cache
def room(path):
    target = client / path
    index = lines(hud, 'roomPaths').index('  - ' + path)
    assert guid(target) in lines(hud, 'stageRooms')[index], path
    current = room_indexes(read(target))
    before = room_indexes(previous(target).decode('utf8'))
    for col, records in before.items():
        changed = [key for key, value in records.items() if current[col].get(key) != value]
        check(changed, [], path + ' old bindings ' + col)
    return current


def audit_play(bindings, key):
    play = source('skillplay')[key]
    row = installed('FightPlay')[key]
    check(row['AnimationClips'], [a['Name'] for a in play['Animations']], (key, 'animations'))
    check(row['AnimationDurations'], [a['Time'] for a in play['Animations']], (key, 'times'))
    for field in ['HitTimes', 'AdditionalTime']:
        check(row[field], play[field], (key, field))
    check(row['DamageDelay'], play['DamageTimes'], (key, 'damage'))
    check(row['SoundKeys'], [x['Name'] for x in play['Sounds']], (key, 'sounds'))
    check(row['Projectile'], int(play['FireBullet']), (key, 'projectile'))
    check(row['CastParticleKeys'], [x['Name'] for x in play['Particles']], (key, 'cast'))
    for col, effect in [
        ('sourceCastEffects', (play['Particles'] or [{}])[0].get('Name')),
        ('sourceHitEffects', (play['HitParticle'] or {}).get('Name')),
        ('sourceProjectileEffects', (play['BulletParam'] or {}).get('Particle')),
    ]:
        ref = guid(assets / 'Widgets/Battle/RecoveredSkills' / (effect.split('/')[-1] + '.prefab')) if effect else 'fileID: 0'
        assert ref in bindings[col][key], (key, col, ref)


@cache
def source_skeleton(directory):
    import UnityPy
    name = directory.name
    measurements = client / 'Library/GameCLI/FixedBattles/bounds.json'
    record, = [x for x in json.loads(measurements.read_bytes())['models'] if x['model'] == name]
    bundle, = (client / 'Library/GameCLI/Continuous/cache106').glob('assets_data_spines_' + name + '_*.bundle')
    assert hashlib.md5(bundle.read_bytes()).hexdigest() in bundle.name
    env = UnityPy.load(str(bundle))
    raw = env.container[f'assets/data/spines/{name}/{name}_skeletondata.asset'].deref().get_raw_data()
    assert struct.pack('<f', record['scale']) in raw
    skel = (directory / (name + '.skel.bytes')).read_bytes()
    assert hashlib.sha256(skel).hexdigest() == record['binarySha256']
    assert any(obj.type.name == 'TextAsset' and skel in obj.get_raw_data() for obj in env.objects)
    return record


def audit_monster(bindings, key, added):
    m = source('monster')[key]
    model = installed('FightModel')[key]
    directory = assets / 'Scenes/FirstBattle' / m['Model'][0].split('/')[0]
    skeleton, = [s for s in directory.glob('*Skeleton.asset') if guid(s) in bindings['monsterModels'][key]]
    if added:
        record = source_skeleton(directory)
        check(float(re.search('  scale: (.*)', read(skeleton))[1]), record['scale'], (key, 'skeleton scale'))
        scale = float(re.search('y: ([^,}]+)', bindings['nativeMeshScales'][key])[1])
        assert math.isclose(record['bounds'][-1] * scale, model['DisplayHeight'], abs_tol=1e-6), key
    atlas = directory / 'Atlas.asset'
    material = directory / 'Skeleton.mat'
    assert guid(skeleton) in bindings['monsterModels'][key], key
    assert guid(atlas) in read(skeleton) and guid(directory / (directory.name + '.skel.bytes')) in read(skeleton)
    assert guid(material) in read(atlas) and guid(directory / (directory.name + '.atlas.txt')) in read(atlas)
    assert guid(directory / (directory.name + '.png')) in read(material)
    for col in fields['textModelIds'] + fields['nativeModelIds']:
        assert key in bindings[col], (key, col)
    assert model['DisplayHeight'] > 0
    stats = {r['AttributeID']: r['Min'] for r in m['BaseAttributeRange']}
    for name, attr in [('EnemyAttack', 4100), ('EnemyHealth', 4101), ('EnemyArmor', 4107), ('Speed', 4110)]:
        check(model[name], stats[attr], (key, name))
    check(model['Level'], m['MonsterLevel'], (key, 'level'))
    check(model['AttackPlayID'], m['AttackPlayId'], (key, 'attack'))
    check(installed('FightModelSkill')[key]['SkillIDs'], m['Skill'], (key, 'skills'))
    check(model['IsBoss'], m['MonsterQuality']['name'] == 'Boss', (key, 'boss'))
    check(model['IsElite'], m['MonsterQuality']['name'] == 'Elite', (key, 'elite'))
    audit_play(bindings, m['AttackPlayId'])
    for skill in m['Skill']:
        src = source('heroskill')[skill]
        row = installed('FightSkill')[skill]
        check(row['EffectIDs'], src['Effects'], (key, 'effects'))
        check(row['PlayID'], src['PlayId'], (key, 'play'))
        check(row['TargetType'], src['Target']['Type']['value'], (key, 'target'))
        check(row['Cooldown'], src['CD'], (key, 'CD'))
        for effect in row['EffectIDs']:
            expected = source('heroskilleffect')[effect]
            actual = installed('FightSkillEffect')[effect]
            check(actual['EffectType'], expected['EffectType']['value'], (key, 'effect type'))
            if 'Value' in expected['Effect']:
                check(actual['Value'], expected['Effect']['Value'], (key, 'coefficient'))
        audit_play(bindings, src['PlayId'])


def audit_stage(key):
    src = source('battle')[key]
    entry = installed('BattleEntry')[key]
    rule = installed('FightRule')[key]
    settlement = installed('FightSettlement')[key]
    check(entry['AreaID'], src['AreaId'], key)
    check(entry['RecommendPower'], src['RecommendPower'], key)
    check(entry['DropTipItemID'], src['DropTips'], key)
    check(localized(entry['NameTextID']), src['BattleName'], key)
    check(localized(entry['TitleTextID']), src['SceneName'], key)
    if key > 106008:
        check(localized(entry['DescriptionTextID']), source('battlearea')[6]['AreaDesc'], (key, 'area description'))
    check(localized(settlement['StageNameTextID']), src['BattleName'], key)
    check(settlement['FinalBossID'], source('battlearea')[6]['Boss'][-1], key)
    check(rule['WinsNeeded'], src['PassedNeedWinTeamNum'], key)
    check((rule['Version'], rule['OrderVersion']), (4, 5), key)
    check(rule['RewardItemIDs'], [v['Id'] for v in src['Reward']], key)
    check(rule['RewardAmounts'], [v['Num'] for v in src['Reward']], key)
    check(rule['RoomPath'], 'Assets/Data/Scenes/Battle/' + src['Scene'] + '.prefab', key)
    bindings = room(rule['RoomPath'])
    normal, elite = [[v['Id'] for g in src[k + 'MonsterGroup'] for v in source('monstergroup')[g]['Monster']]
                     for k in ['Normal', 'Elite']]
    boss, = src['BossMonster']
    for monster in normal + elite + [boss]:
        audit_monster(bindings, monster, key > 106008)
    # Approved v4 fixed stages use the original minimum count and a final boss.
    first, second = [r['Num']['Min'] for r in src['WaveRule']]
    for n, ids in enumerate([normal[:first], normal[:second-len(elite)] + elite, [boss]], 1):
        lane = installed('FightLane')[key * 100 + n]
        wave = installed('FightWave')[key * 100 + n]
        check((lane['StageID'], lane['Lane'], lane['MonsterID']), (key, n, boss), key)
        check((wave['StageID'], wave['Wave']), (key, n), key)
        for field in ['Monsters', 'MiddleMonsters', 'LowerMonsters']:
            check(wave[field], ids, (key, n, field))
        hp = [math.ceil(installed('FightModel')[m]['EnemyHealth'] * rule['HealthOutput'] / rule['HealthInput']) for m in ids]
        check(wave['Health'], hp, (key, n, 'HP'))
    print(key, src['BattleName'], src['Scene'], boss, rule['RewardItemIDs'], rule['RewardAmounts'])


if __name__ == '__main__':
    if not __debug__:
        raise RuntimeError('Use Python without -O')
    probe = sys.argv[1:] == ['--prior-stage']
    audit_book('Recruit', ['BattleEntry'])
    audit_book('Fight', ['FightRule', 'FightLane', 'FightWave', 'FightModel', 'FightModelSkill', 'FightPlay', 'FightSettlement'])
    audit_book('CommonText', ['CommonText'])
    check(installed('ExploreArea')[6]['BossIDs'], source('battlearea')[6]['Boss'], 'area sequence')
    check(installed('TaskChapter')[40]['NextChapterID'], 0, 'chapter gate')
    if not probe:
        fixed = [k for k, v in installed('BattleEntry').items() if v['Mode'] == 0]
        check(fixed[-9:], source('battlearea')[6]['Boss'][7:16], 'fixed sequence')
    for stage in range(106008, 106009 if probe else 106017):
        try:
            audit_stage(stage)
        except Exception as error:
            problems.append(f'{stage} {type(error).__name__}: {error}')
    print('Independent static issues:', len(problems))
    for issue in problems:
        print(issue)
    sys.exit(int(bool(problems)))
