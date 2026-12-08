"""Verify the one-row hero-138 source merge and formal e2cs output using the prepared baseline."""
from io import BytesIO
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[5]
HERE = Path(__file__).resolve().parent


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def values(raw):
    book = load_workbook(BytesIO(raw), data_only=False)
    result = {sheet.title:[list(row) for row in sheet.values] for sheet in book}
    book.close()
    return result


def records(rows):
    return [dict(zip(rows[1], row)) for row in rows[3:] if row[0] is not None]


def verify_source(contract):
    backup = (HERE / 'propExploreDispatch-before.xlsx').read_bytes()
    assert sha(backup) == contract['baselineSourceSHA256'], 'Prepared binary source backup changed'
    before = json.loads((HERE / 'source-values-before.json').read_text(encoding='utf8'))
    assert values(backup) == before, 'Binary and semantic source baselines disagree'
    path = ROOT / contract['workbook']
    after_raw = path.read_bytes()
    after = values(after_raw)
    assert set(after) == set(before), 'Worksheet set changed'
    for sheet, rows in before.items():
        if sheet != contract['sheet']:
            assert after[sheet] == rows, (sheet, 'Non-target worksheet changed')
        else:
            assert after[sheet][:len(rows)] == rows, 'Preexisting target-sheet values or header changed'
            assert len(after[sheet]) == len(rows)+1, 'Must append exactly one source row'
    expected = dict(contract['proposedRow'])
    current = records(after[contract['sheet']])
    assert [row['ID'] for row in current] == contract['expectedHeroIDsAfter']
    assert current[-1] == expected
    setting = next(row for row in records(after['ExploreDispatchSetting']) if row['ID']==1)
    assert setting['MaxHeroes']==6 and setting['InitialPower']==contract['preserve']['InitialPower']
    with ZipFile(BytesIO(backup)) as old_zip, ZipFile(BytesIO(after_raw)) as new_zip:
        old_parts={name:sha(old_zip.read(name)) for name in old_zip.namelist()}
        new_parts={name:sha(new_zip.read(name)) for name in new_zip.namelist()}
    changed_parts=sorted(name for name in set(old_parts)|set(new_parts) if old_parts.get(name)!=new_parts.get(name))
    return dict(status='passed',scope='Source workbook only, not actual hero gameplay',
                binaryBackupIntact=True,nonTargetCellValuesExactlyPreserved=True,
                sourceBeforeSHA256=sha(backup),sourceAfterSHA256=sha(after_raw),
                insertedRow=expected,unchangedMaxHeroes=6,sourceZipPartsChanged=changed_parts,
                packagingNote='Whole XLSX bytes are expected to differ after one row insertion; changed ZIP parts are recorded separately from exact original cell values.')


def verify_export(contract, directory):
    original=json.loads((HERE/'hero-export-before.json').read_text(encoding='utf8'))
    path=directory/'ExploreDispatchHeroConfig.bytes'
    result=json.loads(path.read_text(encoding='utf-8-sig'))
    expected=dict(original['data'])
    expected['138']=contract['proposedRow']
    assert result['name']==original['name'] and result['data']==expected, 'Only hero 138 may be added to exported data'
    untouched=[]
    for name, record in contract['baselineFormalExports'].items():
        if name=='ExploreDispatchHeroConfig.bytes':
            continue
        target=directory/name
        assert target.is_file() and sha(target.read_bytes())==record['sha256'], (name,'Unrelated export changed')
        untouched.append(name)
    generated=ROOT/contract['generatedClass']['path']
    assert sha(generated.read_bytes())==contract['generatedClass']['sha256'], 'Generated class schema unexpectedly changed'
    return dict(status='passed',scope='Formal exported config only; world/UI and lawful funds require independent R',
                heroIDs=[125,129,133,138],newHeroRow=contract['proposedRow'],
                exportedHeroConfigSHA256=sha(path.read_bytes()),generatedClassSchemaUnchanged=True,
                unchangedOtherExportCount=len(untouched),MaxHeroesPreserved=6,nativeSlotCountExpected=6)


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--source',action='store_true')
    parser.add_argument('--output',type=Path)
    args=parser.parse_args()
    contract=json.loads((HERE/'contract.json').read_text(encoding='utf8'))
    report={}
    if args.source:
        report['source']=verify_source(contract)
    if args.output:
        directory=args.output/'json' if (args.output/'json').is_dir() else args.output
        report['export']=verify_export(contract,directory)
    assert report,'Specify --source and/or --output; this verifier never mutates formal inputs'
    (HERE/'verification-result.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
    print(json.dumps(report,ensure_ascii=False))


if __name__ == '__main__':
    main()
