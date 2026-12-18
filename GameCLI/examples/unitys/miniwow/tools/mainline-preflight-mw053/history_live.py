"""D-PRE scoped replay using existing Continuous protection, pointer and media owners.

Default checks archived input offline. The sole Unity operator chooses a frozen case
and --execute. No task mutation, gather, battle submission or claim is sent here.
"""
import argparse
import json
from pathlib import Path
import sys
import time

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS / 'forge-task-verification'))
from live import Forge, r, e, BACKUP
from route055 import Mainline
from continuous import Continuous
from report import checked_restore, lines
from run076 import page
from reconcile import LAST, HASH, ATTEMPT, EVENT

SOURCES = {
    'natural': ('natural/20261215-060537-ad9345db/checkpoints/00012.json',
                '51afbb2d8b71026fa31adf696cf105130a1bad8c4dd3abd24ad8a4f63cb36534'),
    'quality': ('assisted/20261215-065918-20927b93/checkpoints/00020.json',
                '850f9db744dd82da24182c5693c7675ae961f81fa3437a3fd0c3b07586684b32'),
}


def check_source(which):
    location, expected = SOURCES[which]
    path = r.ROOT / location
    assert r.digest(path) == expected
    cursor = path
    while cursor.parent.name == 'checkpoints':
        run = cursor.parents[1]
        checked_restore(run)
        source = r.read(run / 'source.json')
        previous = source['sha256']
        for line in lines(run / 'transactions.jsonl'):
            assert line['parent'] == previous
            last = Path(line['path'])
            assert last.parent == cursor.parent and r.digest(last) == line['sha256']
            previous = line['sha256']
        assert last == cursor and previous == r.digest(cursor)
        cursor = Path(source['path'])
        assert r.digest(cursor) == source['sha256']
    print(which, 'ancestor', cursor, 'checkpoint', expected, flush=True)
    task, home = r.roundtrip(r.read(path))
    assert not r.paid(home) and not home['blacksmith']['listings']
    assert not any(home['recruit'][key] for key in ('pendingCall', 'pendingHorn', 'pendingRewards', 'pendingCallReceipt'))
    assert len(set(home['fightReceipts'])) == len(home['fightReceipts'])
    if which == 'natural':
        assert cursor == LAST and r.digest(cursor) == HASH
        assert task['chapterId'] == 8 and r.current(task, 60980)['progress'] == 2
        assert home['items']['76005'] == 3 and home['fightReceipts'].count(ATTEMPT) == 1
        assert r.paid(r.roundtrip(r.read(LAST))[1])[:2] == (EVENT, ATTEMPT)
        assert ATTEMPT in r.roundtrip(r.read(path.with_name('00003.json')))[1]['fightReceipts']
    else:
        assert task['chapterId'] == 14 and not home['buildings'].get('60005')
        assert home['buildings']['60018'] == 1 and home['buildings']['60003'] == 3
        assert not home['items'].get('110321') and not home['items'].get('76079')
        assert home['items']['70008'] >= 1200 and home['items']['76001'] >= 30
        assert r.config('BlacksmithRecipe')['110321']['PaperID'] == 110321
        assert 110321 in r.config('BlacksmithShop')['60003']['TierFormula']
        assert r.config('BlacksmithMaterial')['76079']['BuyoutPrice'] == 100
        assert {x['ItemID']: x['Amount'] for x in r.config('BlacksmithCost').values()
                if x['RecipeID'] == 110321} == {70001: 67, 76001: 30, 76079: 12}
    return path, expected


def paper_copy(path, expected):
    # The single missing recipe paper is an isolated material grant, never a grant of qualification.
    assert r.digest(path) == expected
    raw = r.read(path)
    task, home = r.roundtrip(raw)
    text = raw[r.vill]
    start = text.index('"items":{') + len('"items":')
    items, length = json.JSONDecoder().raw_decode(text[start:])
    assert items == home['items'] and '110321' not in items
    amended = {**items, '110321': 1}
    clone = {**raw, r.vill: text[:start] + json.dumps(amended, separators=(',', ':')) + text[start + length:]}
    assert r.roundtrip(clone) == (task, {**home, 'items': amended})
    directory = r.BASE / 'MainlinePreflight' / ('quote-' + expected)
    directory.mkdir(parents=True, exist_ok=True)
    destination = directory / 'preferences.json'
    if not destination.exists():
        r.publish(destination, clone)
    assert r.read(destination) == clone
    delta = dict(source=str(path), parent=expected, sha256=r.digest(destination),
                 onlyChanged='home.homeentity.village.items.110321', before=None, added=1, after=1)
    if not (directory / 'delta.json').exists():
        r.publish(directory / 'delta.json', delta)
    assert r.read(directory / 'delta.json') == delta
    print(delta, flush=True)
    return destination, delta['sha256']


class HistoryReview(Mainline):
    mark = Continuous.mark

    def representative(self):
        self.group = self.current_case = self.arguments.case
        self.misses = 0
        self.enter(self.arguments.source)
        if self.previous[0]['chapterId'] == 8:
            self.navigation()
            return
        if self.section=='plaque':
            self.plaque()
            return
        if self.section != 'quote':
            self.hospital()
        if self.section != 'hospital':
            self.quote()

    def navigation(self):
        before, money = self.previous
        assert self.progress()['tracked'] == 60980
        with self.video('entry-without-gather'):
            self.button('MapClick')
            self.pointer('StageClick', owner='UIBattleEntry')
            self.pointer('StageBackClick', owner='UIBattleEntry', click=False)
            self.note('available-stages', page(self))
            self.picture('stages')
            self.pointer('StageBackClick', owner='UIBattleEntry')
            self.pointer('CloseClick', owner='UIBattleEntry')
            self.home()
        with self.video('task-60980'):
            self.jump(60980)
            self.wait(lambda: self.shown('UIBlacksmith'), 'weapon store', 45)
            self.pointer('Forge/EquipmentShopPage/recommendCom', click=False)
            self.note('weapon-target', page(self))
            self.picture('weapon-target')
            after, result = self.mark('no-resubmission')
            assert r.current(after, 60980) == r.current(before, 60980)
            for key in ('receipts', 'fightReceipts', 'assemblies', 'blacksmith'):
                assert result[key] == money[key], key
            assert result['fightReceipts'].count(ATTEMPT) == 1

    def size(self, height, inset):
        self.call('MiniwowHomeProbe', 'SetResolution', 1080, height)
        self.wait(lambda: page(self)['height'] == height, 'logical resolution', 15)
        self.note('insets-' + str(height), json.loads(self.call('EquipmentReviewObserver', 'ApplySafeArea', inset)))
        time.sleep(.65)

    def hospital(self):
        with self.video('hospital-cold'):
            self.walk_to(60018)
            time.sleep(1.5)
            self.note('income-and-waiting', self.progress(True))
            self.pointer('EnterClick', owner='UIHomeBuildingEntries')
            self.pointer('CloseClick', owner='UIHospital', click=False)
            time.sleep(1)
            self.picture('cold')
            self.pointer('CloseClick', owner='UIHospital')
            self.home()
        with self.video('tall-reentry-and-price', True):
            try:
                self.size(2400, True)
                self.pointer('EnterClick', owner='UIHomeBuildingEntries')
                self.pointer('CloseClick', owner='UIHospital', click=False)
                time.sleep(1)
                self.picture('warm')
                self.pointer('CloseClick', owner='UIHospital')
                self.wait(lambda: self.progress()['input'], 'returned to village', 20)
                self.walk_to(60003)
                for height in (2400, 2340, 2160, 1920):
                    self.size(height, height in (1920, 2400))
                    self.note('home-' + str(height), self.progress())
                    self.picture('plaque-' + str(height))
            finally:
                self.size(1920, False)
        self.home()
        self.mark('after-hospital')

    def plaque(self):
        before=self.previous[1]
        with self.video('repair-label',True):
            try:
                self.size(2400,True)
                self.walk_to(60003)
                for height in ((2400,) if args.execute=='R3' else (2400,2340,2160,1920)):
                    self.size(height,height in (1920,2400))
                    self.picture('plaque-'+str(height))
                    self.note('home-'+str(height),self.progress())
                self.size(2400,True)
                self.pointer('RepairClick',owner='UIGraveyardEntry',timeout=10)
                self.pointer('Close',owner='UIGraveyard',click=False,timeout=25)
                self.picture('entrance')
                self.pointer('Close',owner='UIGraveyard')
                self.home()
            finally:
                self.size(1920,False)
        _,after=self.mark('return-without-construction')
        for key in ('buildings','buildingUpgradeReceipts','receipts'):
            assert after[key]==before[key]

    def quote(self):
        with self.video('real-paper-quote'):
            self.open_store(60003)
            self.press(e.FORGE, 'TierFilter')
            self.press(e.FORGE, 'TierChoice1')
            time.sleep(.5)
            self.pointer('SelectClick', owner='UIBlacksmithEntry', identity=110321, scroll=True)
            panel = 'UIBlacksmithConfirm'
            self.press(panel, 'ConfirmClick', click=False)
            selected = e.state(self, 'selected')
            assert selected['selection'] == 110321 and selected['batch'] == 1
            _, before = self.mark('before-quote')
            assert before['items']['110321'] == 1 and before['items'].get('76079', 0) == 0
            for name in (('SupplyConfirm',) if args.execute=='R3' else ('SupplyCancel', 'SupplyConfirm')):
                entered = self.press(panel, 'ConfirmClick')
                e.verify_money(entered, {76079: 0, 70008: 0, 110321: 0})
                self.press(panel, name, click=False)
                time.sleep(.65)
                self.picture(name)
                response = self.press(panel, name)
                if name == 'SupplyCancel':
                    _, cancelled = self.mark('cancelled')
                    assert response['owns'] and response['result']['accepted'] and not response['reports']
                    assert before['blacksmith']==cancelled['blacksmith']
                    assert all(before['items'].get(k,0)==cancelled['items'].get(k,0) for k in ('76079','70008','110321'))
                else:
                    left, right = e.verify_money(response, {76079: 12, 70008: -1200, 110321: 0})
                    assert left == right
            self.press(panel, 'CancelClick')
            self.press(e.FORGE, 'CloseClick')
            self.home()
            _, after = self.mark('paid')
            assert after['items']['76079']==12 and after['items']['70008']==before['items']['70008']-1200
            assert after['items']['110321']==1
            self.note('balance-diff',{k:after['items'].get(k,0)-before['items'].get(k,0)
                       for k in set(after['items'])|set(before['items']) if after['items'].get(k,0)!=before['items'].get(k,0)})
            assert after['blacksmith'] == before['blacksmith']
        self.restart()
        _, restored = self.previous
        for key in ('blacksmith', 'receipts', 'fightReceipts'):
            assert restored[key] == after[key], key
        for key in ('76079', '70008', '110321'):
            assert restored['items'][key] == after['items'][key], key


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('case', choices=('natural', 'quality', 'hospital', 'quote', 'plaque'))
    parser.add_argument('observer', nargs='?', default='JointArenaNew')
    parser.add_argument('--execute', choices=('R1', 'R2', 'R3'))
    args = parser.parse_args()
    assert __debug__
    source = check_source('natural' if args.case == 'natural' else 'quality')
    if args.execute:
        mode = 'JointHistory-' + args.execute + '-' + args.case
        assert not BACKUP.exists() and not (r.ROOT / mode).exists()
        if args.case in ('quality', 'quote'):
            source = paper_copy(*source)
        HistoryReview.section = args.case
        r.execute(HistoryReview, mode, args.observer, *source)
        run, = (r.ROOT / mode).iterdir()
        checked_restore(run)
