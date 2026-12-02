"""Compare all five actual sampled component channels against the decoded original contracts."""
from pathlib import Path
import importlib.util
import hashlib
import json

HERE = Path(__file__).resolve().parent
BASE = HERE.parent / 'battle-text-source'
spec = importlib.util.spec_from_file_location('number_contract', BASE / 'compare_native.py')
reader = importlib.util.module_from_spec(spec)
spec.loader.exec_module(reader)
sources = {}
for path in (BASE / 'source.json', HERE / 'source.json'):
    for row in json.loads(path.read_text(encoding='utf8'))['components']:
        sources[row['name']] = row


def expected(component, time, kind, coordinate=None):
    child = next((row for row in component['children'] if row['name'] == 'title'), component['children'][0])
    tracks = component['transitions'][0]['items']
    active = [track for track in tracks if track['kind'] == kind and track['time'] <= time + 1e-8]
    if not active:
        value = {'x': child['x'], 'y': child['y']} if kind == 0 else child.get('scale', [1,1]) if kind == 2 else child['alpha']
        return value if coordinate is None else value[coordinate]
    track = active[-1]
    def read(value):
        if kind == 0 and value.get(coordinate + 'Enabled') is False:
            return child[coordinate]
        return value if coordinate is None else value[coordinate]
    if 'value' in track:
        return read(track['value'])
    t = max(0, min(1, (time - track['time']) / track['duration']))
    if track['ease'] == 26:
        shifted = t - 1
        eased = 1 + 2.70158 * shifted**3 + 1.70158 * shifted**2
    else:
        eased = reader.ease(track,t)
    return read(track['from']) + (read(track['to']) - read(track['from'])) * eased


actual_path = BASE / 'native-audit.json'
actual = json.loads(actual_path.read_text(encoding='utf8'))
results = []
for row in actual:
    maxima = dict(x=0,y=0,scale=0,alpha=0)
    for sample in row['samples']:
        time = sample['time']
        component = sources[row['name']]
        maxima['x'] = max(maxima['x'],abs(sample['xy'][0]-expected(component,time,0,'x')*1.5))
        maxima['y'] = max(maxima['y'],abs(sample['xy'][1]+expected(component,time,0,'y')*1.5))
        for coordinate in range(2):
            maxima['scale'] = max(maxima['scale'],abs(sample['scale'][coordinate]-expected(component,time,2,coordinate)))
        maxima['alpha'] = max(maxima['alpha'],abs(sample['alpha']-expected(component,time,4)))
    assert max(maxima.values()) < .001,(row['name'],maxima)
    results.append({'name':row['name'],'samples':len(row['samples']),'maximumAbsoluteError':maxima})
report = {'status':'passed-native-channel-audit-only','actualSha256':hashlib.sha256(actual_path.read_bytes()).hexdigest(),
          'components':results,'limits':'Not a dynamic-font glyph/mesh or source-video pixel acceptance.'}
(HERE / 'native-comparison.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps(report))
