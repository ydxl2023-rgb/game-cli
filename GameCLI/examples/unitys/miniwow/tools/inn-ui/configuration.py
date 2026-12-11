"""Append original inn rows to the shared building configuration before spreadsheet export."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[2]
INN_EXTRA_TEXTS = {
    'TEXT_INN_AUTO_ON': '自动生产：已开启',
    'TEXT_INN_AUTO_OFF': '自动生产：已关闭',
    'TEXT_INN_SERVICE_WAIT': '{0}正在等候用餐',
    'TEXT_INN_SERVICE_TO_REST': '{0}正在前往旅店',
    'TEXT_INN_SERVICE_DINING': '{0}用餐中，剩余{1:0.0}秒',
    'TEXT_INN_SERVICE_LEAVING': '{0}已完成用餐',
    'TEXT_INN_HERO_STATUS': '{0} · 行动力 {1}/{2} · 本人金币 {3}',
    'TEXT_INN_COLLECT': '领取旅店收入',
    'TEXT_INN_CANCEL': '取消等候',
    'TEXT_INN_POWER_GAIN': '行动力 +{0}',
    'TEXT_INN_WAIT_CAPACITY': '吃完快出来啊！要饿死了！',
    'TEXT_INN_WAIT_STOCK': '该补货了！',
    'TEXT_INN_WAIT_GOLD': '我破产了，打钱！',
    'TEXT_INN_WAIT_OPEN': '旅馆快开门吧！',
    'TEXT_INN_REVENUE': '旅店收入 {0}',
    'TEXT_INN_SERVICE_FINISHED': '{0}已恢复行动力',
}


def area_condition_contract():
    """Read the reviewed display-only contract and verify its names against the original area table."""
    contract = json.loads((ROOT/'tools/inn-system/condition-description/contract.json').read_text(encoding='utf8'))
    areas = {row['ID']: row for row in json.loads(
        (ROOT/'research/config-study/tables/tbbattlearea.json').read_text(encoding='utf8'))}
    assert len(contract['sourceReferences']) == 15
    for reference in contract['sourceReferences']:
        assert reference['originalAreaName'] == areas[reference['areaID']]['Name']
        assert reference['description'] == '到达' + areas[reference['areaID']]['Name']

    return contract


def extend(sheets, languages, unresolved):
    def read(name):
        return json.loads((ROOT/'research/config-study/tables'/f'{name}.json').read_text(encoding='utf8'))
    sheets.append(dict(name='HomeInnSetting',columns=[['ID','int','旅店建筑ID'],
        ['MaterialCount','int','本地每批原料数量'],['OutputCount','int','本地每批成品数量'],
        ['InitialEnergyPercent','int','本地旧存档初次接入行动力'],['CraftSeconds','float','原作制作表现秒数'],
        ['AutoTargetCount','int','原自动生产库存目标'],['AutoBatchSeconds','float','本地批准自动生产批次间隔'],
        ['FlightSeconds','float','原作原材料飞行秒数']],
        rows=[[60017,1,1,0,3,read('tbglobal')[0]['AutoProductionQty'],3,0.5]]))
    tables={s['name']:s['rows'] for s in sheets}
    descriptions = area_condition_contract()
    condition_columns = next(sheet['columns'] for sheet in sheets if sheet['name'] == 'HomeBuildingCondition')
    if not any(column[0] == 'DescriptionTextID' for column in condition_columns):
        condition_columns.append(['DescriptionTextID', 'int', '本地化条件完整说明，仅展示不参与地区解锁'])
        for row in tables['HomeBuildingCondition']:
            row.append(0)
    description_index = next(index for index, column in enumerate(condition_columns)
                             if column[0] == 'DescriptionTextID')
    description_ids = {row['ID']: row['DescriptionTextID']
                       for row in descriptions['sheets']['HomeBuildingCondition']}
    description_references = {row['conditionID']: row for row in descriptions['sourceReferences']}
    b=next(r for r in read('tbbuilding') if r['ID']==60017)
    feature=next(r for r in read('tbfeatureunlock') if r['ID']==b['Feature'])
    levels=[r for r in read('tbbuildinglevel') if r['ID']//1000==60017]
    response=read('tbglobal')[0]['ResponseEffect']
    tables['HomeBuilding'].append([60017,feature['ID']['value'],30501,30225,b['InitialModelPath'],b['JumpType'],read('tbglobal')[0]['HotelGuideConversation']])
    item_ids=set()
    for r in levels:
        e=r['Effect']
        tables['HomeBuildingLevel'].append([r['ID'],60017,r['Level'],r['BuildingPower'],r['ModelPath'],r['BuildingUpNeedTime'],e['PricePct'],e['CutCdSec'],e['PeopleNum'],r['JumpType']])
        for i,c in enumerate(r['BuildingUpCost'],1):
            tables['HomeBuildingCost'].append([r['ID']*10+i,r['ID'],c['Id'],c['Num']]); item_ids.add(c['Id'])
        for i,c in enumerate(r['BuildingUpCondition'],1):
            key = r['ID']*10+i
            if key in description_references:
                assert c['Type']['value'] == 1 and c['Value'] == description_references[key]['areaID']
            row = [key, 2, r['ID'], c['Type']['value'], c['Value']]
            row.extend([0] * (len(condition_columns) - len(row)))
            row[description_index] = description_ids.get(key, 0)
            tables['HomeBuildingCondition'].append(row)
        for i,g in enumerate(e['Goods']):
            index=len(response)-len(e['Goods'])+i
            # This is the user-approved local oldest-tier correction, not the original algorithm.
            corrected = index < 0 and len(e['Goods']) == 6 and i == 0 and r['Level'] >= 51
            recovery = response[index] if index >= 0 else response[0] if corrected else -1
            tables['HomeBuildingGoods'].append([r['ID']*10+i+1,r['ID'],i,g['Cost'],g['Craft'],g['CraftPrice'],recovery])
            item_ids.update([g['Cost'],g['Craft']])
            if index < 0:
                # Retain original negative-index provenance in the historical collection.
                evidence = dict(goodsID=r['ID']*10+i+1,levelID=r['ID'],responseIndex=index,
                                reason='Original response index outside recovered table')
                if corrected:
                    evidence.update(resolved=True, recoveryPercent=recovery,
                                    resolution='2026-12-08 user-approved local six-food mapping 5/5/15/50/80/100')
                unresolved.append(evidence)
    for i,c in enumerate(feature['UnlockNeedCondition'],1):
        row = [feature['ID']['value']*10+i, 1, feature['ID']['value'], c['Type']['value'], c['Value']]
        row.extend([0] * (len(condition_columns) - len(row)))
        tables['HomeBuildingCondition'].append(row)
    existing={r[0] for r in tables['HomeBuildingItem']}
    for item in read('tbitem'):
        id=item['Id']
        if id not in item_ids or id in existing: continue
        tables['HomeBuildingItem'].append([id,100000+id*2,100001+id*2,item['Icon'],'Assets/Data/Widgets/Common/Icons/'+item['Icon'].split('/')[-1]+'.png',item['UseEffect'].get('Time',0)])
        languages.extend([[100000+id*2,f'TEXT_BUILDING_ITEM_{id}',item['Name']],[100001+id*2,f'TEXT_BUILDING_ITEM_DESC_{id}',item['Desc']]])
    languages.extend([
        [30501,'TEXT_INN_NAME','旅店'],[30502,'TEXT_INN_LEVEL','{0}级 旅店'],
        [30503,'TEXT_INN_DETAIL','恢复行动力 {0}% · 用餐 {1}秒 · 英雄支付 {2}金币'],
        [30504,'TEXT_INN_REPAIR','修复旅店：{0}金币'],[30505,'TEXT_INN_LOCKED','完成并领取医院修复任务后开放旅店'],
        [30506,'TEXT_INN_NO_MATERIAL','原料不足，请到交易行购买鱼'],[30507,'TEXT_INN_REST','安排英雄用餐'],
        [30508,'TEXT_INN_RESTING','用餐中，剩余 {0:0.0}秒'],[30509,'TEXT_INN_ENERGY','英雄行动力 {0}%'],
        [30510,'TEXT_INN_REST_UNAVAILABLE','需要已招募英雄、食物和英雄金币，且行动力未满'],
        [30511,'TEXT_INN_NO_GOLD','金币不足，无法修复旅店'],[30512,'TEXT_INN_REPAIR_HINT','修复后可以制作食物，供英雄恢复行动力'],
        [30513,'TEXT_INN_CRAFTED','食物制作完成'],[30514,'TEXT_INN_REPAIRED','旅店修复完成']])
    languages.extend([[number, alias, text] for number, (alias, text) in enumerate(INN_EXTRA_TEXTS.items(), 30515)])
    languages.extend([[row['NumID'], row['ID'], row['Context']] for row in descriptions['sheets']['CommonText']])
