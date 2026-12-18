"""Apply only measured heights or events whose installed references passed audit."""
from pathlib import Path
import json,sys,csv
root=Path(__file__).resolve().parents[2]
work=root/'client/Library/GameCLI/MW073'
sys.path[:0]=[str(root/'tools'/n) for n in ['manor-mystic-realm','mainline-chapters-27-40/battle','hero-system/completion','explore-system/configuration']]
from fight_config import provider
from updates import update
from prepare_playback_config import exported
data=json.loads((work/'bindings.json').read_bytes())
assert json.loads((work/'apply.json').read_bytes())['ok']
rows=[dict(ID=r['id'],DisplayHeight=float(format(r['displayHeight'],'.15g'))) for room in data['rooms'].values() for r in room]
assert len(set(r['ID'] for r in rows))==len(rows)==1386 and min(r['DisplayHeight'] for r in rows)>0
if sys.argv[1:] == ['--heights']:
    update(provider,work,'propFight.xlsx','FightModel',rows)
elif sys.argv[1:] == ['--events']:
    import subprocess
    result=subprocess.run([sys.executable,str(Path(__file__).with_name('audit.py'))])
    assert result.returncode in (0,2)
    events=list(csv.DictReader(Path(__file__).with_name('events.csv').open(encoding='utf-8-sig')))
    selected={r['stage'] for r in data['previews']}
    ready=[dict(ID=int(r['eventID']),ConsumerAvailable=True) for r in events if int(r['battleID']) in selected and not r['gaps']]
    assert len(ready)==198,len(ready)
    update(provider,work,'propExplore.xlsx','ExploreRandomEvent',ready)
else:
    raise SystemExit('select --heights or --events')
