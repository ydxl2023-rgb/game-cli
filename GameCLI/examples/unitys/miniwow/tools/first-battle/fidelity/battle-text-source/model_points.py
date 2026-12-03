"""Read original battle-model Text anchors from actual prefab/Transform trees without Unity writes."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
hero_rows = json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_text(encoding='utf8'))
monster_rows = json.loads((ROOT / 'research/config-study/tables/tbmonster.json').read_text(encoding='utf8'))
models = [row['FightModel'][0].split('/')[-1] for row in hero_rows if row['ID'] in (125, 129, 133)]
models += [row['Model'][0].split('/')[-1] for row in monster_rows if row['ID'] in (30001, 30005, 30006, 30003, 50001)]
records = []
for model in models:
    folder = ROOT / 'extracted-resources/assets/data/spines' / model
    path = folder / (model + '.prefab.json')
    if not path.exists():
        records.append({'model': model, 'missing': str(path)})
        continue
    objects = {}
    transforms = {}
    for child in (folder / '_subassets/Transform').glob('*.json'):
        transforms[child.name.split('__')[0]] = json.loads(child.read_text(encoding='utf8'))
    for child in (folder / '_subassets/GameObject').glob('*.json'):
        value = json.loads(child.read_text(encoding='utf8'))
        identity = next(str(part['component']['m_PathID']) for part in value['m_Component']
                        if str(part['component']['m_PathID']) in transforms)
        objects[str(transforms[identity]['m_GameObject']['m_PathID'])] = value
    prefab = json.loads(path.read_text(encoding='utf8'))
    root_transform = next(str(part['component']['m_PathID']) for part in prefab['m_Component']
                          if str(part['component']['m_PathID']) in transforms)
    objects[str(transforms[root_transform]['m_GameObject']['m_PathID'])] = prefab
    nodes = []

    def walk(identity, parent, position, scale):
        transform = transforms[identity]
        owner = objects.get(str(transform['m_GameObject']['m_PathID']), {})
        name = owner.get('m_Name', '<unresolved>')
        local = transform['m_LocalPosition']
        local_scale = transform['m_LocalScale']
        current = [position[i] + scale[i] * local[axis] for i, axis in enumerate('xyz')]
        current_scale = [scale[i] * local_scale[axis] for i, axis in enumerate('xyz')]
        node = {'name': name, 'path': parent + '/' + name, 'localPosition': local,
                'localScale': local_scale, 'localRotation': transform['m_LocalRotation'],
                'rootSpacePosition': current, 'rootSpaceScale': current_scale}
        nodes.append(node)
        for entry in transform['m_Children']:
            walk(str(entry['m_PathID']), node['path'], current, current_scale)

    walk(root_transform, '', [0, 0, 0], [1, 1, 1])
    records.append({'model': model, 'source': path.relative_to(ROOT).as_posix(),
                    'sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'nodes': nodes})
(HERE / 'model-points.json').write_text(json.dumps(records, indent=2), encoding='utf8')
print(json.dumps([{'model': row['model'], 'points': [node for node in row.get('nodes', [])
                                                   if node['name'] == 'Text' or node['path'].count('/') < 3],
                   'missing': row.get('missing')} for row in records]))
