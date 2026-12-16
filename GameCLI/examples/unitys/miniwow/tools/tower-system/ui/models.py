"""Compare the original tower's friendly FightModel and hostile Model skeleton source objects."""
from pathlib import Path
import json
import struct
import hashlib
import UnityPy

here = Path(__file__).resolve().parent
root = here.parents[2]
work = root / 'client/Library/GameCLI'
rows = json.loads((root / 'research/config-study/tables/tbhero.json').read_text(encoding='utf-8-sig'))
manifest = json.loads((work / 'TowerSystem/battle/assets.json').read_text(encoding='utf-8-sig'))
models = {r['id']: r for r in manifest['models']}
evidence = []
for row in rows:
    model = models[row['ID']]
    bundle = work / 'Continuous/cache106' / model['bundle']
    assert hashlib.sha256(bundle.read_bytes()).hexdigest() == model['sha256']
    env = UnityPy.load(str(bundle))
    objects = {o.path_id: o for o in env.objects}
    paths = ['assets/data/spines/' + row[name][0].lower() + '.prefab' for name in ('FightModel', 'Model')]
    assert set(paths) <= set(env.container.keys())
    transforms = {o.path_id: o.read() for o in env.objects if o.type.name == 'Transform'}
    transform_by_game_object = {t.m_GameObject.path_id: t for t in transforms.values()}
    references = {}
    for o in env.objects:
        if o.type.name != 'MonoBehaviour':
            continue
        data = o.get_raw_data()
        script_id = struct.unpack_from('<q', data, 20)[0]
        if script_id not in objects or objects[script_id].peek_name() != 'SkeletonAnimation':
            continue
        node = transform_by_game_object[struct.unpack_from('<q', data, 4)[0]]
        parent = node
        while parent.m_Father.path_id:
            parent = transforms[parent.m_Father.path_id]
        skeleton_id = struct.unpack_from('<q', data, 36)[0]
        assert 'skeletondata' in objects[skeleton_id].peek_name().lower()
        references[parent.m_GameObject.path_id] = (str(skeleton_id), node.m_LocalScale.x)
    names = {objects[k].peek_name().lower(): k for k in references}
    roots = [names[Path(path).stem] for path in paths]
    a, b = [references[r] for r in roots]
    assert a[0] == b[0] and str(roots[0]) == model['pathID'], row['ID']
    evidence.append(dict(hero=row['ID'], bundle=bundle.name, sha256=model['sha256'], prefabs=paths,
                         roots=[str(p) for p in roots], skeletonData=a[0], sourceScales=[a[1], b[1]],
                         unity=model['skeleton']))
(here / 'models.json').write_text(json.dumps(evidence, indent=2) + '\n', encoding='utf-8')
print(len(evidence), 'shared original skeletons, scale differences',
      sum(r['sourceScales'][0] != r['sourceScales'][1] for r in evidence))


