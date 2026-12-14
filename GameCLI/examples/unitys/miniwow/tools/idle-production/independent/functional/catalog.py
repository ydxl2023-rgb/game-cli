"""Independent raw-source, workbook, language and e2cs checks. No game or user data is opened."""
import csv
import hashlib
import json
from pathlib import Path

import openpyxl

root = Path(__file__).resolve().parents[4]
hashes = {}


def read(path):
    data = (root / path).read_bytes()
    hashes[path] = hashlib.sha256(data).hexdigest()
    return data


def source(name):
    return json.loads(read(f'research/config-study/tables/tb{name}.json'))


def exported(name):
    table = json.loads(read(f'client/Assets/Data/Jsons/Excels/{name}Config.bytes'))
    assert table['name'] == name[0].lower() + name[1:] + 'Config'
    return table['data']


def workbook(name):
    path = f'config/prop{name}.xlsx'
    read(path)
    return openpyxl.load_workbook(root / path, read_only=True, data_only=True)


def rows(sheet):
    values = iter(sheet.values)
    next(values)
    keys = next(values)
    next(values)
    return [dict(zip(keys, row)) for row in values if row[0] is not None]


def check():
    catalog = read('tools/development-tasks/idle-production-source-catalog.csv').decode('utf-8-sig')
    records = list(csv.DictReader(catalog.splitlines()))
    tiers = source('idleproduction')
    battles = {r['ID']: r for r in source('battle')}
    items = {r['Id']: r for r in source('item')}
    features = {r['ID']['value']: r for r in source('featureunlock')}
    labels = {r['ID']: r['SimpleChinese'] for r in source('language')}
    tasks = {r['TaskID']: r for r in source('task')}
    chapters = {r['ID']: r['TaskId'] for r in source('chaptertask')}
    settings, = source('global')
    rule, = features[1048]['UnlockNeedCondition']
    assert rule['Type']['name'] == 'ChapterTask' and rule['Value'] == 60212
    assert 60212 in chapters[2] and tasks[60212]['FinishConditionType']['name'] == 'ReceiveBuildingGold'
    assert tasks[60212]['FinishConditionValues']['Param1'] == 60018 and tasks[60212]['FinishValue'] == 1
    current_task = exported('Task')['60212']
    assert (current_task['SourceConditionType'], current_task['Param1'], current_task['FinishValue']) == (104, 60018, 1)
    assert (settings['IdleProductionMinTime'], settings['IdleProductionMaxTime']) == (10, 57600)
    assert items[70001]['Name'] == 'Res_Coin' and exported('HomeBuildingItem')['70001']['ID'] == 70001
    assert exported('VillageSetting')['1']['GoldID'] == 70001
    book = workbook('Village')
    expected = dict(ID=1048, RequiredTaskID=60212, MinSeconds=10, MaxSeconds=57600)
    assert rows(book['IdleSetting']) == [expected] and exported('IdleSetting') == {'1048': expected}
    formal = rows(book['IdleProduction'])
    generated = exported('IdleProduction')
    language = exported('Language')
    active = exported('BattleEntry')
    assert len(registered := {r['ID'] for r in tiers}) == len(records) == len(formal) == len(generated) == 90
    assert registered == set(map(int, generated))
    for order, (row, record, xlsx) in enumerate(zip(tiers, records, formal, strict=True), 1):
        stage = row['ID']
        reward, = row['Production']
        assert reward['Id'] == 70001 and stage in battles
        assert (int(record['sourceOrder']), int(record['battleId'])) == (order, stage)
        assert (battles[stage]['MainLevels'], battles[stage]['Sequence']) == (record['mainLevels'], int(record['battleSequence']))
        assert json.loads(record['originalProduction']) == [dict(Id=70001, Num=reward['Num'])]
        assert row['UpTxt'] == record['nextUpgradeText']
        raw = dict(ID=stage, SourceOrder=order, ItemID=70001, Hourly=reward['Num'], UpTxt=row['UpTxt'])
        xlsx['UpTxt'] = xlsx['UpTxt'] or ''
        runtime = generated[str(stage)].copy()
        if runtime['UpTxt']:
            runtime['UpTxt'] = language[runtime['UpTxt']]
        assert raw == xlsx == runtime, (stage, raw, xlsx, runtime)
    assert tiers[-1]['UpTxt'] == '' and all(row['UpTxt'] for row in tiers[:-1])
    texts = {r['ID']: r for r in rows(workbook('CommonText')['CommonText'])}
    common = exported('CommonText')
    for key, expected in dict(INFO=labels['Tax_Info'], TITLE=labels['Tax_Title'], WAN=labels['Res_wan'],
                              YI=labels['Res_yi'], UP='通关{0}产出提升', MAX='产出速度已达上限').items():
        xlsx = texts['TEXT_IDLE_' + key]
        value = language[common[str(xlsx['NumID'])]['Context']]
        assert expected == xlsx['Context'] == value, (key, value)
    return dict(original=len(registered), currentFixedIds=sorted(registered.intersection(map(int, active))),
                hourlyRange=[min(r['Hourly'] for r in formal), max(r['Hourly'] for r in formal)],
                textLinks=6, sha256=hashes)


if __name__ == '__main__':
    print(json.dumps(check(), indent=2))
