"""Read-only exact candidate delta and native repair serialization proof."""
import difflib
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
base = ROOT / 'client/Library/GameCLI/MultiPartyBattle'
sha = lambda data: hashlib.sha256(data).hexdigest()
old_path = base / 'next-capability-candidate-02/manifest.json'
new_path = base / 'next-capability-candidate-03/manifest.json'
old = {row['path']: row for row in json.loads(old_path.read_bytes())['files']}
new = {row['path']: row for row in json.loads(new_path.read_bytes())['files']}
changed = [{'path': path, 'before': old[path]['sha256'], 'after': new[path]['sha256']}
           for path in sorted(old.keys() & new.keys()) if old[path]['sha256'] != new[path]['sha256']]
report = {'fromManifestSha256': sha(old_path.read_bytes()), 'toManifestSha256': sha(new_path.read_bytes()),
          'changed': changed, 'added': sorted(new.keys() - old.keys()), 'removed': sorted(old.keys() - new.keys())}
assert not report['added'] and not report['removed'] and len(changed) == 6, report

# Reconstruct only the previous byte sequence in memory; never write a Unity asset.
asset = 'client/Assets/Data/Widgets/Recruit/UIHeroReward.prefab'
raw = (ROOT / asset).read_bytes()
assert sha(raw) == new[asset]['sha256']
text = raw.decode('utf8')
prior = text
rectangles = json.loads((HERE / 'b/skill-anchor/diagnosis.json').read_bytes())['actualRewardRectangles']
for index in (1, 2):
    file_id = rectangles['SkillIcon' + str(index)]['fileId']
    pattern = rf'(--- !u!224 &{file_id}\r?\n.*?)(?=--- !u!|\Z)'
    match = re.search(pattern, prior, re.S)
    assert match
    block = match.group(1)
    restored = re.sub(r'  m_AnchorMin: \{x: [^,]+, y: 0\}', '  m_AnchorMin: {x: 0, y: 0}', block)
    restored = re.sub(r'  m_AnchorMax: \{x: [^,]+, y: 0\}', '  m_AnchorMax: {x: 0, y: 0}', restored)
    if index == 1:
        restored = restored.replace('  m_AnchoredPosition: {x: -2.4615326, y: 563.4461}',
                                    '  m_AnchoredPosition: {x: -2.4615479, y: 563.4461}')
    prior = prior[:match.start()] + restored + prior[match.end():]
assert sha(prior.encode('utf8')) == old[asset]['sha256'], 'Native repair changed more than expected rectangles.'
report['nativeRepair'] = {'asset': asset, 'previousBytesReconstructedInMemoryOnly': True,
    'matchesCandidate02ExactSha256': True,
    'diff': ''.join(difflib.unified_diff(prior.splitlines(True), text.splitlines(True), 'candidate02', 'candidate03')),
    'unchanged': ['all other serialized objects and fields', 'file IDs', 'hierarchy', 'Metadata', '.meta GUID']}
(HERE / 'candidate02-to03.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
print(json.dumps({'changed': [row['path'] for row in changed], 'nativeOnlyTwoRectangles': True,
                  'manifestSha256': report['toManifestSha256']}))
