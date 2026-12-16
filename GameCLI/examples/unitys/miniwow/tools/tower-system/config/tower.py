"""Build the tower sources, or compare them with an official e2cs export."""
import argparse
import json
import re
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[3]
CONFIG = ROOT / 'config'
ORIGINAL = ROOT / 'research/config-study/tables'
TOWER = CONFIG / 'propTower.xlsx'
ICONS = 'Assets/Data/Widgets/Common/Icons/'
SYSTEM = (10020, 10020, 'TowerSystem', 0, 1)


def require(condition, *details):
    if not condition:
        raise ValueError(details)


def source(name):
    return json.loads((ORIGINAL / ('tb' + name + '.json')).read_text(encoding='utf-8-sig'))


def keyed(rows, field='ID'):
    result = {r[field]: r for r in rows}
    require(len(result) == len(rows), 'duplicate key', field)
    return result


def copy(row, names):
    return {k: row[k] for k in names.split()}


def texts(language, items):
    key = items[70047]['Name']
    cost = language.get(items[70008]['Name'], items[70008]['Name'])
    names = {
        'CURRENT': '当前:{0}层', 'MAX': '已通关', 'LAYER': language['Common_Layer'],
        'NEXT': '再通关<color=#4fec18>{0}</color>层\n解锁掉落', 'BUY': '每日限购: {0}/{1}',
        'FULL': key + '已达上限', 'TIME': '<color=#174600>{0}</color>分钟后，会恢复{1}个' + key,
        'POWER': '战斗力: {0}', 'QUICK': '一键上阵', 'CLEAR': '一键下阵', 'EMPTY': language['Common_SelectHero'],
        'KEY': key + '不足，请前往集市购买', 'LIMIT': '购买次数不足', 'COST': language['Common_Lack'].format(cost),
        'RETRY': '操作失败，请重试', 'ROUND': '{0}回合', 'FIRST': '首通', 'INFO': language['Dungeon_Info'],
        'LOCK': '完成章节任务15-3', 'TITLE': language['Dungeon_Title']
    }
    return [('TEXT_TOWER_' + k, 18511000 + n, value) for n, (k, value) in enumerate(names.items(), 1)]


def add_rows(sheet_name, rows, write):
    path = CONFIG / ('prop' + sheet_name + '.xlsx')
    book = load_workbook(path)
    sheet = book[sheet_name]
    current = list(sheet.values)[3:]
    by_id = {r[0]: r for r in current}
    numeric = {r[1] for r in current}
    missing = []
    for row in rows:
        if row[0] in by_id:
            require(by_id[row[0]] == row, 'conflicting row', sheet_name, row[0])
        else:
            require(row[1] not in numeric, 'numeric ID conflict', row[1])
            numeric.add(row[1])
            missing.append(row)
    if missing and write:
        for row in missing:
            sheet.append(row)
        book.save(path)
    book.close()
    print(sheet_name, 'new rows', len(missing))


def settings():
    g = source('global')[0]
    cost = g['DungeonBattleNeedItem']
    stamina = g['DungeonBattleStamina']
    gate, = [r for r in source('featureunlock') if r['ID']['name'] == 'RunesTower']
    mode, = [r for r in source('playmode') if r['Type']['name'] == 'Dungeon']
    condition, = gate['UnlockNeedCondition']
    require(condition['Type']['name'] == 'ChapterTask' and gate['ID'] == mode['Unlock'], 'tower gate')
    require(cost['Id'] == stamina['ItemID'] and cost['Num'] > 0, 'key cost')
    fight = load_workbook(CONFIG / 'propFight.xlsx', read_only=True)
    def first(name, key):
        lines = fight[name].values
        next(lines)
        header = next(lines)
        next(lines)
        return next(dict(zip(header, r)) for r in lines if r[0] == key)
    require(first('FightRule', 201001)['Version'] == 4, 'shared battle rule')
    gap = first('FightLane', 1)['ActionGap']
    fight.close()
    return dict(ID=1, UnlockTaskID=condition['Value'], KeyItemID=cost['Id'], KeyCost=cost['Num'],
                **copy(stamina, 'Limit RefreshTime RefreshNum CostItemID CostItemNum DayBuyLimit OnceBuyNum'),
                TeamSize=5, FightRuleID=201001, MaxRound=g['MaxRound'], DailyResetTime=g['DailyResetTime'],
                PreviewItemIDs=mode['Rewards'], WinDraws=1, SweepDraws=1, ActionGap=float(gap),
                WalkSeconds=0.6, WaitSeconds=0.2, Speedup=1.5)


def attributes(row):
    return dict(AttributeIDs=[x['AttributeID'] for x in row['Attribute']],
                AttributeValues=[x['AttributeValue'] for x in row['Attribute']])


def opponents():
    types = keyed(source('attribute'))
    roster = keyed(source('hero'))
    heroes = []
    ids = set()
    for h in source('dungeonheros'):
        info = roster[h['Hero']]
        require(0 < h['Lv'] <= info['MaxLevel'] and 0 < h['Star'] <= info['MaxStar'], 'enemy', h['ID'])
        row = dict(**copy(h, 'ID Hero Lv Star Power'), **attributes(h))
        require(len({types[i]['AttributeType']['value'] for i in row['AttributeIDs']})
                == len(row['AttributeIDs']) == 40, 'attribute coverage', h['ID'])
        ids.update(row['AttributeIDs'])
        heroes.append(row)
    require(len(heroes) == 7050, 'enemy row count')
    return heroes, [dict(ID=i, TypeID=types[i]['AttributeType']['value']) for i in sorted(ids)]


def floors(setting, heroes):
    original = source('dungeon')
    layers = keyed(original, 'Layer')
    enemy = keyed(heroes)
    require(len(original) == 1410 and set(layers) == set(range(1, len(original) + 1)), 'layer coverage')
    setting['FirstDungeonID'] = layers[1]['ID']
    rows = []
    for layer in range(1, len(original) + 1):
        r = layers[layer]
        require(r['Reward'] is None and r['Condition'] is None and not r['Functions'], 'new floor behavior', r)
        require(len(r['Heros']) == len({enemy[i]['Hero'] for i in r['Heros']}) == setting['TeamSize'], r['ID'])
        require(r['FirstReward'] and all(x['Num'] > 0 for x in r['FirstReward']), 'first reward', r['ID'])
        preview = r['RewardPreview']
        require(sum(x['Num'] for x in preview) == 10000 and min(x['Num'] for x in preview) > 0, 'rates', r['ID'])
        if layer > 1:
            require(r['ID'] == layers[layer - 1]['ID'] + 1, 'ack.dungeonId - 1 contract', r['ID'])
        milestone = r['NextReward']
        rows.append(dict(**copy(r, 'ID Layer Name Heros'),
                         FirstItemIDs=[x['Id'] for x in r['FirstReward']],
                         FirstAmounts=[x['Num'] for x in r['FirstReward']],
                         PreviewItemIDs=[x['Id'] for x in preview], PreviewWeights=[x['Num'] for x in preview],
                         NextRewardItemID=milestone['ItemID'] if milestone else 0,
                         NextRewardCount=milestone['ItemNum'] if milestone else 0,
                         NextID=layers[layer + 1]['ID'] if layer < len(original) else 0,
                         PreviousID=layers[layer - 1]['ID'] if layer > 1 else 0,
                         DropItemIDs=[x['Id'] for x in preview], DropWeights=[x['Num'] for x in preview]))
    require(sorted(i for r in rows for i in r['Heros']) == sorted(enemy), 'orphan or repeated enemy row')
    chapters = [copy(r, 'ID Name Scene Icon BattleIcon PointType Dungeon') for r in source('dungeonchapter')]
    require(len(chapters) == 5 and [i for r in chapters for i in r['Dungeon']] ==
            [r['ID'] for r in rows[:150]], 'original chapter references')
    return rows, chapters


def icon(url):
    require(url.startswith(('ui://CommonIcon/', 'ui://EquipmentIcon/')), 'unknown icon', url)
    return ICONS + url.rsplit('/', 1)[1] + '.png'


def rewards(items, language, rows, setting):
    grants = [i for i in items.values() if i['UseEffect']['$type'] == 'Zombie.Table.item.GiveTotemEffect']
    definitions = {i['UseEffect']['DefId']: i for i in grants}
    seals = []
    pools = {}
    for r in source('totem'):
        item = definitions[r['ID']]
        require(item['AutoUse'] and item['UseEffect']['Num'] == 1 and item['Tier'] == r['Tier']
                and item['Icon'] == r['Icon'] and item['Quality']['value'] == r['Quality'] // 2,
                'seal grant', r['ID'])
        require(r['Name'].endswith('+1') == bool(r['Quality'] % 2), 'quality', r['ID'])
        if r['Quality'] % 2 == 0:
            pools.setdefault((item['Tier'], item['Quality']['value']), []).append(r['ID'])
        refund, = r['Disassembly']
        cost = r['PromotionCost']
        seals.append(dict(**copy(r, 'ID Name TotemType Tier Quality Slot AddNum'), ItemID=item['Id'],
                          Part=r['Part']['value'], IconPath=icon(r['Icon']), **attributes(r),
                          RandomIDs=[x['Id'] for x in r['AttrRandom']], RandomWeights=[x['Num'] for x in r['AttrRandom']],
                          NextID=r['NextId'], MaxQuality=r['MaxQuality'], PromotionItemID=cost['Id'],
                          PromotionAmount=cost['Num'], DisassemblyItemID=refund['Id'], DisassemblyAmount=refund['Num']))
    require(len(grants) == len(definitions) == len(seals) == 1600, 'seal coverage')
    drops = []
    by_id = keyed(seals)
    for key in sorted({i for r in rows for i in r['DropItemIDs']}):
        item = items[key]
        require(item['ItemType']['name'] == 'TotemPreview' and not item['AutoUse'], 'wrong preview', key)
        ids = pools[item['Tier'], item['Quality']['value']]
        require(len(ids) == len({by_id[i]['Part'] for i in ids}) == 5, 'seal pool', key)
        drops.append(dict(ID=key, DefIDs=ids))
    used = {setting['KeyItemID'], setting['CostItemID'], *setting['PreviewItemIDs']}
    used.update(x['Id'] for x in grants)
    for row in rows:
        used.update(row['FirstItemIDs'] + row['PreviewItemIDs'])
        if row['NextRewardItemID']:
            used.add(row['NextRewardItemID'])
    catalog = []
    # Keep existing item positions stable for e2cs localization. Append the promotion material.
    for key in [*sorted(used), *sorted({s['PromotionItemID'] for s in seals} - used)]:
        i = items[key]
        effect = i['UseEffect']
        require(effect['$type'] in ('Zombie.Table.item.GiveTotemEffect', 'Zombie.Table.item.NoEffect'),
                'unsupported grant', key)
        catalog.append(dict(ID=key, Name=language.get(i['Name'], i['Name']), IconPath=icon(i['Icon']),
                            SmallIconPath=icon(i['Icon'] if i['SmallIcon']=='ui://Common/Statue_Item_1'
                                               else i['SmallIcon']), Tier=i['Tier'], Quality=i['Quality']['value'],
                            DefID=effect.get('DefId', 0), Amount=effect.get('Num', 0), AutoUse=int(i['AutoUse'])))
    return seals, drops, catalog


def tables():
    items = keyed(source('item'), 'Id')
    language = {x['ID']: x['SimpleChinese'] for x in source('language')}
    setting = settings()
    heroes, types = opponents()
    rows, chapters = floors(setting, heroes)
    seals, drops, catalog = rewards(items, language, rows, setting)
    result = dict(TowerSetting=[setting], TowerFloor=rows, TowerHero=heroes, TowerAttribute=types,
                  TowerChapter=chapters, TowerDrop=drops, TowerItem=catalog, Totem=seals)
    for sheet in result.values():
        keyed(sheet)
    return result, texts(language, items)


def build(data):
    book = Workbook()
    book.remove(book.active)
    types = {int: 'int', str: 'string', float: 'float', list: 'List<int>'}
    for name, rows in data.items():
        sheet = book.create_sheet(name)
        fields = list(rows[0])
        sheet.append(fields)
        sheet.append(fields)
        sheet.append([types[type(v)] for v in rows[0].values()])
        for row in rows:
            sheet.append(['{' + ','.join(map(str, v)) + '}' if isinstance(v, list) else v for v in row.values()])
        for line in sheet[1:3]:
            for cell in line:
                cell.font = Font(name='Calibri', bold=True, color='FFFFFF')
                cell.fill = PatternFill('solid', fgColor='175C71' if cell.row != 2 else '153851')
        sheet.freeze_panes = 'B4'
        for index, field in enumerate(fields, 1):
            sheet.column_dimensions[get_column_letter(index)].width = min(84, max(
                len(field) + 4, *(len(str(row[field])) + 2 for row in rows[:50])))
    book.save(TOWER)


def verify(data, labels, output, installed):
    def read(name):
        raw = (output / 'json' / (name + 'Config.bytes')).read_text(encoding='utf-8-sig')
        value = json.loads(raw)
        require(value['name'] == name[0].lower() + name[1:] + 'Config', 'asset field', name)
        return value['data']

    language = read('Language')
    common = read('CommonText')
    for alias, key, expected in labels:
        require(language[common[str(key)]['Context']] == expected, 'text', alias)
    system = read('FunctionSystem')[str(SYSTEM[0])]
    require((system['ClassType'], system['InstallOnStartup'], system['Active']) == SYSTEM[2:], 'tower activation')
    for name, rows in data.items():
        actual = read(name)
        code = output / 'csharp/client' / (name + 'Config.cs')
        field = name[0].lower() + name[1:] + 'Config'
        require(f'public static readonly IReadOnlyDictionary<int, {name}> {field};' in code.read_text(encoding='utf-8-sig'),
                'Excel binding', name)
        require(set(actual) == {str(r['ID']) for r in rows}, 'keys', name)
        for row in rows:
            found = actual[str(row['ID'])]
            require(found.keys() == row.keys(), 'fields', name)
            for key, expected in row.items():
                val = found[key]
                if isinstance(expected, str) and re.search('[\u4e00-\u9fff]', expected):
                    val = language[val]
                require(val == expected, name, row['ID'], key, val, expected)
        if installed:
            assets = ROOT / 'client/Assets'
            for src, dest in [(code, assets / 'Scripts/Config/client'),
                              (output / 'json' / (name + 'Config.bytes'), assets / 'Data/Jsons/Excels')]:
                require(src.read_bytes() == (dest / src.name).read_bytes(), 'install mismatch', src)
    if installed:
        icons = {i[k] for i in data['TowerItem'] for k in ('IconPath', 'SmallIconPath')}
        require(all((ROOT / 'client' / p).is_file() for p in icons), 'missing icons',
                sorted(p for p in icons if not (ROOT / 'client' / p).is_file()))
    models = read('FightModel')
    skills = read('FightSkill')
    links = {(r['HeroID'], r['Star']): r['Skills'] for r in read('HeroSkillMap').values()}
    growth = read('HeroGrowth')
    for r in data['TowerHero']:
        hero = r['Hero']
        require(str(hero) in growth and str(hero) in models, 'missing hero', hero)
        ids = links[hero, r['Star']]
        require(ids and all(str(i) in skills for i in ids), 'missing skills', hero, r['Star'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--dry-run', action='store_true')
    mode.add_argument('--build', action='store_true')
    mode.add_argument('--verify', type=Path)
    parser.add_argument('--installed', action='store_true')
    args = parser.parse_args()
    data, labels = tables()
    if args.verify:
        verify(data, labels, args.verify, args.installed)
    else:
        add_rows('CommonText', labels, args.build)
        add_rows('FunctionSystem', [SYSTEM], args.build)
        if args.build:
            build(data)
    print('Tower', {name: len(rows) for name, rows in data.items()})
