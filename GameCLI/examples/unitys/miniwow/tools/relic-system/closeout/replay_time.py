from replay_closeout import *
def pool():
    first=state(151932,2)
    assert first['daily']['day']==20817 and 80010 not in first['daily']['tasks']
    assert '80010' not in first['daily']['progress'] and first['relicDraw']['freeDay']==20816
    unchanged(first,state(152028,1))
    for t,i,n,cost,total,qty in ((152028,6,1,0,12,11),(152051,4,10,10,22,1)):
        v=state(t,i)
        pending=v['relicDraw']['pending']
        assert pending['poolId']==2 and pending['cost']==cost and len(pending['results'])==n
        assert v['relicDraw']['freeDay']==20817 and v['relicDraw']['totalDraws']==total
        assert v['items']['190004']==qty and v['daily']['progress']['80010']==1
    closed=state(152140,1)
    assert closed['relicDraw']['pending'] is None and closed['items']==v['items']
    assert 80010 in state(152140,6)['daily']['tasks']
    print('day22 pool2, rollover, free, paid x10 and claim passed')
if __name__=='__main__':
    pool()

def unlock():
    import itertools
    assert claim(152235,2)['status']==1 and claim(152235,9)['status']==2
    first=state(152235,9)
    second=state(152459,2)
    assert first['relicDraw']['deferredUnlock'] and not second['relicDraw']['deferredUnlock']
    assert first['explore']['createdDayTicks']-second['explore']['createdDayTicks']==864000000000
    assert claim(152459,2)['status']==2
    assert any(c['owner']=='UIFeatureUnlock' for c in read(run(152459)/'page-2.json')['controls'])
    assert not any(c['owner']=='UIFeatureUnlock' for c in read(run(152518)/'page-1.json')['controls'])
    groups=[list(v) for _,v in itertools.groupby(read(run(152550)/'guide.json'),lambda s:s['mask'])]
    assert [g[0]['target'] for g in groups]==['OpenClick','Relic','Tab0','Map0','OneExploreBtn']
    for g in groups:
        assert abs(g[0]['ready']-g[0]['time']-.2)<.03
        target=g[-1]['target']
        hit='Icon' if target=='Map0' else target
        assert all(s['hit']==('TaskGuideMask' if s['blocked'] else hit) for s in g)
        assert any(c['accepted'] and c['dispatched'] and c['hit']==hit and c['handler']==target
                   for c in (read(f) for f in run(152550).glob('click-*.json')))
        assert all(s['active'] and s['x']==s['fx'] and s['y']==s['fy'] for s in g)
        assert all(s['blocked']==(s['time']<s['ready']) or abs(s['time']-s['ready'])<.0001 for s in g)
    assert state(152550,12)['relicDraw']['pending']['cost']==0
    assert state(152637,2)['relicDraw']['pending'] is None
    unchanged(state(152637,2),state(152637,5))
    print('day1 lock, day2 unlock, guide, free and locked map passed')

if __name__=='__main__':
    unlock()
    for t in (151932,152007,152028,152051,152116,152140,152235,152459,152518,152550,152637):
        print(json.dumps(recording(t),ensure_ascii=False))


def trial():
    before=state(153146,1)
    for t,i,ids in [(153210,1,[90046]),(153228,3,range(90046,90050)),(153228,10,range(90041,90050))]:
        v=state(t,i)
        rewards={'83001':2,'70008':100,'190004':1}
        assert v['growthTrial']['tasks']=={**before['growthTrial']['tasks'],**{str(k):rewards for k in ids}}
        assert v['items']=={**before['items'],**{k:before['items'].get(k,0)+len(ids)*qty for k,qty in rewards.items()}}
        assert before['relicDraw']==v['relicDraw']
    print('trial 9 tasks, +18 points, +900 diamonds, +9 tickets and exact remaining inventory OK')
if __name__=='__main__':
    trial()
    for t in (153045,153109,153146,153210,153228):
        print(json.dumps(recording(t),ensure_ascii=False))

if __name__=='__main__':
    unchanged(state(152140,6),state(153340,2))
    v=state(153340,10)
    assert v['relicDraw']['skipMovie'] and v['relicDraw']['pending']['poolId']==2
    assert v['relicDraw']['pending']['cost']==1 and '30007' in v['relicDraw']['owned']
    assert v['items']['190004']==0 and v['relicDraw']['totalDraws']==23
    end=state(153421,2)
    assert end['relicDraw']['pending'] is None and end['items']==v['items']
    unchanged(end,state(153421,6))
    unchanged(end,state(153445,2))
    for t in (153340,153421,153445):
        print(json.dumps(recording(t),ensure_ascii=False))
    print('restart, skip, paid one, completed, switch, zero balance OK')
