"""Recompute observed windows from b23w Player evidence. No Player or database writes."""
import csv
import hashlib
import json
import math
from pathlib import Path
import statistics
import struct
import sys
import zipfile

here = Path(__file__).resolve().parent
batch = here.parent
root = Path('C:/MWB23w')
format_ = struct.Struct('<iiddii28qdd')
fields = ('frame step sec ms focus gc threadBytes mono heap used reserved main render alloc draw batches '
          'passes tris verts gfx texture mesh audio anim bundles canvas collect present loop editor behaviours '
          'wait canvases script gpu renderMs').split()
with zipfile.ZipFile(batch.parent/'async23a/raw/sync2.zip') as archive:
    expected = sorted(archive.read('values.tsv').decode().splitlines())
assert len(expected)==143 and sum(int(row.split('\t')[1]) for row in expected)==102291


def read(folder):
    tag = folder.parent.name if folder.name=='previous' else folder.name
    args,case,scenario,pid,stamp = json.loads((folder/'launch.json').read_bytes())
    mode = Path(args[0]).parent.name
    assert mode in ('C1','C2','C3','C4','C5','N2','N3','N4','N6','C6') and case in ('chapter-113','restart')
    label = tag + ('hot' if case=='restart' else '')
    for side in ('before','after'):
        assert json.loads((batch/'raw'/(label+side+'.json')).read_bytes())['match']
    data = json.loads((folder/'verified.json').read_bytes())
    assert data['integrity']=='ok' and data['isolated']
    assert json.loads((folder/'provenance.json').read_bytes())['source_sha256'] == (
        '7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55')
    notes = (folder/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'FAIL' not in notes
    setup = next(line for line in notes.splitlines() if line.startswith('setup\t'))
    control = [x for x in notes.splitlines() if x.startswith(('popup ', 'check\t', 'cache\t',
                                                             'pending\t','home\t','active\t'))]
    keys = sorted(row.rsplit('\t',1)[0] for row in (folder/'cache13.tsv').read_text().splitlines())
    warm = sorted((folder/'warm13.tsv').read_text().splitlines())
    condition = [setup,control,keys,warm,(folder/'steps.tsv').read_text()]
    fingerprint = hashlib.sha256(json.dumps(condition).encode()).hexdigest()
    assert 'check Login\tTrue' in notes and 'check Home\tTrue' in notes
    log = (folder/'game.log').read_text(errors='replace').replace('/','\\')
    assert str(root/tag/'miniwow.db') in log
    assert sorted((folder/'values.tsv').read_text().splitlines())==expected
    lines = (folder/'startup.tsv').read_text().splitlines()
    stats = dict(zip(lines[0].split(),lines[1].split()))
    assert stats['ready']=='True' and stats['early']=='0' and stats['earlyLogin']=='0'
    events = {key:(int(frame),int(tick)) for key,frame,tick in (line.split() for line in lines[3:])}
    assert events['ready'][1]<=events['entities'][1]<=events['systems'][1]<=events['login'][1]
    extras = [line.split() for line in (folder/'configuration.tsv').read_text().splitlines()]
    assert extras[0][0]=='clickable'
    events['clickable'] = tuple(map(int,extras[0][1:]))
    if mode in ('C2','C3','C4','N2','N3','N4','N6'):
        assert stats['updateFrames']=='0' and int(stats['worker'])>0 and stats['main']!=stats['worker']
    if mode in ('C3','N3'):
        final = 12 if mode=='C3' else 15
        assert extras[1] == ['faults',str(final),str(2*(final+1)),str(final-2),'1','2']
        assert [int(row[1]) for row in extras if row[0]=='unchanged' and row[3]=='143'] == list(range(final-1))
        assert [int(row[1]) for row in extras if row[0]=='published']==[final-1,final]
        assert any(row[0]=='discard' and int(row[1])==final and row[3]=='2' for row in extras)
        assert int(stats['reads'])>0 and log.count('MINIWOW_CONFIG_LOAD_FAILED')==final-2
        if mode=='N3':
            assert log.count('Missing active startup coordinator or login system.')==2
            assert 'MissingStartupSystem' in log
        assert events['workerEnd'][1]-events['workerStart'][1] >= int(stats['hz'])*4
    elif tag=='cfgfilm':
        assert 'Unexpected Player dimensions 1080x1080' in log
    else:
        assert 'Exception:' not in log and 'MINIWOW_CONFIG_LOAD_FAILED' not in log
    if mode in ('C6','N6'):
        video = [line.split() for line in notes.splitlines() if line.startswith('video\t')]
        pts = [line.split() for line in (folder/'pts.tsv').read_text().splitlines()]
        assert all(float(a[1]) < float(b[1]) for a,b in zip(pts,pts[1:]))
        assert video and len(pts)==sum(int(item[2]) for item in video)
        for _,name,n,code in video:
            assert code=='0' and int(n)>0 and (folder/name).stat().st_size>0
            assert [int(x[0]) for x in pts if x[4]==name]==list(range(int(n)))
        assert int(pts[-1][2])>=events['clickable'][0]
    def ms(start,end):
        if not events[start][1] or not events[end][1]:
            return None
        return round((events[end][1]-events[start][1])*1000/int(stats['hz']),4)

    frames = [dict(zip(fields,record)) for record in format_.iter_unpack((folder/'frames.bin').read_bytes())]
    assert all(a['frame']+1==b['frame'] for a,b in zip(frames,frames[1:]))
    begin,ready = events['begin'][0],events['ready'][0]
    window = [frame for frame in frames if begin<=frame['frame']<=ready]
    assert len(window)==ready-begin+1
    during = window[1:-1]
    previous = next(frame for frame in frames if frame['frame']==begin-1)
    os = list(csv.DictReader((folder/'system.csv').open()))
    # NTFS can preserve a previous creation time when restart recreates notes.tsv.
    # The exit action is flushed immediately at the last recorded LateUpdate.
    offset = (folder/'notes.tsv').stat().st_mtime - stamp - frames[-1]['sec']
    assert offset>0
    load = [x for x in os if offset+previous['sec']<=float(x['sec'])<=offset+window[-1]['sec']]
    after = next((x for x in os if float(x['sec'])>=offset+window[-1]['sec']),None)
    last = [x for x in os if offset+frames[-1]['sec']-2<=float(x['sec'])<=offset+frames[-1]['sec']]
    fg = {int(i):int(p) for i,p in (line.split() for line in (folder/'foreground.tsv').read_text().splitlines())}
    raw = [frame['ms'] for frame in window]
    mid = sorted(frame['ms'] for frame in during)
    waits = len(during)
    result = dict(tag=label,mode=mode,case=case,condition=fingerprint,setup=setup.replace('\t','/'),
                  start=begin,ready=ready,login=events['login'][0],
                  clickable=events['clickable'][0],duration=ms('begin','ready'),toLogin=ms('begin','login'),
                  clickMs=ms('begin','clickable'),copy=ms('begin','copyDone'),workerMs=ms('workerStart','workerEnd'),
                  entities=ms('entities','systems'),systems=ms('systems','installed'),install=ms('entities','installed'),
                  publish=ms('publishStart','ready'),maxFrame=max(raw),over50=sum(x>50 for x in raw),
                  over100=sum(x>100 for x in raw),waiting=waits,waitFps=1000*waits/sum(mid) if waits else None,
                  waitP95=mid[math.ceil(.95*waits)-1] if waits else None,
                  focus=sum(x['focus'] for x in window)/len(window),
                  foreground=sum(fg[x['frame']]==pid for x in window),
                  osOffset=offset,osLoad=len(load),osVisible=sum(int(x['visible']) for x in load),
                  osFront=sum(int(x['foreground'])==pid for x in load),
                  wsLoad=max((int(row['ws']) for row in load),default=None),
                  privateLoad=max((int(row['private']) for row in load),default=None),
                  postDelay=round(float(after['sec'])-offset-window[-1]['sec'],4) if after else None,
                  wsPost=int(after['ws']) if after else None,privatePost=int(after['private']) if after else None,
                  homeSamples=len(last),wsStable=statistics.median(int(x['ws']) for x in last) if last else None,
                  privateStable=statistics.median(int(x['private']) for x in last) if last else None,
                  launchForeground=sum(int(row['foreground'])==pid for row in os),
                  visible=sum(int(row['visible']) for row in os),samples=len(os),
                  draw=statistics.median(x['draw'] for x in window),
                  gc=window[-1]['gc']-previous['gc'],reads=stats['reads'],early=stats['early'],
                  updateFrames=stats['updateFrames'],wsRun=max(int(row['ws']) for row in os),
                  privateRun=max(int(row['private']) for row in os),mainB=None,workerB=None)
    if mode in ('C4','C5','N4'):
        assert extras[1][0]=='allocation'
        result.update(mainB=int(extras[1][1]),workerB=int(extras[1][2]))
    home = [x for x in frames if x['sec']>=frames[-1]['sec']-1]
    for name in ('mono','heap','used','reserved'):
        result[name+'Peak'] = max(x[name] for x in window)
        result[name+'Ready'] = window[-1][name]
        result[name+'Home'] = statistics.median(x[name] for x in home)
    return result


if __name__=='__main__':
    results = []
    for tag in sys.argv[1:]:
        folder = root/tag
        for sample in [folder/'previous',folder]:
            if sample.is_dir():
                v = read(sample)
                print(*(v[key] for key in ('tag','mode','duration','maxFrame','clickable','foreground','focus','visible','samples','draw')))
                results.append(v)
    with (here/'windows.csv').open('x',newline='') as f:
        writer = csv.DictWriter(f,fieldnames=results[0].keys())
        writer.writeheader()
        writer.writerows(results)
