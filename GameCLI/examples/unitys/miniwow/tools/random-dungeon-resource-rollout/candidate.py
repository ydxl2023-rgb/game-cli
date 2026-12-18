"""One bounded, continuous area-six run, with no scripted changes to gameplay data."""
from live import RandomRoute,build,r,source,sha,sys,time,json,idle
from late_routes import purchases
from late import balance,check_delivery

class Candidate(RandomRoute):
    budget=1600
    def button(self,name,click=True):
        if name=='ContinueClick':
            time.sleep(5)
        return super().button(name,click)

    def upgrade(self,level):
        with self.video('level-'+str(level)):
            before=self.money()
            assert before['explore']['areaLevels']['6']==level
            self.button('MapClick')
            self.pointer('ExploreLevelClick',owner='UIBattleEntry')
            self.pointer('UpgradeClick',owner='UIExploreLevel')
            self.form('UIExploreLevelTips','CloseClick',True)
            self.form('UIExploreLevel','CloseClick')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            after=self.mark('level-'+str(level+1))[1]
            assert after['explore']['areaLevels']['6']==level+1
            assert balance(before,83101)-balance(after,83101)==1

    def sizes(self):
        with self.video('sizes',True):
            try:
                for height,safe in ((1920,False),(2160,False),(2340,False),(2400,False),(2400,True)):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    self.wait(lambda:r.page(self)['height']==height,'resolution',15)
                    self.note('safe',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    self.button('MapClick')
                    time.sleep(.7)
                    self.note('cells',self.parsed('EventCells'))
                    self.picture('events-'+str(height)+str(safe))
                    self.pointer('CloseClick',owner='UIBattleEntry')
                    self.home()
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)

    def search(self,n):
        with self.video('search-'+str(n)):
            before=self.money()
            old=purchases(before)
            assert balance(before,83009)>=1
            self.button('MapClick')
            self.button('MapMotion_SearchBtn')
            self.button('SearchBtn')
            self.wait(lambda:len(purchases(self.money()))>len(old),'search receipt',20)
            after=self.mark('search-'+str(n))[1]
            current=purchases(after)
            key,=current.keys()-old.keys()
            assert current[key]['areaId']==6 and balance(before,83009)-balance(after,83009)==1
            self.note('search-receipt',current[key])
            self.button('CloseBtn')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()

    def encounter(self,event,definition):
        before=self.money()
        stage=definition['BattleID']
        label='stage-'+str(stage)
        _,report,terminal=self.battle(label,event)
        assert report['stageId']==stage and report['attemptId'] not in before['fightReceipts']
        assert terminal['fightReceipts'].count(report['attemptId'])==1
        self.mark('settled-'+label)
        with self.video('return-'+label):
            keys=[k for k,v in terminal['tax']['entries'].items() if v['attemptId']==report['attemptId'] and (v['tax'] or v['materials'])]
            def returned():
                v=self.money()
                return v if all(v['tax']['entries'][k]['submitted'] for k in keys) else None
            delivered=self.wait(returned,'material delivery',200)
            ledger=check_delivery(terminal,delivered)
            self.note('ledger',ledger)
            for item,amount in ledger['delivered'].items():
                if int(item)>=76008:
                    assert balance(delivered,int(item))-balance(terminal,int(item))==amount
            if report['won']:
                before=self.money()
                self.event(label+'-reward',event)
                self.wait(lambda:self.money()['explore']['randomEvents'][event]['status']==3,'event receipt',25)
                after=self.money()
                for item,amount in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==amount
                self.button('CloseClick')
            self.home()
        self.mark('returned-'+label)
        return report['attemptId']

    def independent(self):
        self.home()
        before=self.mark('origin')[1]
        idle(before)
        assert before['explore']['currentAreaId']==6
        # R1 already covered the four heights and safe area.
        self.upgrade(53)
        self.upgrade(54)
        wanted={25,27}
        attempts=[]
        for n in range(1,9):
            self.search(n)
            choices=[(k,e['defId']) for k,e in self.money()['explore']['randomEvents'].items()
                     if e['status']==0 and e['areaId']==6 and e['defId'] in wanted]
            for key,i in choices:
                if i not in wanted:continue
                attempts.append(self.encounter(key,r.config('ExploreRandomEvent')[str(i)]))
                wanted.remove(i)
            if not wanted:break
        self.restart()
        after=self.previous[1]
        assert after['explore']['areaLevels']['6']==55
        assert all(after['fightReceipts'].count(k)==1 for k in attempts)
        self.note('verified',dict(missing=sorted(wanted),searches=n,attempts=len(attempts)))

if __name__=='__main__':
    label=sys.argv[2]
    assert label.isalnum()
    if sys.argv[1]=='--build':
        build(label)
    if sys.argv[1]=='--execute':
        r.execute(Candidate,label,label,source,sha)
