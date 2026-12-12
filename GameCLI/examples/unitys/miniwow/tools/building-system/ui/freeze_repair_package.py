"""Freeze this developer's repair delta without mutating the main integration project."""
import difflib
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parents[3]
main = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
out = Path(__file__).resolve().parent
digest = lambda path: hashlib.sha256(path.read_bytes()).hexdigest()
original = json.loads((out / 'package-files.json').read_text(encoding='utf-8'))
original_hashes = {row['path']: row['sha256'] for row in original['files']}
names = {name for name, sha in original_hashes.items() if digest(root / name) != sha}
runtime = 'client/Assets/Scripts/Systems/Building/'
names.update(runtime + name for name in (
    'BuildingRepairRequest.cs', 'BuildingRepairButtonPress.cs', 'BuildingSystem.Repair.cs',
    'UI/UIBuildingRepairEntries.cs', 'UI/UIBuildingRepairBubble.cs', 'UI/UIBuildingRepairConfirm.cs',
    'VM/VMBuildingRepairEntries.cs', 'VM/VMBuildingRepairBubble.cs', 'VM/VMBuildingRepairConfirm.cs'))
names.add('client/Assets/Editor/MiniwowBuildingRepairSetup.cs')
names.update('tools/building-system/ui/' + name for name in (
    'prepare_repair_ui.py', 'repair-source.json', 'repair-config-delta.json',
    'check_repair_source.py', 'repair-code-review.json', 'DEFECTS-UI.md', 'freeze_repair_package.py'))
methods = {
    'BuildingInteractiveModule.cs': ['SetBaseComponent', 'CreateBuildingEntranceBubble',
        'CreateOperateBubble', 'SetByBuildingData', 'OpenOpBubble', 'FlyItemAnim',
        'ConstructBuildingByClickOpBubble', 'OpenBuilding', 'TriggerSetEntranceBubble', 'HandleNotification'],
    'BuildingPlayer.cs': ['FlyItemAnim'],
    'UIFuncButton.cs': ['ConstructFromXML', 'Open', 'Close', 'SetClick', 'OnEnterBuilding', 'OnExitBuilding'],
    'UIBtnCom.cs': ['ConstructFromXML', 'SetNum', 'IsEnough'],
    'UIBuildingOpBubble.cs': ['ConstructFromXML', 'Init', 'Finish', 'OnClick', 'HandleNotification'],
    'UIBuildingEntranceBubble.cs': ['ConstructFromXML', 'OnEnter', 'OnSetPlayerFaceDirection', 'Show'],
    'UIMountCom.cs': ['SetRoot', 'SetOffset', 'OnUpdate'],
    'UIUtils.cs': ['FormatNum', 'GetUIPos']}
source_root = main / 'research/code-study/managed/decompiled/HotUpdate/Zombie'
evidence = {'scope': 'Actual method reads for D067-R01/R02 repair; not full source review',
            'baselineRefreshed': False, 'sources': {}}
for name, inspected in methods.items():
    path = source_root / name
    evidence['sources'][str(path)] = {'sha256': digest(path), 'inspectedMethods': inspected}
(out / 'repair-source-evidence.json').write_text(json.dumps(evidence, indent=2), encoding='utf-8')
names.add('tools/building-system/ui/repair-source-evidence.json')
patch = []
rows = []
for name in sorted(names):
    path = root / name
    old = main / name
    previous = old.read_text(encoding='utf-8-sig').splitlines(keepends=True) if old.exists() else []
    current = path.read_text(encoding='utf-8-sig').splitlines(keepends=True)
    patch.extend(difflib.unified_diff(previous, current,
        fromfile='a/' + name if old.exists() else '/dev/null', tofile='b/' + name))
    rows.append({'path': name, 'sha256': digest(path),
                 'sealedBaseSHA256': original_hashes.get(name),
                 'mainComparisonSHA256': digest(old) if old.exists() else None})
(out / 'repair.patch').write_text(''.join(patch), encoding='utf-8')
manifest = {'scope': 'Offline repair delta only; apply existing files semantically after checking actual base hashes',
            'sealedBaseManifestSHA256': digest(out / 'package-files.json'),
            'patchSHA256': digest(out / 'repair.patch'),
            'status': 'No Unity/native generation/runtime or independent acceptance performed by this developer',
            'files': rows}
(out / 'repair-package-files.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({'files': len(rows), 'manifestSHA256': digest(out / 'repair-package-files.json'),
                  'patchSHA256': manifest['patchSHA256'],
                  'changedExisting': [row['path'] for row in rows if row['sealedBaseSHA256']]}))
