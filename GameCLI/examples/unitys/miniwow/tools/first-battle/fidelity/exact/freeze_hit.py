"""Freeze the original hit/idle/death display delta after final13 independent handback."""
from pathlib import Path
from datetime import datetime, timezone
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline_path = HERE / 'CANDIDATE-native-final13.json'
baseline = json.loads(baseline_path.read_text(encoding='utf8'))
paths = {ROOT / row['path'] for row in baseline['files']}
for relative in ('client/Assets/Scripts', 'client/Assets/Editor',
                 'client/Assets/Plugins/Spine/Runtime/spine-csharp',
                 'tools/first-battle/fidelity/hit-source-audit'):
    paths.update(path for path in (ROOT / relative).rglob('*')
                 if path.is_file() and not any(part in ('obj', 'bin', '__pycache__') for part in path.parts))
source = json.loads((ROOT / 'tools/first-battle/fidelity/hit-source-audit/source-clips.json').read_text(encoding='utf8'))
for row in source['models']:
    model = row['model']
    for suffix in ('.atlas.txt', '.skel.bytes'):
        paths.add(ROOT / 'extracted-resources/assets/data/spines' / model / (model + suffix))
for name in ('BattleHeroEntity', 'BattleMonsterEntity'):
    paths.add(ROOT / 'research/code-study/managed/decompiled/HotUpdate/Battle' / (name + '.cs'))
for case in ('dev-native-hit-tracks-2', 'dev-native-hit-boundaries'):
    for name in ('run.py', 'summary.json', 'hit-source-comparison.json', 'review-video.json'):
        path = ROOT / 'tools/first-battle/fidelity/acceptance' / case / name
        if path.exists(): paths.add(path)
paths.add(Path(__file__).resolve())
for path in paths:
    if not path.is_file(): raise FileNotFoundError(path)
record = {
    'label': 'native-final14-original-hit-slot-colors-battle-idle-and-monster-death-display',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'inheritedManifestSha256': hashlib.sha256(baseline_path.read_bytes()).hexdigest(),
    'originalAccountRecovered': False, 'wholeGoalAccepted': False,
    'reviewScope': [
        'Actual source hit per-slot color tracks with no extra global tint',
        'All8current model types use original battle_idle rather than town idle/missing clip',
        'Monster and Boss hide rendered body immediately and play original ef_guai_dead; hero keeps own death clip',
        'Healing does not play injured animation',
        'Actual1x/2x strong65/58/44 and weak0/0/44, original numbers/pre-post carry, owner cleanup and protected saves'],
    'disclosedAdaptations': baseline['disclosedAdaptations'] + [
        'Local hidden enemy roots remain room-owned until wave/room disposal; original entity destroy waits1second',
        'Original source native animator body unavailable; supplied hit skeletal tracks and actual original Injured calls are used',
        'Actual runtime hit colors compared to original byte-identical inputs, not claimed whole-video pixel equality'],
    'partialPresentation': baseline['partialPresentation'] + [
        'SkillName/background/timing and BattleText_Buff source components are decoded offline but not implemented yet',
        'Original enemy drop/name behavior and exact external animator execution remain outside this scoped pass'],
    'files': [{'path': path.relative_to(ROOT).as_posix(), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
              for path in sorted(paths)]
}
target = HERE / 'CANDIDATE-native-final14.json'
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()}))
