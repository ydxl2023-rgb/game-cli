"""Decode only the already verified original map meshes for native AssetDatabase authoring."""
import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

HERE = Path(__file__).resolve().parent
inventory = json.loads((ROOT / 'tools/next-capability-batch/a/material-dungeon-resource-inventory.json').read_text(encoding='utf8'))
meshes = []
for bundle in inventory['bundles']:
    path = ROOT / bundle['path']
    assert hashlib.sha256(path.read_bytes()).hexdigest() == bundle['sha256']
    if 'room_mesh_' not in path.name:
        continue
    env = UnityPy.load(str(path))
    for source in inventory['meshes']:
        obj = next(obj for obj in env.objects if str(obj.path_id) == source['pathId'])
        handler = MeshHandler(obj.read())
        handler.process()
        meshes.append(dict(id=source['pathId'], name=source['name'], vertices=handler.m_Vertices,
                           uv=handler.m_UV0, triangles=[v for triangle in handler.get_triangles()[0] for v in triangle],
                           original=source['rawInput']))
payload = dict(nodes=inventory['nodes'], meshes=meshes, material=inventory['materials'][0]['source'],
               aliases=json.loads((HERE / 'configuration-source.json').read_text(encoding='utf8'))['aliases'],
               texture=inventory['textures'][0]['existingOriginalImage'])
(HERE / 'map-source.json').write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps(dict(nodes=len(payload['nodes']), meshes=len(meshes), texture=payload['texture'])))
