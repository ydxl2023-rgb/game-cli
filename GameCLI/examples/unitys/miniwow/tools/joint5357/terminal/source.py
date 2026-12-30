"""Check the authored final state against the supplied package and product language export."""
from pathlib import Path
import json
import sys

here = Path(__file__).resolve().parent
root = here.parents[2]
sys.path.insert(0, str(root / 'tools/first-battle/fidelity/exact'))
import decode_ui as source

pid = source.load_package('main')
button = source.component(source.ITEMS[pid]['lhvt4v'])
label, = (row for row in button['children'] if row['name'] == 'n4')
assert label['gears'] == [dict(kind=0, controller=0, pages=['3'])]
assert [label['x'], label['y'], *label['size']] == [104, 11, 116, 39]
fmt = label['textFormat']
assert fmt['size'] == 28 and fmt['color'] == [255] * 4 and not fmt['bold']
assert fmt['align'] == fmt['vertical'] == 0
language = json.loads((root/'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes').read_bytes())['data']
key, = (k for k, v in language.items() if v == label['text'])
record = dict(package=source.PACKAGES[pid], component='lhvt4v', language=key, label=label)
evidence = here / 'caption.json'
if sys.argv[1:] == ['--record']:
    evidence.write_text(json.dumps(record, ensure_ascii=False, indent=2) + '\n', encoding='utf8', newline='\n')
assert record == json.loads(evidence.read_bytes())
print('Verified Main/TaskButton n4', key, label['text'])
