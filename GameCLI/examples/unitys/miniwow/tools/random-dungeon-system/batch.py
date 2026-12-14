"""MW-072 unified native routes, one fresh protected session for the whole candidate."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
from types import SimpleNamespace
import time
import traceback

from smoke import Review, root, protect_current_user, verify_original
import search_cases
import tax_cases
import battle_boundaries
import finish

here=Path(__file__).resolve().parent
cache=root/'client/Library/GameCLI/RandomDungeon'
key='home.homeentity.village'


class Routes(Review):
    def parsed(self,member,*values):
        if member=='Navigation':
            return json.loads(self.call('CompletionObserver','Navigation',*values))
        return super().parsed(member,*values)

    def login(self):
        if self.call('MiniwowPrebattleProbe','IsLoginReady').lower()!='true':
            self.return_login('group boundary')

    def enter(self,path):
        self.login()
        self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
        self.full_restart()
        self.load_observer()
        self.wait_read(lambda:self.observe()['input'],'actual Home input',45)

    def state_at(self,label):
        value=self.observe()['save']
        self.save(label,value)
        return value

    def route(self):
        return self.parsed('Route')

    def event(self,label,identity=None):
        self.button('MapClick')
        def available():
            cells=self.parsed('EventCells')
            return next((cell for cell in cells if cell['id'] and (not identity or cell['id']==identity)
                         and cell['button'] and cell['button']['hitOwnsCenter'] and cell['button']['interactable']),None)
        target=self.wait(available,'actual event '+str(identity),35)
        self.save(label+'-cells',self.parsed('EventCells'))
        pointer=self.parsed('SelectEvent',target['id'])
        self.save(label+'-pointer',pointer)
        assert pointer['accepted']
        return target['id']

    def close_background(self,label,owner):
        pointer=self.wait(lambda:self.parsed('Background',owner),'native background '+owner,20)
        self.save(label+'-background',pointer)
        assert pointer['accepted']

    def battle(self,label,identity=None):
        with self.video(label+'-battle'):
            event=self.event(label,identity)
            self.button('RandomGatherClick',False)
            before=self.state_at(label+'-01-preview')
            assert before['explore']['randomEvents'][event]['status']==0
            self.button('RandomGatherClick')
            def ready():
                value=self.route()
                button=value.get('departure') or {}
                return value if button.get('hitOwnsCenter') and button['interactable'] else None
            gathered=self.wait(ready,'assembled and departure raycast',110)
            self.save(label+'-gathered',gathered)
            paid=self.state_at(label+'-02-paid')
            instance=paid['explore']['randomEvents'][event]
            assert instance['status']==1 and instance['attemptId']==gathered['attemptId']
            definition=search_cases.config('ExploreRandomEvent')[str(instance['defId'])]
            assert before['items']['83008']-paid['items'].get('83008',0)==definition['CostAmount']
            assert self.parsed('ClickDeparture')['accepted']
            self.wait(lambda:self.route()['ready'],'battle rooms ready',90)
            self.button('ContinueClick')
            self.save(label+'-rooms',self.wait(lambda:v if (v:=self.route())['speed']==2 else None,'speed doubled'))
            self.wait(lambda:self.route()['finished'],'five waves terminal',550)
            terminal=self.state_at(label+'-03-settled')
            report=terminal['lastFight']
            assert report['attemptId']==instance['attemptId'] and report['eventId']==event
            assert report['materialDrops']==instance['assembly']['materialDrops']
            self.save(label+'-outcome',self.route())
            self.wait(lambda:'CloseClick' in self.route()['buttons'],'result control')
            self.capture(label+'-settlement')
            if label.startswith('natural-'):
                self.call('TaxDeliveryObserver','TraceBattle',report['attemptId'])
            self.close_background(label,'UIBattleRandomOutcome')
            self.wait(lambda:not self.route()['active'] and self.observe()['input'],'native return',90)
        return event,report,terminal

    def natural(self,path):
        self.enter(path)
        origin=json.loads(json.loads(path.read_bytes())[key])
        self.save('natural-00-input',origin)
        assert not search_cases.active(origin)
        self.wait(lambda:search_cases.active(self.observe()['save']),'exploration discovery',150)
        attempts=set()
        for number in (1,2):
            label='natural-'+str(number)
            event,report,terminal=self.battle(label)
            attempt=report['attemptId']
            attempts.add(attempt)
            receipts={k:v for k,v in terminal['tax']['entries'].items() if v['attemptId']==attempt}
            self.save(label+'-receipts',receipts)
            assert receipts
            with self.video(label+'-return'):
                def arrived():
                    s=self.observe()['save']
                    return s if all(s['tax']['entries'][k]['submitted'] for k,v in receipts.items()
                                     if v['tax'] or v['materials']) else None
                try:
                    delivered=self.wait(arrived,'all committed heroes deliver independently',210)
                finally:
                    self.save(label+'-walks',json.loads(self.call('TaxDeliveryObserver','Stop')))
                self.save(label+'-04-arrived',delivered)
                received=Counter()
                for row in receipts.values():
                    assert row['net']+row['tax']==row['gross']
                    for item in row['materials']:
                        received[str(item['itemId'])]+=item['amount']
                assert received
                self.save(label+'-delivery-deltas',{i:[terminal['items'].get(i,0),n,delivered['items'].get(i,0)]
                                                   for i,n in received.items()})
                if delivered['tax']['balance']:
                    self.walk_to(60020)
                    self.button('TaxClick')
                    self.button('ReportClick')
                    self.wait(lambda:json.loads(self.call('TaxDeliveryObserver','Report')),'report visible')
                    self.save(label+'-report',json.loads(self.call('TaxDeliveryObserver','Report')))
                    self.button('CloseClick')
                    self.button('ReceiveButton')
                    self.wait(lambda:not self.observe()['save']['tax']['balance'],'tax hand claim')
                    self.button('CloseClick')
                self.state_at(label+'-05-collected')
                if report['won']:
                    self.event(label+'-reward',event)
                    self.wait(lambda:self.observe()['save']['explore']['randomEvents'][event]['status']==3,
                              'separate event claim')
                    self.button('CloseClick')
                self.state_at(label+'-06-claimed')
        assert len(attempts)==2
        self.login()
        self.full_restart()
        self.wait_read(lambda:self.observe()['input'],'restart input',45)
        final=self.state_at('natural-3-restarted')
        assert attempts <= {row['attemptId'] for row in final['tax']['entries'].values() if row['submitted']}

    def interrupt(self,path):
        prefs,village=tax_cases.fixture(path)
        rows=village['tax']['entries']
        for i in range(8,16):
            row=rows['fixture-127-0:127'].copy()
            row['attemptId']='fixture-127-'+str(i)
            row['receiptId']=row['attemptId']+':127'
            rows[row['receiptId']]=row
        prefs[key]=json.dumps(village,ensure_ascii=False)
        self.save('interrupt-fixture',prefs)
        self.enter(self.output/'interrupt-fixture.json')
        def moving():
            s=self.observe()['save']
            return s if s['tax']['balance'] and any(not v['submitted'] and v['heroId']==127
                for v in s['tax']['entries'].values()) else None
        with self.video('queue-interrupt'):
            self.call('MiniwowFacilityProbe','PlaceAtResident',60020)
            try:
                middle=self.wait(moving,'available tax with pending deliveries',55)
                self.save('interrupt-before',middle)
                self.button('TaxClick')
                self.button('ReceiveButton')
                self.wait(lambda:not self.observe()['save']['tax']['balance'],'collect during transport')
                self.button('CloseClick')
                current=self.state_at('interrupt-after')
            finally:
                self.call('MiniwowFacilityProbe','RestorePlayer')
            self.login()
        assert any(not v['submitted'] and v['heroId']==127 for v in current['tax']['entries'].values())
        self.full_restart()
        self.load_observer()
        self.wait_read(lambda:self.observe()['input'],'restored Home input')
        def done():
            saved=self.observe()['save']
            return saved if all(v['submitted'] or v['heroId'] in tax_cases.BLOCKED
                for v in saved['tax']['entries'].values()) else None
        delivered=self.wait(done,'interrupted bags resume',120)
        self.save('interrupt-final',delivered)
        assert delivered['tax']['balance']==0
        assert delivered['tax']['collections']==village['tax']['collections']+1
        for i in range(76001,76005):
            total=sum(m['amount'] for v in rows.values() if not v['submitted']
                      and v['heroId'] not in tax_cases.BLOCKED for m in v['materials'] if m['itemId']==i)
            assert delivered['items'].get(str(i),0)-village['items'].get(str(i),0)==total,(i,total)

    def representative(self,path,identity):
        prefs=json.loads(path.read_bytes())
        village=json.loads(prefs[key])
        e=village['explore']
        d=search_cases.config('ExploreRandomEvent')[str(identity)]
        a=d['AreaID']
        area=search_cases.config('ExploreArea')[str(a)]
        e.setdefault('unlockedAreas',[1])
        e.setdefault('viewedAreas',[1])
        if a not in e['unlockedAreas']:
            e['unlockedAreas'].append(a)
            e['viewedAreas'].append(a)
            e['areaLevels'][str(a)]=min(v['ID'] for v in search_cases.config('ExploreLevel').values() if v['AreaID']==a)
        e['currentAreaId']=a
        label='declared-'+str(d['BattleID'])
        index=min(range(len(area['RandomX'])),key=lambda k:abs(area['RandomX'][k]-360)+abs(area['RandomY'][k]-560))
        e['randomEvents'][label]=dict(eventId=label,areaId=a,defId=identity,status=0,
            x=area['RandomX'][index],y=area['RandomY'][index],assemblies=[],victories=0)
        prefs[key]=json.dumps(village,ensure_ascii=False)
        self.save(label+'-fixture',prefs)
        self.enter(self.output/(label+'-fixture.json'))
        event,report,terminal=self.battle(label,label)
        assert report['stageId']==d['BattleID'] and report['roomPath'].endswith('/map_'+('11' if a==1 else '2')+'.prefab')


def run(candidate,groups):
    record=next(r for r in json.loads((root/'tools/growth-capability-batch/NEXT-INPUTS.json').read_bytes())['inputs']
                if r['key']=='natural-green-complete')
    path=root/record['path']
    assert len(path.read_bytes())==record['bytes'] and hashlib.sha256(path.read_bytes()).hexdigest()==record['sha256']
    folder=cache/'observers'/candidate
    observer=folder/'HeroReview.dll'
    assert hashlib.sha256(observer.read_bytes()).hexdigest()==json.loads((folder/'compile.json').read_bytes())['sha256']
    args=SimpleNamespace(mode='072-'+candidate,observer=observer,protection=Path(protect_current_user()['protection']))
    verify_original(args.protection)
    r=Routes(args)
    print(r.output,flush=True)
    results={}
    start=time.monotonic()
    try:
        r.start()
        for group,action in [('continue',lambda:finish.natural(r,path)),('supplement',lambda:finish.cases(r,path)),
            ('natural',lambda:r.natural(path)),('blue',lambda:r.representative(path,3)),
            ('area2',lambda:r.representative(path,4)),('search',lambda:search_cases.run(r,path)),
            ('boundaries',lambda:battle_boundaries.run(r,path)),('interrupt',lambda:r.interrupt(path)),
            ('tax',lambda:tax_cases.run(r,path))]:
            if group not in groups:
                continue
            print(group,flush=True)
            before=time.monotonic()
            try:
                r.login()
                action()
                results[group]=dict(executed=True)
            except Exception:
                results[group]=dict(error=traceback.format_exc())
                print(results[group]['error'][-480:],flush=True)
                try:
                    r.save(group+'-failure-state',r.observe())
                    r.save(group+'-failure-route',r.route())
                except Exception:
                    r.save(group+'-observation-error',traceback.format_exc())
            finally:
                results[group]['seconds']=time.monotonic()-before
                r.save('batch',results)
                r.save(group+'-console',r.cli('console','--type','error','--count','100'))
                r.login()
    finally:
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('candidate',choices=['candidate01','candidate02','candidate03'])
    parser.add_argument('groups',nargs='+',choices=['natural','blue','area2','search','tax','boundaries','interrupt','continue','supplement'])
    opts=parser.parse_args()
    run(opts.candidate,opts.groups)

