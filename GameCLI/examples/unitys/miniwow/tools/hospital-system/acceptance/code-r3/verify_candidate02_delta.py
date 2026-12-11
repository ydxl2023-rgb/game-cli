"""Read-only comparison of frozen candidates and current independent check inputs."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
base = ROOT / 'client/Library/GameCLI/HospitalSystem'
old = json.loads((base / 'candidate01/manifest.json').read_text(encoding='utf8'))
new = json.loads((base / 'candidate02/manifest.json').read_text(encoding='utf8'))
before = {x['path']: x for x in old['files']}
after = {x['path']: x for x in new['files']}
changes = [dict(path=p, before=before.get(p), after=after.get(p))
           for p in sorted(before.keys() | after.keys()) if before.get(p) != after.get(p)]
expected = {'client/Assets/Editor/MiniwowHospitalWorldSetup.cs',
            'client/Assets/Scripts/Systems/Hospital/UI/UIHospital.cs'}
source_checks = []
for name in ['candidate02-code.json', 'candidate02-hospital-code.json',
             'candidate02-architecture.json', 'candidate02-editor-author-style.json']:
    report = json.loads((OUT / name).read_text(encoding='utf8'))
    mismatches = []
    for source in report['sources']:
        path = ROOT / 'client' / source['path']
        actual = hashlib.sha256(path.read_bytes()).hexdigest()
        if actual != source['sha256']:
            mismatches.append(dict(path=str(path), expected=source['sha256'], actual=actual))
    errors = [x for x in report.get('issues', []) if x['severity'] == 'error']
    source_checks.append(dict(report=name, sources=len(report['sources']), mismatches=mismatches,
                              errors=errors, passed=not errors and not mismatches))
passed = ({x['path'] for x in changes} == expected
          and old['policyDependencies'] == new['policyDependencies']
          and all(x['passed'] for x in source_checks))
result = dict(status='passed' if passed else 'failed', changes=changes,
              policyDependenciesUnchanged=old['policyDependencies'] == new['policyDependencies'],
              originalConfigurationAndFrameworkUnchanged=all(not x['path'].startswith((
                  'config/', 'client/Assets/Data/', 'client/LocalPackages/')) for x in changes),
              sourceChecks=source_checks)
(OUT / 'candidate02-delta-verification.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps(dict(status=result['status'], changedFiles=[x['path'] for x in changes],
                      checks=source_checks)))
