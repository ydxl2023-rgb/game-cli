"""Real chapter and inventory interactions through the protected tower driver."""
import sys, time, json, argparse
from collections import Counter
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'tower-system'))
from journey import Journey
from access import current, execute, read, digest, config, popup, balance, roundtrip, publish
from preflight_chain import BASE
from run076 import ready, press, page
ORDER=[61501,61502,61506,61507,61505]
TOWER=BASE/'Continuous/tower-R1/20261216-094919-8042ff8a/checkpoints'
INPUTS={
    'chapter': ('00005.json','9490c2375bb78f87fffcB247D8D8C06EF86776636D7783E909476BB578162299'.lower()),
    'inventory': ('00030.json','826dfc7e9bca0c66826ba9a3a581782c829457ada7109e720eb799985fe2162c')
}

class Statue(Journey):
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
        assert len(set(issued))==len(issued) and 61505 in issued
        assert [i for i in issued if i in ORDER] ==ORDER
        for r in old['tasks']:
            if r['status']==2:
                assert current(task,r['id'])['status']==2
        for i in ORDER:
            if i in issued:
                assert village['receipts'].count(i)==int(current(task,i)['status']==2)
        self.parent=record['sha256']
        self.previous=task,village
        return task,village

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
            assert [r['id'] for r in live['tasks'] if r['id'] in ORDER]==ORDER
            before,old=self.previous
            t,v=self.mark('loaded')
            assert Counter(v['receipts'])==Counter(old['receipts'])
            assert Counter(v['fightReceipts'])==Counter(old['fightReceipts'])
            for row in before['tasks']:
                if row['id'] in ORDER:
                    assert current(t,row['id'])['status']>=row['status']


    def button_on_page(self,name,**kw):
        return self.pointer(name,owner='UIStatue',timeout=8,**kw)

    def item(self,identity):
        return self.pointer('Choose',owner='UIStatueItem',identity=identity,timeout=8)

    def lord(self):
        self.pointer('OpenClick',owner='UIHomeEntry',identity=403)
        self.button_on_page('Enter')
        self.button_on_page('Enhance',click=False)

    def geometry(self,label,preview=False):
        time.sleep(.5)
        report=json.loads(self.call('StatueObservation','Geometry',preview))
        self.note('geometry-'+label,report)
        self.picture(label)
        return report

    def close_lord(self):
        self.button_on_page('BackClick')
        self.home()

    def restored(self):
        t,before=self.mark('before-restart')
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        reboot,after=self.mark('restarted')
        for key in ('totems','lastTotemId','statueParts','statueRevision','statueUpgrades','receipts'):
            assert before.get(key)==after.get(key),key
        for key in (70043,70044):
            assert balance(before,key)==balance(after,key)
        assert all(current(t,i)==current(reboot,i) for i in ORDER)
        self.inspect('restored')

    def preview(self,label):
        self.pointer('Dismiss',owner='UIStatuePreview',click=False,u=.05,v=.05,timeout=8)
        time.sleep(.6)
        self.picture(label)
        self.pointer('Dismiss',owner='UIStatuePreview',u=.05,v=.05)
        self.wait(lambda:not self.shown('UIStatuePreview'),'preview released',8)

    def sweep(self,n):
        assert n in (1,2)
        _,before=self.mark('offer-sweep')
        self.click('Sweep')
        for _ in range(n-1):
            self.click('More')
        self.capture('sweep')
        self.click('ConfirmSweep')
        self.click('CloseDrops',click=False,v=.1)
        self.capture('loot')
        _,v=self.mark('swept')
        new=set(v['totems'])-set(before['totems'])
        assert len(new)==n
        for i,identity in enumerate(sorted(new)):
            self.item(int(identity))
            self.preview('swept-preview-'+str(i))
        self.click('CloseDrops',v=.1)
        assert balance(before,70047)-balance(v,70047)==n
        assert v['tower']['sweeps']==before['tower']['sweeps']+n
        assert v['tower']['victories']==before['tower']['victories']
        if any(b['name']=='CloseSweep' for b in self.progress()['buttons']):
            self.click('CloseSweep')

    def chapter(self):
        if current(self.progress(),61506)['status']=='Completed':
            self.collect(61506,True)
        if current(self.progress(),61507)['status']=='Active':
            with self.video('first-floor'):
                self.battle(True)
                self.click('Exit')
                self.home()
        with self.video('fixed-seal'):
            t,v=self.mark('claimable')
            assert current(t,61507)['status']==1
            self.visible_task(61507)
            self.pointer('InspectClick',owner='UIChapterTaskRow',identity=61507)
            self.preview('definition-preview')
            _,pending=self.mark('preview-dismissed')
            assert pending['totems']==v['totems'] and 61507 not in pending['receipts']
            press(self,'ReceiveClick',61507)
            ready(self,'reward',lambda v:v['popup'])
            time.sleep(1.5)
            self.note('bundle',page(self))
            self.pointer('InspectClick',owner='UIChapterReward')
            self.preview('grant-preview')
            self.pointer('CloseClick',owner='UIChapterReward',u=.06,v=.12)
            ready(self,'dismissed',lambda v:not v['popup'])
            time.sleep(.6)
            self.wait(lambda:self.shown('UIFeatureUnlock'),'estate and statue unlock',15)
            time.sleep(.85)
            self.picture('dual-unlock')
            self.pointer('FeatureCloseClick',owner='UIFeatureUnlock')
            self.pointer('BackClick',owner='UIChapterTask')
            self.home()
            t,end=self.mark('unlocked')
            assert current(t,61507)['status']==2 and current(t,61505)['status']==0
            assert len(end['totems'])==len(v['totems'])+1 and balance(end,610102)==0
            assert [s['defId'] for s in end['totems'].values() if s['receipt']=='task:61507']==[10102]
        self.finish_chapter()

    def finish_chapter(self):
        self.guide()
        self.collect(61505)
        self.restored()
        with self.video('equipped-tower'):
            _,old=self.mark('before-return')
            self.open_tower()
            self.sweep(2)
            _,new=self.mark('after-return')
            assert all(new['totems'][k]==item for k,item in old['totems'].items())
            self.click('Challenge')
            self.click('Start')
            time.sleep(1.6)
            self.capture('boosted')
            _,active=self.mark('boosted-report')
            assert active['tower']['pending']['defId']==10002
            self.click('Skip')
            self.click('Return',click=False,timeout=115)
            self.result_item()
            _,result=self.mark('boosted-settlement')
            assert all(result['totems'][k]==item for k,item in old['totems'].items())
            self.click('Return')
            time.sleep(2)
            self.click('Exit')
            self.home()

    def guide(self):
        with self.video('guide'):
            self.jump(61505)
            for step in range(1031001,1031006):
                path=config('TaskGuide')[str(step)]['ActionExpression'].split('"')[1]
                self.pointer(path,click=False,timeout=8)
                self.picture(str(step))
                self.hit(path)
            self.geometry('equipped')
            t,v=self.mark('equipped')
            assert current(t,61505)['status']==1 and 61505 not in v['receipts']
            assert sum(s.get('inStatue',False) for s in v['totems'].values())==1
            self.close_lord()

    def equipment(self,label):
        sample=json.loads(self.call('StatueObservation','Equipment'))
        self.note('blacksmith-'+label,sample)
        assert sample['detached'] and sample['ratings']
        assert all(row['full']==row['smith'] for row in sample['ratings'])

    def result_item(self):
        self.pointer('ResultItem1',owner='UITower',timeout=8)
        self.preview('result-preview')

    def inventory(self):
        with self.video('inventory'):
            self.lord()
            self.geometry('bag')
            self.equipment('before')
            self.item(2)
            self.button_on_page('DismissCompare',u=.05,v=.05)
            t,before=self.mark('cancel')
            assert current(t,61505)['status']==0 and not any(i.get('inStatue') for i in before['totems'].values())
            for identity in (2,1,3):
                self.item(identity)
                self.geometry('change-'+str(identity))
                self.button_on_page('Swap')
                time.sleep(.5)
                t,v=self.mark('equip-'+str(identity))
                assert v['totems'][str(identity)]['inStatue']
            assert not v['totems']['1']['inStatue'] and current(t,61505)['status']==1
            self.button_on_page('Enhance')
            self.geometry('poor')
            self.button_on_page('SelectEquipStatueCom1')
            self.geometry('other-part')
            self.button_on_page('Fast')
            self.button_on_page('Upgrade')
            self.geometry('promotion')
            self.button_on_page('Promote')
            _,same=self.mark('declined')
            assert same['totems']==v['totems'] and same['statueRevision']==v['statueRevision']
            self.button_on_page('Seals')
            self.equipment('equipped')
            self.button_on_page('Statue1')
            self.geometry('worn')
            self.button_on_page('DismissDetail',u=.05,v=.05)
            self.button_on_page('Overview')
            self.geometry('overview')
            self.button_on_page('CloseSummary')
            self.button_on_page('Breakdown')
            self.button_on_page('Auto')
            self.geometry('auto')
            self.button_on_page('Salvage')
            time.sleep(.28)
            self.button_on_page('Leave')
            _,cancel=self.mark('cancel-recycle')
            assert cancel['totems']==same['totems']
            self.button_on_page('Breakdown')
            self.salvage(cancel)
            self.button_on_page('Enhance')
            self.button_on_page('Refine')
            time.sleep(.7)
            _,once=self.mark('once')
            assert once['statueUpgrades']==1 and balance(once,70043)==188
            self.button_on_page('Fast')
            time.sleep(.8)
            self.geometry('quick')
            self.equipment('paid')
            _,quick=self.mark('quick')
            assert quick['statueUpgrades']>2 and len(quick['statueParts'])==2
            self.button_on_page('Fast')
            _,short=self.mark('quick-short')
            assert short['statueRevision']==quick['statueRevision']
            self.close_lord()
        self.restored()
        self.sizes()
        with self.video('strengthened-tower'):
            self.open_tower()
            self.click('Challenge')
            self.click('Start')
            time.sleep(1.6)
            self.capture('paid-levels')
            _,v=self.mark('strengthened-report')
            assert v['tower']['pending']['defId']==10003 and v['statueUpgrades']==5
            self.click('Skip')
            self.click('Return',click=False,timeout=115)
            self.result_item()
            _,result=self.mark('strengthened-result')
            assert all(result['totems'][k]==item for k,item in v['totems'].items())
            self.click('Return')
            time.sleep(2)
            self.click('Exit')
            self.home()

    def salvage(self,cancel):
        self.item(1)
        time.sleep(.7)
        self.geometry('manual')
        self.button_on_page('Auto')
        self.button_on_page('Salvage')
        time.sleep(2.6)
        self.picture('refund')
        self.pointer('InspectClick',owner='UIChapterReward',timeout=8)
        time.sleep(.6)
        self.picture('refund-material')
        self.pointer('PreviewClose',owner='UIChapterReward',timeout=8,u=.05,v=.05)
        self.pointer('CloseClick',owner='UIChapterReward',u=.06,v=.12,timeout=8)
        self.wait(lambda:not self.shown('UIChapterReward'),'reward released',8)
        self.geometry('returns')
        _,paid=self.mark('decomposed')
        assert set(paid['totems'])=={'2','3'}
        assert balance(paid,70043)-balance(cancel,70043)==208
        self.button_on_page('Leave')

    def refund(self):
        with self.video('salvage-result'):
            self.lord()
            _,cancel=self.mark('before-refund')
            self.button_on_page('Breakdown')
            self.salvage(cancel)
            self.close_lord()
        self.restored()
        with self.video('check-bag'):
            self.lord()
            self.geometry('restored-bag')
            self.close_lord()

    def sizes(self):
        with self.video('sizes',resize=True):
            self.lord()
            try:
                for height in (1920,2160,2340,2400):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(.8)
                    self.geometry('safe-'+str(height),True)
                    shape=self.geometry('stable-'+str(height))
                    assert shape['width']==1080 and shape['height']==height
                    if height in (1920,2400):
                        self.button_on_page('Enhance')
                        self.geometry('enhance-'+str(height))
                        self.button_on_page('Upgrade')
                        self.geometry('promote-'+str(height))
                        self.button_on_page('Seals')
            finally:
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            self.close_lord()

    def representative(self):
        self.arguments.deadline=time.monotonic()+900
        try:
            self.enter(self.arguments.source)
            getattr(self,options.route)()
        except BaseException:
            self.picture('interruption')
            raise

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--observer',required=True)
    parser.add_argument('--route',choices=['chapter','refund','inventory','sizes','guide','finish_chapter'],required=True)
    parser.add_argument('--case',required=True)
    parser.add_argument('--source',type=Path)
    parser.add_argument('--sha256')
    options=parser.parse_args()
    if options.source:
        source,sha=options.source,options.sha256
    else:
        name,sha=INPUTS.get(options.route,INPUTS['inventory'])
        source=TOWER/name
    assert __debug__ and digest(source)==sha
    execute(Statue,options.case,options.observer,source,sha)

