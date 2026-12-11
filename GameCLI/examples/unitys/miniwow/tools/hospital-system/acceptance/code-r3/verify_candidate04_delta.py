"""Read-only review of narrowed hospital Sprite import and candidate02-to04 scope."""
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
BASE = ROOT / 'client/Library/GameCLI/HospitalSystem'
old = json.loads((BASE / 'candidate02/manifest.json').read_text(encoding='utf8'))
new = json.loads((BASE / 'candidate04/manifest.json').read_text(encoding='utf8'))
before = {x['path']: x for x in old['files']}
after = {x['path']: x for x in new['files']}
changes = [dict(path=p, before=before.get(p), after=after.get(p))
           for p in sorted(before.keys() | after.keys()) if before.get(p) != after.get(p)]
expected = {f'client/Assets/Data/Widgets/Common/Icons/{kind}_{tier}.png.meta'
            for kind in ['HpItem', 'HpMaterial'] for tier in range(2, 7)}
expected.update(['client/Assets/Editor/MiniwowHospitalSystemSetup.cs',
                 'tools/hospital-system/configuration/verify_export.py',
                 'tools/hospital-system/freeze_candidate.py',
                 'tools/hospital-ui/install-complete-ui.ps1',
                 'tools/hospital-ui/install-item-icons.ps1'])
native_path = BASE / 'item-icons-authoring/candidate04-final/native-write.json'
native = json.loads(native_path.read_text(encoding='utf8'))
recovery = json.loads((BASE / 'item-icons-authoring/candidate03-scope-recovery-retry/byte-exact-recovery.json').read_text(encoding='utf8'))
recovered = {row['path']: row for row in recovery['restored']}
evidence = []
for item in native['entries']:
    relative = 'client/' + item['path']
    path = ROOT / relative
    meta = Path(str(path) + '.meta')
    old_meta = Path(recovered[relative + '.meta']['original'])
    assert hashlib.sha256(old_meta.read_bytes()).hexdigest() == before[relative + '.meta']['sha256']
    prior_guid = re.search(r'^guid: (.+)$', old_meta.read_text(encoding='utf8'), re.MULTILINE).group(1)
    current_guid = re.search(r'^guid: (.+)$', meta.read_text(encoding='utf8'), re.MULTILINE).group(1)
    assert prior_guid == current_guid == item['guid']
    assert item['spriteLoadable'] and item['pngBytesRetained'] and item['guidRetained']
    assert before[relative] == after[relative]
    assert hashlib.sha256(path.read_bytes()).hexdigest() == after[relative]['sha256']
    evidence.append(dict(itemId=item['itemId'], path=relative, oldAndCurrentGuid=prior_guid,
                         pngUnchanged=True, nativeReportedSpriteLoadable=True,
                         changeRequired=item['changeRequired']))
expected_ids = {70001, *range(77001, 77007), *range(77101, 77107)}
assert {x['itemId'] for x in evidence} == expected_ids
assert len(evidence) == 13 and sum(x['changeRequired'] for x in evidence) == 10
assert {x['path'] for x in changes} == expected
assert old['policyDependencies'] == new['policyDependencies']
source_checks = []
for name in ['candidate04-code.json','candidate04-hospital-code.json',
             'candidate04-architecture.json','candidate04-editor-author-style.json']:
    report = json.loads((OUT / name).read_text(encoding='utf8'))
    mismatches = []
    for row in report['sources']:
        actual = hashlib.sha256((ROOT / 'client' / row['path']).read_bytes()).hexdigest()
        if actual != row['sha256']:
            mismatches.append(row['path'])
    errors = [x for x in report.get('issues',[]) if x['severity'] == 'error']
    source_checks.append(dict(report=name,sources=len(report['sources']),mismatches=mismatches,errors=errors))
result = dict(scopeStatus='passed',codeStatus='failed' if any(x['errors'] for x in source_checks) else 'passed',
              changes=changes,policyDependenciesUnchanged=True,nativeEvidence=str(native_path),
              nativeEvidenceSha256=hashlib.sha256(native_path.read_bytes()).hexdigest(),
              items=evidence,sourceChecks=source_checks,
              limits='Native load results are read from integrator raw evidence; R3 did not operate Unity. Static meta declarations are not runtime loading or UI proof.')
(OUT / 'candidate04-delta-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(scopeStatus=result['scopeStatus'],codeStatus=result['codeStatus'],changes=len(changes),
                      items=len(evidence),changedItems=sum(x['changeRequired'] for x in evidence))))
