"""Freeze the inherited delivery and original number-component delta for independent Unity review."""
from pathlib import Path
from datetime import datetime, timezone
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline_path = HERE / 'CANDIDATE-native-final12.json'
baseline = json.loads(baseline_path.read_text(encoding='utf8'))
previous = {ROOT / row['path'] for row in baseline['files']}
paths = {path for path in previous if path.is_file()}
for relative in ('client/Assets/Scripts', 'client/Assets/Editor',
                 'client/Assets/Data/Widgets/BattleEntry/Numbers',
                 'tools/first-battle/fidelity/battle-text-source'):
    paths.update(path for path in (ROOT / relative).rglob('*')
                 if path.is_file() and '__pycache__' not in path.parts)
for relative in ('client/Assets/Data/Widgets/BattleEntry/Numbers.meta',
                 'client/Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png',
                 'client/Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png.meta',
                 'extracted-resources/assets/data/ui/atlas/common/common_atlas0.png',
                 'extracted-resources/assets/data/ui/atlas/commonbattle/commonbattle_atlas0.png',
                 'extracted-resources/assets/data/ui/atlas/common/common_fui.bytes',
                 'extracted-resources/assets/data/ui/atlas/commonbattle/commonbattle_fui.bytes',
                 'tools/first-battle/fidelity/acceptance/dev-native-numbers-route-2/run.py',
                 'tools/first-battle/fidelity/acceptance/dev-native-numbers-route-2/summary.json',
                 'tools/first-battle/fidelity/acceptance/dev-native-numbers-boundaries/summary.json',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleUtility.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs'):
    paths.add(ROOT / relative)
paths.add(Path(__file__).resolve())
for path in paths:
    if not path.is_file():
        raise FileNotFoundError(path)
record = {
    'label': 'native-final13-original-number-font-tracks-ui-clock-and-owner-cleanup',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'inheritedManifestSha256': hashlib.sha256(baseline_path.read_bytes()).hexdigest(),
    'originalAccountRecovered': False, 'wholeGoalAccepted': False,
    'reviewScope': ['Original native damage/heal/dodge components, glyph metrics and original atlas UVs',
                    'Actual numbers in real1080battle and separately labeled synthetic style coverage',
                    'Independent UI clock at actual1x/2x battle speed and per-component lifetime',
                    'Snapshot projection, page/FIFO ownership, active/pending close and retired callbacks',
                    'Final current strong route65/58/44, return/manual400/duplicate and inherited pre/post carry'],
    'disclosedAdaptations': [
        'FGUI bitmap components ported to UGUI using original glyph metrics and private serialized inputs',
        'Page-local FIFO and owner-scoped coroutine guards replace the original global component pool/PlayerLoop',
        'Checkout restores authored size before native time0 Seek; original engine OnShow body unavailable',
        'NativeAnimationClip handles QuadOut; original201point upper-segment custom XY evaluator runs after sampling',
        '1080native render inference and1.34second absent-network loading hold remain from final12',
        'Bilinear/clamp/uncompressed atlas import; original Texture2D filter metadata unavailable'],
    'partialPresentation': [
        'Complete attacks/hits/skills/VFX and skill-name/buff text indicators still require further fidelity work',
        'Current report has no crit/combo/counter metadata; normal damage is not falsely reclassified',
        'External original CurveSampler implementation and exact movement sampling remain unavailable/unproven',
        'Non-reference aspect close-button limitation remains',
        'Original49841account recovery and final full-editor-exit guard remain unresolved/deferred'],
    'removedPaths': sorted(path.relative_to(ROOT).as_posix() for path in previous if not path.exists()),
    'files': [{'path': path.relative_to(ROOT).as_posix(), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
              for path in sorted(paths)]
}
target = HERE / 'CANDIDATE-native-final13.json'
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest(),
                  'removed': record['removedPaths']}))
