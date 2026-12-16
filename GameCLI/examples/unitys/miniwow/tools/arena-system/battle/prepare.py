"""Prepare arena model/skill rows and the native actor mounts from the product's local v106 cache."""
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/hero-system/completion'))
from prepare_playback_config import original, exported, new_play, play_fields, projectile, hero_speed
from prepare_resources import native, digest, UnityPy

WORK = ROOT / 'client/Library/GameCLI/ArenaSystem/battle'
CACHE = ROOT / 'client/Library/GameCLI/Continuous/cache106'
DEST = 'Assets/Data/Widgets/Battle/RecoveredSkills'


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf8')


def prepare(roster='rankpvprobothero', room='arenabattlescene', dependencies=()):
    WORK.mkdir(exist_ok=True, parents=True)
    robots = original(roster)
    heroes = original('hero')
    maps = exported('HeroSkillMap')
    skills = exported('FightSkill')
    models = exported('FightModel')
    plays = original('skillplay')
    levels = list(original('herolevel').values())
    ids = {row['Hero'] for row in robots.values()}
    enabled = {key for key,row in exported('HeroResource').items() if row['BattleReady']}
    selected = {skill for row in robots.values() for skill in maps[row['Hero']*1000+row['Star']]['Skills']}
    selected.update(skill for row in maps.values() if row['HeroID'] in enabled for skill in row['Skills'])
    # Resolve delegated skills before indexing particle timelines and projectiles.
    delegated = {target for key in selected if skills[key]['TargetType'] == 20
                 for target in skills[key]['TargetIDs']}
    assert all(skills[key]['TargetType'] != 20 for key in delegated)
    selected.update(delegated)
    play_ids = {skills[key]['PlayID'] for key in selected}
    play_ids.update(heroes[key]['AttackPlayId'] for key in ids|enabled)
    play_ids.update(heroes[key]['RebirthPlayId'] for key in ids|enabled)
    play_ids.discard(0)
    missing = play_ids - exported('FightPlay').keys()
    model_rows = []
    mappings = []
    geometry = []
    actor_imports = []
    for key in sorted(ids|enabled):
        hero = heroes[key]
        name = hero['FightModel'][0].split('/')[0]
        source = next(CACHE.glob('assets_data_spines_' + name + '_*.bundle'))
        mount = native(source, f'assets/data/spines/{name}/{name}.prefab')
        mesh, = [node for node in mount['nodes']
                 if any(item['type']=='MeshRenderer' for item in node['components'])]
        points = {node['name']:node['position'] for node in mount['nodes']}
        skeleton = next((path for path in [f'Assets/Data/Scenes/{part}/{name}/Skeleton.asset'
            for part in ('FirstBattle','Town/Spine')] if (ROOT/'client'/path).exists()), None)
        if skeleton is None:
            folder = Path('Assets/Data/Scenes/FirstBattle')/name
            skeleton = (folder/'Skeleton.asset').as_posix()
            target = WORK/'staging/client'/folder
            target.mkdir(parents=True,exist_ok=True)
            bundle = UnityPy.load(str(source))
            for item in bundle.objects:
                if item.type.name=='Texture2D':
                    data = item.read()
                    assert data.m_Name==name
                    path = target/(name+'.png')
                    data.image.save(path)
                elif item.type.name=='TextAsset':
                    data = item.read()
                    suffix = '.bytes' if data.m_Name.endswith('.skel') else '.txt'
                    path = target/(data.m_Name+suffix)
                    path.write_bytes(data.m_Script.encode('utf-8','surrogateescape'))
                else:
                    continue
                actor_imports.append(dict(destination=(folder/path.name).as_posix(),sha256=digest(path)))
            assert all((target/(name+suffix)).is_file() for suffix in ('.png','.atlas.txt','.skel.bytes'))
        geometry.append(dict(id=key, bundle=source.name, sha256=digest(source), pathID=mount['gameObjectPathId'],
            skeleton=skeleton, column=hero['Column'], position=mesh['position'], scale=mesh['scale'],
            rotation=mesh['rotation'], order=next(c['tree']['m_SortingOrder'] for c in mesh['components']
              if c['type']=='MeshRenderer'), **{k:points[k] for k in ('Text','hit_1','hit_2','hit_3')}))
        if key in models:
            continue
        learned = maps[key*1000+hero['InitStar']]['Skills']
        active = next(skills[i] for i in learned if skills[i]['PlayID'])
        row = {k:False if isinstance(v,bool) else 0 for k,v in models[125].items()}
        detail = original('heroskill')[active['ID']]
        row.update(ID=key, AttackPlayID=hero['AttackPlayId'], SkillPlayID=active['PlayID'],
                   SkillID=active['ID'], SkillRounds=detail['CD'], InitialSkillRound=detail['InitCD'],
                   TradeType=hero['TradeType']['value'], Column=hero['Column'], Level=1,
                   RebirthPlayID=hero['RebirthPlayId'], Speed=hero_speed(levels,hero),
                   DisplayHeight=points['Text']['y'])
        model_rows.append(row)
        mappings.append(dict(ID=key, SkillIDs=learned, BasicSkillID=0, InitialBuffIDs=[]))
    play_rows = []
    projectiles = []
    bindings = []
    names = set()
    for key in sorted(play_ids):
        source = plays[key]
        if key in missing:
            row = new_play(source, skills)
            row.update(play_fields(source))
            row['CastDelay'] = row['SourceCastDelay']
            play_rows.append(row)
            if source['FireBullet']:
                projectiles.append(projectile(source))
        casts = [p['Name'] for p in source['Particles']]
        hit = (source['HitParticle'] or {}).get('Name')
        bullet = (source['BulletParam'] or {}).get('Particle')
        bindings.append(dict(id=key, casts=casts, hit=hit, bullet=bullet))
        names.update(x for x in [*casts, hit, bullet] if x)
    entries = {'FightModel':model_rows,'FightModelSkill':mappings,'FightPlay':play_rows,'FightProjectile':projectiles}
    write(WORK/'plan.json', dict(sheets=[dict(file='propFight.xlsx', sheet=k, fields=[],rows=v) for k,v in entries.items()]))
    print({k:len(v) for k,v in entries.items()}, flush=True)
    installed = {p.stem:p.relative_to(ROOT/'client').as_posix() for p in (ROOT/'client/Assets/Data/Widgets/Battle').rglob('*.prefab')}
    installed.update({p.stem:p.relative_to(ROOT/'client').as_posix()
                      for p in (ROOT/'client/Assets/Data/Scenes/FirstBattle/Effects').glob('*.prefab')})
    paths = {n:installed.get(Path(n).name, DEST+'/'+Path(n).name+'.prefab') for n in names}
    extra = sorted(n for n in paths if not (ROOT/'client'/paths[n]).exists())
    if not extra and not (WORK/'effects-source.json').exists():
        write(WORK/'effects-source.json', [])
        write(WORK/'effects-imports.json', {'assets': []})
    if extra:
        dependency_args = [arg for path in dependencies for arg in ('--dependency-bundle', str(path))]
        subprocess.run([sys.executable, str(ROOT/'tools/prebattle-fidelity/collect-effects.py'), *extra,
          '--folder', DEST, '--mesh-identity-paths', '--bundle-directory', str(CACHE), *dependency_args,
          '--output-root',str(WORK/'staging'),'--evidence-prefix', str(WORK/'effects')], check=True)
        imports = json.loads((WORK/'effects-imports.json').read_bytes())
        for asset in imports['assets']:
            current = ROOT/'client'/asset['destination']
            assert not current.exists() or digest(current)==asset['sha256'],current
    scene = next(CACHE.glob('assets_data_scenes_common_*.bundle'))
    nodes = native(scene, f'assets/data/scenes/common/{room}.prefab')['nodes']
    write(WORK/'assets.json', dict(models=geometry, actorImports=actor_imports, plays=bindings, paths=paths, scene=scene.name,
          sceneSha256=digest(scene), roots={n['name']:n['position'] for n in nodes}))
    print(len(geometry), len(play_ids), len(extra), flush=True)

if __name__ == '__main__':
    prepare()
