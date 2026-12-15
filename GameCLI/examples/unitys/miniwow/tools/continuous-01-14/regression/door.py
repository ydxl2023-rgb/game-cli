"""One isolated UI regression after the screen-town readback. No purchase or currency top-up."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'followup'))
from focus import *
from starter import Starter,CALL,REWARD
INPUT='screen-town/20261215-082955-08edbaca/checkpoints/00002.json'
EXPECTED='1b0f0741b58e174aef3ee755dfe85ef22ea39cbe629ee9f47396aa8189166aab'

class Door(Focus):
    page=Starter.page

    def see(self,control):
        self.pointer(control,owner=CALL,click=False,timeout=25)
        return self.page(CALL)

    def representative(self):
        self.group=self.current_case='door'
        self.enter(self.arguments.source)
        self.home()
        with self.segment('screen-arrival'):
            self.positions(4)
            self.walk_to(60018)
            self.positions(4)
            self.walk_to(60004)
        with self.segment('door-first'):
            self.pointer('HornClick')
            first=self.see('DrawClick')
            assert first['FirstDrawVisible'] and first['RefreshVisible'] and not first['AgainDrawVisible']
            _,old=self.mark('first-view')
            assert old['recruit']['callFreeRefreshes']>0 and old['recruit']['callMultiplier']==1
            self.pointer('CloseClick',owner=CALL)
            self.home()
        with self.segment('door-reenter'):
            self.pointer('HornClick')
            self.see('DrawClick')
            self.pointer('RefreshClick',owner=CALL)
            self.see('FreeRefreshClick')
            time.sleep(1)
            self.pointer('FreeRefreshClick',owner=CALL)
            self.see('DrawClick')
            _,fresh=self.mark('fresh')
            assert fresh['recruit']['callFreeRefreshes']==old['recruit']['callFreeRefreshes']-1
            assert fresh['recruit']['callPoolSequence']==old['recruit']['callPoolSequence']+1
            assert balance(fresh,70008)==balance(old,70008) and balance(fresh,81001)==balance(old,81001)
            assert fresh['recruit']['callMultiplier']==1 and not fresh['recruit']['callDrawn']
        with self.segment('door-draw'):
            self.pointer('DrawClick',owner=CALL)
            _,paid=self.mark('paid-once')
            r=paid['recruit']
            token=r['pendingCallReceipt']
            assert token and r['pendingCall'] and set(r['callReceipts'])-set(fresh['recruit']['callReceipts'])=={token}
            assert balance(paid,81001)==balance(fresh,81001)-1 and balance(paid,70008)==balance(fresh,70008)
            if any(x.get('callReceipt')==token for x in r['pendingRewards']):
                self.pointer('CloseClick',owner=REWARD,timeout=55)
            self.pointer('ResultCloseClick',owner=CALL,timeout=55)
            if r['pendingCallLevelAfter']>r['pendingCallLevelBefore']>0:
                self.pointer('PopupCloseClick',owner=CALL)
            page=self.see('AgainClick')
            self.see('ChangeClick')
            assert page['AgainDrawVisible'] and page['ChangeVisible']
            assert not page['RefreshVisible'] and not page['FirstDrawVisible'] and not page['MultipleVisible']
            time.sleep(1.5)
            self.pointer('CloseClick',owner=CALL)
            self.home()
            _,done=self.mark('home')
            assert not done['recruit']['pendingCall'] and done['recruit']['callReceipts']==r['callReceipts']
            assert balance(done,81001)==balance(paid,81001) and balance(done,70008)==balance(paid,70008)

class MapReview(Focus):
    def representative(self):
        self.group=self.current_case='map'
        self.enter(self.arguments.source)
        self.home()
        self.positions(4)
        _,start=self.previous
        with self.segment('max-and-stages'):
            self.button('MapClick')
            self.pointer('ExploreLevelClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIExploreLevel',click=False)
            time.sleep(2)
            self.pointer('CloseClick',owner='UIExploreLevel')
            self.pointer('StageClick',owner='UIBattleEntry')
            time.sleep(2)
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            _,end=self.mark('map-readback')
            assert all(start[k]==end[k] for k in ('passedStages','fightReceipts','receipts'))

def reviewed(label):
    SAMPLES['door']=(INPUT,EXPECTED)
    path,h=original('door')
    prior=path.parents[1]
    doc=read(prior/'actual-input.json')
    assert guard(read(prior/'source.json'),doc['path'])==doc['path']
    assert original('town')==(Path(doc['path']),doc['sha256'])
    SAMPLES['map']=('screen-trial/20261215-083142-56989194/checkpoints/00002.json',
        'a192ce13dc9dac8f0c7a52527071d106f22c150e0d6fa787289622ca410da1ef')
    prior=original('map')[0].parents[1]
    assert guard(read(prior/'source.json'),read(prior/'actual-input.json')['path'])==str(original('trial')[0])
    result=candidate(label)
    result.update(door=digest(Path(__file__)),source=h)
    return result

if __name__=='__main__':
    label,key,mode=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=ROOT/(label+'.json')
    assert digest(manifest)==key and read(manifest)==reviewed(label)
    execute({'door':Door,'map':MapReview}[mode],'screen-'+mode,label+'New',*original(mode))
