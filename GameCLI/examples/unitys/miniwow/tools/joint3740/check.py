from media import root,ledger,read
assert __debug__
a,b,c,d=[ledger(t,i) for t,i in [(163937,3),(164002,2),(164037,2),(164037,5)]]
def diff(a,b):
    a,b=a['items'],b['items']
    return {k:b.get(k,0)-a.get(k,0) for k in a.keys()|b.keys() if a.get(k,0)!=b.get(k,0)}
assert diff(a,b)=={'20005':30,'70008':60}
assert set(b['daily']['tasks'])-set(a['daily']['tasks'])=={80002,80008,80011}
assert b['daily']==c['daily'] and diff(c,d)=={'83008':15,'81001':2}
assert d['daily']['stages']==[1,2,3]
for t,i in [(164037,7),(164149,2),(164203,1),(164203,3)]:
    e=ledger(t,i)
    assert e['daily']==d['daily'] and not diff(e,d),diff(e,d)
x,y,z=[ledger(164510,i) for i in (1,3,7)]
assert x['growthTrial']==ledger(164305,3)['growthTrial'] and x['items']['83001']==121
assert diff(x,y)=={'31156':100,'77006':1,'77016':2} and diff(y,z)=={'31156':120}
assert len(z['growthTrial']['tasks'])==62 and z['growthTrial']['tasks']==x['growthTrial']['tasks']
assert not z['growthTrial']['extra'] and len(z['growthTrial']['normal'])==5
for t,i in [(164510,9),(164538,2),(164617,2),(164630,2),(164630,4)]:
    e=ledger(t,i)
    print(t,i,diff(z,e))
    assert e['growthTrial']==z['growthTrial'] and diff(z,e)==[{}, {'77016':2}, {'77006':2,'77016':3,'76081':3}, {'77006':2,'77016':3,'76081':3}, {'77006':2,'77016':3,'76081':5}][[(164510,9),(164538,2),(164617,2),(164630,2),(164630,4)].index((t,i))]
for t,i in [(164002,4),(164002,7),(164002,10),(164002,13),(164335,0),(164335,4),(164335,7),(164335,10)]:
    def get(key):return read(next(root.glob(f'{t}*/{key}{i}.json')))
    inset=get('inset-')
    w,h=get('geometrypage-')['renderSize']
    assert w==1080 and h==inset['height']+168
    names=['Box0','Box1','Box2','ScoreClick'] if t==164002 else ['Day0','Day4','Group2','ScoreClick','CloseClick','TipsClick']
    key=[v for v in get('Boundspage-') if v['name'] in names]
    assert len(key)==len(names) and all(0<=v['x0']<v['x1']<=w and 72<=v['y0']<v['y1']<=h-96 for v in key),key
    if t==164335:assert inset['count']==1
    else:
        layers=get('Layerspage-')
        assert len(layers)==2 and all(l['live'] and not l['raycastTarget'] for l in layers)
    print(t,h,len(key))
for i,n in [(0,0),(1,2),(2,2),(3,0),(7,0)]:
    assert len(read(next(root.glob(f'164037*/Layerspage-{i}.json'))))==n
print('window transactions, restarts and insets verified')

