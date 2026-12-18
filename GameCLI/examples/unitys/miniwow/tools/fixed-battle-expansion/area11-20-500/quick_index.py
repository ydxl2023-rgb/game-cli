"""Index only safely closed sessions. Does not call Unity, touch native preferences or start a recording."""
import bisect
import csv
import hashlib
import json
from pathlib import Path
from live import r, here, restored, ledger, predecessor, original, wallet, balance, prefix, historical

def lines(path):
    return [json.loads(s) for s in path.read_bytes().splitlines()]

def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream,'sha256').hexdigest()

def join(xs):
    return '|'.join(map(str,xs))

def write(name,rows):
    if not rows:
        return
    with (here/('quick-'+name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(rows)

def process(folder,source):
    restored(folder)
    files=r.links(folder,source)
    mode=folder.parent.name
    head=dict(run=mode,session=folder.name)
    trips,media,markers=[],[],[]
    for timeline in sorted(folder.glob('recordings-*/timeline.jsonl')):
        markers.extend(row['data'] for row in lines(timeline) if row['kind']=='event')
        for clip in sorted(timeline.parent.glob('clip-*')):
            sealed=clip/'sealed.json'
            if not sealed.exists():
                media.append((dict(**head,clip=clip.name,sealed=False,frames='',origin='',lastPTS='',
                                   reason='unsealed',sha256='',ptsSHA256='',stages=''),[]))
                continue
            meta=r.read(sealed)
            video=clip/'window-video/capture.mp4'
            pts=video.with_name('video-timestamps.tsv')
            assert sha(video)==meta['sha256'] and sha(pts)==meta['ptsSha256']
            stamps=[float(line.split()[0]) for line in pts.read_text().splitlines()]
            assert len(stamps)==meta['frames'] and all(x<y for x,y in zip(stamps,stamps[1:]))
            media.append((dict(**head,clip=clip.name,sealed=True,frames=len(stamps),
                               origin=meta['origin'],lastPTS=stamps[-1],reason=meta['reason'],
                               sha256=meta['sha256'],ptsSHA256=meta['ptsSha256'],stages=''),stamps))

    def moment(label,attempt,stage):
        out=[]
        for event in markers:
            if event['label']!=label or event['data'].get('attemptId')!=attempt:
                continue
            for meta,pts in media:
                if not pts:
                    continue
                stamp=event['start']-meta['origin']
                if not pts[0]-.08<=stamp<=pts[-1]+.08:
                    continue
                j=bisect.bisect_left(pts,stamp)
                k=min(range(max(0,j-1),min(j+1,len(pts))),key=lambda n:abs(pts[n]-stamp))
                out.append(f"{meta['clip']}/{k}/{pts[k]:.6f}")
                meta['stages']=join(dict.fromkeys((meta['stages']+'|'+str(stage)).strip('|').split('|')))
        return join(out)

    records=lines(folder/'transactions.jsonl')
    for i,row in enumerate(records):
        if not row['label'].startswith('visible-'):
            continue
        assert i>0 and records[i-1]['label']=='before-departure'
        stage=int(row['label'].split('-')[1])
        paid=r.roundtrip(r.read(files[i]))[1]
        report=paid['lastFight']
        assert report['stageId']==stage
        attempt=report['attemptId']
        settled=i+1<len(files) and records[i+1]['label']=='settled-'+str(stage)
        before=r.roundtrip(r.read(files[i-1]))[1]
        after=r.roundtrip(r.read(files[i+1]))[1] if settled else paid
        record=ledger(stage,before,paid,after)
        assert predecessor[stage] in before['passedStages']
        trips.append(dict(**head,area=original[stage]['AreaId'],stage=stage,required=predecessor[stage],
                          mode='preflight' if mode.startswith(prefix+'Pre') else 'formal',
                          status='returned' if settled else 'settlement-observed-only',
                          won=record['won'],lanes=join(int(record['lanes'][j]) for j in (1,2,3)),
                          first=stage not in before['passedStages'] and report['won'],
                          paid=files[i].stem,returned=files[i+1].stem if settled else '',sha256=row['sha256'],
                          scene=report['roomPath'],receipts=record['receiptCount'],
                          granted=join(f'{k}x{v}' for k,v in record['granted'].items()),
                          before=join(balance(before,k) for k in wallet),after=join(balance(after,k) for k in wallet),
                          unlocked=join(record['unlocked']),
                          **{key+'PTS':moment(key,attempt,stage) for key in
                             ('gather','departure','playing','fixed-settlement','returned')}))
    summary=dict(**head,seconds=round(r.read(folder/'duration.json')['seconds'],3),
                 inputSHA=sha(source),checkpoints=len(files),latest=records[-1]['label'] if files else '',
                 latestSHA=sha(files[-1]) if files else '',clips=len(media),restored=True,
                 consoleErrors=r.read(folder/'final-console.json')['totalCount'],
                 restoreProof=sha(folder/'restoration.json'),toolCompleted=(folder/'completed.json').exists())
    return summary,trips,[m for m,_ in media],files[-1] if files else source

def main():
    initial=source=historical()
    sessions,fights,clips=[],[],[]
    for folder in sorted(r.ROOT.glob(prefix+'*/*'),key=lambda p:p.name):
        if not (folder/'restoration.json').exists():
            print('No restoration proof',folder.name)
            continue
        pre=folder.parent.name.startswith(prefix+'Pre')
        summary,trips,media,last=process(folder,initial if pre else source)
        if not pre:
            source=last
        sessions.append(summary)
        fights.extend(trips)
        clips.extend(media)
    for name,rows in [('sessions',sessions),('fights',fights),('clips',clips)]:
        write(name,rows)
        print(name,len(rows))

if __name__=='__main__':
    main()

