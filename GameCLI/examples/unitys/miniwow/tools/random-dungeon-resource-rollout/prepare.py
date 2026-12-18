"""Stage MW-073 using the same decoder and native Spine reader as the chapter rooms."""
import json,sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
out=root/'client/Library/GameCLI/MW073'
out.mkdir(parents=True,exist_ok=True)
chapter=root/'tools/mainline-chapters-27-40/battle/assets.py'
recipe=chapter.read_text(encoding='utf8')
def run(start,end):
    exec(recipe[recipe.index(start):recipe.index(end,recipe.index(start))],globals())
run('import hashlib','root = Path')
run('cache = root','stages = [')
from prepare_playback_config import exported
events=exported('ExploreRandomEvent')
stages=[e['BattleID'] for e in events.values() if e['AreaID']>6 or e['BattleID'] in (206005,206003)]
assert len(stages)==198
for i in stages:
    assert exported('FightRule')[i]['RoomPath']=='Assets/Data/Scenes/Battle/'+b[i]['Scene']+'.prefab',i
for i in stages:
    if not b[i]['Transform']:
        b[i]['Transform']=[0,1.3]  # UIBossEntranceView.InitBoss
run('ids = {}','for name in names:')
for name in names:
    base=out/'extracted-resources/assets/data/spines'/name
    if not (base/(name+'.prefab.json')).exists():
        run('for name in names:', '# Source atlas')
        break
if 'moster_91_yezhu' in names:
    run('boar = out','reader = root')
run('reader = root','prepare_assets.HERE = out')
assert len(rooms)==18 and sum(map(len,rooms.values()))==1386
for a in inputs:
    dest=root/'client'/a['destination']
    assert digest(dest)==a['sha256'],dest
new=tuple(r for r in rooms if r!='map_30')
prepare_assets.HERE=out
decoder=inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')",repr(new))
decoder=decoder[:decoder.index('    for entry in read(')]+decoder[decoder.index('    write(HERE'):]
decoder=decoder.replace("SOURCE / 'tools/explore-system/world-ui/recovery/research/downloaded-bundles'","SOURCE / 'client/Library/GameCLI/Continuous/cache106'")
namespace=dict(vars(prepare_assets))
exec(decoder,namespace)
namespace['rooms']()
inputs=json.loads((out/'room-source.json').read_bytes())['imports']
plays=[]
required_effects=set()
run('effects = set()','assert effects == required_effects')
run('for entry in plays:', 'import audit_shaders')
print(len(previews),len(rooms),len(names),len(plays),len(inputs))


