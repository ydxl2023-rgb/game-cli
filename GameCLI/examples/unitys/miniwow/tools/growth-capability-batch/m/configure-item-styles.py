"""Merge the reviewed original item presentation and text through the existing Excel writer."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent
writer = (HERE / 'configure.py').read_text(encoding='utf8')
scope = {'__file__': str(HERE / 'configure.py')}
exec(compile(writer.split('contract = json.loads')[0], str(HERE / 'configure.py'), 'exec'), scope)
columns, merge, root = scope['columns'], scope['merge'], scope['ROOT']
columns('propHomeBuilding.xlsx', 'HomeBuildingItem', [('SmallIconPath', 'string'), ('QualityFramePath', 'string')])
items = {row['Id']: row for row in scope['source']('tbitem')}
rows = []
for identity in [70008, 83003, 83008]:
    assert items[identity]['Quality']['value'] == 3
    rows.append(dict(ID=identity,
        SmallIconPath='Assets/Data/Widgets/Common/Icons/CommonIcon_small_zuanshi.png' if identity == 70008 else '',
        QualityFramePath='Assets/Data/Widgets/Common/Icons/common_bg_24.png'))
assert items[70008]['SmallIcon'] == 'ui://CommonIcon/small_zuanshi'
merge('propHomeBuilding.xlsx', 'HomeBuildingItem', rows)
texts = {
    'TEXT_EXPLORE_LEVEL_INSUFFICIENT': '{0}不足！',
    'TEXT_EXPLORE_HORN_LIMIT': '{0}已达上限',
    'TEXT_EXPLORE_HORN_CURRENCY': '{0}不足',
    'TEXT_EXPLORE_HORN_RECOVERY': '{0}分钟后，会恢复{1}个{2}',
    'TEXT_EXPLORE_HORN_SUCCESS': '已购买{0}个{1}',
    'TEXT_EXPLORE_HORN_REPLAY': '{0}购买已结算，请勿重复领取',
    'TEXT_EXPLORE_NUMBER_WAN': '{0}万',
    'TEXT_EXPLORE_NUMBER_YI': '{0}亿',
    'TEXT_EXPLORE_NUMBER_ZHAO': '{0}兆'
}
book = scope['load_workbook'](root / 'config/propCommonText.xlsx', data_only=True)
current = scope['records'](book, 'CommonText')
book.close()
by_alias = {row['ID']: row for row in current}
number = max(row['NumID'] for row in current)
additions = []
for alias, context in texts.items():
    if alias not in by_alias:
        number += 1
    additions.append(dict(ID=alias, NumID=by_alias[alias]['NumID'] if alias in by_alias else number,
                          Context=context))
merge('propCommonText.xlsx', 'CommonText', additions)
exec(compile(writer[writer.index("(OUTPUT / 'planned-actions.json')"):], str(HERE / 'configure.py'), 'exec'),
     dict(scope, model_rows=json.loads((HERE / 'green-model-aliases.json').read_text(encoding='utf8'))))
