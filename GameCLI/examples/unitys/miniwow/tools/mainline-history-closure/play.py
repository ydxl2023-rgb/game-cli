import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'mainline-preflight-mw053'))
from history_live import *
from product.mainline import Campaign
p,h=check_source('natural')
if __name__=='__main__':
 t,s=r.roundtrip(r.read(p))
 print(s['items'],r.config('BlacksmithMaterial')['76005'],s['explore']['randomEvents'].keys(),Campaign.__mro__)
class Natural(Campaign):
    def call(self,owner,member,*args):
        try:
            return super().call(owner,member,*args)
        except RuntimeError as ex:
            if member!='SetResolution' or 'canceled' not in str(ex):
                raise
            time.sleep(3)
            return super().call(owner,member,*args)

    def observe(self):
        state=super().observe()
        if not state['input'] and any(b['name']=='ChargeClick' for b in state['buttons']) and self.shown('UIFirstRecharge') and not getattr(self,'dismissed',False):
            self.dismissed=True
            self.note('automatic-offer',state)
            time.sleep(1.5)
            self.close_first()
            return super().observe()
        return state

    def search(self):
        if 62101 in self.money()['receipts']:
            return super().search()
        self.checked_empty_ticket=True
        self.note('locked-search',dict(required=62101))

    def dungeon(self,desired=2):
        from late import available,shortage
        def needs_discovery():
            events=available(self.money())
            return 0<len(events)<3 and not any(x['defId']==desired for x in events.values())
        if needs_discovery():
            for service in ('hospital','inn'):
                if needs_discovery() and shortage(self.money(),service):
                    self.supply(service)
            until=time.monotonic()+60
            while needs_discovery() and time.monotonic()<until:
                time.sleep(1)
        return super().dungeon(desired)

    def sell(self,item,hero,recipe):
        from late import equip,wallet
        key=str(hero)
        slot=['armor','equipped','rings'][recipe['Slot']]
        self.press(equip.FORGE,'HeroClick')
        self.press('UIBlacksmithHero','DealClick',hero)
        before=self.money()
        self.press('UIDealItem','DealButton',item['id'])
        self.press(equip.FORGE,'CloseClick')
        self.home()
        def sold():
            s=self.money()
            return s if s['blacksmith'][slot].get(key,{}).get('id')==item['id'] and not s['blacksmith']['listings'] else None
        after=self.note('sold',self.wait(sold,'counter settlement',130))
        assert wallet(before,hero)-wallet(after,hero)==recipe['Price']
        self.mark('sale-'+key)

    def representative(self):
        self.group=self.current_case=self.arguments.case
        super().representative()

if len(sys.argv)>1:
    case=sys.argv[1]
    if len(sys.argv)>2:
        prev,=(r.ROOT/sys.argv[2]).iterdir()
        checked_restore(prev)
        record=lines(prev/'transactions.jsonl')[-1]
        p,h=Path(record['path']),record['sha256']
    assert not BACKUP.exists() and not (r.ROOT/case).exists()
    r.execute(Natural,case,'JointArenaBNew',p,h)





