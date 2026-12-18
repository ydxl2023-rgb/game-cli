"""R2 only. Preserve R1, retest the missing purchase-to-forge chain."""
from live import Forge,r,e,terminal,BACKUP,os,sys

class Purchase(Forge):
    def view(self,label=None):
        data=self.parsed('ShopLayout')
        return self.note(label,data) if label else data

    def independent(self):
        with self.video('purchase-to-instance'):
            e.open_auction(self)
            e.use_offer(self,6011)
            self.press('UIShopPurchase','AddTen')
            self.press('UIShopPurchase','PlusClick')
            quote=self.view('quote')
            assert (quote['selectedId'],quote['quantity'])==(6011,12)
            self.picture('purchase')
            order=self.press('UIShopPurchase','ConfirmClick')
            e.verify_money(order,{70001:-120,76001:12})
            receipt=order['committed']['materialTrades'][-1]
            assert receipt['offerId']==6011 and receipt['packs']==12
            self.wait(lambda:not e.state(self)['flights'],'purchase animation',18)
            self.press('UIShop','CloseClick')
            self.home()
            self.mark('paid')
            self.open_store(60002)
            self.press(e.FORGE,'TierFilter')
            self.press(e.FORGE,'TierChoice1')
            piece=e.produce(self,110001)
            self.press(e.FORGE,'CloseClick')
            self.home()
            _,saved=self.mark('produced')
            assert piece in saved['blacksmith']['shelf']
        self.restart()
        assert saved['blacksmith']==self.previous[1]['blacksmith']
        assert receipt in e.state(self,'recovered')['materialTrades']

if __name__=='__main__':
    os.environ.setdefault('DOTNET_ROLL_FORWARD','Major')
    source,sha=terminal()
    case='MW051-R2'
    assert not BACKUP.exists() and not (r.ROOT/case).exists()
    if sys.argv[1:]==['--round2']:
        r.execute(Purchase,case,'MW051ANew',source,sha)
