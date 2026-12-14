"""Author the source workbooks and verify e2cs output against the supplied catalog."""
import argparse
import json
import shutil
from pathlib import Path

import openpyxl

from audit import ROOT, catalog, consumers, levels, require, table

here = Path(__file__).resolve().parent
config = ROOT / 'config'
backup = ROOT / 'client/Library/GameCLI/ShopMarket/source'
manifest = json.loads((here / 'resources/manifest.json').read_bytes())
icons = {'ui://' + r['package'] + '/' + r['name']: r['path'] for r in manifest['images']}
items = {r['Id']: r for r in table('item')}
lang = {r['ID']: r['SimpleChinese'] for r in table('language')}
offers = catalog()
consumers()
require(not levels(offers)[1], 'Unselected gold offers')
common = openpyxl.load_workbook(config / 'propCommonText.xlsx')
texts = {r[0]: r[1:3] for r in list(common.active.values)[3:] if r[0]}
used = {}


def label(name, text):
    key = 'TEXT_' + name
    text = lang.get(text, text)
    require(text.strip(), name)
    if key not in texts:
        number = max(v[0] for v in texts.values()) + 1
        common.active.append([key, number, text])
        texts[key] = number, text
    number, existing = texts[key]
    require(existing == text, (key, existing, text))
    used[number] = text
    return number


def icon(url):
    path = icons[url]
    require((ROOT/'client'/path).is_file() and (ROOT/'client'/(path+'.meta')).is_file(), path)
    return path


for key, value in dict(FREE='免费', SOLD='已售罄', LEVEL='村庄{0}级解锁', DAILY='每天剩余: {0}/{1}',
        LEFT='剩余: {0}', QUOTA='免费刷新次数: {0}/{1}', REFRESH='刷新', NO_QUOTA='免费刷新次数不足',
        EXPIRED='商品已更新，请重新确认', PROMPT='当前存在未领取的免费商品，确认要刷新商店吗？',
        CONFIRM='确认', CANCEL='取消', RESET='重置', TIER='{0}级', LOG_TITLE='交易日报', LOG_INCOME='今日收入',
        LOG_ROW='[{0}] 购买了<color=#71d100>{1}</color>个<color=#71d100>{2}</color>，支付<color=#71d100>{3}</color>金币',
        SHORT='货币不足', REFILL='下次补货 {0}', RECOVER='下次免费刷新 {0}').items():
    label('MARKET_' + key, value)

rows = []
for key in manifest['offers']:
    g = offers[key]
    item_id = g['Goods']['Id']
    item = items[item_id]
    currencies = [p['Id'] for p in g['Price']]
    amounts = [p['Num'] for p in g['Price']]
    rows.append(dict(ID=key, ItemID=item_id, Amount=g['Goods']['Num'],
        CurrencyID=currencies[0] if currencies else 0, Price=amounts[0] if amounts else 0,
        Order=g['Sort'], Limit=g['Limit'], Tier=item['Tier'],
        NameTextID=label('TRADE_ITEM_'+str(item_id), item['Name']),
        DescriptionTextID=label('TRADE_DESC_'+str(item_id), item['Desc']),
        IconPath=icon(item['Icon']), ShopType=g['ShopType']['value'], Group=g['Group'],
        RequiredLevel=(g['UnlockCondition'] or {}).get('Value', 0), RepeatType=g['RepeatType']['value'],
        LockHide=int(g['LockHide']), Discount=g['Discount'], CurrencyIDs=currencies, Prices=amounts,
        CurrencyIconPath=icon(items[currencies[0]]['SmallIcon']) if currencies else '', Quality=item['Quality']['value']))
require(len(rows)==len(offers) and set(manifest['offers'])==set(offers),'resource catalog')
global_row = table('global')[0]
quota = global_row['MaterialShopFreeRefresh']
feature = next(r for r in table('featureunlock') if r['ID']['value']==1013)
old = json.loads((here.parent/'shop-ui/configuration-source.json').read_bytes())['sheets'][1]['rows'][0]
setting = dict(ID=old[0], RequiredTaskID=old[1], MaxQuantity=old[2], Tier=old[3],
    MarketTaskID=feature['UnlockNeedCondition'][0]['Value'], RefreshItemID=quota['ItemID'],
    RefreshSeconds=quota['RefreshTime'], RefreshLimit=quota['Limit'],
    RefreshHours=[x['Hour'] for x in global_row['MaterialShopRefreshStage']], FreeHornOfferID=401)
shows = []
for i, r in enumerate(table('shopshow')):
    kind = r['ShopType']['value']
    shows.append(dict(ID=kind, SourceID=r['Id'], Order=i+1, Feature=r['Feature']['value'],
        NameTextID=label(f'MARKET_NAME_{kind}',r['Name']), TitleTextID=label(f'MARKET_TITLE_{kind}',r['DescTitle']),
        InfoTextID=label(f'MARKET_INFO_{kind}',r['DescInfo']), IconPath=icon(r['Icon']),
        ResourceIcons=[icon(items[k]['SmallIcon']) for k in r['Resources']], Resources=r['Resources']))
sheets = dict(ShopGoods=rows, ShopSetting=[setting], ShopShow=shows,
    ShopArea=[dict(ID=r['ID'],QuickBuyNum=r['QuickBuyNum']) for r in table('battlearea')])
types = {str:'string', int:'int', list:'List<int>'}


def cell(v):
    return '{'+','.join(map(str,v))+'}' if isinstance(v,list) else v


def write():
    backup.mkdir(parents=True,exist_ok=True)
    for name in ['propShop.xlsx','propCommonText.xlsx','propLanguage.xlsx']:
        if not (backup/name).exists():
            shutil.copy2(config/name,backup/name)
    language = openpyxl.load_workbook(config/'propLanguage.xlsx',read_only=True)
    require(not any(any(r[4:8]) for r in list(language.active.values)[3:]), 'Existing translations')
    book = openpyxl.Workbook()
    book.remove(book.active)
    for name, records in sheets.items():
        sheet = book.create_sheet(name)
        sheet.append(list(records[0]))
        sheet.append(list(records[0]))
        sheet.append(['List<string>' if k=='ResourceIcons' else types[type(v)] for k,v in records[0].items()])
        for row in records:
            sheet.append([cell(v) for v in row.values()])
        sheet.freeze_panes='B4'
    book.save(config/'propShop.xlsx')
    common.save(config/'propCommonText.xlsx')


def verify(path):
    def read(name):
        return json.loads((path/(name+'Config.bytes')).read_text(encoding='utf-8-sig'))['data']
    for name, records in sheets.items():
        exported = read(name)
        require(len(exported)==len(records), name)
        for row in records:
            actual = exported[str(row['ID'])]
            for key, expected in row.items():
                require(actual[key] == expected, (name,row['ID'],key,actual[key],expected))
    translated = read('Language')
    ids = read('CommonText')
    for key, expected in used.items():
        value = ids[str(key)]['Context']
        if str(value) in translated:
            value = translated[str(value)]
        require(value==expected,(key,value,expected))
    village = read('HomeSettlement')
    for row in table('guildlevel'):
        require(village[str(row['ID'])]['Goods']==row['Goods'],row['ID'])
    print('Shop exports verified:', {k:len(v) for k,v in sheets.items()}, len(used),'texts, 39 settlements')


if __name__=='__main__':
    parser = argparse.ArgumentParser()
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument('--write',action='store_true')
    group.add_argument('--verify',type=Path)
    args = parser.parse_args()
    if args.write:
        write()
    else:
        verify(args.verify)
