"""Recover only the original actors and particles needed by the completion representatives.

Reuse the installed manifest recovery and native particle collector. Outputs and
download caches stay in Library; the small identity/index report stays here.
"""
import hashlib
import importlib.util
import json
import sys
import argparse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
WORK = ROOT / 'client/Library/GameCLI/HeroSystem/completion/resources'
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    value = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(value)
    return value


def native(bundle_path, container):
    # Same original Transform traversal as MW-068 prepare_resource_request.native.
    environment = UnityPy.load(str(bundle_path))
    declared = []
    for bundle in environment.objects:
        if bundle.type.name != 'AssetBundle':
            continue
        for location, entry in bundle.read_typetree()['m_Container']:
            if location == container:
                candidate = bundle.assets_file.objects[entry['asset']['m_PathID']]
                if candidate.type.name == 'GameObject':
                    declared.append(candidate)
    assert len(declared) == 1, (container, len(declared))
    obj = declared[0]
    objects = obj.assets_file.objects
    root = obj.read_typetree()
    transform_id = next(item['component']['m_PathID'] for item in root['m_Component']
                        if objects[item['component']['m_PathID']].type.name == 'Transform')
    nodes = []

    def walk(current_id, parent):
        transform = objects[current_id].read_typetree()
        object_id = transform['m_GameObject']['m_PathID']
        current = objects[object_id].read_typetree()
        label = parent + '/' + current['m_Name']
        components = []
        for component in current['m_Component']:
            reader = objects[component['component']['m_PathID']]
            if reader.type.name in ('MeshRenderer', 'MeshFilter', 'SkinnedMeshRenderer'):
                components.append(dict(type=reader.type.name, pathId=str(reader.path_id),
                                       tree=reader.read_typetree(), rawSha256=hashlib.sha256(reader.get_raw_data()).hexdigest()))
        nodes.append(dict(path=label, name=current['m_Name'], transformPathId=str(current_id),
                          gameObjectPathId=str(object_id), position=transform['m_LocalPosition'],
                          scale=transform['m_LocalScale'], rotation=transform['m_LocalRotation'], components=components,
                          serializedTransformSha256=hashlib.sha256(objects[current_id].get_raw_data()).hexdigest()))
        for child in transform['m_Children']:
            walk(child['m_PathID'], label)

    walk(transform_id, '')
    return dict(bundle=str(bundle_path), bundleSha256=digest(bundle_path), container=container,
                cab=obj.assets_file.name, gameObjectPathId=str(obj.path_id), nodes=nodes)


def main():
    WORK.mkdir(parents=True, exist_ok=True)
    plays = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbskillplay.json').read_bytes())}
    selected = [plays[key] for key in [2004501, 2004502, 2003201, 2005501, 2005201, 2005801, 2005301, 2006101]]
    names = set()
    for row in selected:
        names.update(particle['Name'] for particle in row['Particles'])
        if row['HitParticle']:
            names.add(row['HitParticle']['Name'])
        if row['BulletParam']:
            names.add(row['BulletParam']['Particle'])
    models = ['hero_20032', 'hero_20045', 'hero_20052', 'hero_20053', 'hero_20055', 'hero_20058', 'hero_20061']
    tool = module('hero_resource_recovery', ROOT / 'tools/prebattle-fidelity/recover-assets.py')
    recovery = WORK / 'recovery'
    tool.ROOT = Path('\\\\?\\' + str(recovery))
    sys.argv = ['recover-assets.py', '--manifest',
                str(ROOT / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
                '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_spines_' + name + '.bundle' for name in models],
                *['assets_data_effects_prefabs_' + name.replace('/', '_') + '.bundle' for name in sorted(names)]]
    loader = UnityPy.load
    def load_verified(*paths):
        environment = loader(*[Path(path).read_bytes() for path in paths])
        seen = set()
        while set(environment.cabs) - seen:
            for key, cab in list(environment.cabs.items()):
                if key not in seen and hasattr(cab, 'container'):
                    cab.container.parse_preload_table()
                seen.add(key)
        return environment
    UnityPy.load = load_verified
    try:
        tool.main()
    finally:
        UnityPy.load = loader
    folder = recovery / 'research/downloaded-bundles'
    report = dict(models=[], plays=selected, particles=sorted(names),
                  limits='Only 145 enters business configuration; other actors are isolated playback representatives.')
    for name in models:
        bundle = next(folder.glob('assets_data_spines_' + name + '_*.bundle'))
        item = native(bundle, 'assets/data/spines/' + name + '/' + name + '.prefab')
        item.update(name=name, heroId=100 + int(name[-2:]), imports=[])
        for suffix in ['.png', '.atlas.txt', '.skel.bytes']:
            source = recovery / 'extracted-resources/assets/data/spines' / name / (name + suffix)
            assert source.is_file(), source
            item['imports'].append(dict(source=str(source), sha256=digest(source),
                                        destination='Assets/Data/Scenes/FirstBattle/' + name + '/' + source.name))
        report['models'].append(item)
    collector = ROOT / 'tools/prebattle-fidelity/collect-effects.py'
    code = collector.read_text(encoding='utf8').replace(
        'path=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest()',
        'path=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest()')
    sys.argv = [str(collector), *sorted(names), '--folder', 'Assets/Data/Widgets/Battle/RecoveredSkills',
                '--mesh-identity-paths', '--bundle-directory', str(folder), '--output-root', str(WORK / 'staging'),
                '--evidence-prefix', str(WORK / 'effects')]
    exec(compile(code, str(collector), 'exec'), {'__file__': str(collector), '__name__': '__main__'})
    imports = json.loads((WORK / 'effects-imports.json').read_bytes())
    for row in imports['assets']:
        row['source'] = str(WORK / 'staging/client' / row['destination'])
        current = ROOT / 'client' / row['destination']
        assert not current.exists() or digest(current) == row['sha256'], row['destination']
    report['effectImports'] = imports
    report['effectSource'] = str(WORK / 'effects-source.json')
    report['effectSourceSha256'] = digest(WORK / 'effects-source.json')
    enrich(report)
    (HERE / 'representative-resources.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(models=len(models), effects=len(names), imports=len(imports['assets']))))


def enrich(report):
    heroes = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_bytes())}
    for row in report['models']:
        path = WORK / 'recovery/extracted-resources/assets/data/spines' / row['name'] / (row['name'] + '_skeletondata.asset.json')
        row['skeletonScale'] = json.loads(path.read_bytes())['scale']
        row['skeletonSourceSha256'] = digest(path)
        row['column'] = heroes[row['heroId']]['Column']
    audio = WORK / 'audio/A_Sfx_Tree_Impact_01.wav'
    report['audioImports'] = [dict(key='A_Sfx_Tree_Impact_01', source=str(audio), sha256=digest(audio),
        originalSource='extracted-resources/assets/data/audios/sound/a_sfx_tree_impact_01.0.m4a',
        originalSha256=digest(ROOT / 'extracted-resources/assets/data/audios/sound/a_sfx_tree_impact_01.0.m4a'),
        destination='Assets/Data/Widgets/Battle/Sounds/A_Sfx_Tree_Impact_01.wav')]
    report['businessRepresentatives'] = [145]
    hero = heroes[145]
    report['deployment'] = [dict(heroId=145,
        body='Assets/Data/Widgets/Hero/Images/' + hero['BodyIcon'].split('/')[-1] + '.png',
        half='Assets/Data/Widgets/Hero/Images/' + hero['HalfIcon'].split('/')[-1] + '.png',
        frame='Assets/Data/Widgets/Hero/Images/card_5.png', ribbon='Assets/Data/Widgets/Hero/Images/card_5_1.png',
        source='HeroDeployListCom -> Common/HeroMainCom quality index4/page7 Gear7 bg/n40')]
    installed = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/FightPlayConfig.bytes').read_bytes())['data']
    plays = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbskillplay.json').read_bytes())}
    report['installedCastMappings'] = [dict(playId=int(key), name=plays[int(key)]['Particles'][0]['Name'])
        for key in installed if len(plays[int(key)]['Particles']) == 1]


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--enrich-existing', action='store_true')
    args = parser.parse_args()
    if args.enrich_existing:
        path = HERE / 'representative-resources.json'
        report = json.loads(path.read_bytes())
        enrich(report)
        path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    else:
        main()
