"""Merge the bounded representative repair inputs and prepare one source-text repair."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
WORK = ROOT / 'client/Library/GameCLI/HeroSystem/completion/fixes'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    path = HERE / 'representative-resources.json'
    report = json.loads(path.read_bytes())
    before = sha(path)
    delta_path = WORK / 'representative-basics/resources-delta.json'
    delta = json.loads(delta_path.read_bytes())
    combined_path = WORK / 'effects-source-combined.json'
    originals = {}
    for file in [Path(report['effectSource']), Path(delta['effectSource'])]:
        for row in json.loads(file.read_bytes()):
            if row['name'] in originals:
                assert originals[row['name']] == row
            originals[row['name']] = row
    combined_path.write_text(json.dumps(list(originals.values()), ensure_ascii=False, indent=2), encoding='utf8')
    report['effectSource'] = str(combined_path)
    report['effectSourceSha256'] = sha(combined_path)
    for field, key in [('plays', 'ID'), ('particles', None)]:
        if key:
            rows = {row[key]: row for row in report[field]}
            for row in delta[field]:
                assert row[key] not in rows or row == rows[row[key]]
                rows[row[key]] = row
            report[field] = list(rows.values())
        else:
            report[field] = list(dict.fromkeys(report[field] + delta[field]))
    rows = {row['destination']: row for row in report['effectImports']['assets']}
    for row in delta['effectImports']['assets']:
        assert row['destination'] not in rows or row['sha256'] == rows[row['destination']]['sha256']
        rows[row['destination']] = row
    report['effectImports']['assets'] = list(rows.values())
    report.setdefault('reusedEffects', {}).update(delta['reusedEffects'])
    report['basicRepairDelta'] = dict(path=str(delta_path), sha256=sha(delta_path),
                                    bundleProvenance=delta['bundleProvenance'])
    path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    plan = dict(sheets=[dict(file='propCommonText.xlsx', sheet='CommonText', fields=[], rows=[
        dict(ID='TEXT_RECRUIT_DYNAMIC_ABANDON', Context='换一批')])],
        source='Original CallChangeBtn text, restore the original single-line caption',
        before='更换英雄', after='换一批')
    (WORK / 'text-plan.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf8')
    evidence = dict(resourceBefore=before, resourceAfter=sha(path), deltaSha256=sha(delta_path),
                    originalEffects=len(originals), imports=len(rows), models=len(report['models']),
                    sourcePlans=['representative-basics/config-plan.json', 'text-plan.json'], appliedAssets=False)
    (WORK / 'integration.json').write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(evidence))


if __name__ == '__main__':
    main()
