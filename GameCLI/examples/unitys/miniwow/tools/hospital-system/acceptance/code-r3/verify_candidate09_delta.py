"""Read-only final candidate09 scope, native reuse and verification input audit."""
import hashlib
import json
from pathlib import Path
import re

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
BASE=ROOT/'client/Library/GameCLI/HospitalSystem'
def manifest(stage):
    data=json.loads((BASE/f'{stage}/manifest.json').read_text(encoding='utf8'))
    return data,{x['path']:x for x in data['files']}
m7,a=manifest('candidate07')
m8,b=manifest('candidate08')
m9,c=manifest('candidate09')
def delta(x,y):
    return [dict(path=p,before=x.get(p),after=y.get(p)) for p in sorted(x.keys()|y.keys()) if x.get(p)!=y.get(p)]
d7=delta(a,c)
d8=delta(b,c)
author='client/Assets/Editor/MiniwowHospitalSystemSetup.cs'
patient='client/Assets/Scripts/Systems/Hospital/UI/UIHospitalPatient.cs'
prefab='client/Assets/Data/Widgets/Hospital/UIHospital.prefab'
assert {x['path'] for x in d7}=={author,patient,prefab}
assert {x['path'] for x in d8}=={author,patient}
assert m7['policyDependencies']==m8['policyDependencies']==m9['policyDependencies']
raw=(ROOT/author).read_bytes()
key=b'            string context = (string)common["data"][id.ToString()]["Context"];'
start=raw.index(key)
end=raw.index(b'        };',start)
part=raw[start:end]
sep=b'\r\n' if b'\r\n' in part else b'\n'
restore=part.replace(sep+sep,sep,1)
restore=re.sub(rb'(return int.TryParse\(context, out int languageId\))\s*\n\s*\?',rb'\1 ?',restore)
old_hash=hashlib.sha256(raw[:start]+restore+raw[end:]).hexdigest()
assert old_hash==b[author]['sha256']
old_patient=(BASE/'candidate09-before-patient-anchor/UIHospitalPatient.cs').read_bytes()
assert hashlib.sha256(old_patient).hexdigest()==a[patient]['sha256']==b[patient]['sha256']
copies=json.loads((BASE/'candidate08-before-native/source-copies.json').read_text(encoding='utf8'))
for item in copies:
    assert hashlib.sha256(Path(item['copy']).read_bytes()).hexdigest()==item['sha256']==a[item['path']]['sha256']
    if item['path']!=prefab:
        assert a[item['path']]==c[item['path']]
assert hashlib.sha256((BASE/'candidate08-native/UIHospital.prefab').read_bytes()).hexdigest()==c[prefab]['sha256']
checks=[]
for name in ['candidate09-pre-freeze-style.json','candidate09-editor-author-style.json','candidate09-code.json',
             'candidate09-hospital-code.json','candidate09-architecture.json']:
    report=json.loads((OUT/name).read_text(encoding='utf8'))
    mismatches=[x['path'] for x in report['sources'] if
                hashlib.sha256((ROOT/'client'/x['path']).read_bytes()).hexdigest()!=x['sha256']]
    errors=[x for x in report.get('issues',[]) if x['severity']=='error']
    assert not errors and not mismatches
    checks.append(dict(report=name,sources=len(report['sources']),errors=errors,mismatches=mismatches))
result=dict(status='passed',candidate07To09=d7,candidate08To09=d8,policyDependenciesUnchanged=True,
            author08To09WhitespaceOnlyReverseHash=old_hash,beforePatientCopyMatches07And08=True,
            actualBeforeNativeCopies=len(copies),native08PrefabEqualsFinal09=True,sourceChecks=checks,
            entitiesSystemsVMExcelPNGLayoutJSONCellsBubbleScenePackageUnchanged=True,
            limits='Whitespace reversal checked only in memory; no older source or product file was created or overwritten.')
(OUT/'candidate09-delta-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(status='passed',delta07To09=len(d7),delta08To09=len(d8),sourceReports=len(checks))))
