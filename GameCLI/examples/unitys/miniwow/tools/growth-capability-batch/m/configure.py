"""Merge this batch's reviewed original rows through UnityCLI, retaining dry-run receipts."""
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import datetime
from openpyxl import load_workbook
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
CLI = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
OUTPUT = ROOT / 'client/Library/GameCLI/GrowthCapability/configuration' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
OUTPUT.mkdir(parents=True, exist_ok=True)
actions = []


def source(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def records(book, sheet):
    values = list(book[sheet].values)
    names = list(values[1])
    return [{name: value for name, value in zip(names, row) if name is not None}
            for row in values[3:] if row[0] is not None]


def columns(file, sheet, fields):
    path = ROOT / 'config' / file
    book = load_workbook(path)
    if sheet not in book.sheetnames:
        # The installed Excel CLI edits rows/cells but cannot create a worksheet.
        # Create only its empty three-row e2cs schema, then write all business rows through CLI.
        page = book.create_sheet(sheet)
        for row in ([name for name, kind in fields], [name for name, kind in fields],
                    [kind for name, kind in fields]):
            page.append(row)
        page.cell(4, 1, 1)
        book.save(path)
    else:
        names = [cell.value for cell in book[sheet][2]]
        for name, kind in fields:
            if name in names:
                continue
            column = len(names) + 1
            for row, value in enumerate([name, name, kind], 1):
                # CLI set rejects selectors above its configured data header (recorded dry-run).
                # Extend only the e2cs schema here; values remain normal CLI data-row writes.
                book[sheet].cell(row, column, value)
            names.append(name)
        book.save(path)
    book.close()


def merge(file, sheet, rows):
    book = load_workbook(ROOT / 'config' / file, data_only=True)
    current = {row['ID']: row for row in records(book, sheet)}
    book.close()
    for row in rows:
        values = {name: ('{' + ','.join(str(v) for v in value) + '}' if isinstance(value, list)
                        else int(value) if isinstance(value, bool) else value)
                  for name, value in row.items()}
        if row['ID'] in current:
            values = {key: value for key, value in values.items() if current[row['ID']].get(key) != value}
            if not values:
                continue
            for field, value in values.items():
                actions.append((file, sheet, 'set', ['--key-field', 'ID', '--key', str(row['ID']),
                    '--field', field, '--value', str(value).lower() if isinstance(value, bool) else str(value)]))
        else:
            actions.append((file, sheet, 'insert', ['--values-json', json.dumps(values, ensure_ascii=False)]))


contract = json.loads((HERE.parent / 'b/configuration-contract.json').read_text(encoding='utf8'))
for sheet, rows in contract['sheets'].items():
    if sheet == 'HomeBuilding':
        continue
    file = 'propHomeBuilding.xlsx' if sheet.startswith('HomeBuilding') else 'propBlacksmith.xlsx'
    if sheet == 'BlacksmithRecipe':
        rows = [row for row in rows if row['ID'] >= 110101]
    if sheet == 'BlacksmithCost':
        rows = [row for row in rows if row['RecipeID'] >= 110101]
    merge(file, sheet, rows)

level_fields = [('ID', 'int'), ('AreaID', 'int'), ('Level', 'int'), ('NextID', 'int'),
                ('CostItemID', 'int'), ('CostAmount', 'int'), ('QualityWeights', 'List<int>'),
                ('RewardItemIDs', 'List<int>'), ('RewardAmounts', 'List<int>'), ('AllowUpgrade', 'bool')]
columns('propExplore.xlsx', 'ExploreLevel', level_fields)
levels = [row for row in source('tbadventurerandomeventlevel') if row['AreaId'] == 1]
merge('propExplore.xlsx', 'ExploreLevel', [dict(ID=row['ID'], AreaID=row['AreaId'], Level=row['Level'],
      NextID=next((n['ID'] for n in levels if n['Level'] == row['Level'] + 1), 0),
      CostItemID=row['UpgradeNeed']['Id'], CostAmount=row['UpgradeNeed']['Num'],
      QualityWeights=[w['Num'] for w in row['Weight']], RewardItemIDs=[r['Id'] for r in row['Reward']],
      RewardAmounts=[r['Num'] for r in row['Reward']], AllowUpgrade=row['Level'] == 1) for row in levels])
columns('propExploreDispatch.xlsx', 'ExploreDispatchEvent', [('RewardItemID', 'int'), ('RewardAmount', 'int')])
merge('propExploreDispatch.xlsx', 'ExploreDispatchEvent', [dict(ID=i, RewardItemID=item, RewardAmount=1)
                                                        for i, item in [(2, 77001), (3, 77011), (4, 76001)]])
columns('propExplore.xlsx', 'ExploreRandomEvent', [('Quality', 'int')])
events = [row for row in source('tbadventurerandomevent') if row['ID'] in [1, 2]]
battles = {row['ID']: row for row in source('tbbattle')}
merge('propExplore.xlsx', 'ExploreRandomEvent', [dict(ID=row['ID'], BattleID=row['TypeEffect']['BattleId'],
      RequiredTaskID=60432, AreaID=row['AreaId'], Quality=row['Quality'],
      CostItemID=battles[row['TypeEffect']['BattleId']]['BattleGroupCost']['Id'],
      CostAmount=battles[row['TypeEffect']['BattleId']]['BattleGroupCost']['Num'],
      RewardItemIDs=[r['Id'] for r in row['Reward']], RewardAmounts=[r['Num'] for r in row['Reward']],
      IconPath='Assets/Data/Widgets/BattleEntry/' + ('Images/expl_icon_45_1.png' if row['Quality']
                                                 else 'Random/expl_icon_45.png'))
      for row in events])

columns('propTask.xlsx', 'TaskSetting', [('CapabilityRequiredTaskID', 'int'), ('CapabilityTaskIDs', 'List<int>')])
merge('propTask.xlsx', 'TaskSetting', [dict(ID=1, CapabilityRequiredTaskID=60756,
                                           CapabilityTaskIDs=[60757, 60860, 60861, 60862, 60758])])

book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
texts = records(book, 'CommonText')
book.close()
number = max(row['NumID'] for row in texts)
existing_text = {row['ID'] for row in texts}
additions = [row for row in contract['texts'] if row['ID'] not in existing_text]
number = max([number] + [row['NumID'] for row in additions])
for line in (HERE.parent / 'a/CONFIG-CONTRACT.md').read_text(encoding='utf8').splitlines():
    if not line.startswith('|TEXT_'):
        continue
    alias, value = line.split('|')[1:3]
    if alias not in existing_text:
        number += 1
        additions.append(dict(ID=alias, NumID=number, Context=value))
extra = {
    'TEXT_GREEN_DUNGEON_NAME': battles[201002]['BattleName'],
    'TEXT_GREEN_DUNGEON_REWARD': '探索事件奖励：40钻石、1000金币（胜利后手动领取）',
}
for alias, value in extra.items():
    if alias not in existing_text:
        number += 1
        additions.append(dict(ID=alias, NumID=number, Context=value))
merge('propCommonText.xlsx', 'CommonText', additions)
text_ids = {row['ID']: row['NumID'] for row in texts + additions}

book = load_workbook(ROOT / 'config/propFight.xlsx', data_only=True)
models = {row['ID']: row for row in records(book, 'FightModel')}
rule = next(row for row in records(book, 'FightRule') if row['ID'] == 201001)
lanes = [row for row in records(book, 'FightLane') if row['StageID'] == 201001]
book.close()
groups = {row['ID']: row for row in source('tbmonstergroup')}
monsters = {row['ID']: row for row in source('tbmonster')}
green = battles[201002]
model_rows = []
for identity, alias in [(30092 + i, 30085 + i) for i in range(7)] + [(91096, 30086)]:
    original = monsters[identity]
    reference = monsters[alias]
    assert original['Model'] == reference['Model'] and original['AttackPlayId'] == reference['AttackPlayId']
    assert original['Skill'] == reference['Skill'] == []
    row = copy.deepcopy(models[alias])
    attributes = {entry['AttributeID']: entry['Min'] for entry in original['BaseAttributeRange']}
    row.update(ID=identity, AttackPlayID=original['AttackPlayId'], EnemyAttack=attributes[4100],
               EnemyHealth=attributes[4101], EnemyArmor=attributes[4107], Gold=original['Gold'],
               Level=original['MonsterLevel'], Column=original['Column'],
               IsBoss=original['MonsterQuality']['name'] == 'Boss',
               IsElite=original['MonsterQuality']['name'] == 'Elite')
    merge('propFight.xlsx', 'FightModel', [row])
    model_rows.append(dict(id=identity, alias=alias, sourceModel=original['Model']))
rule.update(ID=201002)
merge('propFight.xlsx', 'FightRule', [rule])
for lane in lanes:
    lane.update(ID=201002 * 100 + lane['Lane'], StageID=201002)
merge('propFight.xlsx', 'FightLane', lanes)
normal = groups[green['NormalMonsterGroup'][0]]['Monster']
elite = groups[green['EliteMonsterGroup'][0]]['Monster']
merge('propFight.xlsx', 'FightWave', [dict(ID=201002 * 100 + wave['Wave'], StageID=201002,
      Wave=wave['Wave'], Monsters=[], Health=[], DamageDivisor=1, MiddleMonsters=[], LowerMonsters=[],
      MinCount=wave['Num']['Min'], MaxCount=wave['Num']['Max'], WaveRule=wave['Rule']['value'],
      NormalMonsters=[r['Id'] for r in normal], NormalWeights=[r['Num'] for r in normal],
      EliteMonsters=[r['Id'] for r in elite], EliteWeights=[r['Num'] for r in elite]) for wave in green['WaveRule']])
book = load_workbook(ROOT / 'config/propRecruit.xlsx', data_only=True)
entry = next(row for row in records(book, 'BattleEntry') if row['ID'] == 201001)
book.close()
entry.update(ID=201002, RecommendPower=green['RecommendPower'], NameTextID=text_ids['TEXT_GREEN_DUNGEON_NAME'],
             DescriptionSourceTextID=text_ids['TEXT_GREEN_DUNGEON_REWARD'])
merge('propRecruit.xlsx', 'BattleEntry', [entry])

(OUTPUT / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
(HERE / 'green-model-aliases.json').write_text(json.dumps(model_rows, indent=2), encoding='utf8')
for index, (file, sheet, operation, args) in enumerate(actions):
    command = [str(CLI), '--project', str(ROOT / 'client'), '--format', 'json', 'excel', operation,
               '--file', str(ROOT / 'config' / file), '--sheet', sheet, '--header-row', '2', *args]
    for dry in [True, False]:
        process = subprocess.run(command + (['--dry-run'] if dry else []), capture_output=True,
                                 encoding='utf8', timeout=90)
        response = json.loads(process.stdout)
        (OUTPUT / f'{index:03}-{operation}-{"dry" if dry else "apply"}.json').write_text(
            json.dumps(dict(command=command, code=process.returncode, response=response,
                            stderr=process.stderr), ensure_ascii=False, indent=2), encoding='utf8')
        if process.returncode or not response.get('ok'):
            raise RuntimeError((file, sheet, args, response))
    print(json.dumps(dict(action=index + 1, total=len(actions), file=file, sheet=sheet)), flush=True)
