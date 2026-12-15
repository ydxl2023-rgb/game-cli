"""Only new UI actions on both final screenF checkpoints."""
import door
from door import *

class Details(Door):
    def representative(self):
        self.group=self.current_case='details'
        self.enter(self.arguments.source)
        self.home()
        self.positions(3)
        self.walk_to(60004)
        with self.segment('continuation'):
            self.pointer('HornClick')
            self.see('ChangeClick')
            _,old=self.mark('before-change')
            assert old['recruit']['callDrawn']==[133] and old['recruit']['callMultiplier']==1
            time.sleep(1)
            self.pointer('ChangeClick',owner=CALL)
            self.see('DrawClick')
            _,fresh=self.mark('changed')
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


def reviewed(label):
    record=door.reviewed(label)
    SAMPLES['details']=('screen-door/20261215-084622-1e0b52d9/checkpoints/00005.json',
        '48d0408346dd31a613d6638bbbe425c733124d040fad715c5753d3437cdced95')
    SAMPLES['stages']=('screen-map/20261215-084941-2a4fd6e8/checkpoints/00002.json',
        'c19c4a88deb99611c621b173c503e69284e58e84c49c40d82b69d23fdc4c142b')
    for key,previous in [('details','door'),('stages','map')]:
        path,h=original(key)
        run=path.parents[1]
        doc=read(run/'actual-input.json')
        assert guard(read(run/'source.json'),doc['path'])==str(original(previous)[0])
        record[key]=h
    record['scenario']=digest(Path(__file__))
    return record

if __name__=='__main__':
    label,key,mode=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=ROOT/(label+'.json')
    assert digest(manifest)==key and read(manifest)==reviewed(label)
    execute({'details':Details,'stages':MapReview}[mode],'screen-'+mode,label+'New',*original(mode))
