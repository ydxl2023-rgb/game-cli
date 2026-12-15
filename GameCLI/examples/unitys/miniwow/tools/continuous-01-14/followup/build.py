import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
"""Compile alongside the unchanged legacy native probes, outside Assets."""
from preflight_chain import HERE, LEGACY, ROOT, read, digest
import json, sys
import prepare_route

label = sys.argv[1]
assert __debug__ and label.isalnum()
prepare_route.build(label)
stage = LEGACY/'cache'/(label+'-sources')
sources = [HERE/'followup/WaitingCaptionProbe.cs', HERE/'MiniwowPointerProbe.cs', HERE/'MiniwowProgressProbe.cs']
for source in sources:
    (stage/source.name).write_bytes(source.read_bytes())
dll = prepare_route.gear.compile_observer.build(label+'New-route')
data = read(dll.with_name('compile.json'))
with dll.with_name('review.json').open('x') as out:
    json.dump(dict(references=data['references'],dll=str(dll),sha256=digest(dll),
                   sources={str(p.relative_to(ROOT)):digest(p) for p in [*stage.glob('*.cs'),*sources]}),out,indent=2)
