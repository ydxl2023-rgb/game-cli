"""Read-only verification for MW-079 asset inputs and optional imported Unity references."""
from argparse import ArgumentParser
from collections import Counter
import csv
from hashlib import sha256
import json
from pathlib import Path
import re

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / 'client'
RELIC = CLIENT / 'Assets/Data/Widgets/Relic'


def verify_file(row):
    path = CLIENT / row['destination']
    assert path.is_relative_to(CLIENT / 'Assets/Data/Widgets'), path
    assert sha256(path.read_bytes()).hexdigest() == row['sha256'], path
    return path


def metadata(path):
    text = Path(str(path) + '.meta').read_text(encoding='utf-8-sig')
    guid = re.search(r'^guid: ([0-9a-f]{32})$', text, re.M)
    assert guid, path
    return guid[1], text


def verify_sprite(path, row):
    guid, text = metadata(path)
    assert re.search(r'^  spriteMode: 1$', text, re.M), path
    assert re.search(r'^  textureType: 8$', text, re.M), path
    match = re.search(r'spriteBorder: \{x: (.*?), y: (.*?), z: (.*?), w: (.*?)\}', text)
    assert match and [float(x) for x in match.groups()] == row['border'], (path, row['border'])
    return guid


def verify_effects(nodes, textures):
    used = set()
    emitters = Counter()

    def visit(node, root):
        if 'particles' in node:
            emitters[root] += 1
        for container in [node, node.get('trail', {})]:
            used.update(container.get('textures', {}).values())
        for child in node['children']:
            visit(child, root)

    for node in nodes:
        visit(node, node['name'])
    assert used == textures, used ^ textures
    assert len(emitters) == 3, emitters
    return dict(emitters)


def verify_native(nodes, media, emitters):
    spine = RELIC / 'Spine/e_ui_chouka_cangpin_1'

    def refs(owner, *files):
        text = owner.read_text(encoding='utf-8-sig')
        for item in files:
            guid, _ = metadata(item)
            assert 'guid: ' + guid in text, (owner, item)
        return text

    skeleton = refs(spine / 'Skeleton.asset', spine / 'Atlas.asset', spine / (spine.name + '.skel.bytes'))
    scale = float(re.search(r'^  scale: (.+)$', skeleton, re.M)[1])
    assert abs(scale - media['spine']['scale']) < 1e-8
    refs(spine / 'Atlas.asset', spine / 'Skeleton.mat', spine / (spine.name + '.atlas.txt'))
    refs(spine / 'Skeleton.mat', spine / (spine.name + '.png'))

    def materials(node):
        if 'material' in node:
            yield RELIC / 'Effects' / (node['material']['m_Name'] + '.mat')
        for child in node['children']:
            yield from materials(child)

    for node in nodes:
        prefab = RELIC / 'Effects' / (node['name'] + '.prefab')
        text = refs(prefab, *materials(node))
        assert text.count('\nParticleSystem:') == emitters[node['name']], prefab


def verify_prefab(path, nodes, media):
    text = path.read_text(encoding='utf-8-sig')
    for node in nodes:
        prefab = RELIC / 'Effects' / (node['name'] + '.prefab')
        guid, _ = metadata(prefab)
        assert text.count('guid: ' + guid) == 11, prefab
        assert 'ParticleSystem:' in prefab.read_text(encoding='utf-8-sig'), prefab
    stages = re.findall(r'^  stagePosition: (.+)$', text, re.M)
    assert len(stages) == len(set(stages)) == 33, stages
    for asset in [CLIENT / media['video']['destination'], RELIC / 'Spine/e_ui_chouka_cangpin_1/Skeleton.asset']:
        guid, _ = metadata(asset)
        assert 'guid: ' + guid in text, asset


def verify(imported, prefab):
    source = json.loads((HERE / 'source.json').read_text(encoding='utf-8'))
    assert not source['unresolved'], source['unresolved']
    pictures = source['images']
    assert not set(source['urls'].values()) - pictures.keys() - source['components'].keys()
    assert not set(source['icons'].values()) - pictures.keys()
    assert not set(source['smallIcons'].values()) - pictures.keys()
    with (HERE.parent / 'icons.csv').open(encoding='utf-8-sig') as file:
        rows = list(csv.DictReader(file))
    assert len(rows) == 51
    for row in rows:
        assert source['icons'][row['id']] == Path(row['local_png']).stem
        if row['fragment_id']:
            assert source['icons'][row['fragment_id']] == source['icons'][row['id']]
    shared = 0
    guids = set()
    for name, row in pictures.items():
        path = verify_file(row)
        assert path.stem == name, name
        with Image.open(path) as image:
            assert image.size == (row['width'], row['height']), path
            image.verify()
        common = not path.is_relative_to(RELIC)
        shared += int(common)
        if imported or common:
            guid = verify_sprite(path, row)
            assert guid not in guids, path
            guids.add(guid)
    media = source['media']
    files = [media['video'], *media['spine']['objects'].values()]
    imports = json.loads((HERE / 'effects-imports.json').read_text(encoding='utf-8'))
    for row in files + imports['assets']:
        path = verify_file(row)
        if imported:
            metadata(path)
    nodes = json.loads((HERE / 'effects-source.json').read_text(encoding='utf-8'))
    emitters = verify_effects(nodes, {row['destination'] for row in imports['assets']})
    if imported:
        verify_native(nodes, media, emitters)
    if prefab:
        verify_prefab(prefab, nodes, media)
    print(json.dumps(dict(images=len(pictures), shared=shared, components=len(source['components']),
                          transitions=sum(len(c['transitions']) for c in source['components'].values()),
                          urls=len(source['urls']), iconKeys=len(source['icons']), media=len(files),
                          particleTextures=len(imports['assets']), emitters=emitters,
                          verifiedSpriteMeta=len(guids), prefab=str(prefab) if prefab else None)))


if __name__ == '__main__':
    parser = ArgumentParser(description=__doc__)
    parser.add_argument('--imported', action='store_true', help='Require all Unity import settings and GUIDs.')
    parser.add_argument('--prefab', type=Path, help='Check draw page effect slots and native media references.')
    args = parser.parse_args()
    verify(args.imported or bool(args.prefab), args.prefab)
