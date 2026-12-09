"""Apply the source-backed chapter-two overlay through native UnityCLI Excel previews and writes."""
from pathlib import Path
import hashlib
import json
import subprocess
import time
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
CLIENT = ROOT / 'client'
CLI = CLIENT / 'Library/UnityCLI/UnityCLI.exe'
EVIDENCE = CLIENT / 'Library/GameCLI/ChapterTwo/configuration'
EVIDENCE.mkdir(parents=True, exist_ok=True)


def cli(*args):
    for attempt in range(4):
        result = subprocess.run([str(CLI), '--project', str(CLIENT), '--format', 'json', *map(str, args)],
                                capture_output=True, text=True, encoding='utf-8', timeout=60)
        with (EVIDENCE / 'excel.jsonl').open('a', encoding='utf-8') as stream:
            stream.write(json.dumps({'args': args, 'stdout': result.stdout, 'stderr': result.stderr}, ensure_ascii=False) + '\n')
        if not result.stdout.strip() and '--dry-run' in args and attempt < 3:
            time.sleep(.3)
            continue

        data = json.loads(result.stdout)
        if data.get('error', {}).get('code') != 'unauthorized':
            break
        time.sleep(.3)
    assert result.returncode == 0 and data['ok'], data
    return data['data']


def mutate(*args):
    preview = cli(*args, '--dry-run')
    assert not preview.get('issues'), preview
    return cli(*args)


def rows(path, name):
    book = load_workbook(path, read_only=True, data_only=True)
    sheet = book[name]
    # Native CLI appends may leave the optional XLSX dimension cache unchanged.
    # Read the actual XML rows instead of trusting that cached original extent.
    sheet.reset_dimensions()
    values = list(sheet.values)
    book.close()
    return values[1], [dict(zip(values[1], row)) for row in values[3:] if row and row[0] is not None]


def upsert(path, name, row, key='ID'):
    columns, existing = rows(path, name)
    matches = [item for item in existing if str(item[key]) == str(row[key])]
    found = matches[0] if matches else None
    base = ['--file', str(path), '--sheet', name, '--header-row', '2']
    def value(item):
        return '{' + ','.join(map(str, item)) + '}' if isinstance(item, list) else str(item)
    if len(matches) > 1:
        assert all(item[key] == row[key] or str(item[key]) == str(row[key]) for item in matches)
        mutate('excel', 'delete', *base, '--key-field', key, '--key', str(row[key]))
        found = None
    if found is None:
        mutate('excel', 'insert', *base, '--values-json', json.dumps({k: value(v) for k, v in row.items()}, ensure_ascii=False))
    else:
        for column, item in row.items():
            if value(found[column]) != value(item):
                mutate('excel', 'set', *base, '--key-field', key, '--key', str(row[key]),
                       '--field', column, '--value', value(item))


subprocess.run(['python', '-X', 'utf8', str(ROOT / 'tools/recruit/collect.py')], check=True)
source = json.loads((ROOT / 'tools/recruit/configuration-source.json').read_text(encoding='utf-8'))
path = ROOT / 'config/propRecruit.xlsx'
for sheet in source['sheets']:
    for row in sheet['rows']:
        fields = dict(zip((item[0] for item in sheet['columns']), row))
        if sheet['name'] == 'BattleEntry' and fields['ID'] == 101002:
            _, current = rows(path, 'BattleEntry')
            baseline = next(item for item in current if item['ID'] == 101001)
            fields = {**baseline, **fields}
        upsert(path, sheet['name'], fields)

for number, alias, text in source['languages']:
    upsert(ROOT / 'config/propCommonText.xlsx', 'CommonText', {'ID': alias, 'NumID': number, 'Context': text}, 'NumID')

subprocess.run(['python', '-X', 'utf8', str(ROOT / 'tools/hospital-ui/collect.py')], check=True)
building_source = json.loads((ROOT / 'tools/hospital-ui/configuration-source.json').read_text(encoding='utf8'))
item_sheet = next(sheet for sheet in building_source['sheets'] if sheet['name'] == 'HomeBuildingItem')
whistle = next(row for row in item_sheet['rows'] if row[0] == 81001)
upsert(ROOT / 'config/propHomeBuilding.xlsx', 'HomeBuildingItem',
       dict(zip((column[0] for column in item_sheet['columns']), whistle)))
for number, alias, text in building_source['languages']:
    if number not in [whistle[1], whistle[2]]:
        continue
    upsert(ROOT / 'config/propCommonText.xlsx', 'CommonText', {'ID': alias, 'NumID': number, 'Context': text}, 'NumID')

heroes = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_text())}
stars = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbherostar.json').read_text())}
result_path = ROOT / 'config/propRecruitResult.xlsx'
book = load_workbook(result_path, read_only=True, data_only=True)
schema = list(book['RecruitResult'].values)[2]
book.close()
if schema != ('int', 'int', 'int', 'int'):
    # Repair only this new table's known empty-insert/type-row issue using the native cell writer.
    assert schema == (143, 1, 31143, 15), schema
    for field in ['ID', 'InitialStar', 'ChipID', 'StarCost']:
        mutate('excel', 'set', '--file', str(result_path), '--sheet', 'RecruitResult', '--header-row', '1',
               '--row', '3', '--field', field, '--value', 'int')
for hero_id in [143, 127, 139]:
    hero = heroes[hero_id]
    star = stars[hero['StarGroup'] * 1000 + hero['InitStar']]
    upsert(ROOT / 'config/propRecruitResult.xlsx', 'RecruitResult', {
        'ID': hero_id, 'InitialStar': hero['InitStar'], 'ChipID': hero['ChipID'], 'StarCost': star['CostValue']})
if any(row['ID'] == 0 for row in rows(result_path, 'RecruitResult')[1]):
    mutate('excel', 'delete', '--file', str(result_path), '--sheet', 'RecruitResult', '--header-row', '2',
           '--key-field', 'ID', '--key', '0')

upsert(ROOT / 'config/propTask.xlsx', 'TaskChapter', {'ID': 2, 'NextChapterID': 3})
fight_path = ROOT / 'config/propFight.xlsx'
_, fight_rows = rows(fight_path, 'FightLane')
for lane in [item for item in fight_rows if str(item['StageID']) == '101001']:
    assembly = {**lane, 'ID': 10100200 + int(lane['Lane']), 'StageID': 101002,
                'MonsterID': 0, 'HeroDamage': 0, 'EnemyHP': 0, 'EnemyDamage': 0,
                'ActionGap': 0, 'BossActionGap': 0}
    upsert(fight_path, 'FightLane', assembly)
assert rows(ROOT / 'config/propTask.xlsx', 'TaskChapter')[1][2]['NextChapterID'] == 0
report = {'chapterTwo': [60212, 60217, 60218, 60219, 60220], 'nextChapter': 3,
          'normalCall': {'pool': [143, 127, 139], 'result': 139, 'cost': [81001, 1]},
          'sources': source['sources'], 'excelWrites': 'UnityCLI dry-run followed by write',
          'workbookHashes': {name: hashlib.sha256((ROOT / 'config' / name).read_bytes()).hexdigest()
                            for name in ['propRecruit.xlsx', 'propRecruitResult.xlsx', 'propHomeBuilding.xlsx',
                                         'propCommonText.xlsx', 'propTask.xlsx', 'propFight.xlsx']}}
(OUT / 'configuration-source.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'configured': True, 'evidence': str(EVIDENCE)}, ensure_ascii=False))
