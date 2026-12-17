"""Immutable overlay on the project HEAD. Run at product root."""
import datetime
import hashlib
import json
from pathlib import Path
import subprocess
import sys

def git(*args):
    return subprocess.check_output(['git', *args]).decode('utf-8')

label = sys.argv[1]
assert label in ('R1','R2','R3','R4','R5','R6','R7','R8','R9','R10','R11','R12')
paths = git('ls-files', '-mo', '--exclude-standard', '-z', '--', 'client/Assets', 'config',
            'tools/mainline-chapters-15-26', 'tools/explore-system/configuration/verify_export.py', 'tools/statue-system', 'tools/tower-system', 'tools/arena-system/battle/prepare.py',
            'tools/prebattle-fidelity/collect-effects.py', 'tools/recruit/verify.py', 'tools/task-config',
            'tools/growth-capability-batch/m/verify.py', 'tools/town/export-scene-config.ps1')
files = {p:hashlib.sha256(Path(p).read_bytes()).hexdigest() for p in sorted(set(paths.split(chr(0))))
         if p and not p.endswith('.md') and '/matrix/MW055-' not in p and '/independent/' not in p and '/candidates/' not in p}
head = git('rev-parse','HEAD').strip()
path = Path(__file__).parent / 'candidates' / (label+'.json')
path.parent.mkdir(exist_ok=True)
if path.exists():
    old = json.loads(path.read_bytes())
    changed = [p for p in files.keys() | old['files'].keys() if files.get(p)!=old['files'].get(p)]
    assert old['head']==head and not changed, changed[:30]
else:
    with path.open('x', encoding='utf8') as output:
        json.dump(dict(head=head, start=datetime.datetime.now(datetime.timezone.utc).isoformat(), files=files),output,indent=2)
print(label,len(files),hashlib.sha256(path.read_bytes()).hexdigest())

