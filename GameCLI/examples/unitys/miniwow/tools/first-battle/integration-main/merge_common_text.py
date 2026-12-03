"""Merge branch-only battle texts into the published main table through UnityCLI."""
from pathlib import Path
import argparse
import io
import json
import subprocess
import openpyxl

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'client/Library/MW024Merge'
CLI = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
PREFIX = 'GameCLI/examples/unitys/miniwow/'
MAIN = 'f3439906'


def rows(ref):
    raw = subprocess.check_output(['git', 'show', ref + ':' + PREFIX + 'config/propCommonText.xlsx'])
    book = openpyxl.load_workbook(io.BytesIO(raw), read_only=True)
    book.worksheets[0].reset_dimensions()
    result = [list(row[:3]) for row in list(book.worksheets[0].iter_rows(values_only=True))[3:]
              if row[0] is not None]
    book.close()
    return result


def invoke(file, sheet, action, arguments, dry):
    command = [str(CLI), '--project', str(ROOT / 'client'), '--format', 'json', 'excel', action,
               '--file', str(file), '--sheet', sheet, '--header-row', '2', *arguments]
    if dry:
        command.append('--dry-run')
    result = subprocess.run(command, capture_output=True, encoding='utf-8', errors='replace', timeout=45)
    value = json.loads(result.stdout)
    with (OUT / 'excel-operations.jsonl').open('a', encoding='utf-8') as log:
        log.write(json.dumps({'command': command, 'exit': result.returncode, 'result': value,
                              'stderr': result.stderr}, ensure_ascii=False) + '\n')
    if result.returncode or not value['ok']:
        raise RuntimeError(value)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    main_rows = rows(MAIN)
    existing = {row[0] for row in main_rows}
    ids = {row[1] for row in main_rows}
    additions = []
    mapping = {}
    for row in rows('488c155'):
        if row[0] in existing:
            continue
        assert 309000 <= row[1] < 310000, row
        assert row[1] + 10000 not in ids, row
        mapping[row[1]] = row[1] + 10000
        additions.append([row[0], row[1] + 10000, row[2]])
    references = []
    # Only these branch-owned tables refer to the branch's old battle IDs.
    # The published HomeSettlement table deliberately retains its main IDs.
    for name in ('propFight.xlsx', 'propRecruit.xlsx'):
        raw = subprocess.check_output(['git', 'show', '488c155:' + PREFIX + 'config/' + name])
        book = openpyxl.load_workbook(io.BytesIO(raw), read_only=True)
        for sheet in book:
            sheet.reset_dimensions()
            data = list(sheet.iter_rows(values_only=True))
            fields = data[1]
            for row in data[3:]:
                if row[0] is None:
                    continue
                for index, value in enumerate(row):
                    if type(value) is int and value in mapping:
                        assert str(fields[index]).endswith('TextID'), (name, fields[index], value)
                        references.append({'file': name, 'sheet': sheet.title, 'key': row[0],
                                           'keyField': fields[0], 'field': fields[index],
                                           'old': value, 'new': mapping[value]})
        book.close()
    plan = {'publishedMain': subprocess.check_output(['git', 'rev-parse', MAIN], text=True).strip(),
            'battleBranch': '488c155', 'additions': additions, 'idRemap': mapping, 'references': references}
    (OUT / 'text-merge-plan.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    current_book = openpyxl.load_workbook(ROOT / 'config/propCommonText.xlsx', read_only=True)
    current_book.worksheets[0].reset_dimensions()
    current_rows = {row[0]: list(row[:3]) for row in
                    list(current_book.worksheets[0].iter_rows(values_only=True))[3:] if row[0] is not None}
    current_book.close()
    for alias, number, context in additions:
        if alias in current_rows:
            assert current_rows[alias] == [alias, number, context]
            continue
        invoke(ROOT / 'config/propCommonText.xlsx', 'CommonText', 'insert',
               ['--values-json', json.dumps({'ID': alias, 'NumID': number, 'Context': context},
                                           ensure_ascii=False)], not args.write)
    for row in references:
        invoke(ROOT / 'config' / row['file'], row['sheet'], 'set',
               ['--key-field', row['keyField'], '--key', str(row['key']),
                '--field', row['field'], '--value', str(row['new'])], not args.write)
    print(json.dumps({'dryRun': not args.write, 'additions': len(additions), 'references': len(references)}))


if __name__ == '__main__':
    main()
