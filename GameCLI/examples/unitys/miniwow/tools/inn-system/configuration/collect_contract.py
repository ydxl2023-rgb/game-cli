"""Read original inn configuration and prepare a minimal, non-mutating merge contract."""
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
text_spec = importlib.util.spec_from_file_location('inn_source_configuration', ROOT / 'tools/inn-ui/configuration.py')
text_module = importlib.util.module_from_spec(text_spec)
text_spec.loader.exec_module(text_module)
TEXTS = text_module.INN_EXTRA_TEXTS


def source(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def workbook_records(book, sheet):
    values = list(book[sheet].values)
    fields = values[1]
    return [{field: value for field, value in zip(fields, row) if field}
            for row in values[3:] if row[0] is not None]


def collect():
    levels = [row for row in source('tbbuildinglevel') if row['ID'] // 1000 == 60017]
    items = {row['Id']: row for row in source('tbitem')}
    global_row = source('tbglobal')[0]
    response = global_row['ResponseEffect']
    assert response == [5, 15, 50, 80, 100]
    assert len(levels) == 200 and {row['Level'] for row in levels} == set(range(1, 201))
    assert {row['Effect']['PeopleNum'] for row in levels} == {3}
    goods = []
    approved = []
    matrix = []
    for level in levels:
        effect = level['Effect']
        for order, good in enumerate(effect['Goods']):
            index = len(response) - len(effect['Goods']) + order
            if index < 0:
                assert len(effect['Goods']) == 6 and order == 0 and level['Level'] >= 51
                recovery = response[0]
                approved.append(level['ID'] * 10 + order + 1)
            else:
                recovery = response[index]
            row = dict(ID=level['ID'] * 10 + order + 1, LevelID=level['ID'], Order=order,
                       MaterialID=good['Cost'], ProductID=good['Craft'],
                       ServiceBasePrice=good['CraftPrice'], RecoveryPercent=recovery)
            goods.append(row)
            matrix.append(dict(level=level['Level'], levelID=level['ID'], **row,
                               PricePercent=effect['PricePct'], CutSeconds=effect['CutCdSec'],
                               Capacity=effect['PeopleNum'], UseSeconds=items[good['Craft']]['UseEffect']['Time'],
                               serviceSeconds=items[good['Craft']]['UseEffect']['Time'] - effect['CutCdSec'],
                               originalResponseIndex=index, localApprovedCorrection=index < 0))
    assert len(approved) == 150 and len(goods) == 1050
    book = load_workbook(ROOT / 'config/propHomeBuilding.xlsx', data_only=True)
    current_goods = {row['ID']: row for row in workbook_records(book, 'HomeBuildingGoods')}
    current_inn = next(row for row in workbook_records(book, 'HomeInnSetting') if row['ID'] == 60017)
    changes = []
    for row in goods:
        assert row['ID'] in current_goods
        for field, expected in row.items():
            actual = current_goods[row['ID']].get(field)
            if actual != expected:
                assert field == 'RecoveryPercent' and actual == -1 and row['ID'] in approved
                changes.append(dict(ID=row['ID'], RecoveryPercent=expected))
    book.close()
    setting = dict(current_inn, AutoTargetCount=global_row['AutoProductionQty'], AutoBatchSeconds=3,
                   FlightSeconds=0.5)
    heroes = {row['ID']: row for row in source('tbhero')}
    body_rows = []
    for identity in [125, 127, 129, 133, 138, 139, 143]:
        hero = heroes[identity]
        icon = hero['BodyIcon'].split('/')[-1]
        body_path = 'Assets/Data/Widgets/BattleEntry/Images/' + icon + '_body.png'
        assert (ROOT / 'client' / body_path).is_file(), body_path
        body_rows.append(dict(ID=identity, BodyIconPath=body_path))
    book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
    current_texts = workbook_records(book, 'CommonText')
    by_alias = {row['ID']: row for row in current_texts}
    by_number = {row['NumID']: row for row in current_texts}
    texts = []
    for offset, (alias, context) in enumerate(TEXTS.items(), 30515):
        number = by_alias[alias]['NumID'] if alias in by_alias else offset
        assert number not in by_number or by_number[number]['ID'] == alias, (number, alias)
        texts.append(dict(ID=alias, NumID=number, Context=context))
    book.close()
    sources = [ROOT / 'research/config-study/tables' / (name + '.json')
               for name in ['tbbuilding', 'tbbuildinglevel', 'tbitem', 'tbglobal', 'tbfeatureunlock', 'tbhero']]
    sources += [ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie' / (name + '.cs')
                for name in ['ConsumableProxy', 'UIConsumableShopView', 'BuildingHeroStateRest',
                             'BuildingHeroStateRestQueue', 'BuildingHeroStateGotoRest']]
    contract = dict(schemaVersion=1, scope='MW-064 configuration review input; not runtime acceptance',
                    sheets={'HomeBuildingGoods': changes, 'HomeInnSetting': [setting],
                            'BlacksmithHero': body_rows, 'CommonText': texts},
                    appendColumns={'HomeInnSetting': [['AutoTargetCount', 'int'], ['AutoBatchSeconds', 'float'],
                                                     ['FlightSeconds', 'float']],
                                   'BlacksmithHero': [['BodyIconPath', 'string']]},
                    files={'HomeBuildingGoods': 'propHomeBuilding.xlsx', 'HomeInnSetting': 'propHomeBuilding.xlsx',
                           'BlacksmithHero': 'propBlacksmith.xlsx', 'CommonText': 'propCommonText.xlsx'},
                    approvedDifferences=['2026-12-08 six-tier response mapping correction',
                                         '2026-12-08 automatic target=10, three-second one-for-one batches, no offline catch-up'],
                    levelCount=len(levels), goodsCount=len(goods), correctedGoodsIDs=approved,
                    goodsCountByLevel=Counter(len(row['Effect']['Goods']) for row in levels),
                    conditions=Counter(condition['Type']['name'] for row in levels
                                       for condition in row['BuildingUpCondition']),
                    zeroSecondServices=sum(row['serviceSeconds'] == 0 for row in matrix),
                    negativeSecondServices=sum(row['serviceSeconds'] < 0 for row in matrix),
                    sources=[dict(path=str(path.relative_to(ROOT)).replace('\\', '/'),
                                  sha256=hashlib.sha256(path.read_bytes()).hexdigest()) for path in sources])
    (HERE / 'contract.json').write_text(json.dumps(contract, ensure_ascii=False, indent=2), encoding='utf8')
    (HERE / 'level-goods-matrix.json').write_text(json.dumps(matrix, ensure_ascii=False), encoding='utf8')
    print(json.dumps(dict(levels=len(levels), goods=len(goods), changedGoods=len(changes),
                         correctedGoods=len(approved), zeroSeconds=contract['zeroSecondServices'],
                         negativeSeconds=contract['negativeSecondServices'])))


if __name__ == '__main__':
    collect()
