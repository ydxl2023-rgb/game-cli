"""Retain original prefab geometry, source contracts and current presentation differences offline."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prefab_nodes(folder, name):
    transforms = {path.name.split('__')[0]: (path, json.loads(path.read_text('utf8')))
                  for path in (folder / '_subassets/Transform').glob('*.json')}
    names = {}
    for path in (folder / '_subassets/GameObject').glob('*.json'):
        obj = json.loads(path.read_text('utf8'))
        for entry in obj['m_Component']:
            identity = str(entry['component']['m_PathID'])
            if identity in transforms:
                names[identity] = obj['m_Name']
    root_path = folder / (name + '.prefab.json')
    obj = json.loads(root_path.read_text('utf8'))
    root_id = next(str(entry['component']['m_PathID']) for entry in obj['m_Component']
                   if str(entry['component']['m_PathID']) in transforms)
    names[root_id] = obj['m_Name']
    result = []

    def walk(identity, parent):
        path, transform = transforms[identity]
        node_path = parent + '/' + names.get(identity, '<unresolved>')
        result.append({'path': node_path, 'name': names.get(identity, '<unresolved>'),
                       'position': transform['m_LocalPosition'], 'scale': transform['m_LocalScale'],
                       'rotation': transform['m_LocalRotation'],
                       'transformSource': path.relative_to(ROOT).as_posix(), 'transformSha256': sha(path)})
        for entry in transform['m_Children']:
            walk(str(entry['m_PathID']), node_path)

    walk(root_id, '')
    return {'prefab': root_path.relative_to(ROOT).as_posix(), 'prefabSha256': sha(root_path), 'nodes': result}


bounds = json.loads((HERE / 'native-bounds.json').read_text('utf8'))
current = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/FightModelConfig.bytes').read_text('utf8'))['data']
ids = dict(zip(('hero_20025', 'hero_20029', 'hero_20033', 'moster_1_yezhu', 'moster_33_heilang',
                'moster_5_chailangren', 'moster_3_chailangren', 'moster_37_zhizhu'),
               (125, 129, 133, 30001, 30005, 30006, 50001, 30003)))
models = []
for row in bounds['models']:
    model = row['model']
    record = prefab_nodes(ROOT / 'extracted-resources/assets/data/spines' / model, model)
    # SetModel selects renderer at the first part model's first child.
    mesh = record['nodes'][1]
    assert mesh['path'].count('/') == 2
    original_height = row['bounds'][3] * mesh['scale']['y']
    configured_height = current[str(ids[model])]['DisplayHeight']
    record.update({'modelId': ids[model], 'model': model, 'skeletonBounds': row['bounds'],
                   'skeletonDataScale': row['scale'], 'originalPartMesh': mesh,
                   'prefabScaledSetupHeight': original_height,
                   'currentConfiguredHeight': configured_height,
                   'currentToPrefabHeightRatio': configured_height / original_height,
                   'externalModelGroupFinalScaleProven': False,
                   'birthClip': next((clip for clip in row['clips'] if clip['name'] == 'birth'), None)})
    models.append(record)
source_paths = [
    'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleController.cs',
    'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs',
    'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs',
    'research/code-study/managed/decompiled/HotUpdate/Battle/CharacterTeam.cs',
    'research/code-study/managed/decompiled/HotUpdate/Battle/BattleGroupBossEntity.cs',
    'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/ModelTools.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/UIBattleCharacterAttr.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs',
    'client/Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs',
    'client/Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs',
    'client/Assets/Scripts/Systems/BattleEntry/FightRuntime.cs',
    'client/Assets/Data/Jsons/Excels/FightModelConfig.bytes']
report = {
    'scope': 'Offline original-prefab/source audit only; no delivery edits or Unity commands',
    'sources': [{'path': path, 'sha256': sha(ROOT / path)} for path in source_paths],
    'boundsReaderSha256': sha(HERE / 'native-bounds.json'),
    'models': models,
    'room': prefab_nodes(ROOT / 'extracted-resources/assets/data/models/room', 'map_0'),
    'sourceTeam': {'individualSpacing': .61, 'columnSpacingDifferentRow': .1,
                   'columnSpacingSameRow': .35, 'singleX': -1.22, 'singleYRange': [.3, .38],
                   'topYRange': [.66, .7], 'bottomY': 0,
                   'sourceRandomSequenceRecovered': False},
    'sourceTransitions': {'firstWalk': {'distance': 5, 'duration': 2, 'hold': 1},
                          'nextRoom': {'distance': 5, 'duration': 1.5, 'hold': .5},
                          'bossBirth': {'hiddenBattleSeconds': 1, 'nativeClipSeconds': .6,
                                        'joinedToNextRoom': True},
                          'announcement': {'uiDelaySeconds': 1.5,
                                           'source': 'UIGroupBattleCom.ToNextFight GTween',
                                           'currentDelayUsesBattleSpeed': True}},
    'sourceSmallBars': {'mount': 'Text+(0,-.2,0)', 'healthTweenUISeconds': .1,
                        'marchFadeUISeconds': .3, 'deathCelebrateFadeUISeconds': .5,
                        'sourceIsProjectedUI': True, 'currentIsWorldSprite': True},
    'doesNotProve': ['Missing ModelGroup.AddPartModel external body',
                     'Original camera/device/render metadata and random draw sequence',
                     'Original video pixel identity or final Unity behavior after a correction']
}
(HERE / 'source-layout.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'models': len(models), 'roomNodes': len(report['room']['nodes']),
                  'nativeBossBirthSeconds': next(row['birthClip']['duration'] for row in models
                                                 if row['modelId'] == 50001)}))
