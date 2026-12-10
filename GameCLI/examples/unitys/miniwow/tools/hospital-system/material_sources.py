"""Prepare hospital material-bubble source fields from original item jumps; apply only under M's lease."""
import argparse
import datetime
import importlib.util
import json
from pathlib import Path
import shutil
import sys

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/inn-system/configuration'))
from collect_contract import workbook_records
from merge_source import prepare, execute, apply_schema, read_snapshot, verify_preserved

TEXTS = {
    'TEXT_HOSPITAL_ITEM_COUNT': '拥有数量：{0}',
}


def contract():
    original = json.loads((ROOT / 'research/config-study/tables/tbitem.json').read_text(encoding='utf8'))
    by_id = {row['Id']: row for row in original}
    book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
    texts = workbook_records(book, 'CommonText')
    book.close()
    existing = {row['ID']: row for row in texts}
    next_id = max(row['NumID'] for row in texts) + 1
    additions = []
    for alias, text in TEXTS.items():
        identity = existing[alias]['NumID'] if alias in existing else next_id
        next_id += alias not in existing
        additions.append(dict(ID=alias, NumID=identity, Context=text))
    market_id = existing['TEXT_AUCTION_NPC']['NumID']
    assert existing['TEXT_AUCTION_NPC']['Context'] == '商人'
    materials = []
    for identity in range(77001, 77007):
        jumps = by_id[identity]['Jump']
        assert len(jumps) == 1 and jumps[0]['Id'] == 1022001 and jumps[0]['Desc'] == '商人'
        quality = by_id[identity]['Quality']['value']
        frame = f'Assets/Data/Widgets/Common/Icons/common_bg_{21 + quality}.png'
        assert (ROOT / 'client' / frame).is_file()
        materials.append(dict(ID=identity, SourceGuideID=jumps[0]['Id'], SourceTextID=market_id,
                              Tier=by_id[identity]['Tier'], QualityFramePath=frame))
    return dict(files={'HomeBuildingItem': 'propHomeBuilding.xlsx', 'CommonText': 'propCommonText.xlsx'},
                appendColumns={'HomeBuildingItem': [['SourceGuideID', 'int'], ['SourceTextID', 'int'],
                                                   ['Tier', 'int']]},
                sheets={'HomeBuildingItem': materials, 'CommonText': additions})


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    value = contract()
    actions = prepare(value)
    if not args.apply:
        print(json.dumps(dict(readOnly=True, actions=actions, originalJumpOnly=True), ensure_ascii=False))
        return
    output = ROOT / 'client/Library/GameCLI/HospitalSystem/configuration' / datetime.datetime.now(
        datetime.timezone.utc).strftime('%Y%m%d-%H%M%SZ-material-sources')
    output.mkdir(parents=True, exist_ok=False)
    files = sorted(set(value['files'].values()))
    baseline = {file: read_snapshot(file) for file in files}
    for file in files:
        shutil.copy2(ROOT / 'config' / file, output / file)
    (output / 'before-values.json').write_text(json.dumps(baseline, ensure_ascii=False), encoding='utf8')
    (output / 'contract.json').write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf8')
    apply_schema(value, output)
    specification = importlib.util.spec_from_file_location('existing_empty_cell_repair',
        ROOT / 'tools/inn-system/configuration/restore_empty_cells.py')
    repair = importlib.util.module_from_spec(specification)
    specification.loader.exec_module(repair)
    repair.HERE = output
    for flags in [[], ['--apply']]:
        sys.argv = ['existing_empty_cell_repair', '--run', str(output), *flags]
        repair.main()
    execute(actions, output)
    changes = verify_preserved(value, baseline)
    result = dict(passed=True, untargetedValuesPreserved=True, changedExistingValues=changes,
                  materialSourceRows=6, originalJumpOnly=True, receipts=str(output))
    (output / 'preservation-result.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(passed=True, untargetedValuesPreserved=True, receipts=str(output))))


if __name__ == '__main__':
    main()
