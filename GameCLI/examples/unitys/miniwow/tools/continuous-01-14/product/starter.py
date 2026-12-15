"""Isolated historical starter draw. Default mode only verifies local inputs."""
import argparse
from collections import Counter
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from preflight_chain import BASE, LEGACY, ROOT, digest, execute, read
from verified_session import Session, verify
from late import roundtrip, config
from media import publish

SOURCE = BASE/'RecruitStarterFix/acceptance/current-native-derived-input-135844.json'
SHA = '10f409aefde2df54f94918a77538315bac224f043cc507e42caf4007076746fe'
NATIVE = '65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1'
CALL, REWARD = 'UIRecruitCall', 'UIHeroReward'


RUN = BASE/'Continuous/starter/20261215-054118-08ea5025'
RESUME = RUN/'checkpoints/00005.json'
RESUME_SHA = '24ba2adc7ef07ad48ac38b1c1eeba134ca905f23400be412298e08607ec9dd07'


def dispatch(before, after):
    old, new = before['explore'], after['explore']
    for state in (old, new):
        assert state['currentAreaId'] == 1
        assert all(d['areaId'] == 1 for d in state['dispatches'].values())
        assert len(state['eventReceipts']) == len(set(state['eventReceipts']))
    assert set(old['eventReceipts']) <= set(new['eventReceipts'])
    added = sorted(set(new['eventReceipts'])-set(old['eventReceipts']))
    actors = {d['dispatchId']:d for state in (old,new) for d in state['dispatches'].values()}
    for receipt in added:
        key, seq = receipt.split(':')
        assert 0 < int(seq) <= actors[key]['sequence']
    changes = {k:new['counts'].get(k,0)-old['counts'].get(k,0) for k in set(old['counts'])|set(new['counts'])}
    assert all(v >= 0 for v in changes.values()) and sum(changes.values()) == len(added)
    expected = Counter()
    for kind, n in changes.items():
        rewards = {(r['RewardItemID'], r['RewardAmount']) for r in config('ExploreDispatchEvent').values()
                   if r['AreaID'] == 1 and str(r['EventType']) == kind}
        (item, amount), = rewards
        if item and n:
            expected[str(item)] += n*amount
    delta = {k:after['items'].get(k,0)-before['items'].get(k,0) for k in set(before['items'])|set(after['items'])}
    assert {k:v for k,v in delta.items() if v} == dict(expected), (delta,expected)
    return dict(added=added, counts=changes, inventory=dict(expected))


def continuation():
    rows = [json.loads(line) for line in (RUN/'transactions.jsonl').read_text(encoding='utf8').splitlines()]
    assert [r['label'] for r in rows] == ['loaded','before','settled','presented','interrupted']
    parent = SHA
    states = []
    for i,row in enumerate(rows,1):
        path = RUN/f'checkpoints/{i:05}.json'
        assert Path(row['path']) == path and row['parent'] == parent
        parent = digest(path)
        assert row['sha256'] == parent
        states.append(roundtrip(read(path))[1])
    assert parent == RESUME_SHA and rows[3]['sha256'] == parent
    original(states[1])
    paid(states[1],states[2])
    assert states[2]['recruit'] == states[3]['recruit'] == states[4]['recruit']
    report = dispatch(states[2],states[3])
    assert report['inventory'] == {'77011':1,'76001':1}
    return report


def original(home):
    r = home['recruit']
    assert home['heroId'] == 125 and set(r['heroes']) == {129, 133, 139, 143}
    assert r['regularCount'] == len(set(r['callReceipts'])) == 3
    assert not r['pendingCall'] and not r['pendingRewards'] and 60219 in r['completed']
    assert home['items']['81001'] == 5


def claimed(tasks):
    assert tasks['chapterId'] == 5
    return Counter(t['id'] for t in tasks['tasks'] if t['status'] == 2)


def check_source():
    provenance = read(ROOT/'tools/recruit-starter-fix/acceptance/INPUT-PROVENANCE.json')
    assert digest(ROOT/provenance['source']['path']) == provenance['source']['sha256'] == NATIVE
    assert ROOT/provenance['derivedTyped']['path'] == SOURCE
    assert digest(SOURCE) == provenance['derivedTyped']['sha256'] == SHA
    tasks, home = roundtrip(read(SOURCE))
    assert claimed(tasks) == Counter(home['receipts'] + [60001, 60002, 60003, 60004])
    assert len(home['receipts']) == len(set(home['receipts'])) == 30
    original(home)


def observer(label):
    assert label.isalnum()
    return read(LEGACY/'cache'/(label+'-route')/'review.json')


def paid(before, home):
    old, r = before['recruit'], home['recruit']
    token = r['pendingCallReceipt']
    assert token and token not in old['callReceipts']
    assert Counter(r['callReceipts']) == Counter(old['callReceipts']+[token])
    assert r['regularCount'] == 4 and r['pendingCallRuleVersion'] == 2
    assert r['pendingCall'] == 127 and r['pendingCallNewHero'] and r['pendingCallFragments'] == 0
    assert Counter(r['heroes']) == Counter(old['heroes']+[127])
    assert home['items'] == {**before['items'], '81001': 4}
    reward, = r['pendingRewards']
    assert reward['heroId'] == 127 and reward['newHero'] and reward['callReceipt'] == token
    assert not reward['taskId'] and not reward['itemId'] and not reward['fragments']
    return token


class Starter(Session):
    def mark(self, name):
        # The late-chapter checkpoint requires 41 claims. Pin this historical case to its own exact ledger.
        raw = json.loads(self.call('MiniwowChapterProbe', 'CapturePreferences'))
        tasks, home = roundtrip(raw)
        self.serial += 1
        path = self.checkpoints/f'{self.serial:05}.json'
        publish(path, raw)
        assert read(path) == raw
        previous = self.previous[1]
        balances = {k: home['items'].get(k, 0)-previous['items'].get(k, 0)
                    for k in set(home['items']) | set(previous['items'])}
        record = dict(path=str(path), label=name, parent=self.parent, sha256=digest(path),
                      chapter=tasks['chapterId'], claimed=list(claimed(tasks).elements()),
                      receipts=home['receipts'], source=str(RESUME), observer=digest(self.arguments.observer),
                      newReceipts=list((Counter(home['receipts'])-Counter(previous['receipts'])).elements()),
                      balances={k:v for k,v in balances.items() if v}, historical=True)
        self.journal('transactions', **record)
        self.note('checkpoint', record)
        self.journal('dispatch', label=name, **dispatch(previous, home))
        self.parent, self.previous = record['sha256'], (tasks, home)
        first, initial = roundtrip(read(SOURCE))
        assert claimed(tasks) == claimed(first) and Counter(home['receipts']) == Counter(initial['receipts'])
        return tasks, home

    def page(self, owner):
        page, = self.note('page-'+owner, self.heroes.call('Page', owner))['pages']
        assert page['active']
        return page['bindings']

    def overlay(self):
        self.pointer('CloseClick', owner=REWARD, click=False, timeout=55)
        reward, call = self.page(REWARD), self.page(CALL)
        assert reward['NewHeroVisible'] and not reward['FragmentsVisible']
        assert reward['HeroName'] == call['ResultName'] == '铁壁格伦'
        assert not call['ResultVisible'] and not self.heroes.ready(CALL, 'ResultCloseClick')

    def representative(self):
        self.group = 'starter'
        self.note('driver', dict(sha256=digest(Path(__file__)), historical=True))
        self.note('prior-dispatch-00003-00004', continuation())
        self.login()
        assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
        self.call('MiniwowPrebattleProbe','RestoreUser',str(RESUME.resolve()))
        assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences')) == read(RESUME)
        self.call('MiniwowSessionProbe','ClickStart')
        self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
        self.load_observer()
        settled = self.previous[1]
        with self.video('starter/resume-127'):
            self.overlay()
            _, current = self.mark('presented')
            assert current['recruit'] == settled['recruit']
        self.login()
        self.full_restart()
        self.load_observer()
        with self.video('starter/restart-127'):
            self.overlay()
            _, restored = self.mark('restored')
            assert restored['recruit'] == settled['recruit']
            self.pointer('CloseClick', owner=REWARD)
            self.pointer('ResultCloseClick', owner=CALL, click=False)
            assert not self.heroes.call('Page', REWARD)['pages']
            call = self.page(CALL)
            assert call['ResultVisible'] and call['ResultName'] == '铁壁格伦'
            _, result = self.mark('overlay-closed')
            assert result['recruit'] == {**restored['recruit'], 'pendingRewards': []}
            self.pointer('ResultCloseClick', owner=CALL)
            self.pointer('DrawClick', owner=CALL, click=False)
            assert not self.page(CALL)['ResultVisible'] and not self.heroes.call('Page', REWARD)['pages']
            self.pointer('CloseClick', owner=CALL)
            self.home()
            _, final = self.mark('closed')
            r = final['recruit']
            assert not r['pendingCall'] and not r['pendingCallReceipt'] and not r['pendingRewards']
            for key in ('heroes','regularCount','callReceipts'):
                assert r[key] == settled['recruit'][key]


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--observer', required=True)
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError('Assertions required')
    baseline = observer(verify('T3'))
    check_source()
    print(continuation(), flush=True)
    candidate = observer(args.observer)
    assert Counter(candidate['sources'].values()) == Counter(baseline['sources'].values())
    assert digest(Path(candidate['dll'])) == candidate['sha256']
    print('Verified historical input and T2 observer sources', flush=True)
    if args.execute:
        execute(Starter, 'starter', args.observer, RESUME, RESUME_SHA)
