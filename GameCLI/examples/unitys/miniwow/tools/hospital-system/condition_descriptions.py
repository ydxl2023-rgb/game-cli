"""Reuse existing original-region text for hospital MapId conditions, retaining every unlock gate."""
import argparse
import datetime
import json
from pathlib import Path
import shutil
import sys

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/inn-system/configuration'))
from collect_contract import workbook_records
from merge_source import prepare, execute, read_snapshot, verify_preserved


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--verify-output', type=Path)
    args = parser.parse_args()
    book = load_workbook(ROOT / 'config/propHomeBuilding.xlsx', data_only=True)
    rows = workbook_records(book, 'HomeBuildingCondition')
    book.close()
    existing = {row['Value']: row['DescriptionTextID'] for row in rows
                if row['OwnerID'] // 1000 == 60017 and row['Type'] == 1}
    targets = [dict(ID=row['ID'], DescriptionTextID=existing[row['Value']]) for row in rows
               if row['OwnerID'] // 1000 == 60018 and row['Type'] == 1]
    assert len(targets) == 15 and all(row['DescriptionTextID'] > 0 for row in targets)
    contract = dict(files={'HomeBuildingCondition': 'propHomeBuilding.xlsx'}, appendColumns={},
                    sheets={'HomeBuildingCondition': targets})
    if args.verify_output:
        directory = args.verify_output / 'json'
        table = json.loads((directory / 'HomeBuildingConditionConfig.bytes').read_text(encoding='utf8'))['data']
        common = json.loads((directory / 'CommonTextConfig.bytes').read_text(encoding='utf8'))['data']
        language = json.loads((directory / 'LanguageConfig.bytes').read_text(encoding='utf8'))['data']
        for row in targets:
            actual = table[str(row['ID'])]
            assert actual['DescriptionTextID'] == row['DescriptionTextID']
            assert language[str(common[str(actual['DescriptionTextID'])]['Context'])]
        print(json.dumps(dict(passed=True, hospitalMapDescriptions=15, unlockGatesUnchanged=True)))
        return
    actions = prepare(contract)
    if not args.apply:
        print(json.dumps(dict(readOnly=True, actions=actions, reusedExistingInnRegionText=True)))
        return
    output = ROOT / 'client/Library/GameCLI/HospitalSystem/configuration' / datetime.datetime.now(
        datetime.timezone.utc).strftime('%Y%m%d-%H%M%SZ-region-descriptions')
    output.mkdir(parents=True, exist_ok=False)
    baseline = {'propHomeBuilding.xlsx': read_snapshot('propHomeBuilding.xlsx')}
    shutil.copy2(ROOT / 'config/propHomeBuilding.xlsx', output / 'propHomeBuilding.xlsx')
    (output / 'before-values.json').write_text(json.dumps(baseline, ensure_ascii=False), encoding='utf8')
    (output / 'contract.json').write_text(json.dumps(contract, indent=2), encoding='utf8')
    execute(actions, output)
    changes = verify_preserved(contract, baseline)
    result = dict(passed=True, changedDescriptions=len(changes), gatesAndOtherSourceValuesPreserved=True,
                  reusedExistingInnRegionText=True, receipts=str(output))
    (output / 'preservation-result.json').write_text(json.dumps(result, indent=2), encoding='utf8')
    print(json.dumps(result))


if __name__ == '__main__':
    main()
