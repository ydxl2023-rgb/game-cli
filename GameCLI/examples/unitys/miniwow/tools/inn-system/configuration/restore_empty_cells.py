"""Restore only two non-target empty-string XLSX cells from this run's exact source backup.

The e2cs schema fallback's openpyxl save normalizes inline empty strings to empty
cells. This narrowly repairs G33/G35 from the before-merge workbook without
rewriting any other worksheet content. M owns --apply and the shared source files.
"""
import argparse
import hashlib
from io import BytesIO
import json
from pathlib import Path
import re
import shutil
from zipfile import ZipFile
import xml.etree.ElementTree as ET

from openpyxl import load_workbook

from collect_contract import ROOT, HERE
from merge_source import verify_preserved


def digest(data):
    return hashlib.sha256(data).hexdigest()


def cell_pattern(coordinate):
    return re.compile(r'<(?P<tag>(?:[A-Za-z_][\w.-]*:)?c)\b[^>]*\br="' + re.escape(coordinate)
                      + r'"[^>]*?(?:/>|>.*?</(?:[A-Za-z_][\w.-]*:)?c>)', re.DOTALL)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--run', type=Path, required=True)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    backup = args.run / 'propHomeBuilding.xlsx'
    current = ROOT / 'config/propHomeBuilding.xlsx'
    baseline = json.loads((args.run / 'before-values.json').read_text(encoding='utf8'))
    originals = baseline['propHomeBuilding.xlsx']['HomeBuildingItem']
    fields = originals[1]
    assert fields[6] == 'SmallIconPath'
    # These are the two exact cells found in the current run; do not broaden the repair.
    expected = {'G33': 83008, 'G35': 83003}
    book = load_workbook(current, data_only=False)
    for coordinate, identity in expected.items():
        row = int(coordinate[1:])
        assert originals[row - 1][0] == identity and originals[row - 1][6] == ''
        assert book['HomeBuildingItem'][f'A{row}'].value == identity
        assert book['HomeBuildingItem'][coordinate].value in (None, '')
    book.close()
    ns = {'x': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
    with ZipFile(backup) as old_zip, ZipFile(current) as new_zip:
        workbook = ET.fromstring(new_zip.read('xl/workbook.xml'))
        sheets = workbook.find('x:sheets', ns)
        index = next(index + 1 for index, sheet in enumerate(sheets) if sheet.attrib['name'] == 'HomeBuildingItem')
        entry = f'xl/worksheets/sheet{index}.xml'
        old_xml = old_zip.read(entry).decode('utf8')
        current_xml = new_zip.read(entry).decode('utf8')
        patched_xml = current_xml
        repairs = []
        for coordinate, identity in expected.items():
            pattern = cell_pattern(coordinate)
            source = list(pattern.finditer(old_xml))
            target = list(pattern.finditer(patched_xml))
            assert len(source) == len(target) == 1, coordinate
            source = source[0]
            target = target[0]
            assert len(re.findall(r'<(?:[A-Za-z_][\w.-]*:)?c\b', source.group(0))) == 1
            assert len(re.findall(r'<(?:[A-Za-z_][\w.-]*:)?c\b', target.group(0))) == 1
            source_prefix = source.group('tag')[:-1]
            target_prefix = target.group('tag')[:-1]
            replacement = source.group(0)
            if source_prefix != target_prefix:
                replacement = replacement.replace('<' + source_prefix, '<' + target_prefix)
                replacement = replacement.replace('</' + source_prefix, '</' + target_prefix)
            repairs.append(dict(coordinate=coordinate, identity=identity,
                                beforeXML=target.group(0), restoredXML=replacement))
            patched_xml = patched_xml[:target.start()] + replacement + patched_xml[target.end():]
        # Prove the string surgery affected only the selected c nodes.
        stripped_before = current_xml
        stripped_after = patched_xml
        for coordinate in expected:
            stripped_before = cell_pattern(coordinate).sub('', stripped_before)
            stripped_after = cell_pattern(coordinate).sub('', stripped_after)
        assert stripped_before == stripped_after
        output = BytesIO()
        with ZipFile(output, 'w') as result:
            for info in new_zip.infolist():
                result.writestr(info, patched_xml.encode('utf8') if info.filename == entry else new_zip.read(info.filename))
    patched_bytes = output.getvalue()
    proof = load_workbook(BytesIO(patched_bytes), data_only=False)
    assert all(proof['HomeBuildingItem'][coordinate].value == '' for coordinate in expected)
    proof.close()
    receipt = dict(scope='Restore only the two non-target empty strings normalized by the source schema save',
                   run=str(args.run.resolve()), backupSHA256=digest(backup.read_bytes()),
                   beforeSHA256=digest(current.read_bytes()), afterSHA256=digest(patched_bytes),
                   untouchedWorksheetXMLIdentical=True, repairs=repairs, applied=args.apply)
    if args.apply:
        preserved = args.run / 'propHomeBuilding-before-empty-cell-restore.xlsx'
        assert not preserved.exists(), preserved
        shutil.copy2(current, preserved)
        current.write_bytes(patched_bytes)
        contract = json.loads((HERE / 'contract.json').read_text(encoding='utf8'))
        changes = verify_preserved(contract, baseline)
        receipt['baselineValueVerification'] = dict(untargetedExistingValuesPreserved=True,
                                                   approvedExistingValueChanges=len(changes))
    (args.run / ('empty-cell-restore-apply.json' if args.apply else 'empty-cell-restore-plan.json')).write_text(
        json.dumps(receipt, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(receipt, ensure_ascii=False))


if __name__ == '__main__':
    main()
