"""Retain actual room-completion source, native route overlay and original video evidence offline."""
from pathlib import Path
import hashlib
import json
import shutil

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
decoder = HERE.parent / 'battle-text-source/decode.py'
environment = {'__file__': str(HERE / 'study.py')}
script = decoder.read_text('utf8')
exec(script[:script.index('components = [')], environment)
row = next(row for rows in environment['items'].values() for row in rows.values()
           if row['kind'] == 3 and row['name'] == 'GroupBattleCom')
component = environment['scope']['component'](row)
Reader = environment['Reader']
reader = Reader(row['raw'])
reader.strings = row['strings']
assert reader.seek(0, 2)
graphs = []
for index in range(reader.read('h')):
    size = reader.read('H')
    start = reader.pos
    reader.seek(start, 0)
    kind = reader.read('B')
    source = reader.s()
    package = reader.s()
    identity = reader.s()
    name = reader.s()
    if kind == 3 and reader.seek(start, 5):
        block_start = reader.pos
        shape_type = reader.read('B')
        shape = {'name': name, 'id': identity, 'type': shape_type}
        if shape_type:
            shape['lineSize'] = reader.read('i')
            shape['lineColor'] = [reader.read('B') for _ in range(4)]
            shape['fillColor'] = [reader.read('B') for _ in range(4)]
            shape['rounded'] = bool(reader.read('B'))
            if shape['rounded']:
                shape['cornerRadius'] = [reader.read('f') for _ in range(4)]
        shape['rawGraphFieldsHex'] = reader.data[block_start:reader.pos].hex()
        graphs.append(shape)
    reader.pos = start + size
shade = next(graph for graph in graphs if graph['name'] == 'n186')
assert shade['type'] == 1 and not shade['rounded']
over = next(track for track in component['transitions'] if track['name'] == 'over')
progress_list = next(child for child in component['children'] if child['name'] == 'fightProcessList')
progress_url = progress_list['template'][5:]
progress_item = environment['items'][progress_url[:8]][progress_url[8:]]
progress_component = environment['scope']['component'](progress_item)
sources = [
    'research/code-study/managed/decompiled/HotUpdate/Battle/BattleScene.cs',
    'research/code-study/managed/decompiled/HotUpdate/Battle/BattleHeroEntity.cs',
    'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs',
    'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleController.cs',
    'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/DungeonProxy.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/SceneManager.cs',
    'research/code-study/managed/decompiled/HotUpdate/Zombie/UILoadingFadeOutView.cs',
    'client/Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs',
    'client/Assets/Scripts/Systems/BattleEntry/FightRuntime.cs',
    'client/Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs',
    'client/Assets/Plugins/DOTween/DOTween.dll']
source_records = [{'path': relative, 'sha256': hashlib.sha256((ROOT / relative).read_bytes()).hexdigest()}
                  for relative in sources]
native = json.loads((HERE.parent / 'actor-layout-source/native-bounds.json').read_text('utf8'))
room_layout = json.loads((HERE.parent / 'actor-layout-source/source-layout.json').read_text('utf8'))['room']
heroes = []
for model in native['models']:
    if not model['model'].startswith('hero_'):
        continue
    jump = next(clip for clip in model['clips'] if clip['name'] == 'jump')
    assert not any(clip['name'] == 'win' for clip in model['clips'])
    heroes.append({'model': model['model'], 'jumpSeconds': jump['duration'], 'winClipExists': False,
                   'normalCompletionNoLvUpBattleSeconds': .2 + jump['duration'] + 1.4,
                   'bossCompletionNoLvUpBattleSeconds': 1.5 + jump['duration'] + 1.4})
video_source = Path('D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261202-040228')
video_target = HERE / 'video'
video_target.mkdir(exist_ok=True)
video = []
for name in ('timeline-atlas-11.jpg', 'timeline-atlas-11.txt',
             'event-atlas-0294000-0299000ms.jpg', 'event-atlas-0294000-0299000ms.txt',
             'event-atlas-0300000-0306200ms.jpg', 'event-atlas-0300000-0306200ms.txt'):
    path = video_source / name
    shutil.copyfile(path, video_target / name)
    video.append({'original': str(path), 'copy': 'video/' + name,
                  'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})
record = {
    'scope': 'Offline source/video study during independent final16 review; no Unity calls or delivery edits',
    'packages': environment['package_records'], 'sources': source_records,
    'overTransition': over, 'routeShade': shade,
    'groupComponentSize': [component['width'], component['height']],
    'bossTransition': next(track for track in component['transitions'] if track['name'] == 'boss'),
    'progressList': progress_list, 'progressItem': progress_component,
    'routeGraphics': [child for child in component['children'] if child['name'] in ('n186', 'n184', 'n185')],
    'heroes': heroes,
    'parallax': {'sourceRoomPrefab': room_layout['prefab'],
                 'sourceRoomPrefabSha256': room_layout['prefabSha256'],
                 'groups': [{'index': index, 'meshNames': names, 'effectiveNextRoomMoveX': -5 + index}
                            for index, names in enumerate((['Object002', 'Object005'], ['Object003'], ['Object004']))],
                 'sourceDuration': 1.5, 'firstTeamDistance': 5, 'firstTeamDuration': 2,
                 'currentFirstHeroDistance': 2 * 1.4, 'currentFirstEnemyDistance': 2 * 1.6,
                 'sourceStartRoomOffsetRange': [-10, -5],
                 'currentRoomOffset': 'index*-2.3; all4planes move together at0.7world units per battle second'},
    'loadingPhase': {'source': 'FadeOut(1) then OnInitialize; asynchronous controller PreLoad→Start overlaps fade',
                      'current': 'entryLoadingHold is before OpenRooms; RevealLoadedBattle starts after local rooms are ready',
                      'doesNotProve': 'No claim that the1.34hold is running concurrently with the current first walk; compare real visible movement separately'},
    'sourcePhases': {'afterStatusDeathWait': .5, 'normalClearWait': .2, 'bossClearWait': 1.5,
                     'flyCoinWait': [.4, 1], 'levelUpExtraWaitIfPresent': 1,
                     'exitSequenceNotifyTime': .4, 'targetMoveStart': .4,
                     'exitConstructionOrder': 'InsertCallback(.4) before Append Move(3) or AppendInterval(1)',
                     'targetWinExitTotal': 3.4, 'targetLossExitTotal': 1.4, 'winExitDistance': 12, 'winExitDuration': 3,
                     'loseExitWait': 1, 'overviewGate': 'all actual controller FinishGroupBattle callbacks then network acknowledgement'},
    'targetDotween': {'sequenceFactory': 'Sequence() only; original Sequence(object target) overload absent',
                      'ownerAdapter': 'Sequence().SetTarget(owner) plus owned sequence collection/OnKill cleanup',
                      'manualUpdate': 'Global; do not call once per room',
                      'librarySha256': source_records[-1]['sha256']},
    'publicGraphReader': {'url': 'https://raw.githubusercontent.com/fairygui/FairyGUI-unity/master/Assets/Scripts/UI/GGraph.cs',
                          'sha256': hashlib.sha256((HERE / 'GGraph.reference.cs.txt').read_bytes()).hexdigest(),
                          'scope': 'Public binary reader contract; not original game DLL'},
    'video': video,
    'remaining': ['Local v2 has no original coin/drop/status/level-up response payload',
                  'Original network response duration is unavailable; existing2.4s hold is an adapter, not source constant',
                  'Actual target DOTween callback/owner cancellation must be tested before replacing Tick phase gates',
                  'No original video frame/pixel equality is asserted from these aggregate images']
}
(HERE / 'source.json').write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'heroes': heroes, 'routeShade': shade, 'overItems': len(over['items'])}, ensure_ascii=False))
