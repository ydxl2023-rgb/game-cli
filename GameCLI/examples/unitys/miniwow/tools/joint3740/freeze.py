from pathlib import Path
from hashlib import sha256
import json,sys,datetime
r=Path('client/Library/GameCLI/Joint3740')
out=r/(sys.argv[1]+'.json')
def paths():
    for p in ['client/Assets/Scripts','client/Assets/Data/Widgets/DailyTask','client/Assets/Data/Widgets/GrowthTrial','client/Assets/Data/Jsons/Excels','tools/joint3740']:
        yield from (x for x in Path(p).rglob('*') if x.is_file() and '__pycache__' not in x.parts and not x.name.startswith(('ACCEPTANCE','DELIVERY','ROUNDS')))
    yield Path('client/Assets/Editor/MiniwowDailyTaskSetup.cs')
    for d in r.glob('1*-*'):
        if (d/'manifest.json').exists():
            yield from (x for x in d.glob('*.json'))
    yield r/'protected/verified.json'
    yield r/'stopped.json'
a={str(x):sha256(x.read_bytes()).hexdigest() for x in paths()}
if out.exists():
    b=json.loads(out.read_bytes())
    assert b==a,sorted(x for x in set(a)|set(b) if a.get(x)!=b.get(x))[:10]
else:
    out.write_text(json.dumps(a,indent=1))
print(datetime.datetime.now(),len(a),sha256(out.read_bytes()).hexdigest())
