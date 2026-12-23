from pathlib import Path
from safety import sha,work,here
import csv,json
ref=json.loads((here/'delta.json').read_bytes())
csvpath=work/'inventory.csv'
assert sha(csvpath)==ref['manifest']
with csvpath.open(encoding='utf-8-sig') as f:
    rows=list(csv.DictReader(f))
assert len(rows)==ref['count']
changed=[]
for row in rows:
    path=Path('client')/row['path']
    if not path.exists() or sha(path)!=row['source']:changed.append(row['path'])
out={'count':len(rows),'changed':changed,'inventory':ref['manifest']}
(here/'source-check.json').write_text(json.dumps(out,indent=2))
print('checked',len(rows),'different',len(changed))
