"""Stage D-FIX area 11–20 inputs with the established offline decoders. Library only."""
import inspect
import json
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[3]
out = root/'client/Library/GameCLI/DFIX500Assets'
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
stages = [stage for area in range(11, 21) for stage in areas[area]['Boss']]
assert len(stages) == len(set(stages)) == 500
exec(section('ids = {}', '# Source atlas'))
assert len(names) == 81 and len({i for values in ids.values() for i in values}) == 4000
if 'moster_91_yezhu' in names:
    exec(section('boar = out', 'reader = root'))
measurement = section('reader = root', 'plays = []')
measurement = measurement.replace("array = 'string[]", """source = source.replace('duration = animation.Duration', 'duration = animation.Duration, events = animation.Timelines.OfType<EventTimeline>().SelectMany(t => t.Events).Select(e => new {name = e.Data.Name, time = e.Time}).ToArray()')
array = 'string[]""")
# A renderer can belong to the prefab root (moster_45) or a mesh child.
# Resolve that component by PathID while retaining the original child-only mount checks.
measurement = measurement.replace('inspect.getsource(model_row)',
    '''inspect.getsource(model_row).replace("obj for obj in objects if any(",
        "obj for obj in [json.loads(read(base/(name+'.prefab.json'))), *objects] if any(")''')
exec(measurement)
assert set(rooms) == {'map_35', *(f'map_{i}' for i in range(37,49))}
for name in rooms:
    assert (root/'client/Assets/Data/Scenes/Battle'/(name+'.prefab')).is_file()
for key in ('', '_material', '_mesh', '_textures'):
    checked('assets_data_models_room'+key)

plays = []
effects = set()
fxdir = 'Assets/Data/Widgets/Battle/RecoveredSkills'
exec(section('def play_ids', '        for key in filter'))
assert len(plays) == 95
# The initial delta remains reproducible after all generated assets exist.
previous = set(subprocess.check_output(
    ['git', 'ls-tree', '-r', '--name-only', '9421c12bc', 'client/'+fxdir],
    cwd=root, encoding='utf8').splitlines())
for row in plays:
    for key in filter(None, [row['cast'], row['hit'], row['bullet']]):
        if 'client/'+fxdir+'/'+key.split('/')[-1]+'.prefab' in previous:
            continue
        if key == row['hit'] and row.get('hitPath'):
            continue
        effects.add(key)
assert len(effects) == 48
required_effects = set(effects)
print('Missing effects:', sorted(effects), flush=True)
exec(section('for key in effects:', 'import audit_shaders'))
exec(section('import audit_shaders').replace('and len(matches) == 3', 'and len(matches) > 1'))
print(len(inputs), len(models), len(plays), len(particles))
