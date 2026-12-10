"""Read-only frozen hospital prefab ownership, decoration and Metadata audit."""
import difflib
import hashlib
import json
from pathlib import Path
import re

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
BASE=ROOT/'client/Library/GameCLI/HospitalSystem'
def read(stage,path):
    raw=path.read_bytes()
    m=json.loads((BASE/f'{stage}/manifest.json').read_text(encoding='utf8'))
    entry=next(x for x in m['files'] if x['path']=='client/Assets/Data/Widgets/Hospital/UIHospital.prefab')
    assert hashlib.sha256(raw).hexdigest()==entry['sha256']
    records={x.group(2):dict(kind=int(x.group(1)),text=x.group(0)) for x in re.finditer(
        r'^--- !u!(\d+) &(-?\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',raw.decode('utf8'),re.M|re.S)}
    return raw,records
old,a=read('candidate06',BASE/'candidate07-before-native/client/Assets/Data/Widgets/Hospital/UIHospital.prefab')
new,b=read('candidate07',BASE/'candidate07-native/UIHospital.prefab')
assert new==(ROOT/'client/Assets/Data/Widgets/Hospital/UIHospital.prefab').read_bytes()
def index(records):
    names={k:re.search(r'^  m_Name: (.*)$',v['text'],re.M).group(1) for k,v in records.items()
           if v['kind']==1 and re.search(r'^  m_Name: (.*)$',v['text'],re.M)}
    trans={}
    owner={}
    for k,v in records.items():
        go=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',v['text'],re.M)
        if go and go.group(1) in names:
            owner[k]=go.group(1)
            if v['kind'] in (4,224):
                trans[go.group(1)]=k
    def path(go):
        tr=trans.get(go)
        parent=re.search(r'^  m_Father: \{fileID: (\d+)\}',records[tr]['text'],re.M).group(1) if tr else '0'
        return (path(owner[parent])+'/' if parent in owner else '')+names[go]
    paths={k:path(owner.get(k,k)) for k in names.keys()|owner.keys()}
    return names,owner,trans,paths
an,ao,at,ap=index(a)
bn,bo,bt,bp=index(b)
changed=[k for k in a.keys()&b.keys() if a[k]!=b[k]]
decorative_names={'RoomSpine','Priest','CounterSpine','PageBase','Mask'}
decorated=[]
for go,name in an.items():
    if name not in decorative_names:
        continue
    ids={go}|{key for key,owner in ao.items() if owner==go}
    assert all(key in b and a[key]==b[key] for key in ids),(name,ids)
    decorated.append(dict(name=name,path=ap[go],records=len(ids)))
assert {'RoomSpine','Priest','CounterSpine','PageBase'} <= {x['name'] for x in decorated}
room=next(at[k] for k,v in an.items() if v=='Room')
room_go=ao[room]
assert all(k in b and a[k]==b[k] for k in {room_go}|{k for k,v in ao.items() if v==room_go and k!=room})
def without_children(text):
    return re.sub(r'^  m_Children:.*?(?=^  m_Father:)', '',text, flags=re.M|re.S)
assert without_children(a[room]['text'])==without_children(b[room]['text'])
metadata_id=next(k for k,v in b.items() if '  className: VMHospital\n' in v['text'])
def metadata(text,paths):
    result=[]
    for part in re.split(r'^  - hash:',text,flags=re.M)[1:]:
        name=re.search(r'^    name: (.+)$',part,re.M).group(1)
        typ=re.search(r'^    type: (.+)$',part,re.M).group(1)
        targets=re.search(r'^    targets:\n(.*?)(?=^    components:)',part,re.M|re.S).group(1)
        components=re.search(r'^    components:\n(.*?)(?=^    \w+:|\Z)',part,re.M|re.S).group(1)
        ids=re.findall(r'\{fileID: (\d+)\}',targets+components)
        assert ids and all(x in paths for x in ids),(name,ids)
        result.append(dict(name=name,type=typ,targets=[paths[x] for x in re.findall(r'\{fileID: (\d+)\}',targets)],
                           components=[paths[x] for x in re.findall(r'\{fileID: (\d+)\}',components)]))
    return result
ma=metadata(a[metadata_id]['text'],ap)
mb=metadata(b[metadata_id]['text'],bp)
assert [(x['name'],x['type']) for x in ma]==[(x['name'],x['type']) for x in mb]
by_name={x['name']:x for x in mb}
assert by_name['patients']['targets']==['UIHospital/ConsumableSections/RoomSection/Patients']
assert by_name['waitingStatus']['targets']==['UIHospital/ConsumableSections/RoomSection/WaitingStatus']
assert by_name['taskVisible']['targets']==['UIHospital/ConsumableSections/HeaderSection/TaskVisible']
safe=next(v['text'] for v in b.values() if '\n  regions:' in v['text'])
targets=re.findall(r'^  - target: \{fileID: (\d+)\}',safe,re.M)
assert all(x in bp for x in targets)
section_targets=[bp[x] for x in targets if '/ConsumableSections' in bp[x]]
assert section_targets==['UIHospital/ConsumableSections']
def layout(name):
    go=next(k for k,v in bn.items() if v==name)
    text=next(v['text'] for k,v in b.items() if bo.get(k)==go and '\n  m_MinHeight:' in v['text'])
    return {key:float(re.search(r'^  '+key+r': (.+)$',text,re.M).group(1))
            for key in ['m_MinHeight','m_PreferredHeight','m_FlexibleHeight']}
room_layout=layout('RoomSection')
product_layout=layout('ProductsSection')
assert room_layout['m_MinHeight']==0 and abs(room_layout['m_PreferredHeight']-671.407407)<.001
assert product_layout['m_MinHeight']==product_layout['m_PreferredHeight']==314
report=dict(status='passed',beforeSha256=hashlib.sha256(old).hexdigest(),afterSha256=hashlib.sha256(new).hexdigest(),
            changedCommonRecords=len(changed),addedRecords=len(b.keys()-a.keys()),removedRecords=len(a.keys()-b.keys()),
            decorativeRecordsUnchanged=decorated,roomRectUnchangedExceptChildren=True,
            metadataFieldCount=len(mb),metadataFieldOrderTypesUnchanged=True,metadata=mb,
            foregroundSafeAreaTargets=section_targets,roomSection=room_layout,productsSection=product_layout,
            rawCommonRecordDiffs=[dict(fileId=int(k),path=bp.get(k),diff=''.join(difflib.unified_diff(
                a[k]['text'].splitlines(True),b[k]['text'].splitlines(True)))) for k in sorted(changed)])
(OUT/'candidate07-prefab-scope.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps({k:v for k,v in report.items() if k not in ['metadata','rawCommonRecordDiffs']}))
