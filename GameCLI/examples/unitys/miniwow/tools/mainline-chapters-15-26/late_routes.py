"""Late chapter actions through the existing protected player route. Never claims tasks."""
from late import balance, config, current, require


def purchases(save):
    return (save['explore'].get('search') or {}).get('purchases') or {}


def victories(save, definition):
    return sum(event.get('victories', 0) for event in save['explore']['randomEvents'].values()
               if event['areaId'] == 2 and event['defId'] == definition)


class LateRoutes:
    def late_task(self, i):
        self.home()
        row = config('Task')[str(i)]
        if i in (62102, 62302):
            self.quality_victory(row)
        elif i == 62107:
            require(victories(self.money(), 7) > 0, 'Search evidence requires the area 2 purple victory')
            if not getattr(self, 'search_after_purple', False):
                self.paid_refresh(current(self.progress(), i)['status'] == 'Active')
                self.search_after_purple = True
        elif i == 62608:
            area = row['Param1']
            _, before = self.mark('before-area-3')
            require(102012 in before['passedStages'], 'Area 3 requires mine 12')
            with self.segment('guided-area-3'):
                self.jump(i)
                for key in ('Main/MainPage/ExploreBtn', 'Level/ExploreMapPage/SwitchMapBtn',
                            'Level/ExploreBigMapPage/' + str(area)):
                    self.hit(key)
                self.wait(lambda: current(self.progress(), i)['status'] == 'Completed', 'selected area 3', 45)
                self.note('area-confirmed', self.observe())
                self.picture('swamp')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
            _, after = self.mark('after-area-3')
            assert after['explore']['currentAreaId'] == area
            assert after['explore']['areaSelections'][str(area)] == before['explore']['areaSelections'].get(str(area), 0) + 1
        elif i in (62609, 62610):
            self.upgrade_facility(row)
        else:
            raise ValueError(i)
        self.wait(lambda: current(self.progress(), i)['status'] == 'Completed', f'task {i} pending', 30)
        return True

    def quality_victory(self, row):
        area, quality = row['Param1'], row['Param2']
        target, = [r for r in config('ExploreRandomEvent').values()
                   if r['AreaID'] == area and r['Quality'] == quality]
        desired = target['ID']
        assert area == 2 and (desired, target['BattleID']) in ((7, 202004), (6, 202003))
        self.set_area(area)
        _, before = self.mark(f'quality-{desired}-before')
        count = victories(before, desired)
        if count < row['FinishValue']:
            while not any(e['areaId'] == area and e['defId'] == desired and e['status'] == 0
                          for e in self.money()['explore']['randomEvents'].values()):
                rule = config('ExploreSearch')['1']
                reserve = 1 if quality == 3 else 0
                require(balance(self.money(), rule['TicketID']) >= rule['Cost'] * (1 + reserve),
                        f'No matching encounter {desired}. Need search tickets, reserve {reserve} for post-win.')
                self.paid_refresh(False)
            _, start = self.mark(f'quality-{desired}-matched')
            result = self.dungeon(desired)
            _, after = self.mark(f'quality-{desired}-won')
            assert result['ID'] == desired and victories(after, desired) == count + 1
            attempt = after['lastFight']['attemptId']
            assert after['lastFight']['won'] and attempt not in start['fightReceipts']
            assert after['fightReceipts'].count(attempt) == 1
            # battle() checks the charge between preview and paid snapshots, before passive horn recovery.
            event = after['explore']['randomEvents'][after['lastFight']['eventId']]
            assert event['defId'] == desired and event['areaId'] == area and event['status'] == 3
        # Earlier paid discovery can already put 62107 into the pending queue.
        if quality == 3 and purchases(self.money()):
            self.paid_refresh(False)
            self.search_after_purple = True

    def paid_refresh(self, guided):
        rule = config('ExploreSearch')['1']
        ticket, amount = rule['TicketID'], rule['Cost']
        _, before = self.mark('refresh-before')
        require(balance(before, ticket) >= amount, 'No ticket for a paid search')
        assert before['explore']['currentAreaId'] == 2
        with self.segment('paid-search-area-2'):
            if guided:
                self.jump(62107)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/SearchBtn')
                self.hit('Level/BattleSearchPage/SearchBtn')
            else:
                self.button('MapClick')
                self.button('MapMotion_SearchBtn')
                self.button('SearchBtn')
            old = purchases(before)
            self.wait(lambda: len(purchases(self.money())) > len(old), 'paid search receipt', 20)
            _, after = self.mark('refresh-applied')
            new = purchases(after)
            assert old.keys() <= new.keys()
            request, = new.keys() - old.keys()
            receipt = new[request]
            assert (receipt['areaId'], receipt['ticketId'], receipt['amount']) == (2, ticket, amount)
            assert balance(before, ticket) - balance(after, ticket) == amount
            assert receipt['discoveries'] and all(e['areaId'] == 2 for e in receipt['discoveries'])
            self.note('paid-search-receipt', dict(request=request, receipt=receipt, purpleWins=victories(after, 7)))
            self.picture('paid-search-' + str(len(new)))
            self.button('CloseBtn')
            self.pointer('CloseClick', owner='UIBattleEntry')
            self.home()
            _, closed = self.mark('refresh-closed')
            assert purchases(closed) == new and balance(closed, ticket) == balance(after, ticket)

    def upgrade_facility(self, row):
        key = str(row['Param1'])
        service = {'60017':'inn', '60018':'hospital'}[key]
        import time
        owner={'inn':'UIInn','hospital':'UIHospital'}[service]
        with self.video('facility-'+service):
            _,before=self.mark(service+'-before')
            assert 62608 in before['receipts']
            for level in range(before['buildings'][key]+1,row['FinishValue']+1):
                target=int(key)*1000+level
                price,=[r['Amount'] for r in config('HomeBuildingCost').values()
                        if r['LevelID']==target and r['ItemID']==70001]
                require(balance(before,70001)>=price,'Insufficient village gold for '+str(target))
                if not self.shown(owner):
                    self.home()
                    self.jump(row['ID'])
                    self.hit('Consumable/ConsumableShopPage/panel/upgradeBtn',timeout=60)
                else:
                    self.pointer('UpgradeClick',owner=owner,timeout=30)
                self.wait(lambda: current(self.progress(),row['ID'])['progress']==level,
                          service+' committed '+str(level),30)
                time.sleep(1.2)
                task,after=self.mark(f'{service}-{level}-commit')
                assert after['buildings'][key]==level==current(task,row['ID'])['progress']
                assert set(after['buildingUpgradeReceipts'])-set(before['buildingUpgradeReceipts'])=={target}
                old=set(before[service]['collectionReceipts'])
                now=set(after[service]['collectionReceipts'])
                assert old<=now and len(now-old)<=1
                cash=before[service+'Revenue'] if now-old else 0
                delta=balance(after,70001)-balance(before,70001)
                self.note('facility-ledger',dict(target=target,price=price,cash=cash,delta=delta,
                          reconciled=delta==cash-price))
                if level in (12,20,21):
                    self.picture(f'{service}-{level}')
                before=after
            if self.shown(owner):
                self.pointer('CloseClick',owner=owner)
            self.home()
            self.mark(service+'-closed')
