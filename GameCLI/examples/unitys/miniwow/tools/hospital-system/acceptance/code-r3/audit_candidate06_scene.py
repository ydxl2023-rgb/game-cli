"""Compare actual frozen Scene bytes and remapped hospital-template record identity."""
import difflib
import hashlib
import json
from pathlib import Path
import re

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
BASE=ROOT/'client/Library/GameCLI/HospitalSystem'
def read(candidate):
    data=(BASE/f'{candidate}-world/frozen-{candidate}-Home.unity').read_bytes()
    manifest=json.loads((BASE/f'{candidate}/manifest.json').read_text(encoding='utf8'))
    entry=next(x for x in manifest['files'] if x['path']=='client/Assets/Scenes/Home.unity')
    assert hashlib.sha256(data).hexdigest()==entry['sha256']
    records={m.group(2):dict(kind=int(m.group(1)),text=m.group(0)) for m in re.finditer(
        r'^--- !u!(\d+) &(-?\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',data.decode('utf8'),re.M|re.S)}
    return data,records
old,a=read('candidate05')
new,b=read('candidate06')
assert new==(ROOT/'client/Assets/Scenes/Home.unity').read_bytes()
common_changed=[k for k in a.keys()&b.keys() if a[k]!=b[k]]
assert set(common_changed)=={'607102629','1998943123','1857048052','1024284037','1024284038'}
diffs=[dict(fileId=int(k),diff=''.join(difflib.unified_diff(a[k]['text'].splitlines(True),
               b[k]['text'].splitlines(True)))) for k in sorted(common_changed)]

def canonical(records):
    go_names={k:re.search(r'^  m_Name: (.*)$',v['text'],re.M).group(1)
              for k,v in records.items() if v['kind']==1 and re.search(r'^  m_Name: (.*)$',v['text'],re.M)}
    transforms={}
    go_transform={}
    for k,v in records.items():
        owner=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',v['text'],re.M)
        if v['kind'] in (4,224) and owner and owner.group(1) in go_names:
            parent=re.search(r'^  m_Father: \{fileID: (\d+)\}',v['text'],re.M).group(1)
            transforms[k]=(owner.group(1),parent)
            go_transform[owner.group(1)]=k
    def path(go):
        tr=go_transform.get(go)
        if not tr:
            return go_names[go]
        parent=transforms[tr][1]
        if parent in transforms:
            return path(transforms[parent][0])+'/'+go_names[go]
        return go_names[go]
    mapping={}
    counts={}
    for k,v in records.items():
        if v['kind']==1 and k in go_names:
            owner=k
        else:
            match=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',v['text'],re.M)
            if not match or match.group(1) not in go_names:
                continue
            owner=match.group(1)
        key=path(owner)+'/kind'+str(v['kind'])
        script=re.search(r'^  m_Script: \{fileID: \d+, guid: ([a-f0-9]+)',v['text'],re.M)
        if script:
            key+=':'+script.group(1)
        counts[key]=counts.get(key,0)+1
        mapping[k]=key+'#'+str(counts[key])
    result={}
    for k,v in records.items():
        if k not in mapping:
            continue
        text=re.sub(r'^(--- !u!\d+ &)-?\d+',lambda m:m.group(1)+mapping[k],v['text'],count=1)
        text=re.sub(r'\{fileID: (-?\d+)\}',lambda m:'{fileID: '+mapping.get(m.group(1),m.group(1))+'}',text)
        result[mapping[k]]=text
    return mapping,result
am,ac=canonical(a)
bm,bc=canonical(b)
removed=a.keys()-b.keys()
added=b.keys()-a.keys()
new_groups={'1857048055','607102632'}
assert len(removed)==59 and len(added)==61
assert all('/HospitalWorldPresentation/' in am[k] for k in removed)
assert all('/HospitalWorldPresentation/' in bm[k] for k in added-new_groups)
template_keys={am[k] for k in removed}
assert template_keys=={bm[k] for k in added-new_groups}
template_diffs=[key for key in template_keys if ac[key]!=bc[key]]
assert not template_diffs,template_diffs
for group_id,owner in [('1024284039','1024284036'),('1857048055','1857048052'),('607102632','607102629')]:
    record=b[group_id]
    assert record['kind']==225
    for text in ['m_GameObject: {fileID: '+owner+'}','m_Enabled: 1','m_Alpha: 1',
                 'm_Interactable: 0','m_BlocksRaycasts: 0']:
        assert text in record['text']
assert '  visibility:' not in b['1024284038']['text']
assert '  worldFeedback:\n  - {fileID: 1024284039}\n  - {fileID: 1857048055}\n  - {fileID: 607102632}' in b['1998943123']['text']
for key in ['587668655','587668657','2046935895','2046935896','2046935897','1857048054','607102631',
            '818802503','1111807680','1290337783']:
    assert a[key]==b[key],key
result=dict(status='passed',actualBeforeSha256=hashlib.sha256(old).hexdigest(),
            actualAfterSha256=hashlib.sha256(new).hexdigest(),changedCommonRecords=diffs,
            removedHospitalTemplateRecords=59,recreatedEquivalentTemplateRecords=59,
            canonicalTemplateDifferences=[],newCanvasGroups=[1857048055,607102632],
            worldFeedback=[1024284039,1857048055,607102632],
            unchangedPublicCanvasJoystickAndViews=True,
            method='Exact raw common-record diff; recreated hospital records compared after mapping each local reference to owner hierarchy/type/script identity.')
(OUT/'candidate06-scene-scope.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps({k:v for k,v in result.items() if k!='changedCommonRecords'}))
