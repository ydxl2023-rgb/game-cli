"""Apply the approved MW-055 workbook delta through the project Excel provider."""
import csv
import json
import subprocess
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
client = root / 'client'
book = root / 'config/propTask.xlsx'
work = client / 'Library/GameCLI/MW055'
work.mkdir(parents=True, exist_ok=True)
original = json.loads((root/'research/config-study/tables/tbchaptertask.json').read_bytes())
chapters = {r['ID']: r['TaskId'] for r in original}
ids = [i for n in range(15,27) for i in chapters[n]]
assert len(ids) == len(set(ids)) == 88 and ids[-1] == 62610
with (root/'tools/development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as f:
    assert [(int(r['chapter']),int(r['position']),int(r['task_id'])) for r in csv.DictReader(f)
            if 15 <= int(r['chapter']) <= 26] == [
            (n,p,t) for n in range(15,27) for p,t in enumerate(chapters[n],1)]
ticket = json.loads(subprocess.check_output(['node','tools/development-tasks/tasks-db.mjs','--get','MW-055'],cwd=root))
assert ids == ticket['original_task_ids'] == ticket['definition']['originalTaskIds']
assert not any(any(row[4:]) for row in list(openpyxl.load_workbook(
    root/'config/propLanguage.xlsx',read_only=True).active.values)[3:])

def snapshot():
    workbook = openpyxl.load_workbook(book, read_only=True)
    values = {}
    for sheet in workbook:
        sheet.reset_dimensions()
        values[sheet.title] = [list(row) for row in sheet.values]
    workbook.close()
    return values

before = snapshot()
changes = []
def update(sheet,row,col,old,new):
    values=before[sheet][row-1]
    index=ord(col)-65
    if values[index] != new:
        assert values[index] == old
        changes.append((sheet,row,col,new))
        values[index]=new

for index,row in enumerate(before['TaskChapter'][3:],4):
    n=row[0] if row else None
    if n is not None:
        assert list(map(int,row[2].strip('{}').split(','))) == chapters[n]
        if 15 <= n < 26:
            update('TaskChapter',index,'D',0,n+1)
        else:
            assert row[3] == (n+1 if n<15 else 0)
rows={r[0]:i for i,r in enumerate(before['Task'][3:],4) if r}
assert set(ids) <= rows.keys()
assert before['Task'][rows[62002]-1][14] == 1031001
update('Task',rows[62202],'O',1026001,1031001)
for dry in (True, False):
    for sheet,index,col,value in changes:
        command = [client/'Library/UnityCLI/UnityCLI.exe','--format','json','excel','set','--file',book,
                   '--sheet',sheet,'--row',str(index),'--col',col,'--value',str(value)]
        result = subprocess.check_output(command + (['--dry-run'] if dry else []), cwd=client)
        (work/f'{sheet}-{value}-dry-{dry}.json').write_bytes(result)
        reply = json.loads(result)
        assert reply['ok'] and not reply['data']['issues'] and reply['data']['modified'] != dry
assert snapshot() == before
print('88 tasks checked. Changes:',changes)
