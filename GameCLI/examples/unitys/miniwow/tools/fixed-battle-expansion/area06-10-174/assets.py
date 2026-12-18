"""Stage D-FIX area 6–10 inputs with the established offline decoders. Library only."""
import inspect
import json
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[3]
out = root/'client/Library/GameCLI/DFIX174Assets'
prior = Path(__file__).resolve().parent.parent/'area06-106009-106016/assets.py'
recipe = prior.read_text(encoding='utf8')


def section(start, stop=None):
    begin = recipe.index(start)
    end = recipe.index(stop, begin) if stop else None
    return recipe[begin:end]


exec(section('import hashlib', 'root = Path'))
exec(section('cache = root', 'stages ='))
import prepare_assets

areas = original('battlearea')
stages = [stage for area in range(6, 11) for stage in areas[area]['Boss'] if stage > 106016]
assert len(stages) == len(set(stages)) == 174
exec(section('ids = {}', '# Source atlas'))
assert len(names) == 42 and len({i for values in ids.values() for i in values}) == 1392
if 'moster_91_yezhu' in names:
    exec(section('boar = out', 'reader = root'))
measurement = section('reader = root', 'plays = []')
measurement = measurement.replace("array = 'string[]", """source = source.replace('duration = animation.Duration', 'duration = animation.Duration, events = animation.Timelines.OfType<EventTimeline>().SelectMany(t => t.Events).Select(e => new {name = e.Data.Name, time = e.Time}).ToArray()')
array = 'string[]""")
exec(measurement)
assert len(rooms) == 10
new = ('map_29', 'map_33', 'map_36')
assert set(new) <= rooms.keys()
for key in ('', '_material', '_mesh', '_textures'):
    checked('assets_data_models_room'+key)
prepare_assets.HERE = out
decoder = inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')", repr(new))
decoder = decoder[:decoder.index('    for entry in read(')] + decoder[decoder.index('    write(HERE'):]
decoder = decoder.replace("SOURCE / 'tools/explore-system/world-ui/recovery/research/downloaded-bundles'",
                          "SOURCE / 'client/Library/GameCLI/Continuous/cache106'")
scope = dict(vars(prepare_assets))
exec(decoder, scope)
scope['rooms']()
inputs.extend(json.loads((out/'room-source.json').read_bytes())['imports'])

plays = []
effects = set()
fxdir = 'Assets/Data/Widgets/Battle/RecoveredSkills'
exec(section('def play_ids', '        for key in filter'))
assert len(plays) == 49
# The initial delta remains reproducible after all generated assets exist.
previous = set(subprocess.check_output(
    ['git', 'ls-tree', '-r', '--name-only', 'a2c0e8ac4', 'client/'+fxdir],
    cwd=root, encoding='utf8').splitlines())
for row in plays:
    for key in filter(None, [row['cast'], row['hit'], row['bullet']]):
        if 'client/'+fxdir+'/'+key.split('/')[-1]+'.prefab' in previous:
            continue
        if key == row['hit'] and row.get('hitPath'):
            continue
        effects.add(key)
assert len(effects) == 18
required_effects = set(effects)
print('Missing effects:', sorted(effects), flush=True)
exec(section('for key in effects:', 'import audit_shaders').replace('existingRooms=[]',
    "existingRooms=[dict(path='Assets/Data/Scenes/Battle/map_30.prefab')]"))
exec(section('import audit_shaders').replace('and len(matches) == 3', 'and len(matches) == 8'))
print(len(inputs), len(models), len(plays), len(particles))

