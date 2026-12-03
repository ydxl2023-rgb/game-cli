"""Freeze the corrected derived Boss death and native skill/buff text delivery."""
from datetime import datetime, timezone
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline_path = HERE / 'CANDIDATE-native-final14.json'
baseline = json.loads(baseline_path.read_text(encoding='utf8'))
paths = {ROOT / row['path'] for row in baseline['files']}
for relative in ('client/Assets/Scripts', 'client/Assets/Editor',
                 'client/Assets/Data/Jsons/Excels',
                 'client/Assets/Data/Widgets/BattleEntry/Numbers',
                 'tools/first-battle/fidelity/battle-skill-text-source'):
    paths.update(path for path in (ROOT / relative).rglob('*')
                 if path.is_file() and not any(part in ('__pycache__', 'obj', 'bin') for part in path.parts))
for relative in ('config/propCommonText.xlsx', 'config/propLanguage.xlsx', 'config/propFight.xlsx',
                 'client/Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf',
                 'client/Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf.meta',
                 'client/LocalPackages/com.oathx.widget/Runtime/UIWidget.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleGroupBossEntity.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleEntity.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleController.cs',
                 'tools/first-battle/fidelity/acceptance/independent-final14-hit-reactions/REVIEW.md',
                 'tools/first-battle/fidelity/acceptance/independent-final14-hit-reactions/boss-source/INDEPENDENT-BOSS-DEATH.md'):
    paths.add(ROOT / relative)
for case in ('dev-native-skill-labels', 'dev-native-skill-boundaries'):
    directory = ROOT / 'tools/first-battle/fidelity/acceptance' / case
    paths.update(path for path in directory.iterdir()
                 if path.is_file() and path.suffix in ('.py', '.json', '.jsonl', '.tsv', '.txt'))
paths.add(Path(__file__).resolve())
for path in paths:
    if not path.is_file():
        raise FileNotFoundError(path)
record = {
    'label': 'native-final15-derived-boss-death-skill-name-and-beneficial-buff',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'inheritedManifestSha256': hashlib.sha256(baseline_path.read_bytes()).hexdigest(),
    'originalAccountRecovered': False,
    'wholeGoalAccepted': False,
    'correctsFailedGate': 'final14 Boss death incorrectly used ordinary-monster immediate hide',
    'reviewScope': [
        'Derived Boss death length plus0.2 battle seconds then hide and facing-offset effect, including1x and death-window close',
        'SkillName action-start/no-jitter/Text+.2/staticXY-scale/independent backing/title alpha/native font',
        'BeneficialBuff hit_2/no-jitter/original green/transition0/disabledX15/BackOut/native font',
        'Facing-aware original Text mount projection with world jitter after mirror',
        'Actual1x/2x UI time, shared font atlas rebuild, FIFO/page ownership and active-pending/retired callbacks',
        'Current strong/manual400/duplicate, weak/reentry, inherited pre-post, largeBossHUD only and protected saves'],
    'disclosedAdaptations': baseline['disclosedAdaptations'] + [
        'Boss original external animator length replaced by byte-original native Spine clip duration; not waiting for Complete',
        'Dynamic normal single-line text uses inspected public font/mesh contracts, not recovered original FairyGUI engine',
        'Public default four cardinal outline copies; missing original enhanced-eight-direction engine setting is unproven',
        'Beneficial label is triggered by local self-skill effect; full original buff state/stack/expiry is not restored'],
    'partialPresentation': [
        'Full attack/skill/VFX and original particle shaders remain incomplete or adapted',
        'External original CurveSampler body and exact movement remain unproven',
        'Actor model scale/team layout and derived Boss Birth still need actual source audit',
        'Current report has no crit/combo/counter metadata; no unsupported classifications fabricated',
        'No whole-video or pixel-equality acceptance; original49841 account unrecovered and full Editor-exit guard deferred'],
    'files': [{'path': path.relative_to(ROOT).as_posix(),
               'sha256': hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(paths)]
}
target = HERE / 'CANDIDATE-native-final15.json'
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()}))
