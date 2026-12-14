"""Produce the static consumer index; dynamic outcomes remain in the round records."""
import csv
from collections import defaultdict
from pathlib import Path

from configure import ROOT, here, verify, rows, offers, table

verify(ROOT / 'client/Assets/Data/Jsons/Excels')
visible = defaultdict(list)
enabled = defaultdict(list)
for level in table('guildlevel'):
    groups = defaultdict(list)
    for key in level['Goods']:
        row = offers[key]
        groups[row['Group']].append((row['UnlockCondition']['Value'], key))
    n = level['ID']
    for versions in groups.values():
        unlocked = [v for v in versions if v[0] <= n]
        key = (max(unlocked) if unlocked else min(versions))[1]
        visible[key].append(n)
        if unlocked:
            enabled[key].append(n)


def ranges(values):
    chunks = []
    for n in sorted(values):
        if not chunks or n != chunks[-1][-1]+1:
            chunks.append([])
        chunks[-1].append(n)
    return ';'.join(str(c[0]) if len(c)==1 else f'{c[0]}-{c[-1]}' for c in chunks)


with (here/'PRODUCTS.csv').open('w',encoding='utf-8-sig',newline='') as output:
    data = csv.writer(output)
    data.writerow(['ShopID','Source','ItemID','AmountPerPack','Prices','LimitPacks','StockKey','VisibleLevels',
                   'EligibleLevels','Gate','View','Receipt','Consumers','Icon','Check'])
    for g in rows:
        key=g['ID']
        item=g['ItemID']
        kind=g['ShopType']
        prices=';'.join(f'{k}:{v}' for k,v in zip(g['CurrencyIDs'],g['Prices'],strict=True))
        if kind==6:
            stock=f'Never/{key}'
            gate=f'60101+area{g["Tier"]}'
            widget='UIShopOffer'
            dest='materialTrades'
        elif kind==4:
            stock=f'generation/{key}'
            gate='61431'
            widget='UIMarketOffer'
            dest='shop.receipts'
        else:
            stock=f'BJT-day/group{g["Group"]}'
            gate=f'Goods+level{g["RequiredLevel"]}'
            widget='UIMarketOffer'
            dest='shop.receipts'
        extra={83008:'ExploreHorn',83009:'ExploreSearch',81001:'RecruitCall',70008:'Home.gem'}.get(item,'')
        if 77001<=item<=77006:
            extra='Hospital'
        elif 77011<=item<=77016:
            extra='Inn'
        if key==401:
            extra+=';61418'
        consumers='HomeVillage.items;ShopTypeBuyCumulativeTimes'+(';'+extra if extra else '')
        data.writerow([key,kind,item,g['Amount'],prices,g['Limit'],stock,ranges(visible[key]),ranges(enabled[key]),
                       gate,widget,dest,consumers,g['IconPath'],'export-checked'])
