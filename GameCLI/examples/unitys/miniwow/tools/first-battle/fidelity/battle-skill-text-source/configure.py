"""Normalize source skill names and add the original shared angle-bracket format through Excel CLI."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CLI = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
source = ROOT / 'config/propCommonText.xlsx'
backup = HERE / 'propCommonText.before.xlsx'
if backup.exists():
    raise RuntimeError('This one-off migration already has a backup; inspect before rerunning.')
shutil.copyfile(source, backup)
records = []


def invoke(action, arguments, dry=False):
    args = [str(CLI), '--project', str(ROOT / 'client'), '--format', 'json', 'excel', action,
            '--file', str(source), '--sheet', 'CommonText', '--header-row', '2', *arguments]
    if dry:
        args.append('--dry-run')
    run = subprocess.run(args, capture_output=True, encoding='utf8', timeout=30)
    value = json.loads(run.stdout)
    records.append({'args': args, 'exit': run.returncode, 'response': value, 'stderr': run.stderr})
    (HERE / 'config-migration.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf8')
    if not value['ok']:
        raise RuntimeError(value)
    return value


changes = [('319120', '瞬影连击'), ('319123', '沉重打击'), ('319124', '整装速射')]
for key, text in changes:
    invoke('row', ['--key-field', 'NumID', '--key', key])
    invoke('set', ['--key-field', 'NumID', '--key', key, '--field', 'Context', '--value', text], True)
new_row = json.dumps({'ID': 'TEXT_FIGHT_SKILL_NAME_FORMAT', 'NumID': 319132, 'Context': '<{0}>'}, ensure_ascii=False)
invoke('insert', ['--values-json', new_row], True)
for key, text in changes:
    invoke('set', ['--key-field', 'NumID', '--key', key, '--field', 'Context', '--value', text])
invoke('insert', ['--values-json', new_row])
result = {'beforeSha256': hashlib.sha256(backup.read_bytes()).hexdigest(),
          'afterSha256': hashlib.sha256(source.read_bytes()).hexdigest(), 'formatID': 319132,
          'changedNames': [key for key, _ in changes], 'exportPending': True}
(HERE / 'config-result.json').write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps(result))
