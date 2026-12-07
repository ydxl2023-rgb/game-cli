"""Merge source-backed dungeon and tax inputs into the product Excel sources."""
from pathlib import Path
import copy
import hashlib
import json
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
changes = []


def original(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def rows(sheet):
    values = list(sheet.values)
    return [dict(zip(values[1], row)) for row in values[3:] if row[0] is not None]


def columns(sheet, fields):
    names = [cell.value for cell in sheet[2]]
    if names == [None]:
        names = []
    for name, kind in fields:
        if name in names:
            continue
        column = len(names) + 1
        for row, value in enumerate([name, name, kind], 1):
            sheet.cell(row, column, value)
        names.append(name)


def merge(sheet, records):
    names = [cell.value for cell in sheet[2]]
    indices = {sheet.cell(row, 1).value: row for row in range(4, sheet.max_row + 1)}
    for record in records:
        identity = record[names[0]]
        row = indices.get(identity, sheet.max_row + 1)
        indices[identity] = row
        for name, value in record.items():
            if isinstance(value, list):
                value = '{' + ','.join(str(item) for item in value) + '}'
            if value is None:
                value = 0
            sheet.cell(row, names.index(name) + 1, int(value) if isinstance(value, bool) else value)


def save(book, path):
    before = hashlib.sha256(path.read_bytes()).hexdigest()
    book.save(path)
    book.close()
    changes.append(dict(path=str(path.relative_to(ROOT)), before=before,
                        after=hashlib.sha256(path.read_bytes()).hexdigest()))


def main():
    battle = next(row for row in original('tbbattle') if row['ID'] == 201001)
    monsters = {row['ID']: row for row in original('tbmonster')}
    groups = {row['ID']: row for row in original('tbmonstergroup')}
    event = next(row for row in original('tbadventurerandomevent') if row['ID'] == 1)
    inventory = json.loads((ROOT / 'tools/next-capability-batch/a/material-dungeon-resource-inventory.json').read_text(encoding='utf8'))
    book = load_workbook(ROOT / 'config/propCommonText.xlsx')
    existing = {row['ID']: row for row in rows(book['CommonText'])}
    number = max(row['NumID'] for row in existing.values())
    language = {}
    for alias, value in {
        'TEXT_RANDOM_DUNGEON_NAME': battle['BattleName'],
        'TEXT_RANDOM_DUNGEON_COST': '消耗副本号角 ×{0}',
        'TEXT_RANDOM_DUNGEON_REWARD': '探索事件奖励：20钻石、500金币（胜利后手动领取）',
        'TEXT_RANDOM_DUNGEON_GOLD': '获胜路怪物金币分给参战英雄，回村交税',
        'TEXT_RANDOM_DUNGEON_HORN': '副本号角不足',
        'TEXT_DUNGEON_COST': '消耗{0}，持有{1}',
        'TEXT_DUNGEON_HORN_LACK': '副本号角不足',
        'TEXT_TAX_TITLE': '村庄收入',
        'TEXT_TAX_RATE': '{0}%',
        'TEXT_TAX_ROW': '{0} 在集结战斗中收获金币 {1}，净收益 {2}，缴纳税金 {3}',
        'TEXT_TAX_PENDING_ROW': '{0} 在集结战斗中收获金币 {1}，净收益 {2}，待交税金 {3}',
    }.items():
        if alias not in existing:
            number += 1
            merge(book['CommonText'], [dict(ID=alias, NumID=number, Context=value)])
            language[alias] = number
        else:
            language[alias] = existing[alias]['NumID']
    save(book, ROOT / 'config/propCommonText.xlsx')
    book = load_workbook(ROOT / 'config/propFight.xlsx')
    columns(book['FightWave'], [(name, 'int') for name in ['MinCount', 'MaxCount', 'WaveRule']]
            + [(name, 'List<int>') for name in ['NormalMonsters', 'NormalWeights', 'EliteMonsters', 'EliteWeights']])
    columns(book['FightModel'], [('Gold', 'int')])
    gold_column = [cell.value for cell in book['FightModel'][2]].index('Gold') + 1
    book['FightModel'].cell(3, gold_column, 'int')
    model_rows = {row['ID']: row for row in rows(book['FightModel'])}
    aliases = []
    for entry in inventory['monsters']:
        source = monsters[entry['id']]
        alias = entry['existingAliases'][0]
        row = copy.deepcopy(model_rows[alias])
        attributes = {item['AttributeID']: item['Min'] for item in source['BaseAttributeRange']}
        row.update(ID=source['ID'], AttackPlayID=source['AttackPlayId'], EnemyAttack=attributes[4100],
                   EnemyHealth=attributes[4101], EnemyArmor=attributes[4107], Gold=source['Gold'],
                   Level=source['MonsterLevel'], Column=source['Column'],
                   IsBoss=source['MonsterQuality']['name'] == 'Boss', IsElite=source['MonsterQuality']['name'] == 'Elite')
        merge(book['FightModel'], [row])
        aliases.append(dict(id=source['ID'], alias=alias))
    rule = copy.deepcopy(next(row for row in rows(book['FightRule']) if row['ID'] == 101002))
    rule.update(ID=201001, WinsNeeded=2, RewardItemID=0, RewardAmount=0, ExtraRewardItemID=0, ExtraRewardAmount=0)
    merge(book['FightRule'], [rule])
    lanes = [row for row in rows(book['FightLane']) if row['StageID'] == 101002]
    for lane in lanes:
        lane.update(ID=201001 * 100 + lane['Lane'], StageID=201001, MonsterID=0)
    merge(book['FightLane'], lanes)
    normal = groups[10013]['Monster']
    elite = groups[20013]['Monster']
    waves = []
    for wave in battle['WaveRule']:
        waves.append(dict(ID=201001 * 100 + wave['Wave'], StageID=201001, Wave=wave['Wave'],
                          Monsters=[], Health=[], DamageDivisor=1, MiddleMonsters=[], LowerMonsters=[],
                          MinCount=wave['Num']['Min'], MaxCount=wave['Num']['Max'], WaveRule=wave['Rule']['value'],
                          NormalMonsters=[item['Id'] for item in normal], NormalWeights=[item['Num'] for item in normal],
                          EliteMonsters=[item['Id'] for item in elite], EliteWeights=[item['Num'] for item in elite]))
    merge(book['FightWave'], waves)
    save(book, ROOT / 'config/propFight.xlsx')
    book = load_workbook(ROOT / 'config/propRecruit.xlsx')
    columns(book['BattleEntry'], [('Mode', 'int')])
    entry = copy.deepcopy(next(row for row in rows(book['BattleEntry']) if row['ID'] == 101002))
    entry.update(ID=201001, Mode=1, RequiredTaskID=60432, TutorialTaskID=60330,
                 RecommendPower=battle['RecommendPower'], NameTextID=language['TEXT_RANDOM_DUNGEON_NAME'],
                 PreviewItemIDs=[], DescriptionTextID=language['TEXT_RANDOM_DUNGEON_GOLD'],
                 DescriptionSourceTextID=language['TEXT_RANDOM_DUNGEON_REWARD'])
    merge(book['BattleEntry'], [entry])
    hero_actors = {127: 9, 139: 10, 143: 11, 138: 12}
    points = json.loads((HERE / 'hero-projection-source.json').read_text(encoding='utf8'))
    actor_rows = []
    for index, (hero, actor) in enumerate(hero_actors.items()):
        x, y, z = points[index]['position']
        actor_rows.append(dict(ID=hero, ActorID=actor, StartX=x, StartY=y, StartZ=z, EndX=x, EndY=y, EndZ=z))
    merge(book['RecruitHero'], actor_rows)
    evidence_path = ROOT / 'tools/recruit/configuration-source.json'
    evidence = json.loads(evidence_path.read_text(encoding='utf8'))
    for sheet in evidence['sheets']:
        if sheet['name'] != 'RecruitHero':
            continue
        names = [column[0] for column in sheet['columns']]
        for row in sheet['rows']:
            replacement = next((item for item in actor_rows if item['ID'] == row[0]), None)
            if replacement:
                for key, value in replacement.items():
                    row[names.index(key)] = value
    evidence_path.write_text(json.dumps(evidence, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    save(book, ROOT / 'config/propRecruit.xlsx')
    book = load_workbook(ROOT / 'config/propExplore.xlsx')
    name = 'ExploreRandomEvent'
    if name not in book.sheetnames:
        sheet = book.create_sheet(name)
    else:
        sheet = book[name]
    columns(sheet, [(key, kind) for key, kind in [('ID', 'int'), ('BattleID', 'int'), ('RequiredTaskID', 'int'),
            ('AreaID', 'int'), ('CostItemID', 'int'), ('CostAmount', 'int'), ('RewardItemIDs', 'List<int>'),
            ('RewardAmounts', 'List<int>'), ('IconPath', 'string')]])
    merge(sheet, [dict(ID=event['ID'], BattleID=201001, RequiredTaskID=60432, AreaID=event['AreaId'],
          CostItemID=battle['BattleGroupCost']['Id'], CostAmount=battle['BattleGroupCost']['Num'],
          RewardItemIDs=[item['Id'] for item in event['Reward']], RewardAmounts=[item['Num'] for item in event['Reward']],
          IconPath='Assets/Data/Widgets/BattleEntry/Images/expl_icon_45.png')])
    save(book, ROOT / 'config/propExplore.xlsx')
    book = load_workbook(ROOT / 'config/propVillage.xlsx')
    columns(book['VillageSetting'], [('GemID', 'int')])
    merge(book['VillageSetting'], [dict(ID=1, GemID=70008)])
    columns(book['HomeSettlement'], [('Tax', 'int')])
    source_levels = {row['ID']: row for row in original('tbguildlevel')}
    merge(book['HomeSettlement'], [dict(ID=row['ID'], Tax=source_levels[row['ID']]['Tax']) for row in rows(book['HomeSettlement'])])
    sheet = book['HomeTaxSetting'] if 'HomeTaxSetting' in book.sheetnames else book.create_sheet('HomeTaxSetting')
    columns(sheet, [('ID', 'int'), ('RequiredTaskID', 'int')])
    merge(sheet, [dict(ID=60020, RequiredTaskID=60101)])
    save(book, ROOT / 'config/propVillage.xlsx')
    (HERE / 'configuration-source.json').write_text(json.dumps(dict(changes=changes, aliases=aliases,
        sourceBattle=battle, sourceEvent=event, productDifferences='Approved offline discovery, random distribution, two-lane threshold and conserved tax; no unknown Drop.'),
        ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(workbooks=len(changes), models=len(aliases), waves=len(waves))))


if __name__ == '__main__':
    main()
