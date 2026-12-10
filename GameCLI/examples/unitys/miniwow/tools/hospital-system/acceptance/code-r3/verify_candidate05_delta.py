"""Read-only candidate05 frozen source and explicit Scene binding inspection."""
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
BASE = ROOT / 'client/Library/GameCLI/HospitalSystem'
old = json.loads((BASE / 'candidate04/manifest.json').read_text(encoding='utf8'))
new = json.loads((BASE / 'candidate05/manifest.json').read_text(encoding='utf8'))
before = {x['path']: x for x in old['files']}
after = {x['path']: x for x in new['files']}
changes = [dict(path=p,before=before.get(p),after=after.get(p))
           for p in sorted(before.keys() | after.keys()) if before.get(p) != after.get(p)]
pre = json.loads((OUT/'candidate05-pre-freeze-style.json').read_text(encoding='utf8'))
expected = {'client/' + x['path'] for x in pre['sources']} | {'client/Assets/Scenes/Home.unity'}
assert {x['path'] for x in changes} == expected
assert old['policyDependencies'] == new['policyDependencies']
checks = []
for name in ['candidate05-pre-freeze-style.json','candidate05-editor-author-style.json',
             'candidate05-code.json','candidate05-hospital-code.json','candidate05-architecture.json']:
    report = json.loads((OUT/name).read_text(encoding='utf8'))
    mismatches = [x['path'] for x in report['sources']
                  if hashlib.sha256((ROOT/'client'/x['path']).read_bytes()).hexdigest() != x['sha256']]
    errors = [x for x in report.get('issues',[]) if x['severity']=='error']
    assert not mismatches and not errors
    checks.append(dict(report=name,sources=len(report['sources']),mismatches=mismatches,errors=errors))
scene_path = ROOT/'client/Assets/Scenes/Home.unity'
scene = scene_path.read_bytes()
group_match = re.search(rb'^--- !u!225 &1024284039\n.*?(?=^--- !u!)',scene,re.M|re.S)
assert group_match
group = group_match.group(0).decode('utf8')
assert 'm_GameObject: {fileID: 1024284036}' in group
assert 'm_Enabled: 1' in group and 'm_Alpha: 1' in group
assert 'm_Interactable: 0' in group and 'm_BlocksRaycasts: 0' in group
assert scene.count(b'  visibility: {fileID: 1024284039}\n') == 1
assert scene.count(b'  - component: {fileID: 1024284039}\n') == 1
native = json.loads((BASE/'candidate05-world/native-write.json').read_text(encoding='utf8'))
dry = json.loads((BASE/'candidate05-world/native-dry.json').read_text(encoding='utf8'))
for field in ['sceneGuid','wait','healing','interior','hospitalBubble','innPresentationRetained','heroIds']:
    assert dry[field] == native[field]
assert native['visibilityGroup'].endswith('-1024284039-0')
result = dict(status='passed',changes=changes,policyDependenciesUnchanged=True,sourceChecks=checks,
              sceneBinding=dict(canvasGroupFileId=1024284039,rootFileId=1024284036,
                                active=True,alpha=1,interactable=False,blocksRaycasts=False,
                                serializedVisibilityReferences=1),
              nativeDryWritePreservedFields=['sceneGuid','wait','healing','interior','hospitalBubble','innPresentationRetained','heroIds'],
              limits='Scene binding and raw dry/write fields verified; byte-exact reverse-delta proof is tracked separately.')
(OUT/'candidate05-delta-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(status='passed',changes=len(changes),sourceReports=len(checks),sceneBinding=result['sceneBinding'])))
