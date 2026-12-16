"""Collect the downloaded opening effects and their original dependency data."""
from pathlib import Path
import json
import sys
import hashlib
import argparse

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy

cache = ROOT / 'wxecf0e106809a477d/game-cache/StreamingAssets'
download = ROOT / 'research/downloaded-bundles'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('names', nargs='*')
parser.add_argument('--folder', default='Assets/Data/Scenes/Home/Opening/Recovered')
parser.add_argument('--evidence-prefix')
parser.add_argument('--mesh-identity-paths', action='store_true',
                    help='Retain distinct original mesh PathIDs when source objects share a name.')
parser.add_argument('--dependency-bundle', type=Path, action='append', default=[],
                    help='Additional source bundle containing an externally referenced asset.')
parser.add_argument('--bundle-directory', type=Path, help='Additional verified original bundle directory.')
parser.add_argument('--output-root', type=Path, help='Isolated output root; source lookup still uses this product.')
parser.add_argument('--reference-root', type=Path, help='Read original bundles from this explicit product root.')
parser.add_argument('--evidence-output-root', type=Path, help='Write evidence beneath this explicit isolation root.')
args = parser.parse_args()
if args.reference_root:
    ROOT = args.reference_root.resolve()
    cache = ROOT / 'wxecf0e106809a477d/game-cache/StreamingAssets'
    download = ROOT / 'research/downloaded-bundles'
output_root = args.output_root.resolve() if args.output_root else ROOT
assets = output_root / 'client' / args.folder
assets.mkdir(parents=True, exist_ok=True)
names = ('e_jiaoshui_1', 'e_scene_xinshou_point_1', 'e_guide1_initial_1_fire',
         'e_scene_jianzhu_fire_auction_1', 'e_scene_jianzhu_fire_hotel_1', 'e_scene_jianzhu_fire_priest_1')
if args.names:
    names = tuple(args.names)
search_paths = [args.bundle_directory, download] if args.bundle_directory else [download]
bundles = [next(path for directory in search_paths
                for path in directory.glob('assets_data_effects_prefabs_' + name.replace('/', '_').replace(' ', '_') + '_*.bundle'))
           for name in names]
for name in ('materials', 'models', 'textures'):
    matches = list(cache.glob('assets_data_effects_' + name + '_*.bundle'))
    bundles.append(matches[0] if matches else next(download.glob('assets_data_effects_' + name + '_*.bundle')))
bundles.extend(args.dependency_bundle)
environment = UnityPy.load(*map(str, bundles))
imports = {}


def record_import(pointer, path, purpose):
    obj = pointer.deref()
    imports[path.name] = dict(source_file=obj.assets_file.name, path_id=str(pointer.path_id),
        type=obj.type.name, destination=path.relative_to(output_root / 'client').as_posix(),
        sha256=hashlib.sha256(path.read_bytes()).hexdigest(), purpose=purpose)


def native_tree(pointer):
    obj = pointer.deref()
    data = obj.read_typetree()

    def versions(value, node):
        if isinstance(value, dict):
            if node.m_Version > 1:
                value['serializedVersion'] = str(node.m_Version)
            for child in node.m_Children:
                if child.m_Name in value:
                    versions(value[child.m_Name], child)
        elif isinstance(value, list) and node.m_Children:
            array = node if node.m_Type == 'Array' else node.m_Children[0]
            item = next(child for child in array.m_Children if child.m_Name == 'data')
            for entry in value:
                versions(entry, item)

    versions(data, obj._get_typetree_node())
    return data


def collect(pointer):
    transform = pointer.read()
    game_object = transform.m_GameObject.read()
    result = dict(name=game_object.m_Name, active=game_object.m_IsActive, transform=pointer.read_typetree(), children=[])
    result['outputFolder'] = args.folder
    for component in game_object.m_Component:
        obj = component.component
        if obj.type.name == 'ParticleSystem':
            result['particles'] = native_tree(obj)
            sprites = []
            for entry in obj.read().UVModule.sprites:
                pointer = entry.sprite
                if not pointer.path_id:
                    sprites.append(None)
                    continue
                sprite = pointer.read()
                path = assets / ('sprite_' + sprite.m_Name + '.png')
                sprite.image.save(path)
                record_import(pointer, path, 'Particle texture-sheet sprite')
                sprites.append(dict(path=path.relative_to(output_root / 'client').as_posix(),
                    path_id=str(pointer.path_id), source_file=pointer.deref().assets_file.name))
            result['sprites'] = sprites
        elif obj.type.name == 'SpriteRenderer':
            renderer = obj.read()
            sprite = renderer.m_Sprite.read()
            path = assets / ('sprite_' + sprite.m_Name + '.png')
            sprite.image.save(path)
            record_import(renderer.m_Sprite, path, 'Original construction tool sprite')
            result['spriteRenderer'] = native_tree(obj)
            result['toolSprite'] = dict(path=path.relative_to(output_root / 'client').as_posix(),
                pixelsPerUnit=sprite.m_PixelsToUnits, pivot=dict(x=sprite.m_Pivot.x,y=sprite.m_Pivot.y))
        elif obj.type.name == 'ParticleSystemRenderer':
            result['renderer'] = native_tree(obj)
            renderer = obj.read()
            if not renderer.m_Materials or not renderer.m_Materials[0].path_id:
                continue
            material = renderer.m_Materials[0].read()
            result['material'] = renderer.m_Materials[0].read_typetree()
            textures = {}
            for key, value in material.m_SavedProperties.m_TexEnvs:
                if value.m_Texture.path_id:
                    texture = value.m_Texture.read()
                    path = assets / (texture.m_Name + '.png')
                    texture.image.save(path)
                    record_import(value.m_Texture, path, 'Original particle material texture')
                    textures[key] = path.relative_to(output_root / 'client').as_posix()
            result['textures'] = textures
            if len(renderer.m_Materials) > 1:
                trail_pointer = renderer.m_Materials[1]
                trail = trail_pointer.read()
                trail_textures = {}
                for key, value in trail.m_SavedProperties.m_TexEnvs:
                    if value.m_Texture.path_id:
                        texture = value.m_Texture.read()
                        path = assets / (texture.m_Name + '.png')
                        texture.image.save(path)
                        record_import(value.m_Texture, path, 'Original particle trail material texture')
                        trail_textures[key] = path.relative_to(output_root / 'client').as_posix()
                result['trail'] = dict(material=trail_pointer.read_typetree(), textures=trail_textures,
                    outputFolder=args.folder)
            if renderer.m_Mesh.path_id and renderer.m_Mesh.m_FileID > 0 and 'unity default resources' in str(renderer.m_Mesh.assetsfile.externals[renderer.m_Mesh.m_FileID - 1].path).lower():
                result['builtinMesh'] = renderer.m_Mesh.path_id
                continue
            if renderer.m_Mesh.path_id:
                mesh = renderer.m_Mesh.read()
                suffix = '_' + str(renderer.m_Mesh.path_id) if args.mesh_identity_paths else ''
                path = assets / (mesh.m_Name + suffix + '.obj')
                path.write_text(mesh.export(), encoding='utf-8')
                record_import(renderer.m_Mesh, path, 'Original particle mesh')
                result['mesh'] = path.relative_to(output_root / 'client').as_posix()
    result['children'] = [collect(child) for child in transform.m_Children]
    return result


records = []
for name in names:
    # UnityPy may retain the same container path for a prefab and several mesh subassets.
    # Preserve the container mapping and select its uniquely typed GameObject pointer.
    location = 'assets/data/effects/prefabs/' + name + '.prefab'
    matches = []
    for bundle in environment.objects:
        if bundle.type.name != 'AssetBundle':
            continue
        for path, entry in bundle.read_typetree()['m_Container']:
            if path != location:
                continue
            pointer = entry['asset']
            assert pointer['m_FileID'] == 0, (location, 'External root needs explicit source resolution')
            candidate = bundle.assets_file.objects[pointer['m_PathID']]
            if candidate.type.name == 'GameObject':
                matches.append(candidate)
    assert len(matches) == 1, (name, len(matches))
    root = matches[0].read()
    record = collect(root.m_Component[0].component)
    record['sourceIdentity'] = dict(container=location, cab=matches[0].assets_file.name,
                                   gameObjectPathId=str(matches[0].path_id),
                                   sha256=hashlib.sha256(matches[0].get_raw_data()).hexdigest())
    records.append(record)
prefix = 'arrow' if names == ('e_ui_jiantou_1',) else 'smoke' if names == ('e_jianzhu_jiesuo_priest_smoke_1',) else 'recruit' if names == ('e_chouka_2',) else 'effects'
evidence_root = args.evidence_output_root.resolve() if args.evidence_output_root else ROOT
path = evidence_root / ((args.evidence_prefix or 'tools/prebattle-fidelity/' + prefix) + '-source.json')
path.parent.mkdir(parents=True, exist_ok=True)
path.write_text(json.dumps(records, indent=2, ensure_ascii=False), encoding='utf-8')
sources = [dict(path=path.relative_to(ROOT).as_posix() if path.is_relative_to(ROOT) else str(path.resolve()),
               sha256=hashlib.sha256(path.read_bytes()).hexdigest())
           for path in bundles]
path.with_name(path.stem.replace('-source','-imports') + '.json').write_text(json.dumps(dict(bundles=sources,
    assets=list(imports.values())), indent=2, ensure_ascii=False), encoding='utf-8')
print(json.dumps(dict(effects=[row['name'] for row in records], dependencies=len(list(assets.iterdir())))))
