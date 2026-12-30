import itertools
from replay_closeout import *


def maximum():
    a,b=state(134737,1),state(134737,3)
    assert a['relicDraw']['owned']['20011']['level']==29
    assert b['relicDraw']['owned']['20011']['level']==30
    assert a['items']['190001']==5 and b['items']['190001']==0
    assert not any(c['name']=='btnUpgrade' for c in read(run(134737)/'page-3.json')['controls'])
    unchanged(b,state(134754,14))
    assert next(s for s in read(run(134829)/'observe-1.json')['scrolls'] if s['name']=='groupList')['pos']<.001
    events=read(run(134915)/'input-2.json')['events']
    assert [x['target'] for x in events]==['tenExploreBtn','ForceEndBtn','ForceEndBtn']
    a,b=state(134915,1),state(134915,4)
    assert b['relicDraw']['totalDraws']==a['relicDraw']['totalDraws']+10
    assert a['items']['190004']-b['items']['190004']==10
    assert len(b['relicDraw']['pending']['results'])==10
    c=state(134936,16)
    assert c['items']==b['items'] and c['relicDraw']['pending'] is None
    print("map eight, level cap, cancel, album scroll and paid triple tap OK")


def guide():
    d=run(135106)
    groups=[list(rows) for _,rows in itertools.groupby(read(d/'guide.json'),lambda s:s['mask'])]
    assert [g[0]['target'] for g in groups]==['OpenClick','Relic','Tab0','Map0','OneExploreBtn']
    for group in groups:
        assert all(s['active'] and s['x']==s['fx'] and s['y']==s['fy'] for s in group)
        assert all(s['blocked']==(s['time']<s['ready']) or abs(s['time']-s['ready'])<.0001 for s in group)
        assert abs(group[0]['ready']-group[0]['time']-.2)<.03
        assert group[0]['hit']=='TaskGuideMask' and group[-1]['hit']==group[-1]['target']
        print(group[0]['target'],len(group),sum(s['blocked'] for s in group))
    clicks=[read(f) for f in d.glob('click-*.json')]
    assert sum(c['accepted'] and c['dispatched'] and c['masks']==1 for c in clicks)==5
    assert state(135106,10)['daily']['progress']['80010']==1
    unchanged(state(135141,1),state(135141,16))
    assert 80010 in state(135258,2)['daily']['tasks']
    active=read(run(135312)/'cache-7.json')['movies'][0]
    assert active['bound'] and active['isPlaying']
    assert read(run(135349)/'cache-4.json')['activeEffects']>0
    ended=read(run(135349)/'cache-9.json')
    assert not any(ended[k] for k in ('movies','owners','live','opening','loading','activeEffects','effectTargets','captures','surfaces','cameras'))
    print('guide, daily, pool rejection, movie, effects and final release OK')


if __name__=='__main__':
    steps=read(run(135513)/'input-12.json')['events']
    assert steps[0]['target']=='slider' and len(steps)==11
    assert all(e['moved'] and e['x']==365+37*i for i,e in enumerate(steps[1:],1))
    before=state(135513,11)
    unchanged(before,state(135513,13))
    unchanged(before,state(135734,13))
    print('slider drag and cancellation OK')
    maximum()
    guide()
    for t in (134714,134737,134754,134829,134848,134915,134936,135045,135106,135141,135224,135258,135312,135349,135446,135513,135734):
        print(json.dumps(recording(t),ensure_ascii=False))
