"""Read the sealed MW-079 closeout evidence without touching a live game."""
from pathlib import Path
import sys,json
sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
from replay import state,run,read,recording

if not __debug__:
    raise RuntimeError("Assertions required")

def raw(t,i):
    return read(run(t)/f'ledger-{i}.json')

def claim(t,i):
    return next(row for row in json.loads(raw(t,i)['task.taskcollectionentity.chapterid'])['tasks'] if row['id']==63213)

def unchanged(a,b):
    for key in ('items','relicDraw','receipts','growthTrial','daily'):
        assert a.get(key)==b.get(key),key

def source():
    before=state(133519,1)
    after=state(133532,0)
    assert claim(133519,1)['status']==1 and claim(133532,0)['status']==2
    assert 63213 not in before['receipts'] and 63213 in after['receipts']
    assert after['items']['70001']-before['items']['70001']==10000
    a,b=state(133532,4),state(133649,0)
    assert b['items']==dict(a['items'],**{'180003':30})
    assert raw(133532,4)['task.taskcollectionentity.chapterid']==raw(133649,0)['task.taskcollectionentity.chapterid']
    for key in ('relicDraw','receipts','growthTrial','daily'):
        assert a.get(key)==b.get(key),key
    unchanged(b,state(133649,4))
    result=state(133705,1)
    assert result['items']==dict(b['items'],**{'180003':0})
    relic=result['relicDraw']
    assert relic['totalDraws']==0 and not relic['pending'] and relic['progressRevision']==1
    assert list(relic['owned'])==['30003']
    print('63213, 30 auxiliary fragments, synthesis and zero draw total OK')

def movie():
    for t,i in [(133951,5),(134103,0)]:
        taps=read(run(t)/f'input-{i}.json')['events']
        assert [e['accepted'] for e in taps]==[True,False,False]
        assert [e['hit'] for e in taps]==['oneExploreBtn','Video','Video']
        intervals=[(b['stamp']-a['stamp'])/1e4 for a,b in zip(taps,taps[1:])]
        assert all(0<gap<200 for gap in intervals)
        print('tap intervals ms',intervals)
    m=read(run(133951)/'interrupt-6.json')['movies'][0]
    assert m['isPlaying'] and m['frame']>0
    unchanged(state(133951,4),state(134038,2))
    a=state(134103,3)
    unchanged(a,state(134103,16))
    assert a['relicDraw']['totalDraws']==1 and a['relicDraw']['pending']['cost']==0
    b=state(134146,2)
    assert b['items']==a['items'] and b['relicDraw']['totalDraws']==1 and b['relicDraw']['pending'] is None
    print('play stop and full restart OK',m['time'])

def layout():
    for t,start in ((133727,0),(133727,15),(133839,4),(133913,0),(134103,4),
                    (134754,1),(134848,0),(134936,3),(135141,2),(135224,0),(135734,0)):
        for i,h in zip(range(start,start+12,3),(1920,2160,2340,2400)):
            d=run(t)
            a=read(d/f'inset-{i}.json')
            assert a['y']==72 and a['height']==h-168 and a['count']>0
            assert read(d/f'geometry-page-{i}.json')['renderSize']==[1080,h]
            for x in read(d/f'bounds-page-{i}.json'):
                left,right=sorted((x['x0'],x['x1']))
                bottom,top=sorted((x['y0'],x['y1']))
                if -1<=left<right<=1081 and 71<=bottom<top<=h-95:
                    continue
                # Full-screen backdrops and offscreen rows behind a modal are reported separately.
                assert x['name'] in ('Blocker','BlackBack','infoBtn','RelicSetCell30','RelicSetCell31','RelicSetCell32',
                                     'TitleButton0','TitleButton1','TitleButton2','UIRelicAlbumCard(Clone)'),x
    d=run(133839)
    for i in (1,2):
        steps=read(d/f'input-{i}.json')['events']
        assert steps[0]['target']=='list' and all(s['moved'] for s in steps[1:])
    assert next(s for s in read(d/'observe-3.json')['scrolls'] if s['name']=='list')['pos']<.001
    print('eleven layouts, four heights, real list drag to end OK')

if __name__=='__main__':
    source()
    movie()
    layout()
    for t in (133449,133519,133532,133649,133705,133727,133839,133913,133951,134038,134103,134146):
        print(json.dumps(recording(t),ensure_ascii=False))
