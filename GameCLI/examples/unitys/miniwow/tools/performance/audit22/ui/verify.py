"""Check the stored UI evidence against the original working assets, without writing Unity data."""
from pathlib import Path
import csv,re,json,hashlib
here=Path(__file__).resolve().parent
root=here.parents[3]/'client'
def rows(name):
    with (here/(name+'.csv')).open('r',encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def obj(name):
    return json.loads((here/(name+'.json')).read_text('utf-8-sig'))
s=obj('summary')
prefabs=rows('prefabs')
pages=rows('pages')
assert len(prefabs)==545 and len(pages)==60 and len(rows('textures'))==4573
assert len(set(r['path'] for r in pages))==60
for row in prefabs:
    with (root/row['path']).open('rb') as fp:assert hashlib.file_digest(fp,'sha256').hexdigest()==row['sha256'],row['path']
for r in pages:
    assert r['cache']=='false'
    assert r['path'] in (root/r['file']).read_text('utf-8-sig').splitlines()[int(r['line'])-1]
assert sum(int(r['SkeletonGraphic']) for r in pages)==len(rows('spine'))==296
assert len(rows('hero-requests'))==133
assert len(rows('media'))==175
assert len(rows('old-bundles'))==29
w=obj('graph-win')
d=obj('direct-win')
assert w['sha256']==d['sheetSha256']
assert w['mutualPairs']==153 and w['pagesMissing']==[] and w['mismatchedSizes']=={}
assert w['bundles']==36 and w['edges']==511 and not d['differs'] and d['pairs']==185
assert len(w['scenarios'][-1]['blockedAfterIdle'])==18
assert sum(w['graph'][k]['fileBytes'] for k in w['scenarios'][0]['opened'])==279290090
pairs={(r['sourceBundle'],r['targetBundle']) for r in rows('cross-guid') if r['inManifest']=='True'}
assert len(pairs)==181
for name in re.findall(r'\]\(([^)]+)\)',(here/'README.md').read_text('utf-8-sig')):
    assert (here/name).is_file(),name
print('Passed: 545 serialized input hashes, 60 configurations, counts, graph closure and document links.')
