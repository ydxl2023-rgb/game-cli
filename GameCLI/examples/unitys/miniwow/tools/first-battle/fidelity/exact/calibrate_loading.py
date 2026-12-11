"""Measure the recorded source loading fade from a static header crop, preserving native PTS."""
from pathlib import Path
import json
import re
import subprocess

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE / 'loading-fit'
OUT.mkdir(exist_ok=True)
ffmpeg = HERE.parents[7] / '.codex/skills/analyze-video/bin/ffmpeg.exe'
if not ffmpeg.exists():
    ffmpeg = Path('D:/sv_client/game-cli/GameCLI/.codex/skills/analyze-video/bin/ffmpeg.exe')
run = subprocess.run([str(ffmpeg), '-hide_banner', '-y', '-ss', '257.3', '-i',
                      'D:/sv_client/参考视频.mp4', '-t', '1.6', '-vf',
                      'crop=120:60:30:110,showinfo', '-vsync', '0', str(OUT / '%05d.png')],
                     capture_output=True, encoding='utf8', errors='replace')
(OUT / 'ffmpeg.log').write_text(run.stderr, encoding='utf8')
run.check_returncode()
times = [257.3 + float(x) for x in re.findall(r'pts_time:([0-9.]+)', run.stderr)]
samples = []
for path, stamp in zip(sorted(OUT.glob('[0-9]*.png')), times):
    samples.append({'time': stamp, 'brightness': float(np.asarray(Image.open(path)).mean()), 'file': path.name})
base = np.mean([s['brightness'] for s in samples[-8:]])
selected = [s for s in samples if .12 < s['brightness'] / base < .87]
x = np.array([s['time'] for s in selected])
y = np.array([s['brightness'] / base for s in selected])
slope, intercept = np.polyfit(x, y, 1)
result = {'method': 'Static header-crop brightness against the fully revealed scene; fit source linear fade',
          'crop': [30, 110, 120, 60], 'source': 'D:/sv_client/参考视频.mp4',
          'fadeOnset': float(-intercept / slope), 'fadeDuration': float(1 / slope),
          'medianResidual': float(np.median(np.abs(y - (slope*x+intercept)))),
          'baseBrightness': float(base), 'samples': samples}
(OUT / 'fit.json').write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps({k: v for k, v in result.items() if k != 'samples'}))
