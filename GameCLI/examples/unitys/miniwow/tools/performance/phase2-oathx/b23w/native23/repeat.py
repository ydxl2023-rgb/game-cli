"""Repeat the isolated probe with a second unused-asset pass and no intervening page open."""
from pathlib import Path
import sys
here=Path(__file__).resolve().parent
b=here.parent
sys.path.insert(0,str(b))
import hashlib,json
dll=Path('D:/mwb23w/NAT23/Audit_Data/Managed/Assembly-CSharp.dll')
assert hashlib.sha256(dll.read_bytes()).hexdigest()==json.loads((b/'raw/NAT23-inputs.json').read_bytes())[dll.name]
runner=(b/'run.py').read_text().replace("mode in ['F26Checks'", "mode in ['NAT23','F26Checks'").replace("Path(__file__).with_name(scenario+'.tsv').exists()", "False").replace("Path(__file__).resolve().parents[2]/'phase1-game/p123a'", "Path(__file__).parent/'native23'")
ctx={'__file__':str(b/'run.py'),'__name__':'native'}
exec(compile(runner,str(b/'run.py'),'exec'),ctx)
ctx['run']('nativepass','NAT23','chapter-113','repeat')
