"""Merge reviewed requests into the recruitment export comparison, keeping Excel authoritative."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--manifest', type=Path, default=Path('tools/recruit/configuration-source.json'))
parser.add_argument('requests', nargs='+', type=Path)
args = parser.parse_args()
path = ROOT / args.manifest
source = json.loads(path.read_text(encoding='utf8'))
tables = {sheet['name']: sheet for sheet in source['sheets']}
for request_path in args.requests:
    request = json.loads(request_path.read_text(encoding='utf8'))
    for entry in request.get('addColumns', []):
        sheet = tables.get(entry['sheet'])
        if sheet is None:
            continue
        for field in entry['fields']:
            if field['name'] in [column[0] for column in sheet['columns']]:
                continue
            sheet['columns'].append([field['name'], field['type']])
            for row in sheet['rows']:
                row.append(0)
    for entry in request.get('mergeRows', []):
        sheet = tables.get(entry['sheet'])
        if sheet is None:
            continue
        names = [column[0] for column in sheet['columns']]
        for values in entry['rows']:
            row = next((row for row in sheet['rows'] if row[0] == values['ID']), None)
            if row is None:
                row = [0] * len(names)
                row[0] = values['ID']
                sheet['rows'].append(row)
            for name, value in values.items():
                if name not in names:
                    continue
                column = names.index(name)
                if sheet['columns'][column][1].startswith('List<') and isinstance(value, str):
                    value = [int(item) for item in value.strip('{}').split(',') if item]
                row[column] = value
    for language in request.get('lang', []):
        row = [language['NumID'], language['ID'], language['Context']]
        previous = next((item for item in source['languages'] if item[1] == language['ID']), None)
        if previous is None:
            source['languages'].append(row)
        else:
            previous[:] = row
path.write_text(json.dumps(source, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
print(json.dumps({'comparisonUpdated': str(path), 'workbooksWritten': False}))
