"""Freeze source Boss Birth, instance animation mixes, room hold and UI-clock correction."""
from datetime import datetime, timezone
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline_path = HERE / 'CANDIDATE-native-final15.json'
baseline = json.loads(baseline_path.read_text('utf8'))
paths = {ROOT / row['path'] for row in baseline['files']}
for relative in ('client/Assets/Scripts', 'client/Assets/Editor',
                 'tools/first-battle/fidelity/actor-layout-source'):
    paths.update(path for path in (ROOT / relative).rglob('*')
                 if path.is_file() and not any(part in ('bin', 'obj', '__pycache__') for part in path.parts))
for relative in (
        'client/Assets/Plugins/Spine/Runtime/spine-unity/Components/SkeletonAnimation.cs',
        'client/Assets/Plugins/Spine/Runtime/spine-unity/Asset Types/SkeletonDataAsset.cs',
        'research/code-study/managed/decompiled/HotUpdate/Battle/CharacterTeam.cs',
        'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIBattleCharacterAttr.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/ModelTools.cs',
        'tools/first-battle/fidelity/acceptance/independent-final15-skill-labels/REVIEW.md',
        'tools/first-battle/fidelity/exact/GOAL-AUDIT-final15.md'):
    paths.add(ROOT / relative)
for case in ('dev-native-entrance-1x', 'dev-native-entrance-2x', 'dev-native-entrance-2x-instance-mix',
             'dev-native-entrance-birth-boundary', 'dev-native-entrance-weak',
             'dev-native-entrance-1x-startup-probe-failed', 'dev-native-entrance-1x-screenshot-probe-failed'):
    directory = ROOT / 'tools/first-battle/fidelity/acceptance' / case
    paths.update(path for path in directory.iterdir()
                 if path.is_file() and path.suffix in ('.py', '.json', '.jsonl', '.tsv', '.txt'))
paths.add(Path(__file__).resolve())
for path in paths:
    if not path.is_file():
        raise FileNotFoundError(path)
record = {
    'label': 'native-final16-boss-birth-private-animation-mix-next-room-hold-and-ui-clock',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'inheritedManifestSha256': hashlib.sha256(baseline_path.read_bytes()).hexdigest(),
    'originalAccountRecovered': False, 'wholeGoalAccepted': False,
    'reviewScope': [
        'Actual source Boss hidden1 battle second then native birth0.6 with overlapping idle mix0.1',
        'Independent per-actor AnimationStateData, default0, original Hero4 and Boss1 explicit mixes',
        'First enemy run versus later enemy Init battle_idle retained without arrival restart',
        'Source room parallel wait max1.5/(1+birthLength) then hold0.5, no actions before entrance completes',
        'Passage warning/HUD1.5 and detail4 advance on UI clock independent of local battle1x/2x',
        'Current strong65/58/44/manual400/repeat, weak0/0/44 and actual hidden/visible-birth close→new room ownership'],
    'disclosedAdaptations': baseline['disclosedAdaptations'] + [
        'Original external CustomAnimator duration/queue body unavailable; native clip lengths and inspected target Spine mix/queue used',
        'Room phase gates run on existing Tick with measured frame residual; no claim of source PlayerLoop/frame identity',
        'Original UI label x2 maps to source1.5 multiplier; existing local v2 integer2 remains a product adaptation'],
    'partialPresentation': [
        'Warning still retains prior manual0.25seek/2500width fit and BossHUD source0.25alpha transition is not restored',
        'Actual team layout/model proportions/room distances and projected native small-health UI remain incomplete',
        'Original wave celebration uses jump/phase/FlyCoin; current win clip is absent from recovered hero data and needs correction',
        'Full attack/skill/VFX, buff lifecycle and missing source shaders/engine/resource boundaries remain incomplete',
        'External CurveSampler body, original device/render/random sequence and whole-video identity remain unproven',
        'Original49841account recovery unresolved and full Editor-exit native protection check deferred'],
    'files': [{'path': path.relative_to(ROOT).as_posix(),
               'sha256': hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(paths)]
}
target = HERE / 'CANDIDATE-native-final16.json'
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()}))
