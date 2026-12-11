"""Read native scene text for source identities; never serialize scene mutations."""
from pathlib import Path
import json
import re

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
text = (ROOT/'client/Assets/Scenes/Home.unity').read_text(encoding='utf8')
objects = {}
for match in re.finditer(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)', text, re.M|re.S):
    objects[int(match[2])] = (int(match[1]), match[3])
def field(body, key):
    match = re.search(r'^  '+key+r': (.+)$', body, re.M)
    return match[1] if match else None
def number(body, key):
    raw = field(body, key)
    return int(re.search(r'fileID: (\d+)', raw)[1]) if raw else 0
transforms = {identity: body for identity,(kind,body) in objects.items() if kind == 4}
names = {identity: field(body, 'm_Name') for identity,(kind,body) in objects.items() if kind == 1}
def record(identity):
    body=transforms[identity]
    parent=number(body,'m_Father')
    node={'transformFileId':identity,'gameObjectFileId':number(body,'m_GameObject'),
          'name':names.get(number(body,'m_GameObject')),'localPosition':field(body,'m_LocalPosition'),
          'localRotation':field(body,'m_LocalRotation'),'localScale':field(body,'m_LocalScale')}
    if parent:
        node['parent']=record(parent)
    return node
targets=[]
for identity,body in transforms.items():
    name=names.get(number(body,'m_GameObject')) or ''
    if identity == 2056243307 or name=='Point_60002' or 'WeaponStore' in name or name.lower().startswith('tips'):
        targets.append(record(identity))
(HERE/'scene-bindings.json').write_text(json.dumps(targets,ensure_ascii=False,indent=2),encoding='utf8')
for node in targets:
    print(json.dumps(node,ensure_ascii=False))
