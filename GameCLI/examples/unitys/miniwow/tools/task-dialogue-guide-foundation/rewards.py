"""Stage the original automatic-use identities consumed by task rewards."""
from pathlib import Path
import json
import openpyxl

ROOT = Path(__file__).resolve().parents[2]
def table(name):
    return json.loads((ROOT/'research/config-study/tables'/f'{name}.json').read_bytes())

items = {item['Id'] for item in table('tbitem') if item['AutoUse']}
ids = sorted({r['Id'] for task in table('tbtask') for r in task['Reward']} & items)
book = openpyxl.load_workbook(ROOT/'config/propTask.xlsx')
settings = book['TaskSetting']
assert settings['E2'].value in (None, 'AutoUseItemIDs')
for index, value in enumerate(('Original automatic-use task items', 'AutoUseItemIDs', 'List<int>',
                               '{'+','.join(map(str,ids))+'}'), 1):
    settings.cell(index,5,value)
out = ROOT/'client/Library/GameCLI/MW076/propTask.xlsx'
out.parent.mkdir(exist_ok=True,parents=True)
book.save(out)
print(ids)
