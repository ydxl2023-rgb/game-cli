"""Preserve existing localized strings and give source raw skill names distinct presentation references."""
from pathlib import Path
import json
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CLI = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
backup = HERE / 'propFight.before.xlsx'
if backup.exists():
    raise RuntimeError('Inspect the existing one-off migration backup before rerunning.')
shutil.copyfile(ROOT / 'config/propFight.xlsx', backup)
records = []


def invoke(file, sheet, action, arguments, dry=False):
    args = [str(CLI), '--project', str(ROOT / 'client'), '--format', 'json', 'excel', action,
            '--file', str(ROOT / 'config' / file), '--sheet', sheet, '--header-row', '2', *arguments]
    if dry:
        args.append('--dry-run')
    run = subprocess.run(args, capture_output=True, encoding='utf8', timeout=30)
    value = json.loads(run.stdout)
    records.append({'args': args, 'exit': run.returncode, 'response': value, 'stderr': run.stderr})
    (HERE / 'config-preserve-migration.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf8')
    if not value['ok']:
        raise RuntimeError(value)


changes = [('309120', '瞬影连击', 2002901, 'TEXT_FIGHT_KAI_SKILL_NAME', 309133),
           ('309123', '沉重打击', 2002501, 'TEXT_FIGHT_GALEN_SKILL_NAME', 309134),
           ('309124', '整装速射', 2003301, 'TEXT_FIGHT_TOBY_SKILL_NAME', 309135)]
for dry in (True, False):
    for old_key, text, play, name, identity in changes:
        invoke('propCommonText.xlsx', 'CommonText', 'set',
               ['--key-field', 'NumID', '--key', old_key, '--field', 'Context', '--value', '<' + text + '>'], dry)
        invoke('propCommonText.xlsx', 'CommonText', 'insert',
               ['--values-json', json.dumps({'ID': name, 'NumID': identity, 'Context': text}, ensure_ascii=False)], dry)
        invoke('propFight.xlsx', 'FightPlay', 'set',
               ['--key-field', 'ID', '--key', str(play), '--field', 'NameTextID', '--value', str(identity)], dry)
print('Preserved previous localized values; raw skill-name references migrated. Normal export is next.')
