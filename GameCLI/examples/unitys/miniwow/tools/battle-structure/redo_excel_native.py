"""Correct the first Excel edit: restore this task's clean baseline, then use native dry-run/set."""
import hashlib
import json
import re
import subprocess

from migrate import ROOT, HERE, CLIENT, WORK, cli

rows = json.loads((HERE / 'EXCEL-MAPPING.json').read_text(encoding='utf-8'))
backup = WORK / 'excel-first-edit-preserved'
backup.mkdir(exist_ok=False)
generated = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in
    (CLIENT / 'Assets/Data/Jsons/Excels').glob('*.bytes')}
(HERE / 'EXCEL-FIRST-EXPORT-HASHES.json').write_text(json.dumps(generated, indent=2) + '\n', encoding='utf-8')
for name in sorted({row['book'] for row in rows}):
    path = ROOT / 'config' / name
    (backup / name).write_bytes(path.read_bytes())
    path.write_bytes(subprocess.check_output(['git', 'show', 'HEAD:GameCLI/examples/unitys/miniwow/config/' + name], cwd=ROOT))
for row in rows:
    column, number = re.fullmatch(r'([A-Z]+)([0-9]+)', row['cell']).groups()
    args = ['excel', 'set', '--file', str(ROOT / 'config' / row['book']), '--sheet', row['sheet'],
        '--row', number, '--col', column, '--value', row['new']]
    before = cli('excel', 'cell', '--file', str(ROOT / 'config' / row['book']), '--sheet', row['sheet'],
        '--row', number, '--col', column)
    assert before['cell']['value'] == row['old'], before
    preview = cli(*args, '--dry-run')
    assert not preview['modified'] and not preview['issues'], preview
    actual = cli(*args)
    assert actual['modified'] and not actual['issues'], actual
print(json.dumps({'nativeExcelChanges': len(rows), 'dryRunBeforeEverySet': True,
    'firstEditPreservedUnderLibrary': str(backup), 'next': 'formal e2cs export and identical bytes comparison'}))
