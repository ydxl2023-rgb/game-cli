"""Prepare or apply the reviewed inn source merge; never exports or drives Play Mode.

The default is a read-only plan. M owns --apply and serializes the shared Editor.
Excel data writes use the installed UnityCLI with a dry-run receipt before each write.
Only e2cs header cells use the prior reviewed schema-extension fallback.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

from openpyxl import load_workbook

from collect_contract import ROOT, HERE, workbook_records


def file_hash(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_snapshot(file):
    book = load_workbook(ROOT / 'config' / file, data_only=False)
    snapshot = {sheet.title: [[cell.value for cell in row] for row in sheet]
                for sheet in book}
    book.close()
    return snapshot


def prepare(contract):
    actions = []
    for sheet, rows in contract['sheets'].items():
        file = contract['files'][sheet]
        book = load_workbook(ROOT / 'config' / file, data_only=True)
        current = {row['ID']: row for row in workbook_records(book, sheet)}
        book.close()
        for row in rows:
            key = row['ID']
            if key in current:
                for field, value in row.items():
                    if field == 'ID' or current[key].get(field) == value:
                        continue
                    actions.append(dict(file=file, sheet=sheet, operation='set', key=key,
                                        field=field, value=value))
            else:
                actions.append(dict(file=file, sheet=sheet, operation='insert', values=row))
    return actions


def apply_schema(contract, output):
    for sheet, columns in contract['appendColumns'].items():
        path = ROOT / 'config' / contract['files'][sheet]
        book = load_workbook(path)
        names = [cell.value for cell in book[sheet][2]]
        changed = []
        for field, kind in columns:
            if field in names:
                continue
            column = len(names) + 1
            for row, value in enumerate([field, field, kind], 1):
                book[sheet].cell(row, column, value)
            names.append(field)
            changed.append(dict(column=column, field=field, type=kind))
        if changed:
            book.save(path)
        book.close()
        (output / (sheet + '-schema.json')).write_text(
            json.dumps(dict(file=str(path), changes=changed, mechanism='Existing e2cs header-only fallback'), indent=2),
            encoding='utf8')


def execute(actions, output):
    cli = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
    assert cli.is_file(), cli
    for index, action in enumerate(actions):
        command = [str(cli), '--project', str(ROOT / 'client'), '--format', 'json', 'excel',
                   action['operation'], '--file', str(ROOT / 'config' / action['file']),
                   '--sheet', action['sheet'], '--header-row', '2']
        if action['operation'] == 'set':
            command += ['--key-field', 'ID', '--key', str(action['key']), '--field', action['field'],
                        '--value', str(action['value'])]
        else:
            command += ['--values-json', json.dumps(action['values'], ensure_ascii=False)]
        for dry in [True, False]:
            process = subprocess.run(command + (['--dry-run'] if dry else []), capture_output=True,
                                     encoding='utf8', timeout=90)
            response = json.loads(process.stdout)
            receipt = dict(command=command, dryRun=dry, exitCode=process.returncode,
                           response=response, stderr=process.stderr)
            (output / f'{index:03}-{"dry" if dry else "apply"}.json').write_text(
                json.dumps(receipt, ensure_ascii=False, indent=2), encoding='utf8')
            if process.returncode or not response.get('ok'):
                raise RuntimeError(receipt)
        print(json.dumps(dict(action=index + 1, total=len(actions), sheet=action['sheet'])), flush=True)


def verify_preserved(contract, baseline):
    allowed = {}
    for sheet, rows in contract['sheets'].items():
        file = contract['files'][sheet]
        allowed[(file, sheet)] = {row['ID']: set(row) - {'ID'} for row in rows}
    changes = []
    for file, old_book in baseline.items():
        current = read_snapshot(file)
        assert set(current) == set(old_book), (file, 'worksheet additions/removals')
        for sheet, old_rows in old_book.items():
            new_rows = current[sheet]
            old_names = old_rows[1]
            new_names = new_rows[1]
            new_by_key = {row[0]: row for row in new_rows[3:] if row[0] is not None}
            for old_row in old_rows[3:]:
                if old_row[0] is None:
                    continue
                key = old_row[0]
                assert key in new_by_key, (file, sheet, key, 'removed')
                for column, field in enumerate(old_names):
                    if not field:
                        continue
                    old_value = old_row[column] if column < len(old_row) else None
                    new_value = new_by_key[key][new_names.index(field)]
                    if old_value == new_value:
                        continue
                    assert field in allowed.get((file, sheet), {}).get(key, set()), (file, sheet, key, field)
                    changes.append(dict(file=file, sheet=sheet, key=key, field=field,
                                        before=old_value, after=new_value))
    return changes


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    contract = json.loads((HERE / 'contract.json').read_text(encoding='utf8'))
    actions = prepare(contract)
    if not args.apply:
        (HERE / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
        print(json.dumps(dict(mode='read-only plan', actions=len(actions),
                             sheets={sheet: len(rows) for sheet, rows in contract['sheets'].items()})))
        return
    output = ROOT / 'client/Library/GameCLI/InnSystem/configuration' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True, exist_ok=False)
    files = sorted(set(contract['files'].values()))
    baseline = {file: read_snapshot(file) for file in files}
    before_hashes = {}
    for file in files:
        path = ROOT / 'config' / file
        before_hashes[file] = file_hash(path)
        shutil.copy2(path, output / file)
    (output / 'before-hashes.json').write_text(json.dumps(before_hashes, indent=2), encoding='utf8')
    (output / 'before-values.json').write_text(json.dumps(baseline, ensure_ascii=False, indent=2), encoding='utf8')
    (output / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
    apply_schema(contract, output)
    execute(actions, output)
    changes = verify_preserved(contract, baseline)
    result = dict(untargetedExistingValuesPreserved=True, changedExistingValues=changes,
                  beforeSHA256=before_hashes, afterSHA256={file: file_hash(ROOT / 'config' / file) for file in files})
    (output / 'preservation-result.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(applied=True, actions=len(actions), receipts=str(output))))


if __name__ == '__main__':
    main()
