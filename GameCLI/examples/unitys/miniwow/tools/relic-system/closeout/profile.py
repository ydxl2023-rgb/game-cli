import sys,json,hashlib
from pathlib import Path
sys.path[:0]=['tools/save-db','tools/inn-system/acceptance']
import protect_current_user as native, save_db as db
r=Path('client/Library/GameCLI/RelicSystem').resolve()
p=r/'protected-closeout-1335'
src=Path.home()/'AppData/LocalLow/GameCLI/Miniwow/Editor/miniwow.db'
if sys.argv[1]=='protect':
    p.mkdir()
    m=db.backup(src,p/'a',p/'b')
    raw=native.canonical(native.namespace())
    for k in 'ab':
        (p/k/'native.json').write_bytes(raw)
    db.export(src,p/'before.json')
    m.update(native=native.digest(raw),fields=db.digest(p/'before.json'))
    (p/'manifest.json').write_text(json.dumps(m))
    parent=r.parent/'Continuous/MW052-R3-113/20261218-100904-685f45d3'
    state=json.loads((parent/'restoration.json').read_bytes())
    assert state['exactNamespace'] and state['exactTyped'] and not state['backupActive']
    provenance=db.stage(parent/'checkpoints/00021.json',r/'isolated-closeout-113','7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55')
    (p/'source.json').write_text(json.dumps(provenance))
else:
    m=json.loads((p/'manifest.json').read_bytes())
    after=p/'after.json'
    db.export(src,after)
    old=json.loads((p/'a/native.json').read_bytes())
    new=native.namespace()
    diff=sorted(k for k in old.keys()|new.keys() if old.get(k)!=new.get(k))
    v=dict(fields=db.digest(p/'before.json')==db.digest(after)==m['fields'],
           mirrors=all(db.digest(p/k/'native.json')==m['native'] and db.digest(p/k/'miniwow.db')==m['sha256'] for k in 'ab'),
           nativeBusiness=native.typed_native(old)==native.typed_native(new),changed=diff)
    (p/'verified.json').write_text(json.dumps(v))
    print(v)
    assert v['fields'] and v['mirrors'] and v['nativeBusiness']
