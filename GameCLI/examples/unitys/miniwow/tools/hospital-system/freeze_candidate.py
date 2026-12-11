"""Freeze hospital product inputs using the existing complete product manifest mechanism."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('output', type=Path)
parser.add_argument('--stage', choices=['early-integration', 'final-candidate'], required=True)
args = parser.parse_args()
output = args.output.resolve()
assert output.is_relative_to((ROOT / 'client/Library').resolve()) and not output.exists()
base = output.with_name('base-product-manifest.json')
assert not base.exists()
process = subprocess.run([sys.executable, str(ROOT / 'tools/equipment-purchase/freeze.py'), str(base)],
                         capture_output=True, text=True, encoding='utf8', check=True)
record = json.loads(base.read_text(encoding='utf8'))
files = {row['path']: row for row in record['files']}
inputs = ['tools/hospital-system/freeze_candidate.py', 'tools/hospital-system/merge_configuration.py',
          'tools/hospital-system/CONFIGURATION-MERGE.json',
          'tools/hospital-system/condition_descriptions.py',
          'tools/hospital-system/material_sources.py',
          'tools/hospital-system/configuration/verify_export.py',
          'tools/hospital-ui/install-full-page.ps1', 'tools/hospital-ui/prepare-full-page.py',
          'tools/hospital-ui/install-complete-ui.ps1', 'tools/hospital-ui/install-material-bubble.ps1',
          'tools/hospital-ui/install-item-icons.ps1',
          'tools/hospital-ui/prepare-material-bubble.py', 'tools/hospital-ui/consumable-layout.json',
          'tools/hospital-ui/UIHospitalMaterialBubble.json',
          'tools/hospital-ui/UIHospitalMaterialBubble.materials.json',
          'tools/hospital-ui/verify.py', 'tools/town/export-scene-config.ps1',
          'tools/ui-adaptation/layout-rules.json', 'tools/ui-adaptation/build_rules.py']
for name in ['UIHospitalProduct', 'UIHospitalMaterial', 'UIHospitalPatient']:
    inputs += [f'tools/hospital-ui/{name}.json', f'tools/hospital-ui/{name}.materials.json']
for name in ['tbbuilding', 'tbbuildinglevel', 'tbfeatureunlock', 'tbglobal', 'tbitem']:
    inputs.append(f'research/config-study/tables/{name}.json')
for relative in inputs:
    path = ROOT / relative
    files[relative] = dict(path=relative, bytes=path.stat().st_size,
                           sha256=hashlib.sha256(path.read_bytes()).hexdigest())
record.update(scope='MW-065 complete hospital only; no hunting, full exploration, graveyard or chapter batch.',
              stage=args.stage, independentAcceptanceClaimed=False, explicitHospitalInputs=inputs,
              baseProductFreeze=dict(path=base.relative_to(ROOT).as_posix(),
                                     sha256=hashlib.sha256(base.read_bytes()).hexdigest()),
              files=[files[key] for key in sorted(files)])
policy_paths = [ROOT / 'AGENTS.md', ROOT / 'skills/miniwow-project/SKILL.md',
                ROOT.parents[2] / 'AGENTS.md', ROOT.parents[2] / 'skills/oathx/development-rules/SKILL.md',
                ROOT.parents[2] / 'skills/oathx/system/hospital/development/SKILL.md',
                ROOT.parents[2] / 'skills/oathx/system/hospital/acceptance/SKILL.md']
record['policyDependencies'] = [dict(path=str(path.resolve()), bytes=path.stat().st_size,
    sha256=hashlib.sha256(path.read_bytes()).hexdigest()) for path in policy_paths]
raw = (json.dumps(record, ensure_ascii=False, indent=2) + '\n').encode('utf8')
with output.open('xb') as stream:
    stream.write(raw)
print(json.dumps(dict(manifest=str(output), stage=args.stage, files=len(files),
                     sha256=hashlib.sha256(raw).hexdigest(), unityOperated=False, playerStorageOperated=False)))
