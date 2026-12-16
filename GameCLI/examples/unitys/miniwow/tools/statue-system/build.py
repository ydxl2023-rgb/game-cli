"""Compile alongside the unchanged legacy native probes, outside Assets."""
from pathlib import Path
import sys
local = Path(__file__).resolve().parent
sys.path.insert(0, str(local.parent/'continuous-01-14'))
from preflight_chain import HERE, LEGACY, ROOT, read, digest
import json, sys
import prepare_route

label = sys.argv[1]
assert __debug__ and label.isalnum()
prepare_route.build(label)
stage = LEGACY/'cache'/(label+'-sources')
sources = [local.parent/'tower-system/TowerObservation.cs',local/'StatueObservation.cs', HERE/'MiniwowPointerProbe.cs', HERE/'MiniwowProgressProbe.cs']
for source in sources:
    payload=source.read_bytes()
    if source.name=='MiniwowPointerProbe.cs':
        key=b'case VMForgeStock stock: return stock.identity;'
        assert payload.count(key)==1
        payload=payload.replace(key,key+b'\n            case VMStatueItem seal: return seal.instanceId;\n            case VMArenaHero card: return card.heroId;')
    (stage/source.name).write_bytes(payload)
dll = prepare_route.gear.compile_observer.build(label+'New-route')
data = read(dll.with_name('compile.json'))
with dll.with_name('review.json').open('x') as out:
    json.dump(dict(references=data['references'],dll=str(dll),sha256=digest(dll),
                   sources={str(p.relative_to(ROOT)):digest(p) for p in [*stage.glob('*.cs'),*sources]}),out,indent=2)
