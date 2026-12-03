"""Retain public FairyGUI reader/render contracts used to interpret the provided binary data."""
from pathlib import Path
from urllib.request import urlopen
import hashlib
import json

HERE = Path(__file__).resolve().parent
targets = {'BitmapFont': 'Core/Text/BitmapFont.cs', 'TextField': 'Core/Text/TextField.cs',
           'GObject': 'UI/GObject.cs', 'GearColor': 'UI/Gears/GearColor.cs'}
rows = []
for name, path in targets.items():
    url = 'https://raw.githubusercontent.com/fairygui/FairyGUI-unity/master/Assets/Scripts/' + path
    data = urlopen(url, timeout=25).read()
    output = HERE / (name + '.reference.cs.txt')
    output.write_bytes(data)
    rows.append({'url': url, 'output': output.name, 'sha256': hashlib.sha256(data).hexdigest()})
(HERE / 'public-reader-provenance.json').write_text(json.dumps(rows, indent=2), encoding='utf8')
print(json.dumps(rows))
