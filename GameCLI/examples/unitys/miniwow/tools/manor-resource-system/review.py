"""Run one frozen whole-system candidate on an assisted copy. Never modify a historical checkpoint."""
import argparse
import json
from pathlib import Path
import time
import traceback

from check import BASE, HERE, SOURCE, SHA, ORDER, ManorCheck, config, current, digest, execute, history, publish, read, roundtrip
from late import vill, balance
from run076 import page, press, ready


def assist():
    original = read(SOURCE)
    tasks, home = roundtrip(original)
    items = dict(home['items'])
    delta = {}
    for item, needed in [('83038', 4), ('83028', 1), ('83031', 50)]:
        previous = items.get(item, 0)
        assert previous == 0
        items[item] = needed
        delta[item] = dict(before=previous, added=needed, after=needed)
    raw = original[vill]
    offset = raw.index('"items":{') + len('"items":')
    old, end = json.JSONDecoder().raw_decode(raw, offset)
    assert old == home['items']
    copy = {**original, vill: raw[:offset] + json.dumps(items, separators=(',', ':')) + raw[end:]}
    assert roundtrip(copy) == (tasks, {**home, 'items': items})
    folder = BASE/'ManorResource/assisted'
    folder.mkdir(parents=True, exist_ok=True)
    path = folder/'preferences.json'
    if not path.exists():
        publish(path, copy)
    assert read(path) == copy
    report = dict(source=str(SOURCE), parent=SHA, sha256=digest(path), onlyChanged='village.items', delta=delta)
    index = folder/'delta.json'
    if not index.exists():
        publish(index, report)
    assert read(index) == report
    print(report, flush=True)
    return path, digest(path)


def at(land, slot):
    return next(p for p in land['points'] if p['index'] == slot)


def count(land):
    return land.get('gathered', 0)


class Review(ManorCheck):
    def view(self, label=None):
        result = json.loads(self.call('ManorObservation', 'Read'))
        if label:
            self.note(label, result)
            if label.startswith('hero-') or label.endswith('-aura') or label=='aura-restored':
                self.row_samples[label]=result['rows']
        return result

    def ui(self, name, **options):
        return self.pointer(name, owner='UIManor', timeout=9, **options)

    def slot(self, field, index, **options):
        return self.ui('', manorField=field, slot=index, **options)

    def action(self, index):
        if index in (14,19):
            return self.slot('actions', index, u=.07, v=.17)
        return self.slot('actions', index)

    def dismiss(self, index):
        if index in (1,5):
            return self.slot('dismiss',index-1,u=.05,v=.07)
        return self.slot('dismiss', index-1)

    def open_land(self):
        if not self.view()['open']:
            self.home()
            self.pointer('OpenClick', owner='UIHomeEntry', identity=406)
            self.wait(lambda: self.view()['open'], 'manor open', 15)
            time.sleep(.45)

    def leave(self):
        self.ui('LeaveClick')
        self.home()

    def release(self):
        state = self.view()
        if not state['open']:
            return
        for i in range(len(state['pages'])-1, 0, -1):
            if self.view()['pages'][i]:
                if i == 13:
                    self.action(20)
                elif i == 12:
                    self.action(14)
                else:
                    self.dismiss(i)

    def group_run(self, label, run):
        if getattr(self,'obstructed',False):
            self.cases.append(dict(label=label,ok=False,error='blocked by unreleased modal',elapsed=0))
            self.save('groups',self.cases)
            return False
        self.group = self.current_case = label
        start = time.monotonic()
        result = dict(label=label, ok=False)
        try:
            with self.video(label):
                run()
            result['ok'] = True
        except Exception:
            result['error'] = traceback.format_exc()
            print(result['error'], flush=True)
            self.media.check()
            actions = (self.output/'actions.jsonl')
            if actions.exists():
                last = json.loads(actions.read_text(encoding='utf8').splitlines()[-1])
                if 'result' not in last or not last['result']['done']:
                    raise
            self.mark('exception-'+label)
            self.picture('exception-'+label)
            try:
                self.release()
            except Exception:
                self.obstructed=True
                result['release'] = traceback.format_exc()
        finally:
            result['elapsed'] = time.monotonic()-start
            self.cases.append(result)
            self.save('groups', self.cases)
        return result['ok']

    def collect_first(self):
        self.world()
        before = self.previous[1]['manor']
        assert len(before['workers']) == config('ManorGlobal')['1']['InitWorkerNum']
        assert len(before['points']) == config('ManorGlobal')['1']['ResMax']
        self.view('initial')
        for node in range(1058004, 1058008):
            path = config('TaskGuide')[str(node)]['ActionExpression'].split('"')[1]
            self.ui(path)
            self.view('guide-'+str(node))
        task, village = self.mark('dispatched')
        first = at(village['manor'], 3)
        assert len(set(first['workers'])) == 2 and first['endTime'] > first['startTime']
        assert current(task, 62702)['status'] == 0 and count(village['manor']) == 0
        self.action(0)
        self.view('queue-before-restart')
        self.picture('queue-before-restart')
        self.dismiss(3)
        self.leave()
        self.restart()
        land = self.previous[1]['manor']
        if not count(land):
            assert at(land, 3) == first
        self.open_land()
        self.delivery(village, first)
        self.leave()

    def delivery(self, previous, point):
        start = previous['manor']
        expected = count(start)+1
        timeout = max(15, (point['endTime']-point['startTime'])/1000+20)
        def arrived():
            if count(self.progress(True)['save']['manor']) >= expected:
                return True
            time.sleep(.7)
        self.wait(arrived, 'real deadline and payment', timeout)
        self.wait(lambda: self.view()['pages'][12], 'delivery popup', 12)
        time.sleep(.65)
        self.picture('grant-'+str(expected))
        self.view('grant-visible-'+str(expected))
        task, paid = self.mark('delivered-'+str(expected))
        land = paid['manor']
        assert current(task, 62702)['status'] == (1 if expected == 1 else 2)
        assert count(land) == expected and not any(p['id']==point['id'] for p in land['points'])
        assert not any(set(p['workers']) & set(point['workers']) for p in land['points'])
        rows = [r for r in land['receipts'].values() if r.startswith(f"Delivery/{point['id']}/{point['endTime']}/")]
        assert len(rows) == 1
        item, amount = map(int, rows[0].split('/')[-2:])
        definition = config('ManorResource')[str(point['defId'])]
        index = definition['DropItemIDs'].index(item)
        assert definition['DropMins'][index] <= amount <= definition['DropMaxs'][index]
        assert balance(paid,item) - balance(previous,item) == amount
        self.action(14)
        self.wait(lambda: not self.view()['pages'][12], 'dismissed reward', 3)
        _, after = self.mark('acknowledged-'+str(expected))
        assert not after['manor']['rewards'] and count(after['manor']) == expected
        assert balance(after,item) == balance(paid,item)

    def claim_end(self):
        self.release()
        if self.view()['open']:
            self.leave()
        self.home()
        tasks, before = self.mark('pending-62702')
        assert current(tasks, 62702)['status']==1 and 62702 not in before['receipts']
        self.visible_task(62702)
        press(self, 'ReceiveClick', 62702)
        ready(self, 'reward', lambda v:v['popup'])
        time.sleep(1.35)
        self.picture('reward-62702')
        self.pointer('CloseClick', owner='UIChapterReward', u=.06, v=.12)
        ready(self, 'dismissed', lambda v:not v['popup'])
        time.sleep(.65)
        if page(self)['chapter']:
            self.pointer('BackClick',owner='UIChapterTask')
        self.home()
        tasks, end = self.mark('terminal-27')
        assert current(tasks,62702)['status']==2 and balance(end,81001)-balance(before,81001)==3
        assert not self.progress()['tracked']
        self.restart()
        assert not self.progress()['tracked'] and count(self.previous[1]['manor'])==1

    def manual(self):
        self.open_land()
        _, v = self.mark('second-open')
        land = v['manor']
        target = at(land, 0)
        worker = max(land['workers'], key=lambda r:r['power'])['id']
        self.slot('locations', 0)
        self.ui('DefendClick')
        assert self.view('default-worker')['selection'] == [worker]
        self.pointer('ChooseClick', owner='UIManorWorker', identity=worker, timeout=9)
        assert self.view('default-cleared')['selection'] == []
        time.sleep(.55)
        self.ui('DispatchClick')
        assert self.view('empty-rejected')['notice']
        for selected in ([worker], [], [worker]):
            self.pointer('ChooseClick', owner='UIManorWorker', identity=worker, timeout=9)
            assert self.view('manual-toggle')['selection'] == selected
        _, check = self.mark('preview-only')
        assert check['manor']['receipts']==land['receipts']
        self.ui('DispatchClick')
        _, sent = self.mark('manual')
        assert at(sent['manor'], 0)['workers']==[worker]
        self.action(0)
        self.slot('recalls', 0)
        self.action(15)
        _, cancel = self.mark('cancel-recall')
        assert at(cancel['manor'],0)==at(sent['manor'],0)
        self.slot('recalls', 0)
        self.action(4)
        self.dismiss(3)
        _, recalled = self.mark('recalled')
        available = at(recalled['manor'],0)
        assert not available['workers'] and not available['endTime'] and available['id']==target['id']
        assert count(recalled['manor'])==count(land) and available['position'] < target['position']

    def repeat(self):
        self.open_land()
        self.slot('locations', 1)
        self.ui('DefendClick')
        self.ui('QuickClick')
        self.ui('DispatchClick')
        _, sent = self.mark('repeat')
        point = at(sent['manor'], 1)
        assert point['endTime'] and point['workers']
        self.view('repeat-travel')
        self.delivery(sent,point)

    def roster(self):
        self.open_land()
        _, before = self.mark('inspect-workers')
        worker = max(before['manor']['workers'], key=lambda r:r['power'])['id']
        self.action(3)
        self.view('roster-visible')
        self.picture('roster')
        self.pointer('ChooseClick', owner='UIManorWorker', identity=worker, timeout=9)
        time.sleep(.4)
        self.view('worker-visible')
        self.picture('worker')
        self.action(13)
        assert self.view('training-rejected')['notice']
        self.dismiss(11)
        self.action(12)
        assert self.view('population-confirm')['pages'][13]
        self.action(21)
        assert self.view('population-rejected')['notice']
        time.sleep(.48)
        assert self.view('purchase-still-shown')['notice']
        self.action(20)
        self.dismiss(10)
        self.action(0)
        self.action(10)
        self.view('fatigue-visible')
        self.picture('fatigue')
        time.sleep(.8)
        self.action(11)
        assert self.view('fatigue-rejected')['notice']
        self.dismiss(9)
        self.dismiss(3)
        _, end = self.mark('worker-rejections')
        assert all(before['manor'][k]==end['manor'][k] for k in ('receipts','workers','population','fatigue'))

    def refresh_land(self):
        self.open_land()
        _, before = self.mark('before-refresh')
        for action in (5,6,6):
            self.action(1)
            self.action(action)
            _, after = self.mark('refresh-'+str(action))
            left, right = before['manor'], after['manor']
            if action==5:
                assert right['freeAt']>left['freeAt'] and balance(after,83028)==balance(before,83028)
            elif balance(before,83028):
                assert right['refreshCount']==left['refreshCount']+1 and balance(after,83028)==0
            else:
                assert left['receipts']==right['receipts'] and left['points']==right['points']
                self.dismiss(5)
                break
            assert {p['id'] for p in left['points']}.isdisjoint(p['id'] for p in right['points'])
            before=after

    def growth(self):
        self.open_land()
        self.action(2)
        self.action(9)
        self.picture('level-details')
        time.sleep(.5)
        self.dismiss(7)
        _, before = self.mark('level-one')
        self.action(8)
        time.sleep(.55)
        _, after = self.mark('level-two')
        assert after['manor']['level']==2
        assert balance(before,83031)-balance(after,83031)==50 and balance(before,70001)-balance(after,70001)==1000
        self.action(8)
        _, rejected = self.mark('level-rejected')
        assert after['manor']['receipts']==rejected['manor']['receipts']
        assert all(balance(after,i)==balance(rejected,i) for i in (70001,83031))
        self.dismiss(6)

    def blessing(self):
        self.open_land()
        self.ui('AuraClick')
        time.sleep(.9)
        self.action(18)
        time.sleep(.42)
        self.view('materials')
        self.action(19)
        time.sleep(.55)
        before = self.view('hero-before')['hero']
        _, previous = self.mark('before-blessing')
        for level in (1,2,3):
            self.ui('BlessClick')
            view = self.view('hero-at-'+str(level))
            time.sleep(1.2)
            _, end = self.mark('bless-'+str(level))
            assert end['manor']['auraLevel']==min(level,2)
            assert view['conditions']['63302']==min(level,2)
            assert view['conditions']['62702']==1 and view['conditions']['62809']==0
            if level==3:
                assert view['notice'] and previous['manor']['receipts']==end['manor']['receipts']
                assert all(balance(previous,i)==balance(end,i) for i in (70001,83038))
                self.picture('insufficient')
                break
            row=config('ManorAura')[str(level)]
            for key,amount in zip(row['NeedItemIDs'],row['NeedAmounts']):
                assert balance(previous,key)-balance(end,key)==amount
            for key,value in zip(config('ManorGlobal')['1']['AuraAttrs'],row['Totals']):
                assert view['hero']['modifiers'].get(str(key),0)-before['modifiers'].get(str(key),0)==value
            assert view['hero']['health']>before['health']
            self.enhanced = view['hero']
            previous=end
        self.dismiss(8)

    def layouts(self):
        self.open_land()
        with self.video('dimensions',True):
            failed = {}
            try:
                for height,safe in [(1920,False),(2160,False),(2340,False),(2400,False),(2400,True)]:
                    name = 'size-'+str(height)+('-safe' if safe else '')
                    try:
                        self.call('MiniwowHomeProbe','SetResolution',1080,height)
                        time.sleep(.6)
                        self.note(name+'-insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                        time.sleep(.35)
                        view=self.view(name)
                        self.picture(name)
                        assert (view['width'],view['height'])==(1080,height)
                        if height in (1920,2160,2340,2400):
                            self.ui('AuraClick')
                            time.sleep(.55)
                            self.view(name+'-aura')
                            self.picture(name+'-aura')
                            time.sleep(1.1)
                            self.dismiss(8)
                    except Exception:
                        failed[name]=traceback.format_exc()
                        self.media.check()
                        self.release()
                assert not failed, failed
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.65)

    def recovered(self):
        self.release()
        if self.view()['open']:
            self.leave()
        self.restart()
        state = self.inspect('terminal-restart')
        assert not state['tracked'] and state['input'] and not state['guideKeys'] and not state['masks']
        self.open_land()
        view=self.view('restored-effects')
        if hasattr(self,'enhanced'):
            assert self.enhanced==view['hero']
            self.ui('AuraClick')
            time.sleep(.85)
            self.view('aura-restored')
            self.dismiss(8)
        self.leave()
        self.mark('returned-home')

    def offline(self):
        self.open_land()
        self.delivery(self.inflight, at(self.inflight['manor'],1))
        assert count(self.previous[1]['manor'])==2

    def receipts(self):
        _, final=self.mark('receipt-ownership')
        old=self.inflight['manor']['receipts']
        for k,v in final['manor']['receipts'].items():
            if k in old:
                assert old[k]==v
            elif not v.startswith('Delivery/'):
                parts=v.split('/')
                assert bool(parts[2])==(parts[0] in ('Dispatch','Recall')),v

    def representative(self):
        self.cases=[]
        self.arguments.deadline=float('inf')
        self.inflight=roundtrip(read(self.arguments.source))[1]
        self.enter(self.arguments.source)
        self.row_samples={}
        for label,run in [('aura',self.blessing),('roster',self.roster),
                          ('layouts',self.layouts),('recovered',self.recovered)]:
            self.group_run(label,run)
        self.receipts()
        self.save('attribute-rows',self.row_samples)
        assert len(self.cases)==4 and all(r['ok'] for r in self.cases)
        assert len(self.row_samples)==10
        for label,rows in self.row_samples.items():
            assert len(rows)==10,label
            for row in rows:
                title,value=row['title'],row['value']
                assert abs(title['y']-value['y'])<.01 and title['right']<value['left'],(label,row)
                assert title['text'] and value['text'] and title['lines']==value['lines']==1,(label,row)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--execute', metavar='LABELNew')
    parser.add_argument('--round', choices=['4'])
    args=parser.parse_args()
    history()
    assert config('TaskChapter')['26']['NextChapterID']==27 and config('TaskChapter')['27']['TaskIDs']==ORDER
    if args.execute:
        assert args.round
        name='Manor-R'+args.round
        assert not (BASE/'Continuous'/name).exists()
        assert args.round=='4'
        parent=BASE/'Continuous/Manor-R3/20261216-150528-23ec8929'
        restoration=read(parent/'restoration.json')
        assert restoration['exactNamespace'] and restoration['exactTyped'] and not restoration['backupActive']
        path=parent/'checkpoints/00009.json'
        sha='c7c7a3a07ee82e3eb4510bdc01e71b515b4967f8c77e1a88aa92c9e2ab0806f4'
        previous=read(parent/'source.json')['sha256']
        assert previous=='ddea88be016d82d01a20c1b725b25b88f0df1ebb65a5b7cc90fdd647c1aa7c18'
        for number,record in enumerate((parent/'transactions.jsonl').read_text().splitlines()[:9],1):
            row=json.loads(record)
            assert row['parent']==previous
            previous=digest(parent/f'checkpoints/{number:05d}.json')
            assert row['sha256']==previous
        assert previous==sha
        execute(Review,name,args.execute,path,sha)
