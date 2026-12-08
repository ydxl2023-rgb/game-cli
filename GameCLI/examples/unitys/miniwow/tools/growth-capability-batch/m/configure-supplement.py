"""Use the same reviewed CLI writer for the required horn supply and original quality frames."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent
writer = (HERE / 'configure.py').read_text(encoding='utf8')
scope = {'__file__': str(HERE / 'configure.py')}
exec(compile(writer.split('contract = json.loads')[0], str(HERE / 'configure.py'), 'exec'), scope)
columns = scope['columns']
merge = scope['merge']
root = scope['ROOT']
source = scope['source']
records = scope['records']
load_workbook = scope['load_workbook']

contract = json.loads((HERE.parent / 'b/configuration-contract.json').read_text(encoding='utf8'))
columns('propBlacksmith.xlsx', 'BlacksmithRecipe', [('QualityFramePath', 'string')])
merge('propBlacksmith.xlsx', 'BlacksmithRecipe', [dict(ID=row['ID'], QualityFramePath=row['QualityFramePath'])
                                               for row in contract['sheets']['BlacksmithRecipe']])
native = source('tbglobal')[0]['AdventureRandomEventStamina']
horn = dict(ID=1, CostItemID=native['CostItemID'], CostAmount=native['CostItemNum'],
            DayBuyLimit=native['DayBuyLimit'], OnceBuyNum=native['OnceBuyNum'], ItemID=native['ItemID'],
            Capacity=native['Limit'], RefreshSeconds=native['RefreshTime'], RefreshAmount=native['RefreshNum'],
            ResetUtcOffsetHours=8)
columns('propExplore.xlsx', 'ExploreHornSetting', [(key, 'int') for key in horn])
merge('propExplore.xlsx', 'ExploreHornSetting', [horn])
merge('propExplore.xlsx', 'ExploreRandomEvent', [dict(ID=1, IconPath='Assets/Data/Widgets/BattleEntry/Random/expl_icon_45.png')])
building = contract['homeBuildingOriginal']
merge('propHomeBuilding.xlsx', 'HomeBuilding', [dict(ID=60002, FeatureID=building['Feature']['value'],
      NameTextID=30601, NpcNameTextID=30642, InitialModel=building['InitialModelPath'],
      EntryGuideID=building['JumpType'], ConversationID=building['GuideConversationID'])])
merge('propHomeBuilding.xlsx', 'HomeBuildingItem', contract['sheets'].get('HomeBuildingItem', []))
book = load_workbook(root / 'config/propCommonText.xlsx', data_only=True)
current = records(book, 'CommonText')
book.close()
number = max(row['NumID'] for row in current)
present = {row['ID'] for row in current}
texts = {}
for line in (HERE.parent / 'a/CONFIG-CONTRACT.md').read_text(encoding='utf8').splitlines():
    if line.startswith('|TEXT_'):
        alias, value = line.split('|')[1:3]
        texts[alias] = value
texts.update(TEXT_BLACKSMITH_LEVEL='{0}级 铁匠铺', TEXT_BUILDING_BOSS_REQUIREMENT='升级条件：通关 {0}',
             TEXT_BUILDING_UPGRADE_REJECTED='升级未完成，请检查升级条件、金币和当前等级',
             TEXT_BUILDING_UPGRADE_SUCCESS='建筑升级完成')
declared_texts = contract.get('texts', []) + contract.get('textAdditions', [])
texts.update({row['ID']: row['Context'] for row in declared_texts})
explicit_ids = {row['ID']: row['NumID'] for row in declared_texts if 'NumID' in row}
additions = []
for alias, value in texts.items():
    if alias not in present:
        if alias not in explicit_ids:
            number += 1
        additions.append(dict(ID=alias, NumID=explicit_ids.get(alias, number), Context=value))
merge('propCommonText.xlsx', 'CommonText', additions)
exec(compile(writer[writer.index("(OUTPUT / 'planned-actions.json')"):], str(HERE / 'configure.py'), 'exec'),
     dict(scope, model_rows=json.loads((HERE / 'green-model-aliases.json').read_text(encoding='utf8'))))
