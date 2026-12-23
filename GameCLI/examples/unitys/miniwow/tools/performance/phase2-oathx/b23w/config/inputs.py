"""Check the complete generated input against cfg23a and the original Player table digests."""
import csv
from collections import Counter
from pathlib import Path
import hashlib
import json
import struct
import zipfile

here = Path(__file__).resolve().parent
prior = here.parents[1]
scripts = here.parents[4] / 'client/Assets'
tables = list(csv.DictReader((prior/'cfg23a/results/tables.csv').open()))
sites = list(csv.DictReader((prior/'async23a/sites.tsv').open(), delimiter='\t'))
assert len(sites)==1388 and len(set(row['table'] for row in sites))==143
assert (prior/'async23a/sites.tsv').read_bytes()==Path('D:/mwb23w/C3/sites.tsv').read_bytes()
assert len(tables) == 143
expected = {}
for sample in csv.DictReader((prior/'async23a/windows.csv').open()):
    with zipfile.ZipFile(prior/'async23a/raw'/(sample['tag']+'.zip')) as archive:
        records = archive.read('values.tsv').decode().splitlines()
        digest = {name:(int(rows),value.replace('-','').lower()) for name,rows,value in (x.split() for x in records)}
        if not expected:
            expected = digest
        assert len(records)==143 and digest==expected
        frames = list(struct.iter_unpack('<iiddii28qdd',archive.read('frames.bin')))
        lines = archive.read('startup.tsv').decode().splitlines()
        events = {name:(int(frame),int(tick)) for name,frame,tick in (line.split() for line in lines[3:])}
        assert abs(max(f[3] for f in frames if events['begin'][0]<=f[0]<=events['ready'][0])-float(sample['maxFrame']))<1e-5


def unique(entries):
    result = dict(entries)
    assert len(entries)==len(result)
    return result


def summarize(value, stats):
    if value is None:
        stats['nulls'] += 1
    elif isinstance(value,float):
        stats['floats'] += 1
    elif isinstance(value,(list,dict)):
        stats['dicts' if isinstance(value,dict) else 'arrays'] += 1
        stats['members'] += len(value)
        for item in value.values() if isinstance(value,dict) else value:
            summarize(item,stats)


out=[]
for t in sorted(tables,key=lambda x:float(x['ordinal'])):
    path = scripts/'Data/Jsons/Excels'/(t['table']+'.bytes')
    payload = path.read_bytes()
    assert hashlib.sha256(payload).hexdigest()==t['sha256']
    assert len(payload)==int(t['bytes'])
    table = json.loads(payload, object_pairs_hook=unique)
    rows = table['data']
    assert table['name']==t['field'] and t['field']==t['table'][0].lower()+t['table'][1:]
    assert len(rows)==len(set(map(int,rows)))==int(t['rows'])==expected[t['field']][0]
    assert None not in rows.values()
    stats=Counter()
    summarize(rows,stats)
    for key in ('members','dicts','arrays'):
        assert stats[key]==int(t[key])
    out.append(dict(table=t['table'],field=t['field'],bytes=len(payload),rows=len(rows),
                    nulls=stats['nulls'],floats=stats['floats'],arrays=stats['arrays'],members=stats['members'],
                    keys=hashlib.sha256(','.join(rows).encode()).hexdigest(),source=t['sha256'],
                    player=expected[t['field']][1],sites=sum(x['table']==t['field'] for x in sites)))
with (here/'tables.csv').open('x',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=out[0].keys())
    writer.writeheader()
    writer.writerows(out)
print({key:sum(row[key] for row in out) for key in ('bytes','rows','nulls','floats','arrays','members','sites')})
