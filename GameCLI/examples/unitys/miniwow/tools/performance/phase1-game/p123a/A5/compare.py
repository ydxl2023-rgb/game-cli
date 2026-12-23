"""Compare two real diagnostic windows without opening the DB or any save data."""
import csv
import json
import hashlib
import sys
from pathlib import Path

def read(case, expected):
    notes = (case/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()
    if any(x.startswith('FAIL') for x in notes):
        raise RuntimeError(f'{case}: probe failure')
    (marker,) = [x.split('\t') for x in notes if x.startswith('taskprobe\t')]
    _, step, chapter, total, mode = marker
    if mode != expected:
        raise RuntimeError(f'{case}: {mode}, expected {expected}')
    def table(name):
        path = case/f'{name}{step}.tsv'
        with path.open(encoding='utf-8-sig') as f:
            return list(csv.DictReader(f, delimiter='\t'))
    def digest(name):
        return hashlib.sha256((case/name).read_bytes()).hexdigest()
    selectors = table('taskprobe')
    rows = table('taskbench')
    evidence = {}
    for row in rows:
        if int(row['iterations']) == 10:
            continue
        if int(row['iterations']) != 10000:
            raise ValueError('Unexpected iterations')
        n = int(row['iterations'])
        key = row['target'] + '/' + row['condition']
        evidence[key] = dict(scanned=int(row['scanned']), matched=int(row['matched']),
                             bytes=int(row['bytes']), nsPerQuery=int(row['ticks'])*1e9/int(row['frequency'])/n)
    counts = [list(map(int,x.split('\t')[1:])) for x in notes if x.startswith('taskEvents\t')]
    if len(counts)>1 or not evidence or not selectors:
        raise RuntimeError('Missing data or duplicate trace')
    for row in selectors:
        if int(row['scanned']) != int(total if mode=='scan' else row['matched']):
            raise RuntimeError(f'{case}: excessive candidates')
    return dict(path=str(case), checkpoint=json.loads((case/'provenance.json').read_bytes())['source_sha256'],
                steps=digest('steps.tsv'), verified=digest('verified.json'), chapter=int(chapter), total=int(total),
                cases=len(selectors), multi=sum(int(s['matched'])>1 for s in selectors),
                iterations=10000, bench=evidence, taskEvents=counts,
                scanned=sum(int(s['scanned']) for s in selectors)), [
                    (row['target'],row['condition'],row['matched'],row['orderedIds']) for row in selectors]

def main(before, after, out):
    a, x = read(before, 'scan')
    b, y = read(after, 'indexed')
    matching = {field:a[field]==b[field] for field in ['checkpoint','steps','chapter','total','cases']}
    matching['orderedCandidates'] = x==y
    matching['benchInputs'] = ({key:row['matched'] for key,row in a['bench'].items()} ==
                               {key:row['matched'] for key,row in b['bench'].items()})
    result = dict(before=a,after=b,equal=matching)
    with out.open('x', encoding='utf8') as f:
        json.dump(result,f,indent=2)
    if not all(matching.values()):
        raise RuntimeError('Different samples, inspect input and results')

if __name__=='__main__':
    main(*map(Path,sys.argv[1:]))
