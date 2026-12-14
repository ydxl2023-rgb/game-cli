"""Prepare native NPC, particle, font, audio and counter-point source dependencies."""
import importlib.util
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys

from prepare_resources import ROOT, HERE, REPORT, WORK, file_record, save, sha

sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy


def main():
    names = ['npc_ui_forgingtable', 'npc_ui_diningcar', 'npc_ui_tailor',
             'npc_forgingtable_2', 'npc_diningcar_2', 'npc_tailor']
    manifest = ROOT / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
    recovery = WORK / 'recovery'
    spec = importlib.util.spec_from_file_location('equipment_recovery', ROOT / 'tools/prebattle-fidelity/recover-assets.py')
    helper = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(helper)
    helper.ROOT = recovery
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
    arguments = sys.argv
    sys.argv = ['recover-assets.py', '--manifest', str(manifest), '--base-url',
                'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_spines_' + name + '.bundle' for name in names]]
    try:
        helper.main()
    finally:
        sys.argv = arguments
        UnityPy.load = loader

    original_map = json.loads((ROOT / 'extracted-resources/path-manifest.json').read_bytes())['files']
    source_map = {r['restored_path']: r for r in original_map}
    spines = []
    for name in names:
        bundle = next((recovery / 'research/downloaded-bundles').glob('assets_data_spines_' + name + '_*.bundle'))
        environment = load_verified(bundle)
        objects = [dict(cab=o.assets_file.name, pathId=str(o.path_id), type=o.type.name,
                        rawSha256=sha(o.get_raw_data())) for o in environment.objects if o.type.name != 'AssetBundle']
        inputs = []
        folder = ROOT / 'extracted-resources/assets/data/spines' / name
        for source in sorted(folder.glob('*')):
            if not source.is_file() or source.suffix == '.obj':
                continue
            key = source.relative_to(ROOT).as_posix()
            row = source_map[key]
            assert sha(source.read_bytes()) == row['sha256'], source
            # Preserve case of original atlas pages (PMA and additive materials included).
            destination = 'Assets/Data/Widgets/Blacksmith/Resources/Spine/' + name + '/' + source.name
            if not name.startswith('npc_ui_'):
                destination = 'Assets/Data/Scenes/Town/Spine/' + name + '/' + source.name
            output = WORK / 'staging/client' / destination
            output.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, output)
            inputs.append(dict(source=file_record(source), prepared=file_record(output),
                destination=destination, originalAssetId=row['asset_id'], originalBundle=row['source'],
                originalPath=row['original_path'], action='staged-source-for-native-assembly'))
        skeleton = json.loads((folder / (name + '_skeletondata.asset.json')).read_bytes())
        atlas = (folder / (name + '.atlas.txt')).read_text(encoding='utf8')
        pages = re.findall(r'^([^\r\n]+\.png)\s*$', atlas, re.M)
        assert pages and all((folder / page).is_file() for page in pages), (name, pages)
        spines.append(dict(name=name, bundle=file_record(bundle),
            provenance=file_record(bundle.with_suffix('.bundle.provenance.json')),
            objects=objects, inputs=inputs, atlasPages=pages, pma='pma:true' in atlas,
            scale=skeleton['scale'], defaultMix=skeleton['defaultMix'],
            blendModeMaterials=skeleton['blendModeMaterials']))

    # Existing collector preserves particle hierarchy, material parameters, mesh PathIDs and textures.
    subprocess.run([sys.executable, str(ROOT / 'tools/prebattle-fidelity/collect-effects.py'),
        'e_ui_wuping_huode_1', '--folder', 'Assets/Data/Widgets/Blacksmith/Resources/Effects',
        '--mesh-identity-paths', '--output-root', str(WORK / 'staging'),
        '--evidence-prefix', 'tools/equipment-system/resources/item-arrival'], check=True)
    effects = json.loads((REPORT / 'item-arrival-imports.json').read_bytes())
    for row in effects['assets']:
        row['prepared'] = file_record(WORK / 'staging/client' / row['destination'])
        assert row['prepared']['sha256'] == row['sha256']
    save(REPORT / 'item-arrival-imports.json', effects)

    reused = []
    paths = ['Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf',
             'Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf',
             'Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png',
             'Assets/Data/Widgets/Shop/Resources/Sounds/ui_short.wav',
             'Assets/Data/Scenes/Town/Spine/role_01/Skeleton.asset',
             'Assets/Data/Widgets/Shop/Spine/Skeleton.asset',
             'Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/e_ui_shangdian_shengji_1.prefab',
             'Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/e_ui_shangdian_shengji_2.prefab',
             'Assets/Data/Widgets/Battle/SourceBattleParticle.shader']
    for relative in paths:
        path = ROOT / 'client' / relative
        meta = path.with_suffix(path.suffix + '.meta')
        assert path.is_file() and meta.is_file(), relative
        reused.append(dict(**file_record(path), metadata=file_record(meta),
            guid=re.search(r'^guid: (\w+)', meta.read_text(), re.M).group(1)))
    font = ROOT / 'tools/shop-market-system/resources/bitmap-font.json'
    audio = ROOT / 'extracted-resources/assets/data/audios/sound/ui_short.0.m4a'
    shader_sources = []
    shader_pairs = [
        ('extracted-resources/assets/plugins/spine/runtime/spine-unity/shaders/spine-skeleton.shader.json',
         'client/Assets/Plugins/Spine/Runtime/spine-unity/Shaders/Spine-Skeleton.shader', '-905636281508599772'),
        ('extracted-resources/assets/plugins/spine/runtime/spine-unity/shaders/blendmodes/spine-skeleton-pma-additive.shader.json',
         'client/Assets/Plugins/Spine/Runtime/spine-unity/Shaders/BlendModes/Spine-Skeleton-PMA-Additive.shader', '3925847767158781386'),
        ('extracted-resources/assets/data/shaders/fxshader.shader.json',
         'client/Assets/Data/Widgets/Battle/SourceBattleParticle.shader', '6343347784163577601')]
    for source, installed, path_id in shader_pairs:
        assert source in source_map and (ROOT / installed).is_file(), (source, installed)
        assert sha((ROOT / source).read_bytes()) == source_map[source]['sha256']
        shader_sources.append(dict(source=file_record(ROOT / source), installed=file_record(ROOT / installed),
            originalPathId=path_id, originalAssetId=source_map[source]['asset_id']))
    shared_evidence = [ROOT / 'tools/shop-market-system/resources/dependencies.json',
                       ROOT / 'tools/building-system/logic/world-models/manifest.json',
                       ROOT / 'tools/building-system/logic/construction-anchor/original-anchor-graph.json',
                       ROOT / 'tools/equipment-purchase/a/resource-inventory.json']
    scene_path = ROOT / 'tools/main-scene/scene.json'
    nodes = json.loads(scene_path.read_bytes())['nodes']
    by_id = {r['id']: r for r in nodes}
    wanted = {'Point_60002', 'Point_60003', 'Point_60016', 'NPC_forgingtable_2', 'NPC_diningcar_2', 'NPC_tailor',
              'WeaponStore_60002', 'AccessoriesStore_60003', 'Armor_60016'}
    selected = [r for r in nodes if r['name'] in wanted]
    assert wanted <= {r['name'] for r in selected}
    # Include parents; positions are original local coordinates, never mislabeled world positions.
    ancestors = {}
    for row in selected:
        parent = row.get('parent')
        while parent in by_id and parent not in ancestors:
            ancestors[parent] = by_id[parent]
            parent = by_id[parent].get('parent')
    save(REPORT / 'world-points.json', dict(source=file_record(scene_path), nodes=selected,
        ancestors=list(ancestors.values()), limits='Original local transforms and original scene PathIDs. '
        'Native Home bindings and world route verification belong to implementation.'))
    save(REPORT / 'dependencies.json', dict(manifest=file_record(manifest), spines=spines,
        reused=reused, bitmapFont=file_record(font), clickAudioOriginal=file_record(audio),
        shaders=shader_sources, particleProgram=file_record(ROOT / 'tools/multi-party-battle/b/source-skill-shader-v10/program-1.glsl'),
        sharedEvidence=[file_record(p) for p in shared_evidence],
        effectSource=file_record(REPORT / 'item-arrival-source.json'),
        effectImports=file_record(REPORT / 'item-arrival-imports.json'),
        limits='No native skeleton/material/prefab creation, compilation or visual playback. '
        'Original Spine source materials and blend-mode metadata are preserved, not replaced with default UI materials. '
        'UI sound follows the existing shared short-click asset; no new equipment-specific sound is inferred.'))
    print(json.dumps(dict(spines=len(spines), reused=len(reused), scenePoints=len(selected),
                          particleAssets=len(effects['assets']))))


if __name__ == '__main__':
    main()
