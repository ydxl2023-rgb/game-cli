"""Historical MW-036/078, never counted as natural. No transaction or paid-rights API.

Original UIMainActivitiesCom.OpenActivity requests OpenSystem.FirstRecharge through
TaskProxy.RequestOpenSystem before showing Activity/FirstChargePage. Miniwow requires
FirstRechargeSystem.Observe to check this exact manual widget after WaitForEndOfFrame,
UIFirstRecharge.IsPresented (actor, icons and track 5 at frame 12/24), and unlock.
OnClose cancels observation. Automatic display only records firstRechargePopupDay.

Run from Miniwow: python -X utf8 -B tools/continuous-01-14/product/first.py
Append --observer productANew --execute only under the sole operator's run ledger.
One attempt per intent, no retry on unknown result. T1 pointer deadline 360 s.
Review actions.jsonl, transactions.jsonl, wrong-page, fifth-row, cancellation,
offer states and sealed MP4 in Library/GameCLI/Continuous/first-history.
A late closure is a gap, never evidence of cancellation before presentation.
"""
import argparse
from pathlib import Path
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verified_session import Session, digest, execute, read, verify
from history import MIGRATED, POST_HASH
from late import balance, config, current, open_tasks, page, verify_prefix

TASK = 61201
GUIDE = 'Main/MainPage/ActivityButtonListCom/Activities/0'
OFFER = 'UIFirstRecharge'
CHAPTER = [61195, 61197, 61198, 61100, TASK]


def check():
    verify('T3')
    assert digest(MIGRATED) == POST_HASH
    tasks, home = verify_prefix(read(MIGRATED))
    assert tasks['chapterId'] == 11 and config('TaskChapter')['11']['TaskIDs'] == CHAPTER
    assert all(current(tasks, i)['status'] == 0 and i not in home['receipts'] for i in CHAPTER)
    assert current(tasks, TASK)['progress'] == 0 and home['firstRechargePopupDay'] == 15
    row, settings = config('Task')[str(TASK)], config('FirstRechargeSetting')['1']
    assert row['GuideID'] == 1055005 and row['Param1'] == settings['OpenSystem'] == 4
    assert row['FinishValue'] == 1 and settings['EntryID'] == 104
    assert row['Rewards'] == [{'Id':70001, 'Num':10}]
    print('historical', POST_HASH, 'five active', flush=True)


class First(Session):
    def status(self, label, expected):
        tasks, home = self.mark(label)
        task = current(tasks, TASK)
        assert tasks['chapterId'] == 11 and task['status'] == expected
        assert task['progress'] == int(expected != 0)
        assert home['receipts'].count(TASK) == int(expected == 2)
        assert home['firstRechargePopupDay'] == self.initial['firstRechargePopupDay']
        assert home['recruit']['heroes'] == self.initial['recruit']['heroes']
        assert balance(home, 70001) == balance(self.initial, 70001) + 10*int(expected == 2)
        assert sorted(home['receipts']) == sorted(self.initial['receipts'] + ([TASK] if expected == 2 else []))
        return home

    def wrong(self):
        # 102/105 require 61420/61422. The roster is unlocked in this actual archive.
        with self.segment('wrong-page'):
            self.pointer('OpenClick', owner='UIHomeEntry', identity=402)
            self.wait(lambda:self.shown('UIHero') and self.ready('Filter0Click'), 'actual roster', 25)
            state = self.note('wrong-page', self.progress())
            assert current(state, TASK)['status'] == 'Active' and not self.shown(OFFER)
            self.status('wrong-open', 0)
            self.pointer('CloseClick', owner='UIHero')
            self.home()
            self.status('wrong-closed', 0)

    def fifth(self):
        start = open_tasks(self)
        rows = start['rows']
        assert len(rows) == 5 and rows[4]['id'] == TASK and rows[4]['jump']
        clip = next(a['rect'] for a in start['areas'] if a['name'] == 'Tasks')
        assert rows[4]['rect'][1] < clip[1]-1
        event = self.note('fifth-row', self.pointer('JumpClick', task=TASK, timeout=25, scroll=True))
        assert event.get('wheelCount', 0) > 0
        assert event['row'][0] >= event['clip'][0]-1 and event['row'][1] <= event['clip'][1]+1
        self.wait(lambda: not page(self)['chapter'], 'leave real chapter page', 15)
        self.note('guide-1055005', self.wait(lambda:s if GUIDE in (s:=self.progress())['guideKeys']
                                               else None, 'activity finger', 20))

    def dismiss(self):
        return self.pointer('CloseClick', owner=OFFER, top=OFFER, u=.04, v=.04, timeout=12, scroll=False)

    def cancel(self):
        with self.segment('guided-fifth-cancel'):
            self.fifth()
            # No blocking reads between these T1 dispatches. Both must report real hit stamps.
            opened = self.pointer(GUIDE, owner='UIHomeEntry', identity=104)
            closed = self.dismiss()
            def stamp(action):
                click, = [event for event in action['events'] if event['phase'] == 'click' and event['accepted']]
                return click['stamp']
            elapsed = (stamp(closed)-stamp(opened))/10_000_000
            self.home()
            state = self.progress()
            task = current(state, TASK)
            assert task['status'] in ('Active', 'Completed') and not self.shown(OFFER)
            pending = task['status'] == 'Completed'
            self.note('cancellation', dict(elapsed=elapsed, opened=opened, closed=closed,
                       task=task, requiresFrameReview=True, earlyCandidate=0 < elapsed < .5 and not pending))
            self.status('after-close', int(pending))
            return pending

    def present(self, label, status):
        with self.segment(label):
            self.pointer('OpenClick', owner='UIHomeEntry', identity=104)
            def visible():
                s = self.progress()
                if s['top'] == OFFER and any(b['name'] == 'ChargeClick' for b in s['buttons']):
                    if current(s, TASK)['status'] == ('Completed' if status == 1 else 'Claimed'):
                        return s
            self.note('offer-visible', self.wait(visible, 'offer controls and task state', 35))
            # A completed task cannot serve as an entrance clock for a later view.
            time.sleep(1)
            self.note('offer-review', self.observe())
            self.status(label+'-visible', status)
            self.dismiss()
            self.home()
            self.status(label+'-closed', status)

    def representative(self):
        self.save('first-route', dict(historical=True, sha256=digest(Path(__file__))))
        self.initial = verify_prefix(read(MIGRATED))[1]
        self.enter(MIGRATED)
        self.home()
        self.status('active', 0)
        self.wrong()
        pending = self.cancel()
        if not pending:
            self.present('manual-after-cancel', 1)
        self.present('reopened-pending', 1)
        self.restart_check('pending-first')
        self.status('pending-restored', 1)
        self.claim(TASK)
        self.status('paid-once', 2)
        self.present('reopened-claimed', 2)
        self.restart_check('claimed-first')
        self.status('claimed-restored', 2)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--observer', default='productANew')
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__:
        parser.error('Assertions required')
    check()
    if args.execute:
        execute(First, 'first-history', args.observer, MIGRATED, POST_HASH)
