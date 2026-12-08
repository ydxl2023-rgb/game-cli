"""Freeze formal inn product inputs using the existing product freezer, without Unity or save mutation."""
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
output.parent.mkdir(parents=True, exist_ok=True)
base = output.with_name('base-product-manifest.json')
assert not base.exists()
process = subprocess.run([sys.executable, str(ROOT / 'tools/equipment-purchase/freeze.py'), str(base)],
    capture_output=True, text=True, encoding='utf8', check=True)
record = json.loads(base.read_text(encoding='utf8'))
files = {row['path']: row for row in record['files']}
inputs = ['tools/inn-system/freeze_candidate.py', 'tools/inn-system/a/source-ui.json',
          'tools/inn-system/configuration/contract.json', 'tools/inn-system/configuration/level-goods-matrix.json',
          'tools/inn-system/configuration/collect_contract.py', 'tools/inn-system/configuration/merge_source.py',
          'tools/inn-system/configuration/verify_export.py', 'tools/inn-ui/configuration.py',
          'tools/inn-system/install-presentation.ps1', 'tools/inn-system/a/ICON-SOURCES.json',
          'tools/inn-system/condition-description/contract.json',
          'tools/inn-system/condition-description/prepare_merge.py',
          'tools/inn-system/condition-description/planned-actions.json',
          'tools/ui-adaptation/build_rules.py', 'tools/ui-adaptation/layout-rules.json',
          'tools/town/export-scene-config.ps1', 'tools/hospital-ui/verify.py',
          'tools/ui-adaptation/native-audit.json', 'tools/hospital-ui/configuration-source.json',
          'tools/inn-system/a/inspect_source.py',
          'tools/inn-system/configuration/consumer138/workspace/contract.json',
          'tools/inn-system/configuration/consumer138/workspace/prepare.py',
          'tools/inn-system/configuration/consumer138/workspace/verify.py',
          'tools/inn-system/configuration/consumer138/workspace/cli-plan.json',
          'tools/inn-system/configuration/consumer138/workspace/source-values-before.json',
          'tools/inn-system/configuration/consumer138/workspace/hero-export-before.json',
          'tools/first-battle/fidelity/dispatch-source/verify.py',
          'tools/first-battle/fidelity/exact/prepare_map_explorer_binding.py',
          'tools/first-battle/fidelity/exact/map-explorer-assets/binding.json',
          'tools/first-battle/fidelity/exact/map-explorer-assets/RawHead138.png']
for relative in inputs:
    path = ROOT / relative
    files[relative] = dict(path=relative, bytes=path.stat().st_size,
                           sha256=hashlib.sha256(path.read_bytes()).hexdigest())
record.update(scope='MW-064 complete inn production and per-hero paid recovery; no next system or chapters.',
              stage=args.stage, independentAcceptanceClaimed=False,
              baseProductFreeze=dict(path=base.relative_to(ROOT).as_posix(),
                                     sha256=hashlib.sha256(base.read_bytes()).hexdigest(),
                                     tool='tools/equipment-purchase/freeze.py', stdout=process.stdout),
              explicitInnInputs=inputs, files=[files[key] for key in sorted(files)])
raw = (json.dumps(record, ensure_ascii=False, indent=2) + '\n').encode('utf8')
with output.open('xb') as stream:
    stream.write(raw)
print(json.dumps(dict(manifest=str(output), stage=args.stage, files=len(files),
                     sha256=hashlib.sha256(raw).hexdigest(), unityOperated=False, playerStorageOperated=False)))
