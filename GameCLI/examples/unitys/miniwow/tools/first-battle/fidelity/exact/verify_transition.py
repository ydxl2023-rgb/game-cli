"""Independently fit current recorded pixels using the retained source-iris measurement method."""
from pathlib import Path
import json
import sys

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CURRENT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else (
    ROOT / 'tools/first-battle/fidelity/acceptance/dev-map-items-transition-2')
OUTPUT = HERE / ('iris-fit-' + CURRENT.name if len(sys.argv) > 1 else 'iris-fit-corrected')
OUTPUT.mkdir(exist_ok=True)
scope = {'__file__': str(HERE / 'fit_iris.py')}
code = (HERE / 'fit_iris.py').read_text(encoding='utf8')
exec(code[:code.index('logs =')], scope)
fit = scope['fit']
rgb = scope['rgb']
logs = [json.loads(line) for line in (CURRENT / 'items.jsonl').read_text(encoding='utf8').splitlines()]
begin = next(row for row in logs if row['args'][0] == 'call' and 'Begin' in row['args'])
click = next(row for row in logs if row['args'][0] == 'call' and 'Click' in row['args']
             and any('DepartClick' in arg for arg in row['args']))
relative = click['time'] - begin['time']
capture = Path((CURRENT / 'source.txt').read_text(encoding='utf8'))
frames = [(float(line.split('\t')[0]), line.split('\t')[1])
          for line in (capture / 'frames.tsv').read_text(encoding='utf8').splitlines()]


def frame(target):
    stamp, name = min(frames, key=lambda row: abs(row[0] - target))
    pixels = rgb(capture / name, flip=True)
    Image.fromarray(pixels.astype(np.uint8)).save(OUTPUT / f'current-{stamp:.5f}.png')
    return stamp, pixels


base_time, base = frame(relative + 1.2)
results = {'capture': str(capture), 'clickRelativeCli': relative,
           'timestampLimit': 'CLI completion clocks and approximately 20 rendered samples per second',
           'baseTime': base_time, 'iris': []}
for elapsed in (1.7, 1.85):
    stamp, pixels = frame(relative + elapsed)
    fitted = fit(base, pixels)
    fitted.update(frameTime=stamp, irisStartDelay=stamp - fitted['impliedProgress'] - relative)
    results['iris'].append(fitted)

# The same static header crop used for source loading measurement is stable in the current room HUD.
base_stamp, full = frame(relative + 5.2)
base_brightness = full[110:170, 30:150].mean()
samples = []
for stamp, name in frames:
    if relative + 3.1 < stamp < relative + 4.9:
        pixels = rgb(capture / name, flip=True)
        samples.append({'time': stamp, 'brightness': float(pixels[110:170, 30:150].mean() / base_brightness)})
selected = [row for row in samples if .12 < row['brightness'] < .87]
x = np.array([row['time'] for row in selected])
y = np.array([row['brightness'] for row in selected])
slope, intercept = np.polyfit(x, y, 1)
results['loading'] = {'onsetDelayFromCliClick': float(-intercept / slope - relative),
                      'duration': float(1 / slope), 'baseFrameTime': base_stamp,
                      'medianResidual': float(np.median(np.abs(y - (slope*x + intercept)))),
                      'samples': samples}
(OUTPUT / 'fit.json').write_text(json.dumps(results, indent=2), encoding='utf8')
print(json.dumps({**results, 'loading': {key: value for key, value in results['loading'].items() if key != 'samples'}}))
