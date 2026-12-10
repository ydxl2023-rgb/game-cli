"""Apply the hospital-only source delta with the existing native Excel merge mechanism."""
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import sys

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/inn-system/configuration'))
from merge_source import prepare, execute, apply_schema, read_snapshot, verify_preserved

TEXTS = {
    'TEXT_HOSPITAL_AUTO_ON': '自动生产：开启',
    'TEXT_HOSPITAL_AUTO_OFF': '自动生产：关闭',
    'TEXT_HOSPITAL_WAIT_FULL': '里面的人快点啊！疼死啦！',
    'TEXT_HOSPITAL_WAIT_MEDICINE': '该补货了！',
    'TEXT_HOSPITAL_WAIT_GOLD': '我破产了，打钱！',
    'TEXT_HOSPITAL_WAIT_BUSY': '当前无法治疗',
    'TEXT_HOSPITAL_WAIT_LOCKED': '我需要进医院治疗一下！',
    'TEXT_HOSPITAL_PRODUCTION_REJECTED': '原料不足或配方尚未开放',
    'TEXT_HOSPITAL_WAIT_HERO': '{0}：{1}',
}


def main():
    output = ROOT / 'client/Library/GameCLI/HospitalSystem/configuration' / datetime.datetime.now(
        datetime.timezone.utc).strftime('%Y%m%d-%H%M%SZ')
    output.mkdir(parents=True, exist_ok=False)
    book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
    rows = list(book['CommonText'].values)[3:]
    existing = {row[0]: row for row in rows if row[0]}
    next_id = max(row[1] for row in rows if row[0]) + 1
    texts = []
    for alias, value in TEXTS.items():
        identity = existing[alias][1] if alias in existing else next_id
        next_id += alias not in existing
        texts.append(dict(ID=alias, NumID=identity, Context=value))
    book.close()
    contract = dict(files={'HomeBuildingGoods': 'propHomeBuilding.xlsx',
                           'HomeHospitalSetting': 'propHomeBuilding.xlsx',
                           'CommonText': 'propCommonText.xlsx'},
        appendColumns={'HomeHospitalSetting': [['AutoTargetCount', 'int'], ['AutoBatchSeconds', 'float']]},
        sheets={'HomeBuildingGoods': [dict(ID=(60018000 + level) * 10 + 1, RecoveryPercent=5)
                                     for level in range(51, 201)],
                'HomeHospitalSetting': [dict(ID=60018, AutoTargetCount=10, AutoBatchSeconds=3)],
                'CommonText': texts})
    files = sorted(set(contract['files'].values()))
    baseline = {file: read_snapshot(file) for file in files}
    hashes = {}
    for file in files:
        path = ROOT / 'config' / file
        hashes[file] = hashlib.sha256(path.read_bytes()).hexdigest()
        shutil.copy2(path, output / file)
    (output / 'before-values.json').write_text(json.dumps(baseline, ensure_ascii=False, indent=2), encoding='utf8')
    (output / 'contract.json').write_text(json.dumps(contract, ensure_ascii=False, indent=2), encoding='utf8')
    actions = prepare(contract)
    (output / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
    apply_schema(contract, output)
    execute(actions, output)
    changes = verify_preserved(contract, baseline)
    result = dict(beforeSHA256=hashes, untargetedExistingValuesPreserved=True,
                  changedExistingValues=changes, receipts=str(output),
                  approvedHospitalRecoveryCorrections=150, newTextAliases=list(TEXTS))
    (output / 'preservation-result.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    (Path(__file__).parent / 'CONFIGURATION-MERGE.json').write_text(
        json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(applied=True, actions=len(actions), receipts=str(output))))


if __name__ == '__main__':
    main()
