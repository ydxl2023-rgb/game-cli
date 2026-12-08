"""Decode the original GuideFinger transition records; preserve source values."""
import json, sys, hashlib
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT/'tools'))
sys.path.insert(0, str(ROOT/'tools/opening'))
from fairy_catalog import Reader
from audit_original_ui import package
pack,name=sys.argv[1:3]
source = ROOT/f'extracted-resources/assets/data/ui/atlas/{pack}/{pack}_fui.bytes'
data = source.read_bytes()
r = Reader(data)
assert r.read('I') == 0x46475549
version = r.read('I')
assert r.read('B') == 0
r.string(); r.string(); r.pos += 20
start = r.pos
r.seek(start, 4)
r.strings = [r.string() for _ in range(r.read('I'))]
if r.seek(start, 5):
    for _ in range(r.read('I')):
        index = r.read('H'); length = r.read('I'); r.strings[index] = r.string(length)
r.seek(start, 1)
for _ in range(r.read('H')):
    length = r.read('I'); end = r.pos + length
    kind = r.read('B'); item_id = r.s(); item_name = r.s()
    r.s(); r.s(); r.read('B'); r.read('i'); r.read('i')
    if item_name == name:
        r.read('B'); length = r.read('I')
        c = Reader(data[r.pos:r.pos+length]); c.strings = r.strings
        break
    r.pos = end
assert c.seek(0, 5)
transitions = []
def path_points():
    points=[]
    for _ in range(c.read('i')):
        kind=c.read('B')
        points.append(dict(kind=kind,values=[c.read('f') for _ in range({1:4,2:6}.get(kind,2))]))
    return points
def value(kind):
    if kind in (0,1,3,13):
        enabled = [bool(c.read('B')), bool(c.read('B'))]
        xy = [c.read('f'), c.read('f')]
        return dict(enabled=enabled, value=xy, percent=bool(c.read('B')) if kind == 0 and version >= 2 else False)
    if kind == 2: return [c.read('f'), c.read('f')]
    if kind in (4,5): return c.read('f')
    if kind == 8: return bool(c.read('B'))
    if kind in (14,15): return c.s()
    if kind == 10:return dict(name=c.s(),times=c.read('i'))
    if kind == 9:return dict(sound=c.s(),volume=c.read('f'))
    raise ValueError(kind)
for _ in range(c.read('H')):
    length = c.read('H'); end = c.pos + length
    t = dict(name=c.s(), options=c.read('i'), auto=bool(c.read('B')), times=c.read('i'), delay=c.read('f'), items=[])
    for _ in range(c.read('H')):
        length = c.read('H'); begin = c.pos
        c.seek(begin, 0)
        item = dict(kind=c.read('B'), time=c.read('f'), target=c.read('h'), label=c.s())
        tween = bool(c.read('B'))
        if tween:
            c.seek(begin, 1)
            item.update(duration=c.read('f'), ease=c.read('B'), repeat=c.read('i'), yoyo=bool(c.read('B')), endLabel=c.s())
        c.seek(begin, 2); item['start'] = value(item['kind'])
        if tween:
            c.seek(begin, 3); item['end'] = value(item['kind'])
            if version >= 2: item['path'] = path_points()
            if version >= 4 and item['ease'] == 31: item['customEase'] = path_points()
        t['items'].append(item); c.pos = begin + length
    transitions.append(t); c.pos = end
output = dict(source=str(source.relative_to(ROOT)), sha256=hashlib.sha256(data).hexdigest(),
              component=package(source, [name])['components'], transitions=transitions)
(ROOT/f'tools/growth-capability-batch/feedback-repair/{name}-animation-source.json').write_text(json.dumps(output,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(output["transitions"],ensure_ascii=True))
