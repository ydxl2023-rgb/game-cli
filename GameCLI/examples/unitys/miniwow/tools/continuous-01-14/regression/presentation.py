"""Isolated display regression case. Requires the independently frozen P1 candidate."""
import sys,time
from pathlib import Path
from collections import Counter
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'product'))
import json
from starter import Starter, observer, REWARD,CALL,dispatch
from header import Header
from verified_session import Session,HERE,BASE,read,digest,execute
from late import current,page,press,roundtrip
from run076 import ready
from report import checked_restore

folder=BASE/'Continuous'
src=folder/'assisted/20261215-061400-93962393/checkpoints/00010.json'
sha='d13cb67f2bb14f61f58451f423355121a5d6ca7f47c8af64c2984cdc580cca9a'

RESUME=folder/'starter/20261215-072530-61b3eb29/checkpoints/00002.json'
RESUME_SHA='2500b45e195fc2c8d4d2f615ce958f87153d8cafa609695ef6a7c9a9b30074eb'

class Pending127(Header):
    """Recheck the existing result card, without proceeding to another draw."""
    page=Starter.page
    def representative(self):
        self.group='pending-127'
        self.login()
        assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
        self.call('MiniwowPrebattleProbe','RestoreUser',str(RESUME.resolve()))
        assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==read(RESUME)
        self.call('MiniwowSessionProbe','ClickStart')
        self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
        self.load_observer()
        settled=self.previous[1]
        r=settled['recruit']
        assert r['pendingCallReceipt']=='f1f7574274a64188973d32961f713811' and r['pendingCall']==127
        with self.video('pending-127'):
            Starter.overlay(self)
            _,presented=self.mark('presented')
            assert presented['recruit']==r
        self.login()
        self.full_restart()
        self.load_observer()
        with self.video('restart-127'):
            Starter.overlay(self)
            _,restored=self.mark('restored')
            assert restored['recruit']==r
            self.pointer('CloseClick',owner=REWARD)
            self.pointer('ResultCloseClick',owner=CALL,click=False)
            assert not self.heroes.call('Page',REWARD)['pages']
            call=self.page(CALL)
            assert call['ResultVisible'] and call['ResultName']=='铁壁格伦'
            time.sleep(2)
            _,result=self.mark('overlay-closed')
            assert result['recruit']=={**r,'pendingRewards':[]}
            self.pointer('ResultCloseClick',owner=CALL)
            self.pointer('DrawClick',owner=CALL,click=False)
            assert not self.page(CALL)['ResultVisible'] and not self.heroes.call('Page',REWARD)['pages']
            self.pointer('CloseClick',owner=CALL)
            self.home()
            _,final=self.mark('closed')
            x=final['recruit']
            assert not x['pendingCall'] and not x['pendingCallReceipt'] and not x['pendingRewards']
            for key in ('heroes','regularCount','callReceipts'):
                assert x[key]==r[key]
            self.note('dispatch-confirmed',dispatch(settled,final))

class ChapterReward(Session):
    def representative(self):
        self.enter(src)
        self.home()
        tasks,old=self.previous
        assert current(tasks,60869)['status']==1 and 60869 not in old['receipts']
        with self.segment('rollover-reward'):
            view=self.visible_task(60869)
            assert any(t['id']==60869 and t['claim'] for t in view['rows'])
            press(self,'ReceiveClick',60869)
            ready(self,'reward',lambda v:v['popup'])
            time.sleep(3)
            assert self.note('held',page(self))['popup']
            press(self,'CloseClick')
            ready(self,'dismissed',lambda v:not v['popup'])
            press(self,'BackClick')
            self.home()
            time.sleep(6)
            t,s=self.mark('claimed-60869')
            assert t['chapterId']==9 and current(t,60869)['status']==2
            assert Counter(s['receipts'])==Counter(old['receipts']+[60869])
            assert s['items']['81001']==old['items'].get('81001',0)+3
        self.restart_check('rollover')

def check():
    assert __debug__ and digest(folder/'T3.json')=='c6b60a4d639175ad40c7e82a922fa94afac3a56885dbada37dcd209ce95ef970'
    t=read(folder/'T3.json')
    assert t['files']=={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}
    assert t['drivers']=={p.name:digest(p) for p in (HERE/'product').glob('*.py')}
    assert t['recorder']==digest(HERE.parent/'editor-background/window_recording.py')
    a,b=observer(t['label']),observer('productBNew')
    assert a['sha256']==t['observer'] and Counter(a['sources'].values())==Counter(b['sources'].values())
    assert digest(Path(b['dll']))==b['sha256']
    core=folder/'P1-core.json'
    for row in read(core)['files']:
        assert digest(HERE.parents[1]/row['path'])==row['sha256'],row['path']
    assert digest(src)==sha and digest(RESUME)==RESUME_SHA
    checked_restore(src.parents[1])
    checked_restore(RESUME.parents[1])
    return dict(observer='productBNew',dll=b['sha256'],core=digest(core),tools=digest(folder/'T3.json'),case=digest(Path(__file__)))

if __name__=='__main__':
    candidate=check()
    if sys.argv[1:]:
        assert read(folder/'P1.json')==candidate and digest(folder/'P1.json')==sys.argv[2]
        case,path,key={'reward':(ChapterReward,src,sha),'starter':(Pending127,RESUME,RESUME_SHA)}[sys.argv[1]]
        execute(case,'p1-'+sys.argv[1],candidate['observer'],path,key)
    else:
        print(candidate)

