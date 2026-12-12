"""Verify hospital source Excel, exported rows and original configuration with approved local differences."""
import argparse
from collections import Counter
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import struct
import xml.etree.ElementTree as ET
import zipfile

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[3]
BUILDING_ID = 60018
TEXTS = {
    'TEXT_HOSPITAL_AUTO_ON': '自动生产：开启',
    'TEXT_HOSPITAL_AUTO_OFF': '自动生产：关闭',
    'TEXT_HOSPITAL_WAIT_FULL': '里面的人快点啊！疼死啦！',
    'TEXT_HOSPITAL_WAIT_MEDICINE': '该补货了！',
    'TEXT_HOSPITAL_WAIT_GOLD': '我破产了，打钱！',
    'TEXT_HOSPITAL_WAIT_BUSY': '当前无法治疗',
    'TEXT_HOSPITAL_WAIT_LOCKED': '我需要进医院治疗一下！',
    'TEXT_HOSPITAL_PRODUCTION_REJECTED': '原料不足或配方尚未开放',
    'TEXT_HOSPITAL_WAIT_HERO': '{0}：{1}',
    'TEXT_HOSPITAL_ITEM_COUNT': '拥有数量：{0}',
}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def original(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def exported(directory, name):
    data = json.loads((directory / (name + 'Config.bytes')).read_text(encoding='utf-8-sig'))
    assert data['name'] == name[0].lower() + name[1:] + 'Config', name
    return data['data']


def common_text(texts, languages, identity):
    """Follow the actual CommonText.Get contract, including nonlocalized placeholder-only formats."""
    context = texts[str(identity)]['Context']
    try:
        language_id = int(context)
    except ValueError:
        return context
    return languages[str(language_id)]


def workbook_rows(book, name):
    cells = list(book[name].iter_rows())
    fields = [cell.value for cell in cells[1]]
    types = [cell.value for cell in cells[2]]
    records = []
    for row in cells[3:]:
        if not row or row[0].value is None:
            continue
        record = {}
        for field, kind, cell in zip(fields, types, row):
            if field is None:
                continue
            value = cell.value
            assert not isinstance(value, str) or not value.startswith('='), (name, row[0].value, field)
            if kind == 'List<int>':
                if value is None:
                    value = []
                else:
                    raw = str(value).strip()
                    assert re.fullmatch(r'\{\s*(?:[+-]?\d+(?:\s*,\s*[+-]?\d+)*)?\s*\}', raw), (
                        'invalid source integer list', name, row[0].value, field, value)
                    content = raw[1:-1].strip()
                    value = [int(item.strip()) for item in content.split(',')] if content else []
            elif value is None:
                if kind == 'string':
                    value = '' if cell.data_type == 'inlineStr' else None
                else:
                    value = 0
            record[field] = value
        records.append(record)
    keys = [row['ID'] for row in records]
    assert len(keys) == len(set(keys)), ('duplicate source IDs', name)
    return records


def workbook_export_equal(rows, data, name):
    normalized = []
    for row in rows:
        actual = data[str(row['ID'])]
        for field, value in row.items():
            if value is None and actual[field] == '':
                normalized.append(dict(table=name, id=row['ID'], field=field, source=None, exported='',
                    mechanism='Existing e2cs expands an absent interior string cell when later fields are populated'))
                continue
            assert actual[field] == value, ('source/export mismatch', name, row['ID'], field, value, actual[field])
    return normalized


def f32(value):
    return struct.unpack('f', struct.pack('f', value))[0]


def original_price(base, percent):
    """Reproduce the float input and nearest-even integer behavior of the original Mathf.RoundToInt call."""
    return round(f32(f32(base) * f32(1 + f32(f32(percent) / f32(100)))))


def dimension_notes(path):
    """Report stale streaming-reader dimensions without rewriting source workbook XML."""
    notes = []
    ns = {'s': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
    with zipfile.ZipFile(path) as archive:
        for name in archive.namelist():
            if not name.startswith('xl/worksheets/sheet') or not name.endswith('.xml'):
                continue
            root = ET.fromstring(archive.read(name))
            dimension = root.find('s:dimension', ns)
            rows = root.findall('s:sheetData/s:row', ns)
            if dimension is None or not rows:
                continue
            declared = dimension.attrib['ref']
            actual_last = max(int(row.attrib['r']) for row in rows)
            declared_last = int(''.join(char for char in declared.split(':')[-1] if char.isdigit()))
            if declared_last < actual_last:
                notes.append(dict(part=name, declared=declared, actualLastRow=actual_last,
                                  consequence='streaming dimension-limited readers can omit real appended rows'))
    return notes


def verify(directory):
    raw_levels = [row for row in original('tbbuildinglevel') if row['ID'] // 1000 == BUILDING_ID]
    assert len(raw_levels) == 200 and {row['Level'] for row in raw_levels} == set(range(1, 201))
    raw_items = {row['Id']: row for row in original('tbitem')}
    raw_building = next(row for row in original('tbbuilding') if row['ID'] == BUILDING_ID)
    feature_id = raw_building['Feature']['value']
    feature = next(row for row in original('tbfeatureunlock') if row['ID']['value'] == feature_id)
    global_row = original('tbglobal')[0]
    response = global_row['ResponseEffect']
    assert response == [5, 15, 50, 80, 100]
    names = ['HomeBuilding', 'HomeBuildingLevel', 'HomeBuildingCost', 'HomeBuildingCondition',
             'HomeBuildingGoods', 'HomeBuildingItem', 'HomeHospitalSetting']
    data = {name: exported(directory, name) for name in names}
    book_path = ROOT / 'config/propHomeBuilding.xlsx'
    # The current CLI may retain a stale <dimension>; the ordinary typed reader inspects every actual cell.
    book = load_workbook(book_path, data_only=False, read_only=False)
    try:
        source = {name: workbook_rows(book, name) for name in names}
    finally:
        book.close()

    level_ids = {row['ID'] for row in raw_levels}
    item_ids = {70001}
    item_ids.update(good[field] for row in raw_levels for good in row['Effect']['Goods']
                    for field in ('Craft', 'Cost'))
    target_rows = {
        'HomeBuilding': [row for row in source['HomeBuilding'] if row['ID'] == BUILDING_ID],
        'HomeBuildingLevel': [row for row in source['HomeBuildingLevel'] if row['BuildingID'] == BUILDING_ID],
        'HomeBuildingCost': [row for row in source['HomeBuildingCost'] if row['LevelID'] in level_ids],
        'HomeBuildingCondition': [row for row in source['HomeBuildingCondition']
                                  if (row['OwnerKind'] == 1 and row['OwnerID'] == feature_id)
                                  or (row['OwnerKind'] == 2 and row['OwnerID'] in level_ids)],
        'HomeBuildingGoods': [row for row in source['HomeBuildingGoods'] if row['LevelID'] in level_ids],
        'HomeBuildingItem': [row for row in source['HomeBuildingItem'] if row['ID'] in item_ids],
        'HomeHospitalSetting': [row for row in source['HomeHospitalSetting'] if row['ID'] == BUILDING_ID],
    }
    empty_string_normalizations = []
    for name, rows in target_rows.items():
        empty_string_normalizations.extend(workbook_export_equal(rows, data[name], name))
    assert {row['ID'] for row in target_rows['HomeBuildingLevel']} == level_ids
    assert {int(key) for key, row in data['HomeBuildingLevel'].items()
            if row['BuildingID'] == BUILDING_ID} == level_ids
    assert len(target_rows['HomeBuilding']) == len(target_rows['HomeHospitalSetting']) == 1
    building = data['HomeBuilding'][str(BUILDING_ID)]
    assert (building['FeatureID'], building['InitialModel'], building['EntryGuideID'], building['ConversationID']) == (
        feature_id, raw_building['InitialModelPath'], raw_building['JumpType'], global_row['HospitalGuideConversation'])

    expected_costs = set()
    expected_conditions = set()
    expected_goods = set()
    corrected = 0
    zeros = 0
    prices = []
    representatives = []
    counts_by_goods = Counter()
    for raw in raw_levels:
        level_id = raw['ID']
        effect = raw['Effect']
        assert effect['$type'] == 'Zombie.Table.building.CostEffect'
        level = data['HomeBuildingLevel'][str(level_id)]
        expected = {
            'ID': level_id, 'BuildingID': BUILDING_ID, 'Level': raw['Level'], 'Power': raw['BuildingPower'],
            'Model': raw['ModelPath'], 'BuildSeconds': raw['BuildingUpNeedTime'],
            'PricePercent': effect['PricePct'], 'CutSeconds': effect['CutCdSec'],
            'Capacity': effect['PeopleNum'], 'JumpGuideID': raw['JumpType'],
            'ReviveSeconds': 0, 'ReviveHealthPercent': 0,
            'NormalFormula': [], 'PopupDelayMilliseconds': raw['PopupInterfaceDelayTime'],
        }
        assert level == expected, ('original level mismatch', level_id)
        assert level['BuildSeconds'] == 0 and level['Capacity'] == 3
        for order, cost in enumerate(raw['BuildingUpCost'], 1):
            identity = level_id * 10 + order
            expected_costs.add(identity)
            assert data['HomeBuildingCost'][str(identity)] == dict(
                ID=identity, LevelID=level_id, ItemID=cost['Id'], Amount=cost['Num'])
        for order, condition in enumerate(raw['BuildingUpCondition'], 1):
            identity = level_id * 10 + order
            expected_conditions.add(identity)
            current = data['HomeBuildingCondition'][str(identity)]
            assert (current['ID'], current['OwnerKind'], current['OwnerID'], current['Type'], current['Value']) == (
                identity, 2, level_id, condition['Type']['value'], condition['Value'])
        goods = sorted((row for row in data['HomeBuildingGoods'].values() if row['LevelID'] == level_id),
                       key=lambda row: row['Order'])
        assert len(goods) == len(effect['Goods'])
        counts_by_goods[len(goods)] += 1
        level_outputs = []
        for order, (good, raw_good) in enumerate(zip(goods, effect['Goods'])):
            identity = level_id * 10 + order + 1
            expected_goods.add(identity)
            index = len(response) - len(goods) + order
            if index < 0:
                assert len(goods) == 6 and order == 0 and raw['Level'] >= 51
                recovery = 5
                corrected += 1
            else:
                recovery = response[index]
            assert good == dict(ID=identity, LevelID=level_id, Order=order, MaterialID=raw_good['Cost'],
                                ProductID=raw_good['Craft'], ServiceBasePrice=raw_good['CraftPrice'],
                                RecoveryPercent=recovery)
            raw_item = raw_items[good['ProductID']]
            assert raw_item['UseEffect']['$type'] == 'Zombie.Table.item.AddHeroHp'
            item = data['HomeBuildingItem'][str(good['ProductID'])]
            assert item['UseSeconds'] == raw_item['UseEffect']['Time']
            seconds = item['UseSeconds'] - level['CutSeconds']
            assert seconds >= 0
            zeros += seconds == 0
            price = original_price(good['ServiceBasePrice'], level['PricePercent'])
            assert price > 0
            prices.append(price)
            level_outputs.append(dict(productId=good['ProductID'], basePrice=good['ServiceBasePrice'],
                                      finalPrice=price, seconds=seconds, recoveryPercent=recovery,
                                      originalResponseIndex=index, approvedCorrection=index < 0))
        if raw['Level'] in (1, 2, 11, 21, 31, 41, 51, 200):
            representatives.append(dict(level=raw['Level'], capacity=level['Capacity'],
                                        pricePercent=level['PricePercent'], cutSeconds=level['CutSeconds'],
                                        goods=level_outputs))
    for order, condition in enumerate(feature['UnlockNeedCondition'], 1):
        identity = feature_id * 10 + order
        expected_conditions.add(identity)
        current = data['HomeBuildingCondition'][str(identity)]
        assert (current['ID'], current['OwnerKind'], current['OwnerID'], current['Type'], current['Value']) == (
            identity, 1, feature_id, condition['Type']['value'], condition['Value'])
    for name, expected in [('HomeBuildingCost', expected_costs), ('HomeBuildingCondition', expected_conditions),
                           ('HomeBuildingGoods', expected_goods)]:
        assert {row['ID'] for row in target_rows[name]} == expected, ('source coverage', name)
        if name == 'HomeBuildingCondition':
            actual = {row['ID'] for row in data[name].values()
                      if (row['OwnerKind'] == 1 and row['OwnerID'] == feature_id)
                      or (row['OwnerKind'] == 2 and row['OwnerID'] in level_ids)}
        else:
            actual = {row['ID'] for row in data[name].values() if row['LevelID'] in level_ids}
        assert actual == expected, ('exported coverage', name)
    assert (len(expected_goods), corrected, zeros) == (1050, 150, 150)
    assert counts_by_goods == {1: 10, 2: 10, 3: 10, 4: 10, 5: 10, 6: 150}
    assert data['HomeBuildingGoods']['600180021']['ServiceBasePrice'] == 50
    assert original_price(50, data['HomeBuildingLevel']['60018002']['PricePercent']) == 52
    assert data['HomeBuildingCondition']['600180111']['Value'] == 61428

    missing = set()
    resources = []
    texts = exported(directory, 'CommonText')
    languages = exported(directory, 'Language')
    for identity in sorted(item_ids):
        item = data['HomeBuildingItem'][str(identity)]
        raw = raw_items[identity]
        if 77001 <= identity <= 77006:
            jump = raw['Jump'][0]
            assert len(raw['Jump']) == 1 and item['SourceGuideID'] == jump['Id'] == 1022001
            assert common_text(texts, languages, item['SourceTextID']) == jump['Desc'] == '商人'
            assert item['Tier'] == raw['Tier']
            frame = f"Assets/Data/Widgets/Common/Icons/common_bg_{21 + raw['Quality']['value']}.png"
            assert item['QualityFramePath'] == frame and (ROOT / 'client' / frame).is_file()
        assert item['IconSource'] == raw['Icon']
        assert item['UseSeconds'] == raw['UseEffect'].get('Time', 0)
        assert item['NameTextID'] == 100000 + identity * 2
        assert item['DescriptionTextID'] == 100001 + identity * 2
        for field in ('NameTextID', 'DescriptionTextID'):
            assert common_text(texts, languages, item[field])
        expected_icon = 'Assets/Data/Widgets/Common/Icons/' + raw['Icon'].split('/')[-1] + '.png'
        assert item['IconPath'] == expected_icon
        path = ROOT / 'client' / item['IconPath']
        raw_path = ROOT / 'extracted-resources/fairygui/CommonIcon' / (raw['Icon'].split('/')[-1] + '.png')
        assert raw_path.is_file(), ('missing original icon input', raw_path)
        if not path.is_file() or not Path(str(path) + '.meta').is_file():
            missing.add(item['IconPath'])
        else:
            assert sha(path) == sha(raw_path), ('original icon bytes mismatch', identity)
            meta_path = Path(str(path) + '.meta')
            meta = meta_path.read_text(encoding='utf8')
            assert re.search(r'^  textureType: 8\s*$', meta, re.MULTILINE), ('icon must import as Sprite', identity)
            assert re.search(r'^  spriteMode: 1\s*$', meta, re.MULTILINE), ('icon must import as Single', identity)
            resources.append(dict(path=item['IconPath'], sha256=sha(path),
                                  sourcePath=str(raw_path.relative_to(ROOT)), sourceSha256=sha(raw_path),
                                  metaSha256=sha(meta_path), spriteImportDeclared='Single Sprite',
                                  nativeSpriteLoadRequiresSeparateVerification=True))
    setting = data['HomeHospitalSetting'][str(BUILDING_ID)]
    assert setting == dict(ID=BUILDING_ID, CraftSeconds=3, FlightSeconds=.5,
                           AutoTargetCount=10, AutoBatchSeconds=3)
    assert setting['AutoTargetCount'] == global_row['AutoProductionQty']

    text_path = ROOT / 'config/propCommonText.xlsx'
    text_book = load_workbook(text_path, data_only=False, read_only=False)
    try:
        common_source = workbook_rows(text_book, 'CommonText')
    finally:
        text_book.close()
    by_alias = {row['ID']: row for row in common_source}
    numbers = [row['NumID'] for row in common_source]
    assert len(numbers) == len(set(numbers)), 'duplicate CommonText numeric IDs'
    checked_texts = []
    for alias, expected in TEXTS.items():
        row = by_alias[alias]
        assert row['Context'] == expected
        exported_row = texts[str(row['NumID'])]
        assert common_text(texts, languages, row['NumID']) == expected, ('language mismatch', alias)
        checked_texts.append(dict(alias=alias, numId=row['NumID'],
                                  localized=exported_row['Context'] != expected))
    for key, raw_text in [('NameTextID', raw_building['Name']), ('NpcNameTextID', raw_building['NPCName'])]:
        assert common_text(texts, languages, building[key]) == raw_text

    paths = [book_path, text_path]
    paths.extend(ROOT / 'research/config-study/tables' / (name + '.json') for name in (
        'tbbuilding', 'tbbuildinglevel', 'tbfeatureunlock', 'tbglobal', 'tbitem'))
    paths.extend(directory / (name + 'Config.bytes') for name in names + ['CommonText', 'Language'])
    return dict(
        status='pending_assets' if missing else 'passed', dataStatus='passed',
        resourceStatus='pending' if missing else 'passed', missingAssets=sorted(missing),
        checkedUtc=datetime.now(timezone.utc).isoformat(),
        scope='Source Excel, complete original hospital configuration and installed resource references; '
              'computed price expectations are not runtime service or independent acceptance.',
        hospitalLevels=200, hospitalGoods=1050, costs=len(expected_costs), conditions=len(expected_conditions),
        itemDefinitions=len(item_ids), approvedSixTierCorrections=corrected, zeroSecondServices=zeros,
        levelsByGoodsCount=dict(sorted(counts_by_goods.items())),
        finalPriceRange=[min(prices), max(prices)],
        priceAlgorithm='Python stepwise float32 preview of original Mathf expression; not Native Mono precision',
        exactPriceVerification='Compare original table inputs and Mathf.RoundToInt in the actual Unity runtime; '
                               'seven half-value previews differ from Native Mono and are documented in MECHANISMS.md.',
        automaticTarget=setting['AutoTargetCount'], automaticBatchSeconds=setting['AutoBatchSeconds'],
        localizedTexts=checked_texts, representativeExpectations=representatives,
        sourceWorkbookDimensionNotes=dimension_notes(book_path) + dimension_notes(text_path),
        emptyStringExportNormalizations=empty_string_normalizations,
        resources=resources,
        inputs=[dict(path=str(path.resolve()), sha256=sha(path)) for path in paths],
    )


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, help='e2cs output root containing json; omit for installed bytes')
    parser.add_argument('--report', type=Path, help='Optional caller-owned retained report path')
    args = parser.parse_args()
    directory = args.output / 'json' if args.output else ROOT / 'client/Assets/Data/Jsons/Excels'
    try:
        result = verify(directory)
    except Exception as error:
        result = dict(status='failed', error=repr(error),
                      checkedUtc=datetime.now(timezone.utc).isoformat(), directory=str(directory.resolve()))
        if args.report:
            args.report.parent.mkdir(parents=True, exist_ok=True)
            args.report.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
        print(json.dumps(result, ensure_ascii=False))
        raise
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(result, ensure_ascii=False))
    if result['status'] != 'passed':
        raise SystemExit(1)


if __name__ == '__main__':
    main()
