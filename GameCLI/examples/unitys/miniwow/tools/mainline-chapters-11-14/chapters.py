"""Enable only the authorized chapter edges using the installed Excel provider."""
import json
import subprocess
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
client = root / 'client'
book = root / 'config/propTask.xlsx'
work = client / 'Library/GameCLI/MW078'
original = json.loads((root/'research/config-study/tables/tbchaptertask.json').read_bytes())
chapters = {r['ID']: r['TaskId'] for r in original}
assert [len(chapters[n]) for n in range(1,15)] == [18,5,4,5,5,4,6,5,6,5,5,5,9,14]
assert not any(any(row[4:]) for row in list(openpyxl.load_workbook(
    root/'config/propLanguage.xlsx',read_only=True).active.values)[3:])

def snapshot():
    workbook = openpyxl.load_workbook(book, read_only=True)
    values = {s.title: list(s.values) for s in workbook}
    workbook.close()
    return values

before = snapshot()
changes = []
for index, row in enumerate(before['TaskChapter'][3:],4):
    chapter = row[0]
    if chapter is None:
        continue
    assert list(map(int, row[2].strip('{}').split(','))) == chapters[chapter]
    expected = chapter + 1 if chapter < 14 else 0
    if row[3] != expected:
        assert chapter in (10,11,12,13) and row[3] == 0
        changes.append((index, expected))
        before['TaskChapter'][index-1] = (*row[:3],expected,*row[4:])

for dry in (True, False):
    for index, value in changes:
        command = [client/'Library/UnityCLI/UnityCLI.exe','--format','json','excel','set','--file',book,
                   '--sheet','TaskChapter','--row',str(index),'--col','D','--value',str(value)]
        result = subprocess.check_output(command + (['--dry-run'] if dry else []), cwd=client)
        (work/f'chapter-{value}-dry-{dry}.json').write_bytes(result)
        reply = json.loads(result)
        assert reply['ok'] and not reply['data']['issues'] and reply['data']['modified'] != dry
assert snapshot() == before
print('All sheet values checked, edges updated:',changes)

