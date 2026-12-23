"""Greedy chronological matching. No frame-time criterion is used for membership."""
from pathlib import Path
import json
import statistics
import sys

from verify import read,root,here


def identity(row):
    samples = row['ready']-row['start']+1
    def level(n,total):
        if not total:
            return 'no sample'
        return 'all' if n==total else 'partial' if n else 'none'
    return (row['condition'], row['focus'] if row['focus'] in (0,1) else 'mixed',
            level(row['foreground'],samples),level(row['osFront'],row['osLoad']),
            level(row['osVisible'],row['osLoad']))


def eligible(row):
    return (row['case']=='chapter-113' and row['mode'] in ('C1','N2')
            and not row['tag'].startswith('cfgfilm') and row['draw']>0 and row['clickable']>0
            and '1080x1920/5/1/False/False' in row['setup']
            and identity(row)[4]=='all' and identity(row)[1]!='mixed'
            and identity(row)[2] in ('all','none') and identity(row)[2]==identity(row)[3])


def match(rows):
    left = [v for v in rows if eligible(v) and v['mode']=='C1']
    right = [v for v in rows if eligible(v) and v['mode']=='N2']
    result = []
    for before in left:
        for after in right:
            if identity(before)==identity(after):
                result.append((before,after))
                right.remove(after)
                break
    return result


if __name__=='__main__':
    records = []
    for tag in sys.argv[1:]:
        folder = root/tag
        if (folder/'previous').is_dir():
            folder = folder/'previous'
        row = read(folder)
        print(row['tag'],identity(row),row['draw'],eligible(row),flush=True)
        records.append(row)
    pairs = match(records)
    print('Pairs',[(x['tag'],y['tag']) for x,y in pairs])
    for key in ('duration','maxFrame','toLogin','clickMs','copy','workerMs','publish','waitFps','waitP95','gc',
                'monoPeak','heapPeak','usedPeak','reservedPeak','monoReady','heapReady','usedReady','reservedReady',
                'monoHome','heapHome','usedHome','reservedHome','wsLoad','privateLoad','wsPost',
                'privatePost','wsStable','privateStable','entities','systems','install','postDelay'):
        medians=[]
        for group in zip(*pairs):
            data = [row[key] for row in group if row[key] is not None]
            if key.endswith(('Peak','Ready','Home','Load','Post','Stable')):
                data = [v/1048576 for v in data]
            medians.append(round(statistics.median(data),3) if data else None)
        print(key,*medians)
