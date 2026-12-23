"""Recompute all statistics from the original logs, including the initial UTF-8 BOM line."""
from pathlib import Path
import sys,json,csv,math
import run

path = Path(sys.argv[1]).resolve()
run.OUT = path / "verified"
run.OUT.mkdir(exist_ok=True)
samples = []
for metadata in sorted(path.glob('*.json')):
    if metadata.name=='build.json':
        continue
    info=json.loads(metadata.read_text(encoding='utf-8'))
    for phase in ('import','restart'):
        raw = path / f'{info["case"]}-{phase}.log'
        with raw.open(encoding='utf-8-sig') as stream:
            for row in csv.reader(stream):
                if row[0].lstrip("\ufeff")=="sample":
                    samples.append(dict(chapter=info['chapter'],name=row[1],**dict(zip(
                        ['i','ticks','freq','bytes','gc','queries','writes','commit_ticks'],map(int,row[2:]),strict=True))))
    run.require(info['before']==info['after'] and info['backup']['isolated'],'Unexpected DB state')
rows = run.summarize(samples)
run.require(sum(r['name']=='FirstImport' for r in rows)==6,'Missing imports')
run.require(sum(r['name']=='FirstRestart' for r in rows)==6,'Missing restarts')
for r in rows:
    expected = 1 if r['name'].startswith('First') else 30 if r['name']=='ReopenLoad' else 60
    run.require(r['n']==expected, 'Missing repeated sample')
    if r['name'].startswith('Unchanged'):
        run.require(r['writes_sum']==0 and r['queries_sum']==0,'No-op changed')
run.csvout('all.csv',samples)
run.csvout('complete.csv',sorted(rows,key=lambda x:(x['chapter'],x['name'])))
print(len(samples),'samples',len(rows),'groups')
