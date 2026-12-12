"""Read-only source/proposal/export verification; does not sign Unity or runtime acceptance."""
import argparse
import hashlib
import json
import re
from pathlib import Path
import struct

from openpyxl import load_workbook

HERE = Path(__file__).resolve().parent
NEW_TABLES = ('FightSkill', 'FightSkillEffect', 'FightBuff', 'FightModelSkill', 'FightBuffPlay', 'FightBuffShow')


def normalize(value, kind, enum_values=None):
    if kind == 'enum':
        assert enum_values is not None, 'Enum field must have its actual generated definition'
        if value is None or value == '':
            return 0
        if str(value) in enum_values:
            return enum_values[str(value)]
        return int(value)
    if kind.startswith('List<'):
        if value is None or value == '':
            return []
        values = value if isinstance(value, list) else str(value).strip('{}').split(',')
        convert = float if 'float' in kind else str if 'string' in kind else int
        return [convert(item) for item in values if str(item).strip()]
    if kind == 'string':
        return '' if value is None else str(value)
    if kind == 'bool':
        return str(value).lower() in ('true', '1')
    return float(value or 0) if kind in ('float', 'double') else int(value or 0)


def equal(actual, expected, kind, owner):
    if kind.startswith('List<'):
        actual = actual or []
    if kind == 'string' and actual is None:
        actual = ''
    if kind == 'float':
        assert struct.pack('f', actual) == struct.pack('f', expected), (owner, actual, expected)
    elif kind == 'List<float>':
        assert len(actual) == len(expected), (owner, actual, expected)
        for a, b in zip(actual, expected):
            equal(a, b, 'float', owner)
    else:
        assert actual == expected, (owner, actual, expected)


def verify(product, directory, generated, plans, only):
    enum_path = generated / 'ExcelEnumDefine.cs'
    enum_source = enum_path.read_text(encoding='utf-8-sig')
    enums = {name: {member: int(value) for member, value in re.findall(r'(\w+)\s*=\s*(-?\d+)', body)}
             for name, body in re.findall(r'public\s+enum\s+(\w+)\s*\{([^}]+)\}', enum_source)}
    sheets = {}
    for plan in plans:
        for entry in json.loads(plan.read_text(encoding='utf-8'))['sheets']:
            key = (entry['file'], entry['sheet'])
            merged = sheets.setdefault(key, {'rows': {}, 'fields': {}})
            merged['fields'].update(dict(entry['fields']))
            for row in entry['rows']:
                merged['rows'].setdefault(str(row['ID']), {}).update(row)
    if only:
        sheets = {key: entry for key, entry in sheets.items() if key[1] in only}
        assert {key[1] for key in sheets} == set(only), 'Unknown --only sheet'
    language = json.loads((directory / 'LanguageConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    results = []
    hashes = {str(enum_path): hashlib.sha256(enum_path.read_bytes()).hexdigest()}
    for (filename, name), proposal in sheets.items():
        path = product / 'config' / filename
        hashes[str(path)] = hashlib.sha256(path.read_bytes()).hexdigest()
        book = load_workbook(path, read_only=True, data_only=True)
        sheet = book[name]
        # The existing CLI appends real worksheet XML rows without refreshing dimension metadata.
        # Scan actual cells rather than silently truncating the formal source at its previous bounds.
        sheet.reset_dimensions()
        rows = list(sheet.iter_rows(values_only=True))
        fields = list(rows[1])
        kinds = list(rows[2])
        source = {}
        for cells in rows[3:]:
            if not cells or cells[0] is None:
                continue
            row = {field: value for field, value in zip(fields, cells) if field}
            identity = str(row['ID'])
            assert identity not in source, (name, 'duplicate source ID', identity)
            source[identity] = row
        book.close()
        exported_path = directory / (name + 'Config.bytes')
        hashes[str(exported_path)] = hashlib.sha256(exported_path.read_bytes()).hexdigest()
        data = json.loads(exported_path.read_text(encoding='utf-8-sig'))['data']
        generated_path = generated / (name + 'Config.cs')
        assert generated_path.is_file(), ('Missing generated class', str(generated_path))
        generated_text = generated_path.read_text(encoding='utf-8-sig')
        hashes[str(generated_path)] = hashlib.sha256(generated_path.read_bytes()).hexdigest()
        property_types = dict((field, kind) for kind, field in
                              re.findall(r'public\s+(\w+)\s+(\w+)\s*\{\s*get;\s*private set;', generated_text))
        enum_fields = {field: enums[property_types[field]] for field, kind in zip(fields, kinds) if kind == 'enum'}
        if name == 'CommonText':
            numbers = [int(row['NumID']) for row in source.values()]
            assert len(numbers) == len(set(numbers)), 'Duplicate CommonText NumID'
            assert set(data) == {str(value) for value in numbers}, 'CommonText complete identity set'
        else:
            assert set(data) == set(source), (name, 'complete source/export identity set')
        for identity, proposed in proposal['rows'].items():
            assert identity in source, (name, 'proposal row missing', identity)
            for field, value in proposed.items():
                kind = kinds[fields.index(field)]
                if name == 'CommonText':
                    kind = 'int' if field == 'NumID' else 'string'
                equal(normalize(source[identity].get(field), kind, enum_fields.get(field)),
                      normalize(value, kind, enum_fields.get(field)), kind,
                      (name, identity, field, 'proposal/source'))
            if name == 'CommonText':
                pattern = r'public\s+const\s+int\s+' + re.escape(identity) + r'\s*=\s*' + str(proposed['NumID']) + r'\s*;'
                assert re.search(pattern, generated_text), (name, identity, 'generated alias/NumID')
        for identity, row in source.items():
            if name == 'CommonText':
                context = data[str(row['NumID'])]['Context']
                resolved = language[str(context)] if str(context).isdecimal() else context
                equal(resolved, normalize(row.get('Context'), 'string'), 'string',
                      (name, identity, 'resolved language'))
                continue
            for field, kind in zip(fields, kinds):
                if not field or not kind:
                    continue
                actual = normalize(data[identity][field], kind, enum_fields[field]) if kind == 'enum' else data[identity][field]
                equal(actual, normalize(row.get(field), kind, enum_fields.get(field)), kind,
                      (name, identity, field, 'source/export'))
        for field in proposal['fields']:
            assert field in generated_text, (name, 'missing generated field', field)
        results.append({'sheet': name, 'sourceRows': len(source), 'proposalRows': len(proposal['rows']),
                        'generated': str(generated_path)})
    return {'status': 'passed', 'scope': 'configuration-only', 'sheets': results,
            'plans': {str(path): hashlib.sha256(path.read_bytes()).hexdigest() for path in plans},
            'hashes': hashes, 'legacyPolicy': 'Blank legacy lists accept null or empty; all source rows are compared.'}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--product', type=Path, required=True)
    parser.add_argument('--directory', type=Path, help='Export output/json, or installed Excels directory')
    parser.add_argument('--generated', type=Path, help='Export output/csharp/client, or installed Config/client')
    parser.add_argument('--plan', type=Path, action='append')
    parser.add_argument('--only', help='Comma-separated sheet subset')
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    directory = args.directory or args.product / 'client/Assets/Data/Jsons/Excels'
    generated = args.generated or args.product / 'client/Assets/Scripts/Config/client'
    try:
        report = verify(args.product, directory, generated,
                        args.plan or [HERE / 'battle-source-plan.json'], args.only.split(',') if args.only else None)
    except Exception as error:
        report = {'status': 'failed', 'scope': 'configuration-only', 'error': repr(error)}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report, ensure_ascii=False))
    raise SystemExit(0 if report['status'] == 'passed' else 1)


if __name__ == '__main__':
    main()
