"""Decode the actual CommonBattle number components and their native font references, without Unity writes."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
decoder = HERE.parent / 'exact/decode_ui.py'
scope = {'__file__': str(decoder)}
code = decoder.read_text(encoding='utf8')
exec(code[:code.index('for package in ("common",')], scope)
Reader = scope['Reader']
items = scope['ITEMS']
package_records = []
for package in ('common', 'commonbattle', 'groupbattle'):
    path = ROOT / f'extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes'
    reader = Reader(path.read_bytes())
    assert reader.read('I') == 0x46475549
    version = reader.read('I')
    assert not reader.read('B')
    identity = reader.string()
    title = reader.string()
    reader.pos += 20
    start = reader.pos
    reader.seek(start, 4)
    reader.strings = [reader.string() for _ in range(reader.read('I'))]
    if reader.seek(start, 5):
        for _ in range(reader.read('I')):
            index = reader.read('H')
            reader.strings[index] = reader.string(reader.read('I'))
    items[identity] = {}
    reader.seek(start, 1)
    for _ in range(reader.read('H')):
        size = reader.read('I')
        end = reader.pos + size
        kind = reader.read('B')
        row = dict(kind=kind, id=reader.s(), name=reader.s(), source=reader.s(), file=reader.s(),
                   exported=bool(reader.read('B')), width=reader.read('i'), height=reader.read('i'),
                   version=version, package=identity)
        if kind == 3:
            row['extension'] = reader.read('B')
            count = reader.read('I')
            row.update(raw=reader.data[reader.pos:reader.pos + count], strings=reader.strings)
        if kind == 5:
            count = reader.read('I')
            row.update(raw=reader.data[reader.pos:reader.pos + count], strings=reader.strings)
        items[identity][row['id']] = row
        reader.pos = end
    package_records.append({'name': title, 'id': identity, 'path': path.relative_to(ROOT).as_posix(),
                            'version': version, 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})

components = [scope['component'](row) for rows in items.values() for row in rows.values()
              if row['kind'] == 3 and (row['name'].startswith('BattleText')
                                      or row['name'] == 'GroupBattleMainPage')]
# Read actual color-controller pages that the generic geometry decoder intentionally leaves opaque.
for rows in items.values():
    for row in rows.values():
        if row['kind'] != 3 or not row['name'].startswith('BattleText'):
            continue
        decoded = next(component for component in components if component['id'] == row['id'])
        reader = Reader(row['raw'])
        reader.strings = row['strings']
        if not reader.seek(0, 2):
            continue
        for child_index in range(reader.read('h')):
            size = reader.read('H')
            start = reader.pos
            if reader.seek(start, 2):
                for _ in range(reader.read('h')):
                    length = reader.read('H')
                    end = reader.pos + length
                    kind = reader.read('B')
                    controller = reader.read('h')
                    if kind == 4:
                        values = {}
                        for _ in range(reader.read('h')):
                            page = reader.s()
                            if page is not None:
                                values[page] = {'color': [reader.read('B') for _ in range(4)],
                                                'stroke': [reader.read('B') for _ in range(4)]}
                        default = {'color': [reader.read('B') for _ in range(4)],
                                   'stroke': [reader.read('B') for _ in range(4)]} if reader.read('B') else None
                        decoded['children'][child_index]['colorGear'] = {
                            'controller': controller, 'values': values, 'default': default}
                    reader.pos = end
            reader.pos = start + size
fonts = []
for rows in items.values():
    for row in rows.values():
        if row['kind'] == 5:
            raw = row['raw']
            output = HERE / (row['package'] + '-' + row['id'] + '.font.bytes')
            output.write_bytes(raw)
            reader = Reader(raw)
            reader.strings = row['strings']
            reader.seek(0, 0)
            font = {key: row[key] for key in ('package', 'id', 'name', 'width', 'height')}
            font.update(ttf=bool(reader.read('B')), canTint=bool(reader.read('B')),
                        resizable=bool(reader.read('B')), hasChannel=bool(reader.read('B')),
                        size=reader.read('i'), defaultAdvance=reader.read('i'), lineHeight=reader.read('i'), glyphs=[])
            reader.seek(0, 1)
            for _ in range(reader.read('i')):
                length = reader.read('H')
                end = reader.pos + length
                character = reader.read('H')
                image_id = reader.s()
                glyph = dict(character=character, text=chr(character), image=image_id,
                             bx=reader.read('i'), by=reader.read('i'), x=reader.read('i'), y=reader.read('i'),
                             width=reader.read('i'), height=reader.read('i'), advance=reader.read('i'),
                             channel=reader.read('B'))
                image = items[row['package']].get(image_id)
                if image:
                    glyph.update(imageName=image['name'], originalSize=[image['width'], image['height']])
                font['glyphs'].append(glyph)
                reader.pos = end
            fonts.append(font | {'raw': output.name, 'sha256': hashlib.sha256(raw).hexdigest()})
result = {'packages': package_records, 'components': components, 'fonts': fonts}
(HERE / 'source.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'components': [row['name'] for row in components], 'fonts': fonts}, ensure_ascii=False))
