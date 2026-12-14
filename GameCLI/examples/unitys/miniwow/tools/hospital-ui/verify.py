"""Verify e2cs output, preserving raw gaps and the approved six-tier hospital and inn corrections."""
from pathlib import Path
import argparse
import hashlib
import json

ROOT = Path(__file__).resolve().parents[2]
DIRECTORY = Path(__file__).resolve().parent


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    manifest = json.loads((DIRECTORY/'configuration-source.json').read_text(encoding='utf-8'))
    source_directory = ROOT/'research/config-study/tables'
    original = [r for r in json.loads((source_directory/'tbbuildinglevel.json').read_text())
                if r['ID']//1000 in (60017,60018)]
    # Keep the raw negative-index evidence; both systems now have explicit, separate local approval.
    approved_inn_recovery = {row['ID']*10+1 for row in original
                             if row['ID']//1000 == 60017 and len(row['Effect']['Goods']) == 6}
    assert len(approved_inn_recovery) == 150
    approved_hospital_recovery = {row['ID']*10+1 for row in original
                                  if row['ID']//1000 == 60018 and len(row['Effect']['Goods']) == 6}
    assert len(approved_hospital_recovery) == 150
    approved_recovery = approved_inn_recovery | approved_hospital_recovery
    sanctuary = [row for row in json.loads((source_directory/'tbbuildinglevel.json').read_text())
                 if row['ID']//1000 == 60005]
    growth_buildings = {60002, 60003, 60016}
    growth_levels = [row for row in json.loads((source_directory/'tbbuildinglevel.json').read_text())
                     if row['ID']//1000 in growth_buildings]
    growth_features = {row['Feature']['value'] for row in json.loads(
        (source_directory/'tbbuilding.json').read_text()) if row['ID'] in growth_buildings}
    features = json.loads((source_directory/'tbfeatureunlock.json').read_text())
    areas = json.loads((source_directory/'tbbattlearea.json').read_text())
    explore_levels = json.loads((source_directory/'tbadventurerandomeventlevel.json').read_text())
    explore_items = {item['Id'] for area in areas for item in area['RewardPreview']}
    explore_items |= {row['UpgradeNeed']['Id'] for row in explore_levels}
    explore_items |= {item['Id'] for row in explore_levels for item in row['Reward']}
    item_sources = {row['Id']: row for row in json.loads((source_directory/'tbitem.json').read_text())}
    battle_reward_items = {70047}
    random_ids = {row['TypeEffect']['BattleId'] for row in json.loads((source_directory/'tbadventurerandomevent.json').read_bytes())}
    dungeon_items = {item['Id'] for row in json.loads((source_directory/'tbbattle.json').read_bytes())
                     if row['ID'] in random_ids for item in row['RewardPreview']
                     if item['Num'] > 0 and item_sources[item['Id']]['ItemType']['name'] == 'Material'} | {83009}
    permitted_additions = {
        'HomeBuilding': {60005} | growth_buildings,
        'HomeBuildingLevel': {row['ID'] for row in sanctuary + growth_levels},
        'HomeBuildingCost': {row['ID']*10+index for row in sanctuary + growth_levels
                             for index in range(1, len(row['BuildingUpCost'])+1)},
        'HomeBuildingCondition': {10411} | {row['ID']*10+index for row in sanctuary + growth_levels
                                          for index in range(1, len(row['BuildingUpCondition'])+1)}
            | {row['ID']['value']*10+index for row in features if row['ID']['value'] in growth_features
               for index in range(1, len(row['UnlockNeedCondition'])+1)},
        'HomeBuildingItem': explore_items | battle_reward_items | dungeon_items,
    }
    actual = {}
    for source in manifest['sources']:
        assert hashlib.sha256((ROOT/source['path']).read_bytes()).hexdigest() == source['sha256'], source['path']
    for sheet in manifest['sheets']:
        data = json.loads((args.output/'json'/f'{sheet["name"]}Config.bytes').read_text(encoding='utf-8-sig'))['data']
        historical_ids = {row[0] for row in sheet['rows']}
        assert {int(identity) for identity in data} == historical_ids | permitted_additions.get(sheet['name'], set()), sheet['name']
        for row in sheet['rows']:
            exported = data[str(row[0])]
            for column, value in zip(sheet['columns'], row):
                # Preserve the historical source manifest while comparing the current asset location.
                if isinstance(value, str):
                    value = value.replace('Assets/Data/Widgets/BattleEntry/', 'Assets/Data/Widgets/Battle/')
                if (sheet['name'] == 'HomeBuildingGoods' and column[0] == 'RecoveryPercent'
                        and row[0] in approved_recovery):
                    assert value in (-1, 5)
                    value = 5
                if sheet['name'] == 'HomeBuildingItem' and column[0] == 'Tier' and row[0] in explore_items:
                    value = item_sources[row[0]]['Tier']
                assert exported[column[0]] == value, (sheet['name'], row[0], column[0])
        actual[sheet['name']] = data
    level = actual['HomeBuildingLevel']
    items = actual['HomeBuildingItem']
    # MW-068 adds the original item quality to every existing item; no historical field is replaced.
    for identity, row in items.items():
        assert type(row['Quality']) is int and row['Quality'] == item_sources[int(identity)]['Quality']['value'], (
            'HomeBuildingItem', identity, 'Quality')
    for row in actual['HomeBuildingCost'].values():
        assert str(row['LevelID']) in level and str(row['ItemID']) in items
    for row in actual['HomeBuildingGoods'].values():
        assert str(row['LevelID']) in level and str(row['MaterialID']) in items and str(row['ProductID']) in items
    for row in level.values():
        assert row['ID'] == row['BuildingID']*1000+row['Level']
    assert len([row for row in level.values() if row['BuildingID'] in (60017, 60018)]) == len(original) == 400
    assert len(growth_levels) == 54
    assert len(level) == 400 + len(sanctuary) + len(growth_levels)
    response = json.loads((source_directory/'tbglobal.json').read_text())[0]['ResponseEffect']
    failures = []
    for row in original:
        goods = sorted((g for g in actual['HomeBuildingGoods'].values() if g['LevelID']==row['ID']),
                       key=lambda g:g['Order'])
        assert len(goods) == len(row['Effect']['Goods'])
        for index,(product,raw) in enumerate(zip(goods,row['Effect']['Goods'])):
            assert (product['MaterialID'],product['ProductID'],product['ServiceBasePrice']) == (
                raw['Cost'],raw['Craft'],raw['CraftPrice'])
            position = len(response)-len(goods)+index
            if position < 0:
                failures.append(product['ID'])
                assert product['RecoveryPercent'] == (5 if product['ID'] in approved_recovery else -1)
            else:
                assert product['RecoveryPercent']==response[position]
    assert sorted(failures) == sorted(r['goodsID'] for r in manifest['unresolved'])
    # Historical manifests keep raw -1 evidence; new provenance marks only the approved local resolution.
    for evidence in manifest['unresolved']:
        if evidence.get('resolved'):
            assert evidence['goodsID'] in approved_recovery
            assert evidence['responseIndex'] == -1 and evidence['recoveryPercent'] == 5
    inn = actual['HomeBuildingGoods']['600170011']
    assert inn['RecoveryPercent']==100 and inn['ServiceBasePrice']==17
    assert inn['MaterialID']==77011 and inn['ProductID']==77111
    assert actual['HomeBuildingCost']['600170011']['Amount']==280
    assert actual['HomeBuildingCondition']['10091']['Value']==60101
    first = actual['HomeBuildingGoods']['600180011']
    assert first['RecoveryPercent']==100 and first['ServiceBasePrice']==50
    assert items['77101']['UseSeconds']-level['60018001']['CutSeconds']==4
    assert actual['HomeBuildingCost']['600180011']['Amount']==280
    feature = actual['HomeBuildingCondition']['10101']
    assert (feature['OwnerKind'],feature['OwnerID'],feature['Type'],feature['Value'])==(1,1010,6,60004)
    common = json.loads((args.output/'json/CommonTextConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    languages = json.loads((args.output/'json/LanguageConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    for id,alias,text in manifest['languages']:
        assert str(id) in common, alias
        assert languages[common[str(id)]['Context']] == text, alias
    for identity in battle_reward_items:
        row = items[str(identity)]
        source = item_sources[identity]
        assert row['ID'] == source['Id'] and row['IconSource'] == source['Icon']
        assert row['IconPath'] == 'Assets/Data/Widgets/Common/Icons/' + source['Icon'].rsplit('/', 1)[1] + '.png'
        assert row['SmallIconPath'] == 'Assets/Data/Widgets/Common/Icons/' + source['SmallIcon'].rsplit('/', 1)[1] + '.png'
        assert row['QualityFramePath'] == 'Assets/Data/Widgets/Common/Icons/common_bg_24.png'
        assert source['Quality']['value'] == 3 and row['Tier'] == source['Tier'] == 0
        assert row['UseSeconds'] == row['SourceGuideID'] == row['SourceTextID'] == 0
        for field, original_field in [('NameTextID', 'Name'), ('DescriptionTextID', 'Desc')]:
            assert languages[str(common[str(row[field])]['Context'])] == source[original_field]
    report = dict(exportStatus='passed',scope='configuration-only',
                  tables={name:len(rows) for name,rows in actual.items()},
                  firstLevel=dict(repairGold=280,serviceGold=50,useSeconds=4,recoveryPercent=100),
                  originalNegativeIndexGoods=len(failures),
                  approvedInnRecoveryCorrections=len(approved_inn_recovery),
                  approvedHospitalRecoveryCorrections=len(approved_hospital_recovery),
                  growthExtensionRows=len(growth_levels),
                  growthExtensionFieldValidator='tools/building-system/configuration/verify_export.py',
                  originalBattleRewardItemIDs=sorted(battle_reward_items),
                  originalItemQualityRows=len(items),
                  unresolvedOriginalGoods=len(failures)-len(approved_recovery),
                  limitation='Original six-tier negative-index evidence retained; hospital uses the '
                             '2026-12-09 approved mapping, inn the 2026-12-08 mapping. '
                             'Configuration validation is not runtime acceptance.')
    (DIRECTORY/'configuration-validation.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(report,ensure_ascii=False))


if __name__ == '__main__':
    main()
