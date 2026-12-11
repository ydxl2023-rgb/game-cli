"""Read-only final frozen delta and independent check-input audit."""
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
BASE=ROOT/'client/Library/GameCLI/HospitalSystem'
old=json.loads((BASE/'candidate05/manifest.json').read_text(encoding='utf8'))
new=json.loads((BASE/'candidate06/manifest.json').read_text(encoding='utf8'))
before={x['path']:x for x in old['files']}
after={x['path']:x for x in new['files']}
changes=[dict(path=p,before=before.get(p),after=after.get(p)) for p in sorted(before.keys()|after.keys())
         if before.get(p)!=after.get(p)]
pre=json.loads((OUT/'candidate06-pre-freeze-style.json').read_text(encoding='utf8'))
expected={'client/'+x['path'] for x in pre['sources'] if not x['path'].endswith('MiniwowHospitalSystemSetup.cs')}
expected.add('client/Assets/Scenes/Home.unity')
assert {x['path'] for x in changes}==expected and len(changes)==6
assert old['policyDependencies']==new['policyDependencies']
checks=[]
for name in ['candidate06-pre-freeze-style.json','candidate06-editor-author-style.json',
             'candidate06-code.json','candidate06-hospital-code.json','candidate06-architecture.json']:
    report=json.loads((OUT/name).read_text(encoding='utf8'))
    mismatches=[x['path'] for x in report['sources'] if
                hashlib.sha256((ROOT/'client'/x['path']).read_bytes()).hexdigest()!=x['sha256']]
    errors=[x for x in report.get('issues',[]) if x['severity']=='error']
    assert not mismatches and not errors
    checks.append(dict(report=name,sources=len(report['sources']),mismatches=mismatches,errors=errors))
native=json.loads((BASE/'candidate06-world/native-write.json').read_text(encoding='utf8'))
assert [int(x.split('-')[-2]) for x in native['worldFeedbackGroups']]==[1024284039,1857048055,607102632]
result=dict(status='passed',changes=changes,policyDependenciesUnchanged=True,sourceChecks=checks,
            entityEconomyConfigurationPNGPrefabPackageAndInnEquipmentViewSourceUnchanged=True,
            nativeWorldFeedbackGroups=native['worldFeedbackGroups'])
(OUT/'candidate06-delta-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(status='passed',changes=len(changes),checks=checks)))
