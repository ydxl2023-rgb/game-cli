"""Run the unedited Chapter 15 path in the existing single-operator protected session."""
import argparse
from collections import Counter
import json
from pathlib import Path
import sys
import time

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/'continuous-01-14'))
from preflight_chain import BASE, ROOT, execute, digest, read
from verified_session import Session
from media import publish
from late import config, current, roundtrip, balance, popup, require
from history import Route
from checkpoint import paid

HISTORY = BASE/'Continuous/arena-R3-chapter/20261216-084230-c0185392/snapshot-chapter-end.json'
HISTORY_SHA = 'fc444221efea92a8364c471a2600d94672316525be4b449118a4cde2458cbdcc'
ORDER = [61501,61502,61506,61507]


class Access(Session):
    def picture(self, label):
        self.cli('screenshot','--dst',str(self.output/(label+'.png')))

    def inspect(self, label):
        state=self.note(label,self.progress())
        print(label,state['chapter'],state['tracked'],state['status'],state['top'],flush=True)
        return state

    def mark(self, label):
        # The historical arena branch may legitimately lack the earlier chapter receipts.
        # Validate the actual parent, issued prefix and each retained receipt.
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,village=roundtrip(raw)
        old,previous=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        publish(path,raw)
        assert read(path)==raw
        record=dict(label=label,path=str(path),parent=self.parent,sha256=digest(path),chapter=task['chapterId'],
                    receipts=village['receipts'],passed=village['passedStages'],observer=digest(self.arguments.observer))
        self.journal('transactions',**record)
        self.note('checkpoint',record)
        print(label,record['sha256'],flush=True)
        assert task['chapterId']==15 and Counter(village['receipts'])>=Counter(previous['receipts'])
        assert len(set(village['receipts']))==len(village['receipts'])
        assert set(village['passedStages'])>=set(previous['passedStages'])
        assert Counter(village['fightReceipts'])>=Counter(previous['fightReceipts'])
        issued=[r['id'] for r in task['tasks']]
        assert len(set(issued))==len(issued) and 61505 not in issued
        assert [i for i in issued if i in ORDER] in [ORDER[:2],ORDER]
        for r in old['tasks']:
            if r['status']==2:
                assert current(task,r['id'])['status']==2
        for i in ORDER:
            if i in issued:
                assert village['receipts'].count(i)==int(current(task,i)['status']==2)
        self.parent=record['sha256']
        self.previous=task,village
        return task,village

    def home(self):
        with self.video('home-ready'):
            for _ in range(4):
                self.wait_read(lambda:(s:=self.progress())['top'] in ('UISevenDaySign','UIFirstRecharge')
                               or s['input'],'home or automatic offer',45)
                time.sleep(.75)
                s=self.progress()
                if s['top']=='UISevenDaySign':
                    self.pointer('CloseClick',owner='UISevenDaySign')
                    self.wait(lambda:self.progress()['top']!='UISevenDaySign','sign released',12)
                elif s['top']=='UIFirstRecharge':
                    assert any(b['name']=='ChargeClick' for b in s['buttons'])
                    self.close_first()
                elif s['input']:
                    if s['tracked']:
                        self.pointer('TaskChapterPlate',click=False)
                    return
        raise RuntimeError('Unexpected top page')

    def enter(self,path):
        with self.video('login-copy'):
            self.login()
            assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
            self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
            assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==read(path)
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
            self.load_observer()
            self.home()
            live=self.inspect('issued')
            assert [r['id'] for r in live['tasks'] if r['id'] in ORDER+[61505]]==ORDER
            before,old=self.previous
            t,v=self.mark('loaded')
            assert Counter(v['receipts'])==Counter(old['receipts'])
            assert Counter(v['fightReceipts'])==Counter(old['fightReceipts'])
            for row in before['tasks']:
                if row['id'] in ORDER:
                    assert current(t,row['id'])['status']>=row['status']

    def collect(self,i,unlock=False):
        with self.video('claim-'+str(i)):
            t,v=self.mark('pending-'+str(i))
            assert current(t,i)['status']==1 and i not in v['receipts']
            self.visible_task(i)
            popup(self,i)
            if unlock:
                self.wait(lambda:self.shown('UIFeatureUnlock'),'feature unlock',15)
                time.sleep(.85)
                self.picture('unlock-'+str(i))
                self.pointer('FeatureCloseClick',owner='UIFeatureUnlock')
            self.pointer('BackClick',owner='UIChapterTask')
            self.home()
            t,end=self.mark('claimed-'+str(i))
            assert current(t,i)['status']==2 and end['receipts'].count(i)==1
            for reward in config('Task')[str(i)]['Rewards']:
                item=reward['Id']
                assert balance(end,item)-balance(v,item)==reward['Num']

    def participation(self):
        if current(self.progress(),61502)['status']=='Active':
            with self.video('arena-participation'):
                self.jump(61502)
                for i in range(1025003,1025013):
                    self.hit(config('TaskGuide')[str(i)]['ActionExpression'].split('"')[1])
                self.pointer('ResultExit',owner='UIArena',click=False,timeout=115)
                self.picture('arena-result')
                self.hit('ResultExit')
                time.sleep(.65)
                if any(b['name']=='HistoryExit' for b in self.progress()['buttons']):
                    self.hit('HistoryExit')
                self.hit('RankExit')
                self.home()
        if current(self.progress(),61502)['status']=='Completed':
            self.collect(61502)
        assert current(self.progress(),61502)['status']=='Claimed'

    def set_area(self,area):
        if self.money()['explore']['currentAreaId']==area:
            return
        with self.video('area-'+str(area)):
            self.button('MapClick')
            self.pointer('RegionLabel',owner='UIBattleEntry')
            self.pointer('Area'+str(area),owner='UIExploreBigMap')
            self.wait(lambda:self.progress(True)['save']['explore']['currentAreaId']==area,'region switched',30)
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()

    def battle_wait(self,predicate,description,timeout):
        # Keep the console intact. Ignore earlier errors and fail fast on a repeating playback exception.
        def errors():
            return self.cli('console','--type','error','--count','8')

        baseline=errors()['totalCount']
        next_check=time.monotonic()+3

        def guarded():
            nonlocal next_check
            result=predicate()
            if not result and time.monotonic()>=next_check:
                data=errors()
                next_check=time.monotonic()+3
                added=data['totalCount']-baseline
                if added>=3:
                    counts=Counter(r['message'].splitlines()[0] for r in data['entries'] if r.get('message'))
                    if counts and max(counts.values())>=3:
                        self.note('battle-console-failure',data)
                        raise RuntimeError(description+' halted on repeated console error: '+counts.most_common(1)[0][0])
            return result

        return self.wait(guarded,description,timeout)

    def mine(self,stage):
        with self.video('guided-mine'):
            self.jump(61506)
            self.hit('Main/MainPage/ExploreBtn')
            self.hit('Level/ExploreMapPage/BossLayer/'+str(stage)+'/Button')
            self.hit('Level/BossListPage/List/0')
            self.wait(lambda:not self.progress()['masks'],'guide release',12)
            self.pointer('GatherClick',owner='UIBattleEntry')
            gathering=self.note('mine-gather',self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'mine gathering',120))
            assert gathering['stageId']==stage and current(self.progress(),61506)['status']=='Active'
            assert self.parsed('ClickDeparture')['accepted']
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            self.picture('mine-settlement')
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            return gathering['attemptId']

    def reach_tower(self):
        self.arguments.deadline=float('inf')
        self.enter(self.arguments.source)
        assert current(self.progress(),61501)['status']=='Claimed'
        self.participation()
        stage=config('Task')['61506']['Param1']
        target=config('BattleEntry')[str(stage)]
        area=config('ExploreArea')[str(target['AreaID'])]
        assert area['BossIDs'][0]==stage
        if current(self.progress(),61506)['status']=='Active':
            for required in area['RequiredBossIDs']:
                parent=config('BattleEntry')[str(required)]['AreaID']
                for boss in config('ExploreArea')[str(parent)]['BossIDs']:
                    if boss not in self.money()['passedStages']:
                        self.set_area(parent)
                        before=self.money()
                        require(not paid(before),'Pending paid encounter')
                        with self.video('prerequisite-'+str(boss)):
                            Route.fixed(self,boss)
                        _,v=self.mark('won-'+str(boss))
                        attempt=v['lastFight']['attemptId']
                        assert attempt not in before['fightReceipts'] and v['fightReceipts'].count(attempt)==1
                    if boss==required:
                        break
            self.set_area(target['AreaID'])
            _,v=self.mark('before-mine')
            assert stage not in v['passedStages'] and not paid(v)
            attempt=self.mine(stage)
            t,end=self.mark('mine-result')
            result=end['lastFight']
            assert result['stageId']==stage and result['attemptId']==attempt
            assert attempt not in v['fightReceipts'] and end['fightReceipts'].count(attempt)==1
            assert (stage in end['passedStages'])==result['won']==(current(t,61506)['status']==1)
            require(result['won'],'Mine defeat recorded, no retry')
            for item,amount in [(70047,2),(70008,100)]:
                assert balance(end,item)-balance(v,item)==amount
        if current(self.progress(),61506)['status']=='Completed':
            self.collect(61506,True)
        live=self.inspect('tower-ready')
        assert current(live,61506)['status']=='Claimed'
        self.mark('tower-ready')

    def representative(self):
        self.reach_tower()


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--source',type=Path,default=HISTORY)
    parser.add_argument('--sha256',default=HISTORY_SHA)
    parser.add_argument('--observer')
    parser.add_argument('--execute',action='store_true')
    args=parser.parse_args()
    assert __debug__ and digest(args.source)==args.sha256
    if args.source==HISTORY:
        restore=read(HISTORY.parent/'restoration.json')
        assert restore['exactNamespace'] and restore['exactTyped'] and not restore['backupActive']
    tasks,village=roundtrip(read(args.source))
    assert tasks['chapterId']==15 and current(tasks,61501)['status']==2
    print('Input checked',args.sha256,'arena status',current(tasks,61502)['status'],
          'passed',village['passedStages'],'area',village['explore']['currentAreaId'])
    if args.execute:
        assert args.observer and config('TaskChapter')['15']['TaskIDs']==ORDER
        execute(Access,'tower-access',args.observer,args.source,args.sha256)
