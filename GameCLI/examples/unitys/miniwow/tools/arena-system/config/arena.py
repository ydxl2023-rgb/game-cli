"""Rebuild the arena Excel source and check the official e2cs output. Never write runtime assets."""
import argparse
import json
import re
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[3]
CONFIG = ROOT / 'config'
SOURCES = ROOT / 'research/config-study/tables'
COMMON = CONFIG / 'propCommonText.xlsx'
TASK = CONFIG / 'propTask.xlsx'
ARENA = CONFIG / 'propArena.xlsx'


def require(condition, *details):
    if not condition:
        raise ValueError(details)


def source(name):
    return json.loads((SOURCES / ('tb' + name + '.json')).read_text(encoding='utf-8-sig'))


def keyed(rows, field='ID'):
    result = {r[field]: r for r in rows}
    require(len(result) == len(rows), 'duplicate key', field)
    return result


def excel(book, name):
    data = book[name].values
    next(data)
    names = next(data)
    next(data)
    return keyed([dict(zip(names, row)) for row in data if row[0] is not None])


def copy_fields(row, names):
    return {k: row[k] for k in names.split()}


def reward(items, prefix=''):
    require(items and all(j['Num'] > 0 for j in items), 'reward', items)
    return {prefix + 'ItemIDs': [j['Id'] for j in items],
            prefix + 'Amounts': [j['Num'] for j in items]}


def language(items):
    names = {
        'TITLE': '竞技场', 'TRIAL': '试炼', 'LOCK': '完成章节任务15-1', 'UNRANKED': '未上榜',
        'RANK': '我的排名: {0}', 'SUMMARY': '排名:{0}名   {1}', 'WIN': '胜利+{0}', 'ROBOT': '机器人无法查看',
        'TICKET': '挑战次数不足', 'FULL': '次数已满', 'BUY': '是否消耗{0}{1}购买决斗凭证', 'LEFT': '剩余次数: {0}',
        'FAIL': '操作失败，请检查余额、次数或刷新后重试', 'LOCKED': '竞技场结算时间,不能进行战斗',
        'LIMIT': '今日购买次数已达上限', 'EMPTY': '请选择英雄', 'SUCCESS': '挑战成功', 'DEFEAT': '挑战失败',
        'BEST': '历史排名提升 {0} +{1}', 'DAY': '每日奖励将在{0}后发放\n每日结算前十分钟无法进行挑战',
        'WEEK': '排名奖励将在{0}后发放\n每日结算前十分钟无法进行挑战', 'RANGE': '第{0}~{1}名',
        'SHOP': '剩余兑换: {0}', 'ME': '我', 'MORE': '敬请期待', 'ROUND': '{0}回合',
        'RETRY': '战报播放失败，请重新进入', 'TOWER': '完成章节任务{0}',
        'ITEM_190002': items[190002]['Name'], 'DESC_190002': items[190002]['Desc'],
        'SHORT': '道具不足', 'SOLD': '已售罄',
        'STALE': '竞技场数据已更新，请重新确认', 'PENDING': '请先完成当前战斗结算'
    }
    return [('TEXT_ARENA_' + key, 18500000 + i, value)
            for i, (key, value) in enumerate(names.items(), 1)]


def append_missing(path, name, rows, write):
    book = load_workbook(path)
    sheet = book[name]
    current = {row[0]: row for row in list(sheet.values)[3:]}
    ids = {row[1] for row in current.values()} if name == 'CommonText' else set()
    changed = False
    for row in rows:
        if row[0] in current:
            require(row == current[row[0]], name, 'different existing record', row[0])
            continue
        require(write and row[1] not in ids, name, 'missing record or ID conflict', row[0])
        sheet.append(row)
        changed = True
    if changed:
        book.save(path)
    book.close()


def tables(write):
    items = keyed(source('item'), 'Id')
    texts = language(items)
    append_missing(COMMON, 'CommonText', texts, write)
    ids = {key: i for key, i, _ in texts}
    stone = items[190002]
    append_missing(TASK, 'TaskRewardDisplay', [
        (190002, 'Assets/Data/Widgets/Common/Icons/big_gongming_2.png',
         'Assets/Data/Widgets/Common/Icons/common_bg_24.png', stone['Tier'], stone['Star'],
         stone['ShowType']['value'], ids['TEXT_ARENA_ITEM_190002'], ids['TEXT_ARENA_DESC_190002'], 0, 0, 0, 0)
    ], write)
    tasks = load_workbook(TASK, read_only=True)
    displays = excel(tasks, 'TaskRewardDisplay')
    tasks.close()
    fight = load_workbook(CONFIG / 'propFight.xlsx', read_only=True)
    rules = excel(fight, 'FightRule')
    require(rules[201001]['Version'] == 4, 'FightRule.Version')
    action_gap = excel(fight, 'FightLane')[1]['ActionGap']
    fight.close()
    g = source('global')[0]
    stamina = g['PvpRankChallengeStamina']
    refresh = g['PvpRankRefresCost']
    gate = next(r for r in source('featureunlock') if r['ID']['name'] == 'Pvp')
    mode = next(r for r in source('playmode') if r['Type']['name'] == 'Arena')
    condition, = gate['UnlockNeedCondition']
    require(condition['Type']['name'] == 'ChapterTask' and gate['ID'] == mode['Unlock'], 'unlock')
    require(g['PvpRankChallengeCount'] == stamina['ItemID'], 'ticket')
    setting = dict(ID=1, UnlockTaskID=condition['Value'], TicketItemID=stamina['ItemID'],
                   TokenItemID=g['PvpRankShopItem'], RefreshItemID=refresh['ItemID'],
                   RefreshItemNum=refresh['ItemNum'], InitialPoints=g['PvPInitialPoint'],
                   LockSeconds=600, TeamSize=5, OpponentCount=5, FightRuleID=201001,
                   ActionGap=float(action_gap), WalkSeconds=2.0, WaitSeconds=1.0, Speedup=1.5,
                   PreviewItemIDs=mode['Rewards'],
                   **copy_fields(stamina, 'Limit DayBuyLimit OnceBuyNum CostItemID CostItemNum'),
                   **copy_fields(g, 'VictoryBasePoints DefeatBasePoints MaxRound'),
                   **reward(g['PVPVictoryRewards'], 'Victory'), **reward(g['PVPDefeatRewards'], 'Defeat'))
    robots = [copy_fields(r, 'ID Name Head Body Border Heros Scope') for r in source('rankpvprobot')]
    heroes = [dict(**copy_fields(r, 'ID Hero Lv Star Power'),
                   AttributeIDs=[v['AttributeID'] for v in r['Attribute']],
                   AttributeValues=[v['AttributeValue'] for v in r['Attribute']])
              for r in source('rankpvprobothero')]
    attr = keyed(source('attribute'))
    attr_ids = {v for h in heroes for v in h['AttributeIDs']}
    attributes = [dict(ID=i, TypeID=attr[i]['AttributeType']['value']) for i in sorted(attr_ids)]
    history = [dict(**copy_fields(r, 'ID HistoryRank'), **reward(r['Reward'])) for r in source('rankpvpreward')]
    ranks = [dict(ID=r['ID'], RepeatType=r['RepeatType']['value'], Min=r['Min'], Max=r['Max'],
                  **reward(r['Reward'])) for r in source('rank') if r['RankType']['name'] == 'PvpRank']
    goods = []
    for r in source('shop'):
        if r['ShopType']['name'] == 'PvP':
            price, = r['Price']
            require(not r['UnlockCondition'] and r['Discount'] == 1, 'unsupported shop row', r['Id'])
            goods.append(dict(ID=r['Id'], ItemID=r['Goods']['Id'], Amount=r['Goods']['Num'],
                              PriceItemID=price['Id'], PriceAmount=price['Num'], Limit=r['Limit'],
                              RepeatType=r['RepeatType']['value'], Sort=r['Sort']))
    used = {70001, setting['TicketItemID'], setting['TokenItemID'], setting['RefreshItemID'], setting['CostItemID']}
    used.update(item for k, values in setting.items() if k.endswith('ItemIDs') for item in values)
    used.update(i for r in ranks + history for i in r['ItemIDs'])
    used.update(i for r in goods for i in (r['ItemID'], r['PriceItemID']))
    lang = {r['ID']: r['SimpleChinese'] for r in source('language')}
    icons = [dict(ID=i, Name=lang.get(items[i]['Name'], items[i]['Name']),
                  Icon=items[i]['Icon'], SmallIcon=items[i]['SmallIcon'], IconPath=displays[i]['IconPath'])
             for i in sorted(used)]
    result = dict(ArenaSetting=[setting], ArenaRobot=robots, ArenaRobotHero=heroes, ArenaAttribute=attributes,
                  ArenaHistoryReward=history, ArenaRankReward=ranks, ArenaShop=goods, ArenaItem=icons)
    for name, rows in result.items():
        keyed(rows)
    require((len(robots), len(heroes), len(history)) == (1053, 1914, 500), 'source count drift')
    by_id = keyed(heroes)
    for r in robots:
        require(len(r['Heros']) == len({by_id[i]['Hero'] for i in r['Heros']}) == setting['TeamSize'], r)
    for field in ('Head', 'Body', 'Border'):
        require({r[field] for r in robots} <= keyed(source(field.lower())).keys(), field)
    roster = keyed(source('hero'))
    for h in heroes:
        hero = roster[h['Hero']]
        require(0 < h['Lv'] <= hero['MaxLevel'] and 0 < h['Star'] <= hero['MaxStar'], 'hero', h['ID'])
        require(len(set(h['AttributeIDs'])) == len(h['AttributeIDs']), 'attribute', h['ID'])
    require(sorted(r['HistoryRank'] for r in history) == list(range(1, 501)), 'history coverage')
    for period in (1, 2):
        coverage = [i for r in ranks if r['RepeatType'] == period for i in range(r['Min'], r['Max'] + 1)]
        require(coverage == list(range(1, 1001)), 'rank coverage', period)
    return result, texts


def workbook(data):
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
        for i, field in enumerate(fields, 1):
            sheet.column_dimensions[get_column_letter(i)].width = min(84, max(
                len(field) + 4, *(len(str(row[field])) + 2 for row in rows[:50])))
    book.save(ARENA)


def check(data, texts, output):
    def read(name):
        raw = (output / 'json' / (name + 'Config.bytes')).read_text(encoding='utf-8-sig')
        value = json.loads(raw)
        require(value['name'] == name[0].lower() + name[1:] + 'Config', name, 'asset field')
        return value['data']

    def compare(row, key, expected):
        value = row[key]
        if isinstance(expected, str) and re.search('[\u4e00-\u9fff]', expected):
            value = lang[value]
        require(value == expected, row['ID'], key, value, expected)

    lang = read('Language')
    common = read('CommonText')
    for _, key, expected in texts:
        compare(common[str(key)], 'Context', expected)
    for name, rows in data.items():
        actual = read(name)
        generated = (output / 'csharp/client' / (name + 'Config.cs')).read_text(encoding='utf-8-sig')
        field = name[0].lower() + name[1:] + 'Config'
        require(f'public static readonly IReadOnlyDictionary<int, {name}> {field};' in generated,
                name, 'Excel binding')
        require(set(actual) == {str(r['ID']) for r in rows}, name, 'keys')
        for row in rows:
            found = actual[str(row['ID'])]
            require(found.keys() == row.keys(), name, 'fields')
            for key, value in row.items():
                compare(found, key, value)
    growth = read('HeroGrowth')
    models = read('FightModel')
    skills = read('FightSkill')
    links = {(r['HeroID'], r['Star']): r['Skills'] for r in read('HeroSkillMap').values()}
    for row in data['ArenaRobotHero']:
        hero = row['Hero']
        require(str(hero) in growth and str(hero) in models, 'model', hero)
        ids = links[hero, row['Star']]
        require(ids and all(str(i) in skills for i in ids), 'skills', hero, row['Star'])
    displays = read('TaskRewardDisplay')
    for row in data['ArenaItem']:
        require(displays[str(row['ID'])]['IconPath'] == row['IconPath'], 'display', row['ID'])
    guide = read('TaskGuide')
    for step in source('guidetask'):
        if 1025003 <= step['ID'] <= 1025012:
            entry = guide[str(step['ID'])]
            require(entry['ConditionExpression'] == 'true'
                    and entry['ActionExpression'] == f'GuideFinger("{step["ActionParam"][0]}")'
                    and entry['NextID'] == step['NextID'] and entry['FailureNextID'] == step['FNextID'],
                    'arena guide', step['ID'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--build', action='store_true')
    mode.add_argument('--verify', type=Path)
    args = parser.parse_args()
    data, texts = tables(args.build)
    if args.build:
        workbook(data)
    else:
        check(data, texts, args.verify)
    print('Arena', 'Excel' if args.build else 'e2cs', {k: len(v) for k, v in data.items()})
