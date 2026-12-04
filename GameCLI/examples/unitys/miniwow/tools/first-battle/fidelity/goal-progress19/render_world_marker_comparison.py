"""Build a labeled review derivative while preserving both source images unchanged."""
from pathlib import Path
import hashlib
import json
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
inputs = [
    (HERE / 'video-review/full-frame-000252218ms.png', 'Reference 04:12.218'),
    (HERE.parent / 'acceptance/independent-final19-native-presentation/strong-1x/gathering-derived720.png',
     'Frozen19 independent 1x - before D19-01 repair'),
]
canvas = Image.new('RGB', (1440, 1700), '#202020')
draw = ImageDraw.Draw(canvas)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 22)
small = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
manifest = {'scope': 'Labeled comparison derivative only; animation/account states differ', 'inputs': []}
for index, (path, label) in enumerate(inputs):
    with Image.open(path) as frame:
        assert frame.size == (720, 1600)
        canvas.paste(frame.convert('RGB'), (index * 720, 42))
    draw.text((index * 720 + 12, 10), label, font=font, fill='white')
    manifest['inputs'].append({'path': str(path.resolve()),
                               'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                               'additionalResize': False})
draw.text((12, 1652), 'D19-01: passive priest / patient-count markers missing. Revenue depends on actual saved state.',
          font=small, fill='white')
draw.text((12, 1675), 'Reference hero foot bars exist too. Player location and portal animation phases differ.',
          font=small, fill='white')
output = HERE / 'gathering-before-fix-comparison.png'
canvas.save(output)
manifest['output'] = {'path': str(output.resolve()), 'sha256': hashlib.sha256(output.read_bytes()).hexdigest()}
(HERE / 'gathering-before-fix-comparison.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
print(json.dumps(manifest['output']))
