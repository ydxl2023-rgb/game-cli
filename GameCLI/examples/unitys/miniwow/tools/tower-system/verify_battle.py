from chapter.verify import client, table, read, keys, lines, guid, digest
import json
from pathlib import Path

folder=client/'Assets/Data/Widgets/Tower'
room=folder/'BossBattleScene.prefab'
raw=read(room)
manifest=json.loads((client/'Library/GameCLI/TowerSystem/battle/assets.json').read_bytes())
plays=table('FightPlay')
ids=keys(raw,'sourceEffectKeys')
assert ids==[row['id'] for row in manifest['plays']]
results=json.loads(Path(__file__).with_name('isolated').joinpath('results.json').read_bytes())
executed=set(results['records'][-1]['playIds'])
assert executed<=set(ids), executed-set(ids)
report={'scene':manifest['scene'],'source':manifest['sceneSha256'],'room':digest(room),'plays':len(ids)}
for field,targets,refs in [('CastParticleKeys','sourceParticleKeys','sourceParticlePrefabs'),('SoundKeys','soundKeys','soundClips')]:
    names=[line.removeprefix('  - ').strip("'") for line in lines(raw,targets)]
    assets=lines(raw,refs)
    assert len(names)==len(set(names))==len(assets)
    required={k for i in ids for k in plays[str(i)].get(field,[]) if k}
    if field=='SoundKeys':
        required.add('ChestOpen or room clear')
        assert guid(folder/'RoomClear.wav') in assets[names.index('ChestOpen or room clear')]
    missing=[k for k in sorted(required) if k not in names or 'guid:' not in assets[names.index(k)]]
    print(field,len(required),missing)
    assert not missing
    report[field]=len(required)
for field,source in [('sourceCastEffects','casts'),('sourceHitEffects','hit'),('sourceProjectileEffects','bullet')]:
    refs=lines(raw,field)
    assert len(refs)==len(ids)
    for i,row in enumerate(manifest['plays']):
        value=row[source]
        if value:
            key=value[0] if source=='casts' else value
            assert guid(client/manifest['paths'][key]) in refs[i],(i,field,key)
models=keys(raw,'monsterIds')
actors=lines(raw,'monsterModels')
assert len(models)==len(actors)
for row in manifest['models']:
    assert guid(client/row['skeleton']) in actors[models.index(row['id'])]
assert {r['Hero'] for r in table('TowerHero').values()}<=set(models)
report['models']=len(models)
print(report)
Path(__file__).with_name('native-battle.json').write_text(json.dumps(report,indent=2)+'\n')
