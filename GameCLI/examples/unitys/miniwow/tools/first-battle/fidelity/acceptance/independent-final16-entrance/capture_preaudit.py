"""Readonly capture for source review; this script never accesses Unity or preferences."""
from pathlib import Path
from datetime import datetime,timezone
import hashlib,json,zipfile
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
paths=[
'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleController.cs',
'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs',
'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs',
'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleMainView.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleScene.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleEntity.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleHeroEntity.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleMonsterEntity.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/BattleGroupBossEntity.cs',
'research/code-study/managed/decompiled/HotUpdate/Battle/CharacterTeam.cs',
'research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs',
'client/Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs',
'client/Assets/Scripts/Systems/BattleEntry/FightRuntime.cs',
'client/Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs',
'client/Assets/Scripts/Systems/GameRuntime.cs',
'client/Assets/Plugins/Spine/Runtime/spine-csharp/AnimationState.cs',
'client/Assets/Plugins/Spine/Runtime/spine-csharp/AnimationStateData.cs',
'client/Assets/Plugins/Spine/Runtime/spine-unity/Components/SkeletonAnimation.cs',
'client/Assets/Plugins/Spine/Runtime/spine-unity/Asset Types/SkeletonDataAsset.cs',
'client/Assets/Data/Scenes/FirstBattle/moster_3_chailangren/Skeleton.asset',
'client/Assets/Data/Scenes/Town/Spine/hero_20025/Skeleton.asset',
'client/Assets/Data/Scenes/Town/Spine/hero_20029/Skeleton.asset',
'client/Assets/Data/Scenes/Town/Spine/hero_20033/Skeleton.asset',
'tools/first-battle/fidelity/acceptance/dev-native-entrance-1x/source-entrance-comparison.json',
'tools/first-battle/fidelity/acceptance/dev-native-entrance-2x/source-entrance-comparison.json']
data={path:(ROOT/path).read_bytes() for path in paths}
changed=[path for path,value in data.items() if (ROOT/path).read_bytes()!=value]
assert not changed,changed
with zipfile.ZipFile(BASE/'preaudit-inputs.zip','w',zipfile.ZIP_DEFLATED) as z:
    for path,value in data.items():z.writestr(path,value)
record={'createdUtc':datetime.now(timezone.utc).isoformat(),'status':'readonly unfrozen source preaudit, no independent runtime acceptance','unityCalls':0,'deliveryWrites':0,'sourceChangedDuringCapture':changed,'files':[{'path':path,'sha256':hashlib.sha256(value).hexdigest(),'bytes':len(value)} for path,value in data.items()]}
(BASE/'preaudit-inputs.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf8')
print(json.dumps({'files':len(data),'changedDuringCapture':changed,'archiveSha256':hashlib.sha256((BASE/'preaudit-inputs.zip').read_bytes()).hexdigest()}))
