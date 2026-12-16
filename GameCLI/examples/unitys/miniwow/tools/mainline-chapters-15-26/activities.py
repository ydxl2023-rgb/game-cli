"""Recorded UI actions for chapter activities. Reward claiming belongs to Mainline."""
import time

from late import balance, config, current, require


class Activities:
    def activity(self, i):
        row = config('Task')[str(i)]
        with self.video('activity-' + str(i)):
            task, before = self.mark('before-activity-' + str(i))
            assert current(task, i)['status'] == 0
            if i in (61801, 62401):
                self._participate(before, row['FinishValue'])
            elif i in (61802, 62402):
                self._statue(before, row, True)
            elif i in (62002, 62202):
                self._statue(before, row, False)
            elif i in (62001, 62201, 62601, 62602):
                if not self._tower(before, i, row):
                    return False
            else:
                raise ValueError(i)
            self.wait(lambda: current(self.progress(), i)['status'] == 'Completed', 'activity completion', 15)
            task, after = self.mark('after-activity-' + str(i))
            assert current(task, i)['status'] == 1 and i not in after['receipts']
            return True

    def _participate(self, before, target):
        def arena(name, **kw):
            return self.pointer(name, owner='UIArena', **kw)

        self.pointer('OpenClick', owner='UIHomeEntry', identity=404)
        arena('Enter')
        while before['arena']['participation'] < target:
            old = before['arena']
            require(balance(before, 70041) > 0, 'Arena challenge requires 70041')
            assert old['attack'] and not old['pending']
            arena('Challenge')
            arena('challengeBtn', arenaField='offerButtons', slot=4)
            arena('AttackConfirm')
            arena('Skip', timeout=45)
            arena('ResultExit', timeout=115)
            time.sleep(.65)
            if any(b['name'] == 'HistoryExit' for b in self.progress()['buttons']):
                arena('HistoryExit')
            arena('Challenge', click=False)
            _, after = self.mark('arena-result-' + str(old['participation'] + 1))
            new = after['arena']
            assert not new['pending'] and new['participation'] == old['participation'] + 1
            assert new['records'][0]['id'] not in {r['id'] for r in old['records']}
            assert balance(before, 70041) - balance(after, 70041) == 1
            before = after
        arena('RankExit')
        self.home()

    def _tower(self, before, i, row):
        def click(name, **kw):
            return self.pointer(name, owner='UITower', **kw)

        self.pointer('OpenClick', owner='UIHomeEntry', identity=404)
        self.pointer('TowerEnter', owner='UIArena')
        click('Challenge', click=False)
        passed = True
        if i == 62602:
            old = before['tower']
            count = old['activeCounts'].get(str(i), 0)
            assert row['FinishValue'] - count == 1
            click('Sweep')
            click('ConfirmSweep')
            click('CloseDrops', v=.1)
            _, after = self.mark('tower-paid-sweep')
            new = after['tower']
            assert new['sweeps'] == old['sweeps'] + 1 and new['victories'] == old['victories']
            assert balance(before, 70047) - balance(after, 70047) == 1
            assert len(after['totems']) == len(before['totems']) + 1
            assert new['activeCounts'][str(i)] == count + 1
            if any(b['name'] == 'CloseSweep' for b in self.progress()['buttons']):
                click('CloseSweep')
        else:
            target = row['Param1']
            while str(target) not in before['tower']['victories']:
                old = before['tower']
                floor = old['currentId']
                assert 0 < floor <= target and not old.get('pending')
                click('Challenge')
                if old.get('team'):
                    click('Quick')
                click('Quick')
                click('Start')
                click('Skip', timeout=45)
                click('Return', click=False, timeout=115)
                self.picture('tower-'+str(floor))
                _, after = self.mark('tower-result-' + str(floor))
                new = after['tower']
                assert not new.get('pending') and balance(before, 70047) == balance(after, 70047)
                click('Return')
                time.sleep(2)
                if not new['won']:
                    assert new['currentId'] == floor and new['victories'] == old['victories']
                    self.note('tower-defeat', dict(floor=floor))
                    passed = False
                    break
                assert new['clearedId'] == floor and len(after['totems']) == len(before['totems']) + 1
                assert new['victories'][str(floor)] not in old['victories'].values()
                assert len(new['victories']) == len(old['victories']) + 1
                before = after
        click('Exit')
        self.home()
        return passed

    def _statue(self, before, row, upgrade):
        def click(name, **kw):
            return self.pointer(name, owner='UIStatue', **kw)

        self.pointer('OpenClick', owner='UIHomeEntry', identity=403)
        click('Enter')
        click('Enhance', click=False)
        if upgrade:
            click('Enhance')
            while before.get('statueUpgrades', 0) < row['FinishValue']:
                click('Refine')
                time.sleep(.75)
                _, after = self.mark('paid-statue-level')
                assert after['statueUpgrades'] == before.get('statueUpgrades', 0) + 1
                assert balance(after, 70043) < balance(before, 70043)
                assert before['statueParts'] != after['statueParts']
                before = after
        else:
            seals = config('Totem')
            while True:
                eligible = {key: seals[str(item['defId'])] for key, item in before['totems'].items()
                            if seals[str(item['defId'])]['Tier'] >= row['Param1']
                            and seals[str(item['defId'])]['Quality'] // 2 >= row['Param2']}
                worn = {seal['Part'] for key, seal in eligible.items() if before['totems'][key].get('inStatue')}
                if len(worn) >= row['FinishValue']:
                    break
                choices = [key for key, seal in eligible.items() if seal['Part'] not in worn]
                require(choices, 'Missing qualifying seal on a new part')
                key = max(choices, key=lambda k: (before['totems'][k]['receipt'].startswith('task:'), eligible[k]['Quality'], eligible[k]['Tier']))
                self.pointer('Choose', owner='UIStatueItem', identity=int(key))
                self.picture('compare-'+key)
                click('Swap')
                time.sleep(.55)
                _, after = self.mark('statue-equipped-' + key)
                assert after['totems'][key]['inStatue'] and not before['totems'][key].get('inStatue')
                assert before.get('statueUpgrades') == after.get('statueUpgrades')
                before = after
        click('BackClick')
        self.home()
