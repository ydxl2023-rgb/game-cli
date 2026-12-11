"""Record original counter timings and truthful offline attribute feedback in the product source."""
import hashlib
import json
from pathlib import Path
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
changes = []
language_changes = {}


def save(book, path):
    before = hashlib.sha256(path.read_bytes()).hexdigest()
    book.save(path)
    changes.append(dict(path=str(path.relative_to(ROOT)), before=before,
                        after=hashlib.sha256(path.read_bytes()).hexdigest()))


path = ROOT / 'config/propBlacksmith.xlsx'
book = load_workbook(path)
sheet = book['BlacksmithSetting']
names = [cell.value for cell in sheet[2]]
for name, kind, value in [('PurchaseMoveSpeed', 'float', 3.5), ('PurchaseCommitSeconds', 'float', .5),
                          ('PurchaseWaitSeconds', 'float', 2)]:
    column = names.index(name) + 1 if name in names else len(names) + 1
    if name not in names:
        names.append(name)
    for row, content in enumerate([name, name, kind, value], 1):
        sheet.cell(row, column, content)
save(book, path)
path = ROOT / 'config/propExploreDispatch.xlsx'
book = load_workbook(path)
sheet = book['ExploreDispatchSetting']
names = [cell.value for cell in sheet[2]]
for name, value in [('ReturnMoveSpeed', 3), ('WorldHeroMoveSpeed', 3.2)]:
    column = names.index(name) + 1 if name in names else len(names) + 1
    if name not in names:
        names.append(name)
    for row, content in enumerate([name, name, 'float', value], 1):
        sheet.cell(row, column, content)
save(book, path)
path = ROOT / 'config/propBlacksmith.xlsx'
book = load_workbook(path)
sheet = book['BlacksmithRecipe']
names = [cell.value for cell in sheet[2]]
source = {row['recipeId']: row for row in json.loads(
    (Path(__file__).parent / 'a/equipment-source.json').read_text(encoding='utf8'))}
for name, key in [('Quality', 'quality'), ('Tier', 'tier'), ('Stars', 'stars')]:
    column = names.index(name) + 1 if name in names else len(names) + 1
    if name not in names:
        names.append(name)
    for row, content in enumerate([name, name, 'int'], 1):
        sheet.cell(row, column, content)
    for row in range(4, sheet.max_row + 1):
        identity = sheet.cell(row, 1).value
        if identity in source:
            value = source[identity][key]
            sheet.cell(row, column, value['value'] if isinstance(value, dict) else value)
save(book, path)
path = ROOT / 'config/propCommonText.xlsx'
book = load_workbook(path)
sheet = book['CommonText']
rows = list(sheet.values)
names = list(rows[1])
existing = {row[0]: index for index, row in enumerate(rows, 1) if index > 3 and row[0]}
number = max(row[names.index('NumID')] for row in rows[3:] if row[0])
for alias, context in {
    'TEXT_BLACKSMITH_PURCHASING': '英雄正在前往柜台购买装备',
    'TEXT_BLACKSMITH_BUSY': '英雄或装备正在交易中',
    'TEXT_EQUIPMENT_ATTRIBUTES': '攻击 {0}→{1}\n生命 {2}→{3}\n护甲 {4}→{5}',
    'TEXT_EQUIPMENT_PURCHASE_PRAISE': '这才是像样的装备！',
    'TEXT_BLACKSMITH_COUNTER_UNAVAILABLE': '暂时无法前往铁匠柜台，请稍后重试',
}.items():
    if alias not in existing:
        number += 1
        sheet.append([dict(ID=alias, NumID=number, Context=context).get(name) for name in names])
    else:
        row = existing[alias]
        previous = sheet.cell(row, names.index('Context') + 1).value
        if previous != context:
            old_table = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes')
                .read_text(encoding='utf-8-sig'))['data']
            for key, value in old_table.items():
                if value == previous:
                    language_changes[key] = dict(before=previous, after=context)
            sheet.cell(row, names.index('Context') + 1, context)
save(book, path)
(Path(__file__).parent / 'configuration-source.json').write_text(
    json.dumps(changes, indent=2), encoding='utf8')
(Path(__file__).parent / 'language-changes.json').write_text(
    json.dumps(language_changes, ensure_ascii=False, indent=2), encoding='utf8')
