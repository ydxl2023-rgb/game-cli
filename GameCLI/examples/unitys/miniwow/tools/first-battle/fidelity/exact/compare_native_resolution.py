"""Compare unchanged game UI at two real render sizes against the same-coordinate reference crop."""
from pathlib import Path
import json

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CASE = ROOT / 'tools/first-battle/fidelity/acceptance/dev-native-resolution-pair'
source = np.array(Image.open('D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261201-232020/full-frame-000244000ms.png').convert('RGB'), dtype=float)
regions = {'caption': (8, 428, 72, 457), 'tier': (10, 462, 37, 478),
           'allItems': (8, 462, 72, 646), 'firstItem': (8, 462, 72, 522)}
result = {'method': 'Same-coordinate RGB MAE and gradient MAE; no image translation or geometry compensation',
          'limitation': 'Source video is lossy; this cannot identify original render resolution from metadata',
          'regions': {name: list(box) for name, box in regions.items()}, 'profiles': {}}
for filename in ('resolution-720-map.png', '1080-to720-bilinear.png', '1080-to720-bicubic.png', '1080-to720-lanczos.png'):
    current = np.array(Image.open(CASE / filename).convert('RGB'), dtype=float)
    rows = {}
    for name, (left, top, right, bottom) in regions.items():
        ref = source[top:bottom, left:right]
        live = current[top:bottom, left:right]
        rows[name] = {'rgbMeanAbsoluteDifference': float(np.abs(ref-live).mean()),
                      'gradientMeanAbsoluteDifference': float((np.abs(np.diff(ref, axis=0)-np.diff(live, axis=0)).mean()
                                                               + np.abs(np.diff(ref, axis=1)-np.diff(live, axis=1)).mean())*.5)}
    result['profiles'][filename] = rows
(CASE / 'comparison.json').write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps(result))
