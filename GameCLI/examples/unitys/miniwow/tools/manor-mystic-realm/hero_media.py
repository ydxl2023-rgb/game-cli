"""Trace all playable hero skill media and prepare a read-only native height plan."""
import argparse
import json
from pathlib import Path
import struct
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/hero-system/completion'))
sys.path.insert(0, str(ROOT / 'tools/random-dungeon-system'))
from prepare_playback_config import original, exported, hero_speed, projectile, play_fields
from verify_area2 import read, keys, lines, guid, digest, client

WORK = client / 'Library/GameCLI/MW049Heroes'
HEROES = original('hero')
MAPS = original('herostarmaptoskilllist')
SKILLS = original('heroskill')
SOURCE = original('skillplay')
LEARNED = {s for i in HEROES for row in MAPS[i]['StarMapToSkillList'].values() for s in row}
PLAYS = sorted(({r[k] for r in HEROES.values() for k in ['AttackPlayId','RebirthPlayId']}
                | {SKILLS[s]['PlayId'] for s in LEARNED}) - {0})
CASTS = {c['Name'] for i in PLAYS for c in SOURCE[i]['Particles']}
NAMES = (CASTS | {SOURCE[i]['HitParticle']['Name'] for i in PLAYS if SOURCE[i]['HitParticle']}
         | {SOURCE[i]['BulletParam']['Particle'] for i in PLAYS if SOURCE[i]['BulletParam']})
SOUNDS = {s['Name'] for i in PLAYS for s in SOURCE[i]['Sounds']}


def save(name, value):
    WORK.mkdir(exist_ok=True, parents=True)
    (WORK/name).write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf8')


def stage():
    save('effects-source.json', [])
    src = WORK/'effects-source.json'
    result = dict(plays=[SOURCE[k] for k in PLAYS], particles=sorted(CASTS),
                  audioImports=[], reusedEffects={}, effectSource=str(src), effectSourceSha256=digest(src),
                  effectImports=dict(assets=[]), installedCastMappings=[])
    for key in sorted(NAMES):
        filename = key.split('/')[-1]+'.prefab'
        path = client/'Assets/Data/Widgets/Battle/RecoveredSkills'/filename
        if not path.is_file():
            path = client/'Assets/Data/Scenes/FirstBattle/Effects'/filename
        result['reusedEffects'][key] = dict(path=path.relative_to(client).as_posix(), sha256=digest(path))
    history = json.loads((ROOT/'tools/hero-system/completion/representative-resources.json').read_bytes())
    for key in sorted(SOUNDS):
        row, = [r for r in history['audioImports'] if r['key']==key]
        path = client/row['destination']
        assert digest(ROOT/row['originalSource']) == row['originalSha256'] and digest(path) == row['sha256']
        result['audioImports'].append(dict(row, source=str(path)))
    save('media.json',result)


def check_tables():
    models = exported('FightModel')
    learned = exported('FightModelSkill')
    skills = exported('FightSkill')
    plays = exported('FightPlay')
    bullets = exported('FightProjectile')
    levels = list(original('herolevel').values())
    assert set(HEROES)==set(MAPS)==set(exported('HeroResource'))
    for i,h in HEROES.items():
        init = MAPS[i]['StarMapToSkillList'][str(h['InitStar'])]
        assert learned[i]['SkillIDs']==init, i
        expect = dict(AttackPlayID=h['AttackPlayId'],RebirthPlayID=h['RebirthPlayId'],
                      Speed=hero_speed(levels,h),TradeType=h['TradeType']['value'],Column=h['Column'])
        active, = [SKILLS[j] for j in init if SKILLS[j]['SkillType']['value']==1]
        expect.update(SkillPlayID=active['PlayId'],SkillID=active['ID'],
                      SkillRounds=active['CD'],InitialSkillRound=active['InitCD'])
        for k,v in expect.items():
            assert models[i][k]==v, (i,k,v,models[i][k])
    effects=exported('FightSkillEffect')
    buffs=exported('FightBuff')
    used=set()
    for i in LEARNED:
        r=SKILLS[i]
        trigger=r['Trigger']
        target=r['Target']
        expect=dict(PlayID=r['PlayId'],SkillType=r['SkillType']['value'],Cooldown=r['CD'],
                    InitCooldown=r['InitCD'],Order=r['Order'],AddAct=r['AddAct'],
                    TriggerType=trigger['Type']['value'],TriggerNum=trigger['Num'],TriggerPercent=trigger['Percent'],
                    TargetType=target['Type']['value'],TargetNum=target['Num'],TargetIDs=target['Ids'],
                    EffectIDs=r['Effects'])
        for k,v in expect.items():
            assert skills[i][k]==v, (i,k,v,skills[i][k])
        used.update(r['Effects'])
    for key in used:
        buff=effects[key]['BuffID']
        assert not buff or buff in buffs, (key,buff)
    for i in PLAYS:
        for table, expected in [(plays,play_fields(SOURCE[i])),(bullets,projectile(SOURCE[i]) if SOURCE[i]['FireBullet'] else {})]:
            for k,v in expected.items():
                assert table[i][k]==v,(i,k,v,table[i][k])
    print(dict(heroes=len(HEROES),stars=sum(len(m['StarMapToSkillList']) for m in MAPS.values()),
               skills=len(LEARNED),skillEffects=len(used),plays=len(PLAYS),bullets=sum(bool(SOURCE[i]['FireBullet']) for i in PLAYS),
               casts=len(CASTS),effects=len(NAMES),sounds=len(SOUNDS)))



def geometry(path, verify):
    report=json.loads(path.read_bytes())
    assert report['ok']
    measurements={r['heroId']:r for r in report['geometry']}
    assert len(measurements)==len(report['geometry']) and measurements.keys()==HEROES.keys()
    catalog=json.loads((WORK/'representative-resources.json').read_bytes())
    paths={r['heroId']:r['nativePath'] for r in catalog['models']}
    rows=[]
    models=exported('FightModel')
    for i,r in sorted(measurements.items()):
        assert r['skeletonPath']==paths[i] and guid(client/paths[i])==r['guid'], (i,r)
        h=r['displayHeight']
        assert h>0
        if struct.pack('<f',models[i]['DisplayHeight'])!=struct.pack('<f',h):
            rows.append(dict(ID=i,DisplayHeight=h))
    if verify:
        assert not rows,rows
    else:
        save('fight-plan.json',dict(sheets=[dict(file='propFight.xlsx',sheet='FightModel',
             fields=[],rows=rows)] if rows else [],nativeSha256=digest(path)))
    print('native',len(measurements),'different heights',len(rows))


def verify_rooms():
    media=json.loads((WORK/'media.json').read_bytes())
    allowed={}
    for name,row in media['reusedEffects'].items():
        path=client/row['path']
        assert digest(path)==row['sha256']
        allowed[name]={guid(path)}
        alternate=client/'Assets/Data/Scenes/FirstBattle/Effects'/path.name
        if alternate.is_file():
            allowed[name].add(guid(alternate))
    for row in media['audioImports']:
        path=client/row['destination']
        assert digest(path)==row['sha256']
        allowed[row['key']]={guid(path)}
    buffs={r['Particle'] for r in exported('FightBuffPlay').values()}
    rooms=list((client/'Assets/Data/Scenes').glob('*/map_*.prefab'))
    rooms.extend(client/'Assets/Data/Widgets'/p for p in ['Tower/BossBattleScene.prefab','Arena/ArenaBattleScene.prefab'])
    errors=[]
    checked=[]
    for path in rooms:
        raw=read(path)
        if 'sourceEffectKeys:' not in raw:
            continue
        checked.append(path.stem)
        for field in ['monsterIds','nativeModelIds','textModelIds']:
            if HEROES.keys()-set(keys(raw,field)):
                errors.append((path.stem,field,'incomplete'))
        def validate(name,line,field):
            if name is None:
                valid='{fileID: 0}' in line
            else:
                valid=any('guid: '+g in line for g in allowed[name])
            if not valid:
                errors.append((path.stem,field,name,line))
        for k,v,expected in [('sourceParticleKeys','sourceParticlePrefabs',CASTS),
                             ('buffParticleKeys','buffParticlePrefabs',buffs),
                             ('soundKeys','soundClips',SOUNDS)]:
            names=[x[4:].strip(chr(34)) for x in lines(raw,k)]
            values=lines(raw,v)
            assert len(names)==len(values)==len(set(names)), (path,k)
            for name in sorted(expected):
                line=values[names.index(name)] if name in names else ''
                if k=='buffParticleKeys':
                    if 'guid: ' not in line:
                        errors.append((path.stem,k,name))
                else:
                    validate(name,line,k)
        ids=keys(raw,'sourceEffectKeys')
        fields=['sourceCastEffects','sourceHitEffects','sourceProjectileEffects']
        arrays=[lines(raw,k) for k in fields]
        assert all(len(a)==len(ids) for a in arrays)
        for i in PLAYS:
            if i not in ids:
                errors.append((path.stem,'play',i))
                continue
            play=SOURCE[i]
            expected=[play['Particles'][0]['Name'] if play['Particles'] else None,
                      play['HitParticle']['Name'] if play['HitParticle'] else None,
                      play['BulletParam']['Particle'] if play['BulletParam'] else None]
            for field,array,name in zip(fields,arrays,expected):
                validate(name,array[ids.index(i)],field)
    print('checked rooms',sorted(checked))
    assert len(checked)>=13 and not errors, (len(errors),errors[:6])


if __name__=='__main__':
    if not __debug__:
        raise RuntimeError('Assertions required')
    parser=argparse.ArgumentParser()
    parser.add_argument('--stage',action='store_true')
    parser.add_argument('--native',type=Path)
    parser.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    if args.stage:
        stage()
    check_tables()

    if args.native:
        geometry(args.native,args.verify)
    if args.verify:
        verify_rooms()
