"""Check every inn level/goods row against original data and approved local differences."""
import argparse
import json
from pathlib import Path

from openpyxl import load_workbook

from collect_contract import ROOT, HERE, TEXTS, source, workbook_records


def read_table(directory, name):
    return json.loads((directory / (name + 'Config.bytes')).read_text(encoding='utf-8-sig'))['data']


def verify(directory):
    missing_assets = set()
    level_data = read_table(directory, 'HomeBuildingLevel')
    goods_data = read_table(directory, 'HomeBuildingGoods')
    item_data = read_table(directory, 'HomeBuildingItem')
    cost_data = read_table(directory, 'HomeBuildingCost')
    condition_data = read_table(directory, 'HomeBuildingCondition')
    settings = read_table(directory, 'HomeInnSetting')['60017']
    source_levels = [row for row in source('tbbuildinglevel') if row['ID'] // 1000 == 60017]
    response = source('tbglobal')[0]['ResponseEffect']
    source_items = {row['Id']: row for row in source('tbitem')}
    assert len(source_levels) == 200
    assert len([row for row in level_data.values() if row['BuildingID'] == 60017]) == 200
    inspected_goods = 0
    corrected_goods = 0
    zero_seconds = 0
    for original in source_levels:
        effect = original['Effect']
        level = level_data[str(original['ID'])]
        assert (level['BuildingID'], level['Level'], level['PricePercent'], level['CutSeconds'], level['Capacity']) == (
            60017, original['Level'], effect['PricePct'], effect['CutCdSec'], effect['PeopleNum'])
        assert (level['Power'], level['Model'], level['BuildSeconds'], level['JumpGuideID']) == (
            original['BuildingPower'], original['ModelPath'], original['BuildingUpNeedTime'], original['JumpType'])
        for order, cost in enumerate(original['BuildingUpCost'], 1):
            row = cost_data[str(original['ID'] * 10 + order)]
            assert (row['LevelID'], row['ItemID'], row['Amount']) == (original['ID'], cost['Id'], cost['Num'])
        for order, condition in enumerate(original['BuildingUpCondition'], 1):
            row = condition_data[str(original['ID'] * 10 + order)]
            assert (row['OwnerKind'], row['OwnerID'], row['Type'], row['Value']) == (
                2, original['ID'], condition['Type']['value'], condition['Value'])
        entries = sorted((row for row in goods_data.values() if row['LevelID'] == original['ID']),
                         key=lambda row: row['Order'])
        assert len(entries) == len(effect['Goods'])
        for order, (good, raw) in enumerate(zip(entries, effect['Goods'])):
            assert (good['ID'], good['Order'], good['MaterialID'], good['ProductID'], good['ServiceBasePrice']) == (
                original['ID'] * 10 + order + 1, order, raw['Cost'], raw['Craft'], raw['CraftPrice'])
            index = len(response) - len(entries) + order
            if index < 0:
                assert len(entries) == 6 and order == 0 and original['Level'] >= 51
                expected = 5
                corrected_goods += 1
            else:
                expected = response[index]
            assert good['RecoveryPercent'] == expected, good
            item = item_data[str(good['ProductID'])]
            assert item['UseSeconds'] == source_items[good['ProductID']]['UseEffect']['Time']
            seconds = item['UseSeconds'] - level['CutSeconds']
            assert seconds >= 0
            zero_seconds += seconds == 0
            for identity in [good['MaterialID'], good['ProductID']]:
                display = item_data[str(identity)]
                assert display['IconSource'] == source_items[identity]['Icon']
                if not (ROOT / 'client' / display['IconPath']).is_file():
                    missing_assets.add(display['IconPath'])
            inspected_goods += 1
    assert (inspected_goods, corrected_goods, zero_seconds) == (1050, 150, 150)
    assert (settings['MaterialCount'], settings['OutputCount'], settings['InitialEnergyPercent'],
            settings['CraftSeconds'], settings['AutoTargetCount'], settings['AutoBatchSeconds'],
            settings['FlightSeconds']) == (1, 1, 0, 3, 10, 3, 0.5)
    assert settings['AutoTargetCount'] == source('tbglobal')[0]['AutoProductionQty']
    heroes = read_table(directory, 'BlacksmithHero')
    original_heroes = {row['ID']: row for row in source('tbhero')}
    for identity in [125, 127, 129, 133, 138, 139, 143]:
        expected = 'Assets/Data/Widgets/BattleEntry/Images/' + original_heroes[identity]['BodyIcon'].split('/')[-1] + '_body.png'
        assert heroes[str(identity)]['BodyIconPath'] == expected
        if not (ROOT / 'client' / expected).is_file():
            missing_assets.add(expected)
    texts = read_table(directory, 'CommonText')
    language = read_table(directory, 'Language')
    book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
    source_texts = {row['ID']: row for row in workbook_records(book, 'CommonText')}
    book.close()
    for alias, expected in TEXTS.items():
        original = source_texts[alias]
        assert original['Context'] == expected
        context = str(texts[str(original['NumID'])]['Context'])
        assert language[context] == expected
    return dict(status='pending_assets' if missing_assets else 'passed',
                dataStatus='passed', resourceStatus='pending' if missing_assets else 'passed',
                missingAssets=sorted(missing_assets),
                scope='configuration and installed resource references only; not service/runtime acceptance',
                innLevels=200, innGoods=inspected_goods, approvedSixTierCorrections=corrected_goods,
                zeroSecondServices=zero_seconds, existingHeroBodyIcons=7, localizedTextCount=len(TEXTS),
                automaticTarget=settings['AutoTargetCount'], automaticBatchSeconds=settings['AutoBatchSeconds'])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path)
    args = parser.parse_args()
    directory = args.output / 'json' if args.output else ROOT / 'client/Assets/Data/Jsons/Excels'
    result = verify(directory)
    (HERE / 'export-validation.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(result))
    if result['status'] != 'passed':
        raise SystemExit(1)


if __name__ == '__main__':
    main()
