"""Restore the original crystal display dependency without changing reward transactions."""
import hashlib
import json
from pathlib import Path
import subprocess

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'client/Library/GameCLI/TaskRewardDisplayFix'
OUT.mkdir(parents=True, exist_ok=True)
CLI = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'


def cli(*args):
    result = subprocess.run([str(CLI), '--project', str(ROOT / 'client'), '--format', 'json', *args],
                            capture_output=True, text=True, encoding='utf-8', check=True, timeout=60)
    with (OUT / 'excel.jsonl').open('a', encoding='utf-8') as stream:
        stream.write(json.dumps({'args': args, 'stdout': result.stdout, 'stderr': result.stderr}) + '\n')
    value = json.loads(result.stdout)
    assert value['ok'], value
    return value['data']


def insert(filename, sheet, key, row):
    path = ROOT / 'config' / filename
    book = load_workbook(path, read_only=True, data_only=True)
    page = book[sheet]
    page.reset_dimensions()
    values = list(page.values)
    book.close()
    matches = [dict(zip(values[1], value)) for value in values[3:] if value and
               str(value[values[1].index(key)]) == str(row[key])]
    if matches:
        assert len(matches) == 1 and all(matches[0][k] == v for k, v in row.items()), matches
        return
    args = ('excel', 'insert', '--file', str(path), '--sheet', sheet, '--header-row', '2',
            '--values-json', json.dumps({k: str(v) for k, v in row.items()}, ensure_ascii=False))
    preview = cli(*args, '--dry-run')
    assert not preview.get('issues'), preview
    cli(*args)


item = next(row for row in json.loads((ROOT / 'research/config-study/tables/tbitem.json').read_text(
    encoding='utf-8')) if row['Id'] == 70008)
sprite = ROOT / 'client/Assets/Data/Widgets/Common/Icons/big_zuanshi.png'
source = ROOT / 'extracted-resources/fairygui/CommonIcon/big_zuanshi.png'
assert sprite.read_bytes() == source.read_bytes(), 'Reuse must preserve original resource identity.'
row = {'ID': 70008, 'NameTextID': 240016, 'DescriptionTextID': 240017, 'IconSource': item['Icon'],
       'IconPath': str(sprite.relative_to(ROOT / 'client')).replace('\\', '/'), 'UseSeconds': 0}
insert('propHomeBuilding.xlsx', 'HomeBuildingItem', 'ID', row)
texts = [(240016, 'TEXT_BUILDING_ITEM_70008', item['Name']),
         (240017, 'TEXT_BUILDING_ITEM_DESC_70008', item['Desc'])]
for number, alias, text in texts:
    insert('propCommonText.xlsx', 'CommonText', 'NumID', {'ID': alias, 'NumID': number, 'Context': text})

manifest = ROOT / 'tools/hospital-ui/configuration-source.json'
data = json.loads(manifest.read_text(encoding='utf-8'))
sheet = next(value for value in data['sheets'] if value['name'] == 'HomeBuildingItem')
if not any(value[0] == 70008 for value in sheet['rows']):
    sheet['rows'].append([row[column[0]] for column in sheet['columns']])
for text in texts:
    if not any(value[0] == text[0] for value in data['languages']):
        data['languages'].append(list(text))
manifest.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf-8')
(OUT / 'language-changes.json').write_text('[]', encoding='utf-8')
(OUT / 'original-item-and-resource.json').write_text(json.dumps({
    'item': item, 'target': row, 'texts': texts,
    'sourceMetadata': json.loads(source.with_suffix('.json').read_text(encoding='utf-8')),
    'imageSha256': hashlib.sha256(sprite.read_bytes()).hexdigest(),
    'unityMeta': sprite.with_suffix('.png.meta').read_text(encoding='utf-8'),
    'existingRowsPreserved': True, 'rewardAmountsAndReceiptsUnchanged': True,
}, ensure_ascii=False, indent=2), encoding='utf-8')
print('Original item70008 source row and shared artwork dependency restored; export and native rebind required.')
