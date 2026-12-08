"""Check the complete move against captured bytes, GUIDs, and committed behavior contracts."""
import csv
import hashlib
import json
from pathlib import Path
import re
import subprocess

from migrate import ROOT, HERE, CLIENT


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def normalized(raw):
    return raw.decode('utf-8-sig').replace('\r\n', '\n')


def original(path):
    return subprocess.check_output(['git', 'show', 'HEAD:GameCLI/examples/unitys/miniwow/' + path], cwd=ROOT)


baseline = json.loads((HERE / 'MIGRATION-BASELINE.json').read_text())
allowed = {'Assets/Scripts/Systems/Battle/BattleSystem.cs', 'Assets/Scripts/Systems/Battle/FightReport.cs',
    'Assets/Scripts/Systems/Battle/UI/UIBattleDeployment.cs', 'Assets/Scripts/Systems/Battle/UI/UIBattleEntry.cs',
    'Assets/Scripts/Systems/Battle/UI/UIFight.cs', 'Assets/Data/Widgets/Battle/UIBattleDeployment.prefab'}
changed = []
guid_count = 0
mapping = []
for row in baseline['files']:
    target = CLIENT / row['new']
    assert target.is_file(), row
    after = digest(target)
    if 'guid' in row:
        actual = re.search(r'^guid: (.+)$', target.read_text(encoding='utf-8-sig'), re.M).group(1)
        assert actual == row['guid'], row
        guid_count += 1
    if after != row['sha256']:
        changed.append(row['new'])
    mapping.append({'old': row['old'], 'new': row['new'], 'guid': row.get('guid', ''),
        'oldSha256': row['sha256'], 'newSha256': after, 'contentEqual': after == row['sha256']})
assert set(changed) == allowed, changed
assert not (CLIENT / 'Assets/Scripts/Systems/BattleEntry').exists()
assert not (CLIENT / 'Assets/Data/Widgets/BattleEntry').exists()
assert len(list((CLIENT / 'Assets/Scripts/Systems/Battle').rglob('*.cs'))) == 40

old_report = normalized(original('client/Assets/Scripts/Systems/BattleEntry/FightReport.cs'))
marker = '/// <summary>Generates the versioned local report before presentation starts.</summary>'
next_type = '/// <summary>One attack and its post-action state.'
start = old_report.index(marker)
end = old_report.index(next_type, start)
block = old_report[start:end]
assert normalized((CLIENT / 'Assets/Scripts/Systems/Battle/FightReport.cs').read_bytes()) == old_report[:start] + old_report[end:]
legacy = normalized((CLIENT / 'Assets/Scripts/Systems/Battle/FightResolver.Legacy.cs').read_bytes())
expected_legacy = 'using System;\nusing System.Linq;\nusing Newtonsoft.Json;\n\n' + block.rstrip('\n') + '\n'
assert legacy == expected_legacy
for row in baseline['files']:
    if row['new'] not in allowed or row['new'].endswith('FightReport.cs'):
        continue
    expected = normalized(original('client/' + row['old']))
    expected = expected.replace('Assets/Data/Widgets/BattleEntry/', 'Assets/Data/Widgets/Battle/')
    expected = expected.replace('BattleEntrySystem', 'BattleSystem')
    expected = expected.replace('Owns the unlocked first-stage entry without fabricating combat results.',
        'Coordinates battle entry, deployment, gathering, playback settlement and return.')
    assert normalized((CLIENT / row['new']).read_bytes()) == expected, row['new']

with (HERE / 'FINAL-FILE-MAPPING.csv').open('w', encoding='utf-8-sig', newline='') as output:
    writer = csv.DictWriter(output, fieldnames=list(mapping[0]))
    writer.writeheader()
    writer.writerows(mapping)

# Prove the active deployment installer adapts immutable materials without changing their source.
manifest_directory = ROOT / 'tools/multi-party-battle/a/formation-design/ui-input-v6'
materials = []
for path in sorted(manifest_directory.glob('*.materials.json')):
    data = json.loads(path.read_text(encoding='utf-8'))
    for asset in data['assets']:
        current = asset['path'].replace('Assets/Data/Widgets/BattleEntry/', 'Assets/Data/Widgets/Battle/')
        assert (CLIENT / current).is_file(), current
        assert (path.parent / asset['file']).resolve().is_file(), asset['file']
    materials.append({'path': path.relative_to(ROOT).as_posix(), 'sha256': digest(path),
        'assetCount': len(data['assets']), 'allAdaptedDestinationsPresent': True})

result = {'status': 'passed', 'baseHead': baseline['head'], 'relocatedFiles': len(mapping),
    'unchangedGuids': guid_count, 'changedContent': changed, 'sourceCount': 40,
    'resolverMethodsByteEquivalentAfterNewlineNormalization': True,
    'legacyExtractionBoundaryOnlyRemovesTerminalBlankLines': True,
    'remainingReportDtoAndCaptureContractUnchanged': True,
    'otherFiveChangesExactlyExpectedTypeOrPathReplacement': True,
    'legacyResolverOriginalBlockSha256': hashlib.sha256(block.encode()).hexdigest(),
    'immutableDeploymentMaterials': materials}
(HERE / 'MIGRATION-VALIDATION.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

paths = set()
for base in [CLIENT / 'Assets/Scripts', CLIENT / 'Assets/Editor', CLIENT / 'Assets/Data/Widgets/Battle',
    CLIENT / 'Assets/Data/Jsons', ROOT / 'config']:
    for path in base.rglob('*'):
        if not path.is_file():
            continue
        if base == ROOT / 'config' and path.suffix != '.xlsx':
            continue
        paths.add(path)
paths.update([CLIENT / 'Assets/Scripts/Systems/Battle.meta', CLIENT / 'Assets/Data/Widgets/Battle.meta',
    CLIENT / 'ProjectSettings/WidgetSettings.asset'])
files = [{'path': path.relative_to(ROOT).as_posix(), 'sha256': digest(path)} for path in sorted(paths)]
candidate = {'purpose': 'complete Battle structural migration; no feature/rule changes',
    'baseHead': baseline['head'], 'files': files}
(HERE / 'FINAL-CANDIDATE.json').write_text(json.dumps(candidate, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'status': 'passed', 'files': len(mapping), 'guids': guid_count,
    'candidateFiles': len(files), 'candidateSha256': digest(HERE / 'FINAL-CANDIDATE.json')}))
