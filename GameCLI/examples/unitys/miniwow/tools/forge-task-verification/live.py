from pathlib import Path
import sys,time,json,os
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'mainline-chapters-27-40/route'))
from reopen056 import terminal, Continuation, r, BACKUP
import equipment_batch as e

class Forge(Continuation):
    branch='forge'
    budget=360
    def press(self,owner,name='',identity=0,click=True,timeout=16):
        if identity and owner=='UIBlacksmithEntry':
            return self.pointer(name,owner=owner,identity=identity,click=click,timeout=timeout,scroll=True)
        return super().press(owner,name,identity,click,timeout)

    def order(self,key,maximum):
        recipe=r.config('BlacksmithRecipe')[str(key)]
        self.open_store(recipe['BuildingID'])
        self.press(e.FORGE,'TierFilter')
        self.press(e.FORGE,'TierChoice'+str(recipe['Tier']))
        time.sleep(.5)
        if key==110011:
            for height in (2160,2340,2400):
                e.viewport(self,height,height==2400)
                self.press(e.FORGE,'TierFilter',click=False)
                self.picture('geometry-'+str(height))
        e.select(self,key)
        if key==110011:
            e.viewport(self,2400,True)
        panel='UIBlacksmithConfirm'
        self.press(panel,'ConfirmClick',click=False)
        if key==110011:
            prior=self.previous[1]['blacksmith']
            self.press(panel,'MaximumClick')
            self.press(panel,'CancelClick')
            assert self.mark('cancel')[1]['blacksmith']==prior
            e.select(self,key)
            self.press(panel,'ConfirmClick',click=False)
            e.viewport(self,2400,True)
        if maximum:
            self.press(panel,'MaximumClick')
        n=e.state(self,'selected')['batch']
        assert n>1 if maximum else n==1
        self.picture('before-'+str(key))
        if key==110001 and not maximum:
            from shops import Shops
            left=e.state(self,'before-double')
            Shops.double(self,panel,'ConfirmClick')
            time.sleep(2.2)
            right=e.state(self,'after-double')
            a,b=left['blacksmith'],right['blacksmith']
            for item,amount in [(76001,12),(76002,5),(70001,67)]:
                assert e.balance(left,item)-e.balance(right,item)==amount
        else:
            result=e.manufacture(self)
        costs={a['ItemID']:-n*a['Amount'] for a in r.config('BlacksmithCost').values() if a['RecipeID']==key}
        if maximum:
            a,b=e.verify_money(result,costs)
        ids=list(range(a['nextId'],b['nextId']))
        assert len(ids)==n and [i['id'] for i in b['shelf'][-n:]]==ids
        assert all(i['recipeId']==key for i in b['shelf'][-n:])
        assert b['forged'][str(key)]-a['forged'].get(str(key),0)==n and a['sold']==b['sold']
        self.note('ledger',dict(recipe=key,ids=ids,costs=costs,before=sum(a['forged'].values()),after=sum(b['forged'].values())))
        close='ResultClose' if n>1 else 'DetailClose'
        self.press(e.FORGE,close,click=False)
        self.picture('after-'+str(key))
        self.press(e.FORGE,close)
        time.sleep(.9)
        self.press(e.FORGE,'CloseClick')
        if key!=110011:
            self.home()
        assert self.mark('committed')[1]['blacksmith']==b
        return b

    def independent(self):
        if self.arguments.case.endswith('R1'):
            return self.formal()
        with self.video('forge'):
            api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
            assert api['listing']['item']['id']==2**53+1
            b=self.order(110001,True)
        self.restart()
        assert self.previous[1]['blacksmith']==b

    def formal(self):
        import traceback
        errors=[]
        with self.video('material'):
            try:
                e.open_auction(self)
                e.use_offer(self,6011)
                self.press('UIShopPurchase','AddTen')
                self.press('UIShopPurchase','PlusClick')
                order=self.press('UIShopPurchase','ConfirmClick')
                e.verify_money(order,{70001:-120,76001:12})
                assert order['committed']['materialTrades'][-1]['packs']==12
                self.wait(lambda:not e.state(self)['flights'],'flights',15)
                self.mark('purchase')
            except Exception:
                errors.append(traceback.format_exc())
                self.note('purchase-error',errors[-1])
            if self.shown('UIShop'):
                self.press('UIShop','CloseClick')
            self.home()
        for key in (110001,110011):
            with self.video('order-'+str(key),key==110011):
                try:
                    b=self.order(key,key==110011)
                except Exception:
                    errors.append(traceback.format_exc())
                    self.note('order-error',errors[-1])
                    b=self.mark('reconcile')[1]['blacksmith']
                    if self.shown('UIBlacksmithConfirm'):
                        self.press('UIBlacksmithConfirm','CancelClick')
                    if self.shown(e.FORGE):
                        self.press(e.FORGE,'CloseClick')
                finally:
                    if key==110011:
                        e.viewport(self,1920,False)
            self.restart()
            assert self.previous[1]['blacksmith']==b
        assert not errors,errors

if __name__=='__main__':
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'continuous-01-14/product'))
    from shops import Shops
    os.environ.setdefault('DOTNET_ROLL_FORWARD','Major')
    source,sha=terminal()
    if not sys.argv[1:]:
        print('Verified source',sha)
        sys.exit(0)
    assert sys.argv[1:]==['--round1']
    case='MW051-R1'
    assert not BACKUP.exists() and not (r.ROOT/case).exists()
    r.execute(Forge,case,'MW051ANew',source,sha)
