from pathlib import Path
import sys,csv
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'continuous-01-14'))
from report import BASE,summarize,read,digest,lines
out=[]
for run in sorted((BASE/'Continuous').glob('quality-*/*')):
    if not (run/'duration.json').exists():continue
    row=summarize(run)
    doc=read(run/'source.json')
    if (run/'actual-input.json').exists():
        actual=read(run/'actual-input.json')
        assert actual['path']==doc['path'] and actual['sha256']==doc['sha256']==digest(Path(doc['path']))
    out.append(row)
    print(row['mode'],row['seconds'],row['rawResult'],row['issues'],row['restored'])
with (here/'runs.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fieldnames=dict.fromkeys(k for r in out for k in r))
    w.writeheader()
    w.writerows(out)
