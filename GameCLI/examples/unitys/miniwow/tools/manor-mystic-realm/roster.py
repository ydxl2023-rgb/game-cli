"""Bind an obtainable original hero already present in the native combat and portrait catalogs."""
from pathlib import Path
import datetime
import json
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'tools/explore-system/configuration'))
sys.path.insert(0, str(root/'tools/hero-system/completion'))
from prepare_playback_config import exported, original
from prepare_regions import apply_plan

assert __debug__
if '--all' in sys.argv:
    from roster_all import main
    main()
    sys.exit()
hero = original('hero')[132]
assert hero['HeroQuality']['value'] == 3
pool, = [r for r in exported('RecruitCallPool').values() if r['HeroID'] == 132]
assert pool['PoolID'] == 3 and pool['Probability'] == 20 and not pool['NeedActive']
assert 132 in exported('FightModel') and 132 in exported('FightModelSkill')
model = hero['Model'][0].split('/')[0]
skeleton = f'Assets/Data/Scenes/FirstBattle/{model}/Skeleton.asset'
deploy, = [r for r in json.loads((root/'tools/hero-system/completion/owned-deployment.json').read_bytes())
           if r['heroId'] == 132]
assert deploy['body'] == exported('BlacksmithHero')[132]['BodyIconPath']
for path in [skeleton, *(deploy[k] for k in ['body','half','frame','ribbon'])]:
    assert (root/'client'/path).is_file(), path
assert all(row['ID']==132 or row['ActorID']!=19 for row in exported('RecruitHero').values())
assert exported('RecruitHero')[132]['ActorID'] in (0,19)
x, y, z = -28.0, 35.3, -5.33
world = dict(ID=132,ActorID=19,Model=model,SkeletonPath=skeleton,StartX=x,StartY=y,StartZ=z,EndX=x,EndY=y,EndZ=z)
dispatch = dict(ID=132,ActorID=19,ReturnX=x,ReturnY=y,ReturnZ=z)
ready = dict(ID=132,WorldReady=True,BattleReady=True)
sheets = [dict(file='prop'+book+'.xlsx',sheet=sheet,fields=[],rows=[row]) for book,sheet,row in [
    ('Recruit','RecruitHero',world),('ExploreDispatch','ExploreDispatchHero',dispatch),('Hero','HeroResource',ready)]]
if '--apply' in sys.argv:
    out = root/'client/Library/GameCLI/LakeExpansion/roster'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=sheets),out)
if '--verify' in sys.argv:
    for entry in sheets:
        actual = exported(entry['sheet'])[132]
        for key, expected in entry['rows'][0].items():
            assert actual[key] == expected,(key,actual[key],expected)
    eligible = {r['HeroID'] for r in exported('RecruitCallPool').values()
                if r['Probability']>0 and not r['NeedActive']}
    installed = {k for k,r in exported('HeroResource').items() if r['BattleReady'] and r['WorldReady']}
    print('Reachable roster',sorted(installed & eligible))
print('Roster input',world)
