from pathlib import Path
import json
import hashlib
here=Path(__file__).resolve().parent
def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
root=here.parents[4]/'client'
sources=json.loads((here/'before.json').read_text())
before=json.loads((here.parent/'projectstart.json').read_text())
after=json.loads((here.parent/'A5-files.json').read_text())
for name, digest in sources.items():
    assert before[name]==digest==sha(here/'before'/(Path(name).name+'.in')),name
    assert after[name]==sha(root/name),name
    print(name,digest,after[name])
for table in ('Task','TaskChapter','TaskGuide','TaskSetting'):
    name='Assets/Data/Jsons/Excels/'+table+'Config.bytes'
    assert before[name]==sha(root/name)
    print(name,before[name])
