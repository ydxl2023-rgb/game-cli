"""Read actual UTF-8 table strings using the recovered constructor field order.

Run Python with -X utf8 so Windows console encoding does not obscure Chinese
output. This independent offline subset reader preserves originals and does not
rewrite existing research tables, their SQLite index, or any Unity input.
"""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


class Reader:
    def __init__(self, data):
        self.data, self.position = data, 0

    def byte(self):
        result = self.data[self.position]
        self.position += 1
        return result

    def integer(self):
        first = self.byte()
        count = 0 if first < 128 else 1 if first < 192 else 2 if first < 224 else 3 if first < 240 else 4
        result = first & (0 if count == 4 else (127 >> count))
        for _ in range(count):
            result = result << 8 | self.byte()
        return result if result < 2**31 else result - 2**32

    def boolean(self):
        value = self.byte()
        assert value in (0, 1)
        return bool(value)

    def string(self):
        length = self.integer()
        assert length >= 0 and self.position + length <= len(self.data)
        value = self.data[self.position:self.position + length].decode('utf8', errors='strict')
        self.position += length
        return value

    def integers(self):
        return [self.integer() for _ in range(self.integer())]


def skill(reader):
    row = {'ID': reader.integer(), 'NextLevelId': reader.integer(), 'Name': reader.string()}
    for field in ('TradeType', 'SkillType', 'CD', 'InitCD', 'Order', 'AddAct'):
        row[field] = reader.integer()
    row['Trigger'] = {'Type': reader.integer(), 'Num': reader.integer(), 'Percent': reader.boolean()}
    row['Target'] = {'Type': reader.integer(), 'Num': reader.integer(), 'Ids': reader.integers()}
    row['Effects'] = reader.integers()
    row['Quality'], row['Level'] = reader.integer(), reader.integer()
    row['Icon'], row['Description'], row['PlayId'] = reader.string(), reader.string(), reader.integer()
    return row


def buffshow(reader):
    return {'ID': reader.integer(), 'Color': reader.string(), 'Size': reader.integer(),
            'Name': reader.string(), 'Icon': reader.string(), 'ShowSort': reader.integer(), 'ShowStack': reader.boolean()}


def language(reader):
    return {'ID': reader.string(), 'SimpleChinese': reader.string(), 'English': reader.string()}


def main():
    records = {}
    for name, parse in [('tbheroskill', skill), ('tbbuffshow', buffshow), ('tblanguage', language)]:
        path = ROOT / 'extracted-resources/config-tables' / (name + '.bytes')
        reader = Reader(path.read_bytes())
        count = reader.integer()
        rows = [parse(reader) for _ in range(count)]
        assert reader.position == len(reader.data), (name, reader.position, len(reader.data))
        records[name] = {'path': path.relative_to(ROOT).as_posix(), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                         'rows': count, 'consumed': reader.position, 'data': rows}
    skills = [row for row in records['tbheroskill']['data'] if row['ID'] in (1250101, 1290101, 1330101, 8000001)]
    displays = records['tbbuffshow']['data']
    (HERE / 'native-names.json').write_text(json.dumps({'tables': records, 'selectedSkills': skills}, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'selectedSkills': skills, 'buffDisplays': displays}, ensure_ascii=False))


if __name__ == '__main__':
    main()
