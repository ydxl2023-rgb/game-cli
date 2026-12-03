"""Freeze original scene/model projection, native attribute UI, warning and dual-layer Boss presentation."""
from datetime import datetime, timezone
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline_path = HERE / 'CANDIDATE-native-final18.json'
target = HERE / 'CANDIDATE-native-final19.json'
if target.exists():
    raise RuntimeError('Preserve earlier frozen candidates; do not overwrite the manifest')
baseline = json.loads(baseline_path.read_text(encoding='utf8'))
paths = {ROOT / row['path'] for row in baseline['files']}
for relative in ('client/Assets/Scripts', 'client/Assets/Editor',
                 'client/Assets/Data/Jsons/Excels', 'client/Assets/Data/Widgets/BattleEntry',
                 'client/Assets/Data/Scenes/FirstBattle',
                 'tools/first-battle/fidelity/presentation-source'):
    paths.update(path for path in (ROOT / relative).rglob('*')
                 if path.is_file() and not any(part in ('__pycache__', 'bin', 'obj') for part in path.parts))
for relative in ('config/propFight.xlsx', 'config/propLanguage.xlsx',
                 'client/ProjectSettings/GameCLIProject.json',
                 'client/Assets/Plugins/DOTween/DOTween.dll',
                 'client/Assets/Plugins/DOTween/DOTween.dll.meta',
                 'client/Assets/Plugins/Spine/Runtime/spine-unity/Components/SkeletonGraphic.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleUtility.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Battle/CharacterTeam.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIBattleCharacterAttr.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs',
                 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs',
                 'tools/first-battle/fidelity/acceptance/independent-final18-speed-authoring/REVIEW.md',
                 'tools/first-battle/fidelity/exact/GOAL-AUDIT-final19.md'):
    paths.add(ROOT / relative)
layout = json.loads((ROOT / 'tools/first-battle/fidelity/presentation-source/layout.json').read_text(encoding='utf8'))
paths.update(ROOT / name for name in layout['camera']['sources'])
for model in layout['models']:
    paths.add(ROOT / model['part']['transformSource'])
    paths.add(ROOT / model['mesh']['transformSource'])
for case in ('dev-native-entrance-2x-projection19-first',
             'dev-native-entrance-2x-native-health19-first',
             'dev-native-health19-weak-boundaries',
             'dev-native-entrance-2x-native-warning19-first',
             'dev-native-entrance-2x-native-warning19-retry',
             'dev-native-entrance-2x-native-boss19-first',
             'dev-native-entrance-2x-native-boss19-clock-final',
             'dev-native-entrance-1x-native-boss19-clock-final',
             'dev-native-health19-weak-boundaries-clock-final',
             'dev-native-health19-weak-boundaries-clock-final-retry'):
    directory = ROOT / 'tools/first-battle/fidelity/acceptance' / case
    paths.update(path for path in directory.rglob('*') if path.is_file())
paths.add(Path(__file__).resolve())


def digest(path):
    value = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(8 * 1024 * 1024), b''):
            value.update(block)
    return value.hexdigest()


for path in paths:
    if not path.is_file():
        raise FileNotFoundError(path)
record = {
    'label': 'native-final19-original-scene-model-projection-attribute-ui-warning-and-dual-layer-boss',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'inheritedManifestSha256': digest(baseline_path),
    'originalAccountRecovered': False,
    'wholeGoalAccepted': False,
    'reviewScope': [
        'Complete original first-stage HANDOFF1-5 and primary pre/post source/video requirements on current frozen inputs',
        'Original camera narrow-screen projection, fractional rows, CharacterTeam columns/prefix sorting and model-part native TRS',
        'Original projected attribute geometry/pivot/assets/fill, frozen maxima/old-field source fallbacks and normalized weak opening HP',
        'Native source UI .1 health/.3 movement/.5 death fades and .5 Boss trail sampled per owned tween on existing UI clock',
        'Synchronous Boss attachment/current/max callback, immediate red and native source title/portrait/frame/bar geometry',
        'Original warning time0 nonloop playback, native Graph center and source-derived skeleton-to-canvas234 conversion',
        'Current source room/speed/animation/effect ownership and native generation with all manifest files checked',
        'Fresh historical save/report playback, configuration isolation, swap/identity, multiple effects, A/B/A, failure/rapid reentry',
        'Actual current 1x/local2 strong/weak/manual400/repeat/return and complete pre/post source/video comparison'],
    'disclosedAdaptations': baseline['disclosedAdaptations'] + [
        'Source single battle camera is split into3owned RT cameras with explicit original projected world width/height',
        'Original source ModelRoot/identity-part/renderer TRS is reconstructed from actual prefab data; missing external ModelGroup body not invented',
        'Native UGUI component assets/MaskableGraphic replace FGUI while retaining original geometry/root pivot/images/fill/font metrics',
        'Local rule2hero health is normalized percent100; enemy maximum is frozen wave HP, explicit nullable maxima preserve older reports',
        'Original table column/Boss/Elite fallback mapping is serialized immutably for old reports, not read from current mutable tables',
        'Target DOTween independent realtime clock quantization was observed and rejected; native per-tween Manual/Goto samples use existing double UI notification clock',
        'Warning original StageCamera serialization/pinned public-body/metadata support156source234native conversion; original native method body still unproven',
        'SkeletonGraphic built-in mesh multiplier is divided out of local transform so the actual composed coefficient is234'],
    'partialPresentation': [
        'Native hero morale background is restored but original server morale/maxMorale state is missing; gray differs from reference purple',
        'Complete original shield changes/buffs/drops/coins/level-up payloads and full attack/skill/VFX/shader appearance remain unavailable or adapted',
        'Original random draw/model arrival stream, external ModelGroup/CurveSampler/custom animator and native engine bodies remain unproven',
        'Original x2caption source1.5 and current local rule2integer2remain distinct disclosed playback policies',
        'Original-device/internal-render metadata is not recovered; current1080x2400render/720x1600capture is an evidenced profile',
        'No original-video pixel identity or whole-goal acceptance; original49841account unrecovered and full Editor-exit guard unexecuted'],
    'files': [{'path': path.relative_to(ROOT).as_posix(), 'sha256': digest(path)} for path in sorted(paths)]
}
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'sha256': digest(target)}))
