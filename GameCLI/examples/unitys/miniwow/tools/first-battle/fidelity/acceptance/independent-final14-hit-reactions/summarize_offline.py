"""Summarize frozen acceptance inputs only; never invoke Unity or alter delivery."""
from pathlib import Path
from collections import Counter
import hashlib
import json

BASE = Path(__file__).resolve().parent
ROOT = BASE.parents[4]
def write(name, value):
    (BASE / name).write_text(json.dumps(value, indent=2) + '\n', encoding='utf8')

old = json.loads((ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final13.json').read_text())
new = json.loads((ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final14.json').read_text())
old = {r['path']:r['sha256'] for r in old['files']}
new = {r['path']:r['sha256'] for r in new['files']}
dependencies = []
for path in new:
    if any(token in path for token in ['BattleNumber', 'BattleBitmapText', 'BattlePassageView', 'UIBattleEntry', 'FightReport.cs', 'BattleEntryEntity.cs', 'TaskCollection.cs', 'TaskEntity.cs', 'TaskSystem.cs', 'HomeVillageEntity.cs', 'UIFight.prefab', 'FightRuntime.cs']):
        dependencies.append({'path':path, 'final13':old.get(path), 'final14':new[path], 'unchanged':old.get(path)==new[path]})
write('carryover-dependencies.json', dependencies)

summary = {'sourceGate':'FAILED: derived Boss death branch not implemented in final14', 'cases':{}}
for case in ['strong','boundary']:
    frames = json.loads((BASE/case/'independent-hit-frames.json').read_text(encoding='utf8'))
    comparison = json.loads((BASE/case/'independent-source-comparison.json').read_text(encoding='utf8'))
    idle = Counter()
    deaths = Counter()
    hidden = {}
    effects = {}
    for frame in frames:
        for actor in frame['actors']:
            model = actor['binary'].split('/')[-2]
            if actor['active'] and actor['renderer'] and actor['track'] == 'battle_idle':
                idle[model] += 1
            if actor['active'] and actor['renderer'] and actor['track'] == 'death':
                deaths[model] += 1
            if not actor['hero'] and not actor['renderer'] and actor['id'] not in hidden:
                hidden[actor['id']] = {'frame':frame['frame'], 'uiTime':frame['uiTime'], 'model':model, 'lane':actor['lane'], 'position':actor['position']}
        for effect in frame['effects']:
            if effect['deathCloneNameMatches'] and effect['id'] not in effects:
                effects[effect['id']] = {'frame':frame['frame'], 'uiTime':frame['uiTime'], 'lane':effect['lane'], 'position':effect['position']}
    pairs = []
    for actorid, actor in hidden.items():
        matching = [dict(id=effectid, **effect) for effectid,effect in effects.items() if effect['lane']==actor['lane'] and effect['position']==actor['position'] and abs(effect['frame']-actor['frame'])<=1]
        pairs.append({'actorId':actorid, **actor, 'matchingEffects':matching})
    summary['cases'][case] = {'frameCount':len(frames), 'comparison':comparison, 'visibleIdleObservations':idle, 'visibleDeathObservations':deaths, 'firstHiddenEnemyModels':Counter(r['model'] for r in hidden.values()), 'deathEffectBirths':len(effects), 'hiddenEffectPairs':pairs}
write('offline-summary.json', summary)
print('dependencies',len(dependencies),'changed',[r['path'] for r in dependencies if not r['unchanged']])
