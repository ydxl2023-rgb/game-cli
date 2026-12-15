"""Presentation-only checks from the two last screenH ledgers."""
import details
from details import *

class Cover(Door):
    def close_panel(self,owner):
        self.pointer('CloseClick',owner=owner,click=False)
        time.sleep(1.6)
        self.pointer('CloseClick',owner=owner)
        self.home()

    def representative(self):
        self.group=self.current_case='cover'
        self.enter(self.arguments.source)
        self.home()
        with self.segment('door-cover'):
            self.walk_to(60004)
            self.pointer('HornClick')
            self.see('ChangeClick')
            _,old=self.mark('old')
            assert old['recruit']['callDrawn']==[125]
            time.sleep(1)
            self.pointer('ChangeClick',owner=CALL)
            self.see('DrawClick')
            self.close_panel(CALL)
            _,fresh=self.mark('new')
            assert fresh['recruit']['callPoolSequence']==old['recruit']['callPoolSequence']+1
            assert fresh['recruit']['callReceipts']==old['recruit']['callReceipts']
            assert all(balance(fresh,i)==balance(old,i) for i in (70008,81001))
        with self.segment('sold-out'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=201)
            self.pointer('MarketTab',owner='UIMarketShop',click=False)
            time.sleep(1.5)
            self.pointer('MarketTab',owner='UIMarketShop')
            self.close_panel('UIMarketShop')
            self.mark('market')
        for building,entry,owner in ((60018,'EnterClick','UIHospital'),(60017,'HotelClick','UIInn')):
            with self.segment(owner):
                self.walk_to(building)
                self.pointer(entry,owner='UIHomeBuildingEntries')
                self.close_panel(owner)
                self.mark(owner)
        with self.segment('costs'):
            self.walk_to(60016)
            self.pointer('ArmorClick',owner='UIHomeBuildingEntries')
            self.pointer('RecipesClick',owner='UIBlacksmith',click=False,timeout=35)
            self.pointer('SelectClick',owner='UIBlacksmithEntry',identity=110111)
            self.pointer('CancelClick',owner='UIBlacksmithConfirm',click=False)
            time.sleep(1.5)
            self.pointer('CancelClick',owner='UIBlacksmithConfirm')
            self.close_panel('UIBlacksmith')
            _,end=self.mark('cancelled')
            assert all(end[k]==fresh[k] for k in ('receipts','fightReceipts','passedStages'))
            assert all(balance(end,i)==balance(old,i) for i in (70008,81001))

def reviewed(label):
    record=details.reviewed(label)
    SAMPLES['cover']=('screen-details/20261215-085855-20e97280/checkpoints/00005.json',
        '0d453b2f5c968fe82ee653cbd70e453eba52471dcb70f6db67388f0899be64e4')
    SAMPLES['badge']=('screen-stages/20261215-090051-4c2bddb3/checkpoints/00002.json',
        '275985814c5ad4e5f751f6f5e60cf1ec313e19b0c44b5b1bdb034ef4414d27c8')
    for key,previous in [('cover','details'),('badge','stages')]:
        path,h=original(key)
        run=path.parents[1]
        doc=read(run/'actual-input.json')
        assert guard(read(run/'source.json'),doc['path'])==str(original(previous)[0])
        record[key]=h
    record['checks']=digest(Path(__file__))
    return record

if __name__=='__main__':
    label,key,mode=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=ROOT/(label+'.json')
    assert digest(manifest)==key and read(manifest)==reviewed(label)
    execute({'cover':Cover,'badge':MapReview}[mode],'screen-'+mode,label+'New',*original(mode))
