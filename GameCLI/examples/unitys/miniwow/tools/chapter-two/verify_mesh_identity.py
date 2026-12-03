"""Verify recovered original mesh identities, exact exported geometry and actual native prefab references."""
from pathlib import Path
import hashlib
import json
import subprocess

root = Path(__file__).resolve().parents[2]
client = root / 'client'
output = client / 'Library/GameCLI/ChapterTwo/final03'
output.mkdir(parents=True, exist_ok=True)
imports = json.loads((root / 'tools/chapter-two/calling-imports.json').read_text())['assets']
meshes = [row for row in imports if row['type'] == 'Mesh']
assert len(meshes) == 2
assert len({row['destination'] for row in meshes}) == 2
for row in meshes:
    original = root / 'research/chapter-two-original/calling/dependencies' / ('Mesh_Cylinder001_' + row['path_id'] + '.obj')
    actual = client / row['destination']
    assert hashlib.sha256(original.read_bytes()).hexdigest() == row['sha256']
    assert hashlib.sha256(actual.read_bytes()).hexdigest() == row['sha256']

arguments = ['prefab', 'inspect', '--prefab',
             'Assets/Data/Widgets/Recruit/Calling/Effects/e_zhaomu_baokai_1.prefab', '--recursive']
result = subprocess.run([str(client / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(client), '--format', 'json',
                         *arguments], capture_output=True, text=True, encoding='utf8', timeout=120)
(output / 'burst-native-references.json').write_text(result.stdout, encoding='utf8')
value = json.loads(result.stdout)
assert value['ok'], value
data = value['data']
assert data['missingReferenceCount'] == 0 and data['missingScriptCount'] == 0
branch = next(node for node in data['nodes'] if node['path'].endswith('/kuosan'))
renderer = next(component for component in branch['components'] if component['type'] == 'UnityEngine.ParticleSystemRenderer')
reference = next(item for item in renderer['objectReferences'] if item['propertyPath'] == 'm_Mesh')
assert reference['assetPath'].endswith('Cylinder001_-6987001256673052433.obj'), reference
(output / 'mesh-identity.json').write_text(json.dumps({'passed': True, 'meshes': meshes,
    'actualBurstMesh': reference}, ensure_ascii=False, indent=2), encoding='utf8')
print('Two distinct original meshes match source bytes; native burst branch uses the correct negative PathID.')
