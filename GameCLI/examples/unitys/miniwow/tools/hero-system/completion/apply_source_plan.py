"""Project reviewed MW-070 rows into source workbooks, following build_growth.py.

Writes Excel source only. Existing cells outside the explicit plan are preserved;
generated C# and bytes still come exclusively from the existing e2cs export.
"""
import argparse
import datetime
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import sys

import openpyxl

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/explore-system/configuration'))
from prepare_regions import encode


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def equal(actual, expected):
    if isinstance(actual, float) and isinstance(expected, float):
        return math.isclose(actual, expected, rel_tol=1e-14, abs_tol=1e-12)
    return actual == expected or expected == '' and actual is None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('plans', nargs='+', type=Path)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    output = ROOT / 'client/Library/GameCLI/HeroSystem/completion/source-apply' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True, exist_ok=False)
    groups = {}
    for path in args.plans:
        for entry in json.loads(path.read_bytes())['sheets']:
            groups.setdefault(entry['file'], []).append(entry)
    reports = []
    for file, entries in groups.items():
        target = ROOT / 'config' / file
        assert target.resolve().parent == (ROOT / 'config').resolve() and target.suffix == '.xlsx'
        before = digest(target)
        shutil.copy2(target, output / file)
        book = openpyxl.load_workbook(target)
        original = {page.title: {cell.coordinate: cell.value for row in page for cell in row if cell.value is not None}
                    for page in book}
        allowed = set()
        changed = []
        for entry in entries:
            name = entry['sheet']
            page = book[name] if name in book else book.create_sheet(name)
            fields = {cell.value: cell.column for cell in page[2] if cell.value is not None}
            for field, kind in entry['fields']:
                if field not in fields:
                    column = max(fields.values(), default=0) + 1
                    fields[field] = column
                    for row, value in [(1, field), (2, field), (3, kind)]:
                        cell = page.cell(row, column, value)
                        allowed.add((name, cell.coordinate))
                else:
                    assert page.cell(3, fields[field]).value == kind, (name, field, 'schema conflict')
            identities = {}
            for index in range(4, page.max_row + 1):
                identity = page.cell(index, fields['ID']).value
                if identity is not None:
                    assert identity not in identities, (name, identity, 'duplicate ID')
                    identities[identity] = index
            for row in entry['rows']:
                index = identities.get(row['ID'])
                if index is None:
                    index = page.max_row + 1
                    identities[row['ID']] = index
                for field, value in row.items():
                    assert field in fields, (name, field)
                    encoded = encode(value)
                    # Keep source field types; list and string encodings match the existing exporter.
                    if isinstance(value, (list, tuple)):
                        value = encoded
                    cell = page.cell(index, fields[field])
                    allowed.add((name, cell.coordinate))
                    if cell.value != value:
                        changed.append(dict(sheet=name, id=row['ID'], field=field, old=cell.value, new=value))
                        cell.value = value
        for name, cells in original.items():
            for coordinate, value in cells.items():
                assert (name, coordinate) in allowed or book[name][coordinate].value == value, (name, coordinate)
        if args.apply:
            temporary = target.with_name(target.stem + '.completion.tmp.xlsx')
            book.save(temporary)
            book.close()
            verified = openpyxl.load_workbook(temporary)
            try:
                for entry in entries:
                    page = verified[entry['sheet']]
                    fields = {cell.value: cell.column for cell in page[2] if cell.value is not None}
                    ids = {page.cell(i, fields['ID']).value: i for i in range(4, page.max_row + 1)}
                    for row in entry['rows']:
                        for field, value in row.items():
                            expected = encode(value) if isinstance(value, (list, tuple)) else value
                            actual = page.cell(ids[row['ID']], fields[field]).value
                            assert equal(actual, expected), (entry['sheet'], row['ID'], field)
                for name, cells in original.items():
                    for coordinate, value in cells.items():
                        assert (name, coordinate) in allowed or equal(verified[name][coordinate].value, value)
            finally:
                verified.close()
            assert digest(target) == before, 'Source changed during projection'
            os.replace(temporary, target)
        else:
            book.close()
        reports.append(dict(file=file, before=before, after=digest(target), changes=changed))
    result = dict(applied=args.apply, plans=[str(path) for path in args.plans], files=reports)
    (output / 'readback.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(output=str(output), applied=args.apply,
                          changes={entry['file']: len(entry['changes']) for entry in reports})))


if __name__ == '__main__':
    main()
