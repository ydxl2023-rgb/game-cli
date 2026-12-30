import sys,json
from pathlib import Path
sys.path.insert(0,'tools/relic-system/closeout/resources')
import check
check.RUNS=check.CLIENT/'Library/GameCLI/Joint3740'
check.HERE=check.RUNS/'report'
check.HERE.mkdir(exist_ok=True)
p=Path((check.RUNS/'build.txt').read_text())
check.build(p)
m=json.loads((p/'inputs.json').read_bytes())
daily=m['map']['miniwow_ui_dailytask']
assert set(x for x in m['links']['Assets/Data/Widgets/DailyTask/UIDailyTask.prefab'] if x.startswith('Assets/Data/Widgets/DailyTask/Effects/'))<=set(daily)
assert sum(x.endswith('.prefab') and '/Effects/' in x for x in daily)==2
for k in ('bundle-dependencies.csv','verified-build.csv','audit.json','result.json'):
    (Path('tools/joint3740')/k).write_bytes((check.HERE/k).read_bytes())
