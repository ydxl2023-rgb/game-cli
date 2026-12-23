from pathlib import Path
import json,hashlib
base=Path(__file__).parent
def read(p):
    a=(p/'notes.tsv').read_text('utf-8-sig').splitlines()
    assert not any('FAIL' in row for row in a)
    assert 'exit' in [row.split('\t')[4] for row in a if row.startswith('action\t')]
    v=json.loads((p/'verified.json').read_bytes())
    assert v['isolated'] and v['integrity']=='ok'
    return [x for x in a if x.startswith(('quote\t','cost\t','recipe\t','clicked '))]
def check(tag):
    p=Path('C:/MWB23w')/tag
    first,second=read(p/'previous'),read(p)
    assert first.count('clicked True')==2
    assert [int(row.split('\t')[2]) for row in first if row.startswith('quote')]==[51,51,51,52,51,52]
    assert [int(row.split('\t')[2]) for row in second if row.startswith('quote')]==[52,52]
    assert [int(row.split('\t')[-1]) for row in first if row.startswith('cost\t1')]==[1118736,1109006]
    now=[row.split('\t')[2:] for row in first if row.startswith('recipe\t1')]
    reload=[row.split('\t')[2:] for row in second if row.startswith('recipe')]
    assert len(now)==12 and now==reload
    assert all(row.endswith('\t1109006') for row in second if row.startswith('cost'))
    return dict(first=first,restart=second,inputs=[hashlib.sha256((d/'steps.tsv').read_bytes()).hexdigest() for d in [p/'previous',p]],source=json.loads((p/'provenance.json').read_bytes())['source_sha256'])
old=json.loads((base.parents[1]/'phase1-game/p123a/facility.json').read_bytes())['records']
import sys
tag=sys.argv[1] if len(sys.argv)>1 else 'up'
new=check(tag)
assert old==new
with (base/('facility.json' if tag=='up' else 'finalfacility.json')).open('x') as f:json.dump(dict(equal=True,records=new),f,indent=2)
