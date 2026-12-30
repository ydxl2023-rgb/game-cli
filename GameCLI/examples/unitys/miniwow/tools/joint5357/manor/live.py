"""Drive a single isolated editor through the real manor UI, never import a save."""
import argparse
import json
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from window_run import Run, work

if not __debug__:
    raise RuntimeError('Checks must be enabled')


def table(name):
    return json.loads(Path('client/Assets/Data/Jsons/Excels', name+'Config.bytes').read_text(encoding='utf-8-sig'))['data']


resources = table('ManorResource')
rules = table('ManorGlobal')['1']
tasks = table('Task')
ids = {tasks[str(i)]['TaskConditionType']: i for i in table('TaskChapter')['114']['TaskIDs']}
goals = {ids[t]: tasks[str(ids[t])]['FinishValue'] for t in (49, 51, 48)}


def points(m):
    return m['points'] + [p for r in m['rivals'] for p in r['points']]


def progress(tv):
    t, v = tv
    assert t['chapterId'] == 114
    counts = {}
    for i, goal in goals.items():
        row, = (r for r in t['tasks'] if r['id'] == i)
        n = v['manor']['activeCounts'].get(str(i), 0)
        assert 0 <= n <= goal and row['progress'] == n, (row, n)
        assert (row['status'] > 0) == (n == goal)
        assert v['receipts'].count(i) == int(row['status'] == 2)
        counts[i] = n
    return counts


def check(sent, paid, job):
    old = progress(sent)
    before, after = sent[1], paid[1]
    land = after['manor']
    assert not any(p['id'] == job['id'] for p in points(land))
    prefix = (f"ContestResult/{job['id']}/", f"Delivery/{job['id']}/")
    receipt, = (x for x in land['receipts'].values() if x.startswith(prefix))
    fields = receipt.split('/')
    assert int(fields[2]) == job['endTime']
    owner, attacker, help_id = job['owner'], job['attacker'], job['helpTarget']
    winner = owner if job['speed'] > 0 else attacker
    if fields[0] == 'ContestResult':
        result, = (r for r in land['results'] if r['resourceId'] == job['id'])
        assert list(map(int, fields[3:7])) == [owner, attacker, winner, help_id]
        assert [result[k] for k in ('owner','attacker','winner','helpTarget','time')] == [owner, attacker, winner, help_id, job['endTime']]
        item, amount = result['itemId'], result['amount']
        assert result['initial'] + result['bonus'] == amount + result['loss']
        assert list(map(int,fields[7:])) == [item, result['initial'], amount, result['loss'], result['bonus']]
    else:
        assert owner == winner == 1 and attacker == help_id == 0
        item, amount = map(int, fields[-2:])
    assert item == job['itemId'] and amount > 0
    delta = after['items'].get(str(item),0) - before['items'].get(str(item),0)
    assert delta == (amount if winner == 1 else 0), (receipt, delta)
    credit = None
    if winner == 1:
        credit = ids[49 if owner == 1 else 51]
        assert land['rewards'][str(item)] == amount
    elif help_id:
        assert any(h['uid'] == 1 and h['target'] == help_id and h['workerId'] in job['workers'] for h in job['helpers'])
        if help_id == winner:
            credit = ids[48]
        def balance(v):
            return next(r for r in v['manor']['rivals'] if r['uid'] == winner)['inventory'].get(str(item),0)
        assert balance(after)-balance(before) >= amount
    expected = old.copy()
    if credit:
        expected[credit] = min(goals[credit], old[credit]+1)
    assert progress(paid) == expected, (receipt, old, progress(paid), expected)
    return dict(receipt=receipt, item=item, amount=amount, playerDelta=delta, credit=credit, before=old, after=expected)


class Manor(Run):
    def prepare(self):
        super().prepare()
        self.call('System.Reflection.Assembly', 'LoadFrom', str(work/'FinalManorPointer.dll'))

    def view(self):
        return json.loads(self.call('FinalManorPointer', 'View'))

    def call(self, owner, member, *args):
        if owner == 'RelicReviewPointer':
            owner = 'FinalManorPointer'
            if member == 'Begin':
                args = (json.dumps({**json.loads(args[0]), **self.options}),)
        return super().call(owner, member, *args)

    def press(self, name, owner='UIManor', identity=0, **options):
        self.options = options
        self.pointer(self.rec, owner, name, identity)
        time.sleep(.5)

    def slot(self, field, index):
        offset = dict(u=.07, v=.17) if (field,index) in (('actions',14),('dismiss',0)) else {}
        self.press('', manorField=field, slot=index, **offset)

    def tap(self, n):
        self.slot('plunderButtons',n)

    def mark(self, label):
        tv = self.ledger(label)
        print(label, progress(tv), flush=True)
        self.save('view-'+label,self.view())
        return tv

    def open(self):
        if not self.view():
            self.press('OpenClick','UIHomeEntry',406)
            self.wait(self.view,'opening manor',12)
            time.sleep(.75)
        if self.view()['pages'][12]:
            self.slot('actions',14)
        if self.view()['pages'][1]:
            self.slot('dismiss',0)
        if self.view()['pages'][14]:
            self.tap(1)
        if self.view()['owner'] != 1:
            self.press('LeaveClick')

    def choose(self, mode, index):
        m = self.mark('before-'+index)[1]['manor']
        assert not any(p['workers'] for p in points(m)), 'Previous dispatch still active'
        aid = mode in ('cheer','recall','loss')
        if mode in ('gather','defend'):
            pool = [p for p in m['points'] if bool(p['attacker']) == (mode=='defend')]
            q = min(pool, key=lambda p: p['position']*resources[str(p['defId'])]['SpeedWeight']/resources[str(p['defId'])]['MaxWorkerCount'])
            self.slot('locations',q['index'])
            self.press('DefendClick')
        elif mode == 'raid':
            self.tap(0)
            m = self.mark('neighbors-'+index)[1]['manor']
            pool = [p for r in m['rivals'] if r['uid'] in m['neighborIds']
                    and sum(not q['attacker'] for q in r['points']) > rules['ResProtect']
                    for p in r['points'] if not p['attacker'] and p['protectUntil'] <= m['now']]
            q = max(pool,key=lambda p:(resources[str(p['defId'])]['MaxWorkerCount'], p['position'], -resources[str(p['defId'])]['SpeedWeight']))
            self.press('GoClick','UIManorRival',q['owner'])
            self.slot('locations',q['index'])
            self.tap(3)
        else:
            for attempt in range(12):
                self.tap(0)
                m = self.mark(f'offers-{index}-{attempt}')[1]['manor']
                invites = {(i['playerId'],i['resId'],i['helpTarget']) for i in self.view()['invitations']}
                pool = [p for r in m['rivals'] if r['uid'] in m['neighborIds'] for p in r['points']
                        if (p['owner'],p['id'],p['owner']) in invites and (p['owner'],p['id'],p['attacker']) in invites
                        and (not p['endTime'] or p['endTime'] > int(time.time()*1000)+16000)]
                if pool:
                    break
                self.tap(1)
                time.sleep(1)
            else:
                raise RuntimeError('No live invitation in current neighborhood')
            q = max(pool, key=lambda p:abs(p['attackPower']-p['defendPower']))
            attack = (q['attackPower'] > q['defendPower']) != (mode == 'loss')
            self.press('GoClick','UIManorRival',q['owner'])
            self.slot('locations',q['index'])
            side = 4 if attack else 5
            if mode == 'recall':
                self.tap(side)
                self.tap(11)
                cancel = self.mark('cancel-'+index)
                assert not any(p['workers'] for p in points(cancel[1]['manor']))
                assert progress(cancel) == self.initial
            self.tap(side)
            self.tap(12)
            selected, = self.view()['selection']
            if mode == 'loss':
                weak = min(m['workers'],key=lambda w:w['power'])['id']
                if weak != selected:
                    for worker in (selected,weak):
                        self.press('ChooseClick','UIManorWorker',worker)
        if not aid:
            self.press('QuickClick')
        assert self.view()['selection']
        preview = self.mark('preview-'+index)
        assert progress(preview) == self.initial
        assert not any(p['workers'] for p in points(preview[1]['manor']))
        self.press('DispatchClick')
        sent = self.mark('sent-'+index)
        assert progress(sent) == self.initial
        job, = (p for p in points(sent[1]['manor']) if p['workers'])
        assert job['id'] == q['id'] and job['owner'] == q['owner']
        if aid:
            assert job['helpTarget'] == (q['attacker'] if attack else q['owner'])
        elif mode == 'raid':
            assert job['attacker'] == 1
        else:
            assert job['owner'] == 1
        if mode in ('raid','defend') and (job['endTime'] == 0 or job['endTime']-job['startTime'] > 120000 or (job['speed'] < 0) != (mode=='raid')):
            self.slot('locations',job['index'])
            self.tap(4 if mode=='raid' else 5)
            if self.view()['pages'][1]:
                self.slot('dismiss',0)
            sent = self.mark('invited-'+index)
            job, = (p for p in points(sent[1]['manor']) if p['workers'])
            assert progress(sent) == self.initial
        print('dispatch', job['id'], job['owner'], job['attacker'], job['helpTarget'], job['speed'], job['endTime']/1000-time.time(), flush=True)
        return sent, job

    def withdraw(self,job,index):
        self.slot('actions',0)
        self.press('RecallClick','UIManorQueue',job['id'])
        self.slot('actions',4)
        self.slot('dismiss',2)
        after = self.mark('withdrawn-'+index)
        assert progress(after) == self.initial
        p, = (p for p in points(after[1]['manor']) if p['id']==job['id'])
        assert not p['workers'] and not p['helpTarget'] and not any(h['uid']==1 for h in p['helpers'])

    def settle(self, sent, job, index):
        assert job['endTime'] > 0, 'Tied teams need a real new action'
        wait = job['endTime']/1000 - time.time()
        if wait > 410:
            raise RuntimeError('Long queue, resume using --resume '+str(self.output/('ledger-sent-'+index+'.json')))
        time.sleep(max(0,wait)+1.4)
        paid = self.mark('paid-'+index)
        summary = check(sent,paid,job)
        self.save('receipt-'+index,summary)
        print(summary,flush=True)
        if self.view() and self.view()['pages'][12]:
            self.slot('actions',14)
        if self.view() and self.view()['owner'] != 1:
            self.press('LeaveClick')
        if self.view():
            self.tap(19)
            self.tap(20)
        after = self.mark('reviewed-'+index)
        assert progress(after) == progress(paid)
        assert list(after[1]['manor']['receipts'].values()).count(summary['receipt']) == 1
        assert after[1]['items'].get(str(summary['item']),0) == paid[1]['items'].get(str(summary['item']),0)
        return summary

    def play(self, mode, index, defer=False, resume=None, leave=False):
        with self.record() as self.rec:
            self.initial = progress(self.mark('start-'+index))
            if resume:
                raw = json.loads(resume.read_text(encoding='utf8'))
                sent = json.loads(raw['task.taskcollectionentity.chapterid']),json.loads(raw['home.homeentity.village'])
                job, = (p for p in points(sent[1]['manor']) if p['workers'])
                self.settle(sent,job,index)
            elif mode != 'inspect':
                self.open()
                sent, job = self.choose(mode,index)
                if mode == 'recall' or job['endTime']==0:
                    self.withdraw(job,index)
                elif not defer:
                    self.settle(sent,job,index)
            if leave and self.view():
                if self.view()['owner'] != 1:
                    self.press('LeaveClick')
                self.press('LeaveClick')
                assert not self.view()
            self.snap('final')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('folder')
    parser.add_argument('modes', nargs='+', choices=('inspect','gather','defend','raid','cheer','recall','loss'))
    parser.add_argument('--defer',action='store_true')
    parser.add_argument('--resume',type=Path)
    parser.add_argument('--leave',action='store_true')
    args = parser.parse_args()
    assert not ((args.defer or args.resume) and len(args.modes) != 1)
    for i, mode in enumerate(args.modes):
        Manor(args.folder).play(mode,str(i),args.defer,args.resume,args.leave and i==len(args.modes)-1)
