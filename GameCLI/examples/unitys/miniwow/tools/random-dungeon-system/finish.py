"""Final impact verification. Continue the retained, unmodified natural village after the first delivery."""
import hashlib
import json
import time
import traceback
from collections import Counter
from pathlib import Path

from search_cases import config, VILLAGE

root=Path(__file__).resolve().parents[2]
prior=root/'client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-100448-party-072-candidate02'


def load(name):
    return json.loads((prior/(name+'.json')).read_bytes())


def continuation(path):
    prefs=json.loads(path.read_bytes())
    state=load('natural-failure-state')
    assert hashlib.sha256((prior/'natural-failure-state.json').read_bytes()).hexdigest()=='ce2659d672a357bebe0709f7493e2ad878df8fa6b8dbc2390c519c401b82c76d'
    tasks=json.loads(prefs['task.taskcollectionentity.chapterid'])
    assert state['phase']=='AwaitRecruit' and prefs['home.homeentity.opening']==15
    assert state['chapter']==tasks['chapterId']
    assert sorted((v['id'],v['progress'],v['status']) for v in tasks['tasks'])==sorted(
        (v['id'],v['progress'],['Active','Completed','Claimed'].index(v['status'])) for v in state['tasks'])
    village=state['save']
    assert village==load('natural-1-04-arrived')
    assert village['lastFight']['attemptId']=='c785a5d66cdb49008ce22ea361476563'
    prefs[VILLAGE]=json.dumps(village,ensure_ascii=False)
    return prefs,village


def visible(r,name):
    return r.call('MiniwowIncomeRecruitProbe','IsButtonReady',name).lower()=='true'


def report(r,label,scroll):
    r.button('TaxClick')
    r.button('ReportClick')
    r.wait(lambda:v if (v:=json.loads(r.call('TaxDeliveryObserver','Report'))) and v['rows'] and v['total'] else None,
           'original daily report bound',20)
    r.save(label+'-daily',json.loads(r.call('TaxDeliveryObserver','Report')))
    r.capture(label+'-daily')
    if scroll:
        values=[]
        for _ in range(10):
            data=json.loads(r.call('CompletionObserver','Scroll'))
            values.append(data)
            if data is None:
                break
        r.save(label+'-scroll',values)
        r.capture(label+'-scrolled')
    r.button('CloseClick')


def collect(r,label,report_data):
    before=r.state_at(label+'-04-arrived')
    if before['tax']['balance']:
        if not visible(r,'TaxClick'):
            r.walk_to(60020)
        report(r,label,True)
        r.button('ReceiveButton')
        r.wait(lambda:not r.observe()['save']['tax']['balance'],'native tax collection',30)
        r.button('CloseClick')
    paid=r.state_at(label+'-05-collected')
    assert paid['tax']['collections']==before['tax']['collections']+int(before['tax']['balance']>0)
    if report_data['won']:
        identity=report_data['eventId']
        r.event(label+'-reward',identity)
        r.wait(lambda:r.observe()['save']['explore']['randomEvents'][identity]['status']==3,'separate hand claim',25)
        r.button('CloseClick')
    return r.state_at(label+'-06-claimed')


def natural(r,path):
    prefs,village=continuation(path)
    r.save('continuation-input',prefs)
    r.save('continuation-provenance',dict(source=str(prior/'natural-failure-state.json'),
        taskAndOpening='47 unchanged configurations, status, progress, chapter, and opening verified against retained input',
        village='HomeVillageEntity.Snapshot unchanged and equal to natural-1-04-arrived',edits=[]))
    r.enter(r.output/'continuation-input.json')
    first=village['lastFight']
    start=r.state_at('continuation-start')
    assert start['lastFight']['attemptId']==first['attemptId'] and start['tax']==village['tax']
    issues=[]
    def claims(label,battle):
        try:
            collect(r,label,battle)
        except Exception:
            issues.append(traceback.format_exc())
            r.save('claims-errors',issues)
    with r.video('natural-1-hand-claims'):
        claims('natural-1',first)
    if issues:
        r.login()
        r.full_restart()
        r.load_observer()
    r.wait_read(lambda:r.observe()['input'],'second attempt Home',45)
    attempts=[first['attemptId']]
    for index in range(2,5):
        label='natural-'+str(index)
        identity=r.wait(lambda:next((k for k,v in r.observe()['save']['explore']['randomEvents'].items()
                                     if v['status']==0 and v['areaId']==1),None),'available discovery',150)
        event,battle,settled=r.battle(label,identity)
        attempt=battle['attemptId']
        assert attempt not in attempts
        receipts={k:v for k,v in settled['tax']['entries'].items() if v['attemptId']==attempt}
        r.save(label+'-receipts',receipts)
        received=Counter()
        for row in receipts.values():
            for item in row['materials']:
                received[str(item['itemId'])]+=item['amount']
        with r.video(label+'-deliveries'):
            def arrived():
                s=r.observe()['save']
                return s if all(s['tax']['entries'][k]['submitted'] for k in receipts) else None
            try:
                delivered=r.wait(arrived,'receipt-specific material delivery by heroes',240)
            finally:
                r.save(label+'-walks',json.loads(r.call('TaxDeliveryObserver','Stop')))
            r.save(label+'-delivery-deltas',{i:[settled['items'].get(i,0),n,delivered['items'].get(i,0)]
                                            for i,n in received.items()})
            claims(label,battle)
        if received:
            attempts.append(attempt)
            break
    r.login()
    r.full_restart()
    r.load_observer()
    r.wait_read(lambda:r.observe()['input'],'restart Home')
    final=r.state_at('natural-9-restarted')
    r.save('natural-published',json.loads(r.call('CompletionObserver','Progress')))
    assert len(attempts)==2
    for attempt in attempts:
        assert final['fightReceipts'].count(attempt)==1
        assert any(row['attemptId']==attempt and row['submitted'] and row['materials']
                   for row in final['tax']['entries'].values())
    r.login()
    r.save('natural-final-typed',json.loads(r.call('MiniwowChapterProbe','CapturePreferences')))
    assert not issues,issues


def cases(r,path):
    prefs=json.loads(path.read_bytes())
    village=load('search-restored')
    e=village['explore']
    e['unlockedAreas'].append(2)
    e['viewedAreas'].append(2)
    e['currentAreaId']=2
    e['areaLevels']['2']=min(v['ID'] for v in config('ExploreLevel').values() if v['AreaID']==2)
    definitions=config('ExploreRandomEvent')
    def event(identity,definition,status,victories):
        area=definitions[str(definition)]['AreaID']
        source=config('ExploreArea')[str(area)]
        index=min(range(len(source['RandomX'])),key=lambda i:abs(source['RandomX'][i]-360)+abs(source['RandomY'][i]-560))
        e['randomEvents'][identity]=dict(eventId=identity,areaId=area,defId=definition,status=status,
            x=source['RandomX'][index],y=source['RandomY'][index],assemblies=[],victories=victories)
    event('declared-unavailable',5,0,0)
    event('declared-empty',29,2,1)
    assert not definitions['5']['ConsumerAvailable'] and not definitions['29']['RewardItemIDs']
    for task in load('search-task-apply'):
        if task['declaredAreaWins']:
            for index in range(task['target']):
                event('quality-'+str(task['id'])+'-'+str(index),task['definition'],3,1)
    now=621355968000000000+time.time_ns()//100
    tick=((now+8*3600*10000000)//864000000000)*864000000000-8*3600*10000000
    for i in (0,1):
        k='declared-date-'+str(i)
        village['tax']['entries'][k]=dict(receiptId=k,heroId=133,attemptId=k,eventId=k,
            gross=100,net=78,tax=22,submitted=True,submittedUtcTicks=tick-1+i,materials=[])
        village['tax']['balance']+=22
        village['heroGoldById']['133']+=78
    prefs[VILLAGE]=json.dumps(village,ensure_ascii=False)
    r.save('declared-final-input',prefs)
    r.save('declared-final-scope',dict(natural=False,source=str(prior/'search-restored.json'),
          changes='area 2, unavailable and empty instances, four task-quality inputs, two timestamped unclaimed receipts',
          actualPayment='retained c2 search, ticket declared',taskReceipts='unchanged'))
    r.enter(r.output/'declared-final-input.json')
    failures=[]
    def check(name,fn):
        try:
            fn()
        except Exception:
            failures.append(dict(case=name,trace=traceback.format_exc()))
            r.save('supplement-issues',failures)
    def progress():
        result=json.loads(r.call('CompletionObserver','Progress'))
        r.save('task-published',result)
        assert len(result['matches'])==26 and all(v['progress']>0 for v in result['matches'])
    def economy():
        result=json.loads(r.call('CompletionObserver','Economy'))
        r.save('day-and-empty',result)
        assert result['earlier']==9 and result['later']==4 and result['balance']==result['retained']==44
        assert result['empty'] and result['unchanged'] and not any(result[k] for k in ('repeat','duplicate','emptyRepeat'))
    def missing():
        with r.video('unsupported'):
            before=r.state_at('unavailable-before')
            r.event('unsupported','declared-unavailable')
            r.wait(lambda:json.loads(r.call('CompletionObserver','Missing'))['visible'],'resource refusal visible',15)
            r.capture('unsupported')
            after=r.state_at('unavailable-after')
            assert before['items']['83008']==after['items']['83008'] and not r.route()['active']
            r.button('CloseClick')
    def daily():
        r.login()
        r.full_restart()
        r.load_observer()
        r.wait_read(lambda:r.observe()['input'],'retained balance Home')
        state=r.state_at('day-restart')
        assert state['tax']['balance']==44
        with r.video('two-dates'):
            r.call('MiniwowFacilityProbe','PlaceAtResident',60020)
            try:
                report(r,'two-dates',True)
                r.button('CloseClick')
            finally:
                r.call('MiniwowFacilityProbe','RestorePlayer')
    def empty():
        bare=json.loads(path.read_bytes())
        s=json.loads(bare[VILLAGE])
        s['tax']=dict(balance=0,entries={},collections=0,collectionReceipts={})
        bare[VILLAGE]=json.dumps(s,ensure_ascii=False)
        r.save('declared-empty-report',bare)
        r.enter(r.output/'declared-empty-report.json')
        with r.video('empty-report'):
            r.call('MiniwowFacilityProbe','PlaceAtResident',60020)
            try:
                report(r,'empty',False)
                r.button('CloseClick')
            finally:
                r.call('MiniwowFacilityProbe','RestorePlayer')
    for name,fn in [('progress',progress),('economy',economy),('missing',missing),('daily',daily),('empty',empty)]:
        check(name,fn)
    assert not failures,failures

