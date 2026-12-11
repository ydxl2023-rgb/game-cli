"""Freeze exploration and its explicit sanctuary dependency using the existing product manifest mechanism."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    parser.add_argument('--stage', choices=['early-integration', 'final-candidate'], required=True)
    args = parser.parse_args()
    output = args.output.resolve()
    assert output.is_relative_to((ROOT / 'client/Library').resolve()) and not output.exists()
    base = output.with_name('base-product-manifest.json')
    assert not base.exists()
    subprocess.run([sys.executable, str(ROOT / 'tools/equipment-purchase/freeze.py'), str(base)],
                   capture_output=True, text=True, encoding='utf8', check=True)
    record = json.loads(base.read_text(encoding='utf8'))
    files = {row['path']: row for row in record['files']}
    inputs = {ROOT / 'tools/town/export-scene-config.ps1',
              ROOT / 'tools/development-tasks/NEXT-EXPLORE-SYSTEM-PLAN.md'}
    inputs.update(ROOT / path for path in [
        'extracted-resources/assets/data/spines/e_tansuo_yun_1/e_tansuo_yun_1_material.mat.json',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UICloudView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/MTimers.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/Utility.cs',
        'research/code-study/managed/decompiled/HotUpdate/ExploreSystem.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/LevelProxy.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreMapView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreBigMapView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreUpgradeLevelView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreRewardPreviewView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIGraveyardUpgradeView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/DungeonProxy.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreBigMapAreaCom.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIArrowsBubble.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIHeroBehaviorBubble.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIMountCom.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/BuildingHeroStateHealingQueue.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreEventCom.cs',
        'client/Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-StaightAlphaTexture/CanvasGroupCompatible/SkeletonGraphicDefaultGrayscale-CanvasGroupStraight.mat',
        'client/Assets/Plugins/Spine/Runtime/spine-unity/Shaders/SkeletonGraphic/Spine-SkeletonGraphic.shader',
        'client/Assets/Plugins/Spine/Runtime/spine-unity/Shaders/SkeletonGraphic/CGIncludes/Spine-SkeletonGraphic-NormalPass.cginc'])
    for directory in ['configuration', 'world-ui', 'graveyard']:
        for path in (ROOT / 'tools/explore-system' / directory).rglob('*'):
            if path.is_file() and path.suffix in ['.py', '.ps1', '.cs', '.json', '.md', '.png',
                                                 '.bytes', '.txt', '.glsl', '.shader'] \
                    and not any(part in ['recovery', '__pycache__'] for part in path.parts):
                inputs.add(path)
    for name in ['MECHANISMS.md', 'CONTRACTS.md', 'HEALTH-CONTRACT.md', 'REGIONS-MECHANISMS.md', 'freeze_candidate.py']:
        inputs.add(ROOT / 'tools/explore-system' / name)
    for name in ['tbbattlearea', 'tbbattlestage', 'tbbattle', 'tblanguage', 'tbadventureevent', 'tbadventureyield',
                 'tbadventurerandomeventlevel',
                 'tbadventurerandomevent', 'tbmonster', 'tbskillplay', 'tbhero', 'tbherolevel',
                 'tbglobal', 'tbbuilding', 'tbbuildinglevel', 'tbfeatureunlock', 'tbitem',
                 'tbguildlevel', 'tbattribute', 'tbtotalattribute']:
        inputs.add(ROOT / 'research/config-study/tables' / (name + '.json'))
    for descriptor, references in [
        ('world-ui/selection-semantics.json', [('shader', 'shaderSha256'), ('programSource', 'programSha256')]),
        ('graveyard/source-ghost/index.json', [('source', 'sourceSha256'), ('material', 'materialSha256')])]:
        source = json.loads((ROOT / 'tools/explore-system' / descriptor).read_text(encoding='utf8'))
        for field, checksum in references:
            path = ROOT / source[field]
            assert hashlib.sha256(path.read_bytes()).hexdigest() == source[checksum], str(path)
            inputs.add(path)
    for path in sorted(inputs):
        relative = path.relative_to(ROOT).as_posix()
        files[relative] = dict(path=relative, bytes=path.stat().st_size,
                              sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    repo = ROOT.parents[2]
    policies = [ROOT / 'AGENTS.md', ROOT / 'skills/miniwow-project/SKILL.md', repo / 'AGENTS.md',
                repo / 'skills/oathx/development-rules/SKILL.md',
                repo / 'skills/oathx/system/explore/development/SKILL.md',
                repo / 'skills/oathx/system/explore/acceptance/SKILL.md']
    policies += [repo / 'skills/oathx' / path for path in [
        'SKILL.md', 'core/SKILL.md', 'entity/SKILL.md', 'widget/SKILL.md', 'widget-extension/SKILL.md',
        'system/home/development/SKILL.md', 'system/home/acceptance/SKILL.md',
        'system/actor/development/SKILL.md', 'system/actor/acceptance/SKILL.md',
        'system/battle/development/SKILL.md', 'system/battle/acceptance/SKILL.md',
        'system/hospital/development/SKILL.md', 'system/hospital/acceptance/SKILL.md',
        'system/graveyard/development/SKILL.md', 'system/graveyard/acceptance/SKILL.md',
        'references/development/README.md',
        'references/development/AUTHOR-STYLE.md', 'references/development/CONFIRMED-CONVENTIONS.md',
        'references/development/SYSTEMS.md', 'references/development/FRAMEWORK.md',
        'references/development/CONFIGURATION.md', 'system-development/references/template-fidelity.md']]
    policies += [ROOT / 'skills/miniwow-project/references' / path for path in [
        'runtime-conventions.md', 'group-battle.md', 'ui-integration-lessons.md']]
    policies += [ROOT / 'tools/development-tasks/DEVELOPMENT-WORKFLOW.md',
                 ROOT / 'tools/editor-background/README.md',
                 repo / '.codex/skills/analyze-video/SKILL.md']
    policy_dependencies = []
    for path in policies:
        raw_policy = path.read_bytes()
        checksum = hashlib.sha256(raw_policy).hexdigest()
        original_relative = Path(os.path.relpath(path, ROOT)).as_posix()
        snapshot = output.parent / 'policy-sources' / path.resolve().relative_to(repo.resolve())
        snapshot.parent.mkdir(parents=True, exist_ok=True)
        with snapshot.open('xb') as stream:
            stream.write(raw_policy)
        frozen_relative = snapshot.relative_to(ROOT).as_posix()
        files.pop(original_relative, None)
        files[frozen_relative] = dict(path=frozen_relative, bytes=len(raw_policy), sha256=checksum,
                                     logicalSource=original_relative)
        policy_dependencies.append(dict(path=str(path.resolve()), logicalPath=original_relative,
                                        frozenPath=frozen_relative, bytes=len(raw_policy), sha256=checksum))
    record.update(scope='MW-066 complete regional exploration with actual HP and explicit sanctuary dependency.',
                  stage=args.stage, independentAcceptanceClaimed=False,
                  files=[files[key] for key in sorted(files)],
                  explicitExploreInputs=[path.relative_to(ROOT).as_posix() for path in sorted(inputs)],
                  baseProductFreeze=dict(path=base.relative_to(ROOT).as_posix(),
                                         sha256=hashlib.sha256(base.read_bytes()).hexdigest()),
                  policySnapshotMechanism='immutable-consumed-policy-text-with-original-source-mapping/1',
                  livePolicyReview='Review subsequent original-source changes separately at phase boundaries and delivery; '
                                   'new user instructions retain priority. Product/configuration paths remain live checks.',
                  policyDependencies=policy_dependencies)
    raw = (json.dumps(record, ensure_ascii=False, indent=2) + '\n').encode('utf8')
    with output.open('xb') as stream:
        stream.write(raw)
    print(json.dumps(dict(manifest=str(output), stage=args.stage, files=len(files),
                         sha256=hashlib.sha256(raw).hexdigest(), unityOperated=False, playerStorageOperated=False)))


if __name__ == '__main__':
    main()
