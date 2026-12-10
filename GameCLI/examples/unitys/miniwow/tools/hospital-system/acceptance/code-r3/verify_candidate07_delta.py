"""Read-only frozen candidate07 scope, byte copies and check-input audit."""
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
BASE=ROOT/'client/Library/GameCLI/HospitalSystem'
a=json.loads((BASE/'candidate06/manifest.json').read_text(encoding='utf8'))
b=json.loads((BASE/'candidate07/manifest.json').read_text(encoding='utf8'))
before={x['path']:x for x in a['files']}
after={x['path']:x for x in b['files']}
changes=[dict(path=p,before=before.get(p),after=after.get(p)) for p in sorted(before.keys()|after.keys())
         if before.get(p)!=after.get(p)]
assert {x['path'] for x in changes}=={'client/Assets/Editor/MiniwowHospitalSystemSetup.cs',
    'tools/hospital-ui/consumable-layout.json','client/Assets/Data/Widgets/Hospital/UIHospital.prefab'}
assert a['policyDependencies']==b['policyDependencies']
checks=[]
for name in ['candidate07-pre-freeze-style.json','candidate07-editor-author-style.json','candidate07-code.json',
             'candidate07-hospital-code.json','candidate07-architecture.json']:
    report=json.loads((OUT/name).read_text(encoding='utf8'))
    mismatches=[x['path'] for x in report['sources'] if
                hashlib.sha256((ROOT/'client'/x['path']).read_bytes()).hexdigest()!=x['sha256']]
    errors=[x for x in report.get('issues',[]) if x['severity']=='error']
    assert not mismatches and not errors
    checks.append(dict(report=name,sources=len(report['sources']),mismatches=mismatches,errors=errors))
copies=json.loads((BASE/'candidate07-before-native/source-copies.json').read_text(encoding='utf8'))
copy_checks=[]
for item in copies['copies']:
    path=ROOT.parents[2]/item['copy']
    actual=hashlib.sha256(path.read_bytes()).hexdigest()
    assert actual==item['sha256']==before[item['path']]['sha256']
    unchanged=item['path']!='client/Assets/Data/Widgets/Hospital/UIHospital.prefab'
    if unchanged:
        assert after[item['path']]==before[item['path']]
    copy_checks.append(dict(path=item['path'],beforeCopyMatchesManifest=True,currentUnchanged=unchanged))
native=json.loads((BASE/'candidate07-native/native-write.json').read_text(encoding='utf8'))
assert native['ok'] and not native['dryRun'] and not native['configureCells']
assert native['guid']=='80bd7395187bb844eb03bfee7e8effc3'
result=dict(status='passed',changes=changes,policyDependenciesUnchanged=True,sourceChecks=checks,
            beforeCopyChecks=copy_checks,mainPrefabGuid=native['guid'],formalNativeBindOnly=True,
            runtimeVMExcelPNGSceneBubbleCellMetaAndPackageUnchanged=True)
(OUT/'candidate07-delta-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(status='passed',changes=len(changes),sourceReports=len(checks),beforeCopies=len(copy_checks))))
