"""Run one bounded set of real GUI actions inside the nominated save sandbox."""
import argparse
import json
from pathlib import Path
import sys
import time
import uuid

from proof import audit, get, rules, table
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from window_run import Run, work

CALL = 'UIRecruitCall'
ARENA = 'UIArena'
FORGE = 'UIBlacksmith'
CONFIRM = 'UIBlacksmithConfirm'


class Player(Run):
    def click(self, owner, name, identity=0, timeout=20, settle=.46, **opts):
        self.inspect()
        key = uuid.uuid4().hex
        request = dict(recorderPid=self.recorder.process.pid, id=key, name=name, owner=owner,
                       identity=identity, timeout=timeout, click=True, **opts)
        self.save('request-' + key, request)
        reply = json.loads(self.call('OrderPointer', 'Begin', json.dumps(request, separators=(',', ':'))))
        stop = time.monotonic() + timeout + 5
        while not reply['done']:
            if time.monotonic() > stop:
                self.call('OrderPointer', 'Cancel', key)
                raise TimeoutError(name)
            time.sleep(.18)
            reply = json.loads(self.call('OrderPointer', 'Poll', key))
        self.save('click-' + key, reply)
        print(name, reply['reason'], reply.get('hero', ''), flush=True)
        if not reply['accepted']:
            raise RuntimeError((name, reply['reason'], reply.get('top')))
        time.sleep(settle)

    def visible(self, owner, name=None):
        return any(b['owner'] == owner and (not name or b['name'] == name)
                   for b in self.inspect()['controls'] if b['enabled'])

    def jump(self, name):
        if not self.visible('UIChapterTaskRow'):
            self.click('UIHome', 'TaskChapterPlate')
        self.click('UIChapterTaskRow', 'JumpClick', rules[name])

    def note(self, label, value):
        self.save(label, value)
        print(label, value, flush=True)

    def draw(self, index, options):
        if not self.visible(CALL):
            self.jump('call')
            self.wait(lambda: self.visible(CALL, 'DrawClick') or self.visible(CALL, 'AgainClick'), 'call page', 60)
            time.sleep(1.2)
        r = self.ledger(index + '-pool')[1]['recruit']
        assert not r['pendingCall']
        if options.multiplier and options.multiplier != r['callMultiplier']:
            assert not r['callDrawn']
            self.click(CALL, 'MultipleClick')
        before = self.ledger(index + '-before')
        r = before[1]['recruit']
        assert not options.multiplier or options.multiplier == r['callMultiplier']
        if options.action == 'call-cancel':
            self.click(CALL, 'CloseClick')
            self.note(index, audit(before, self.ledger(index + '-closed'), 'call', 0))
            return
        self.click(CALL, 'AgainClick' if r['callDrawn'] else 'DrawClick')
        paid = self.ledger(index + '-paid')
        self.note(index + '-receipt', audit(before, paid, 'call'))
        assert paid[1]['recruit']['pendingCall']
        if options.pending:
            return
        self.ack_call(index)
        after = self.ledger(index + '-ack')
        assert not after[1]['recruit']['pendingCall']
        self.note(index + '-ack-proof', audit(before, after, 'call'))

    def ack_call(self, index):
        def reveal():
            controls = self.inspect()['controls']
            for owner, name in (('UIHeroReward', 'CloseClick'), (CALL, 'ResultCloseClick')):
                if any(b['owner'] == owner and b['name'] == name and b['enabled'] for b in controls):
                    return owner
        if self.wait(reveal, 'draw result', 55) == 'UIHeroReward':
            self.snap(index + '-reward')
            self.click('UIHeroReward', 'CloseClick')
        self.click(CALL, 'ResultCloseClick', timeout=45)
        time.sleep(1.3)
        popup = [b['name'] for b in self.inspect()['controls']
                 if b['owner'] == CALL and b['name'].startswith('PopupCloseClick') and b['enabled']]
        if len(popup) == 1:
            self.click(CALL, popup[0])

    def arena(self, index, options):
        before = self.ledger(index + '-before')
        assert not before[1]['arena']['pending']
        if options.action == 'arena-guide':
            self.jump('arena')
            key = table('Task')[str(rules['arena'])]['GuideID']
            visited = set()
            while key > 0:
                assert key not in visited
                visited.add(key)
                guide = table('TaskGuide')[str(key)]
                action = guide['ActionExpression']
                assert action.startswith('GuideFinger("')
                self.click('', action.split('"')[1])
                key = guide['NextID']
        else:
            if not self.visible(ARENA, 'Challenge'):
                self.click('UIHomeEntry', 'OpenClick', 404)
                self.click(ARENA, 'Enter')
            if options.action == 'arena-replay':
                self.click(ARENA, 'History')
                self.click('UIArenaRecord', 'Play', latest=True)
            else:
                self.click(ARENA, 'Challenge')
                self.click(ARENA, 'challengeBtn', offer=options.offer)
                self.snap(index + '-draft')
                self.note(index + '-prepare', audit(before, self.ledger(index + '-prepare'), 'arena', 0))
                if options.action == 'arena-cancel':
                    self.click(ARENA, 'AttackExit')
                    self.note(index, audit(before, self.ledger(index + '-cancel'), 'arena', 0))
                    return
                if options.hero:
                    hero = str(options.hero)
                    growth = before[1]['growth'][hero]
                    if options.level is not None:
                        assert growth['level'] == options.level, growth
                    trade = table('BlacksmithHero')[hero]['Trade']
                    self.click(ARENA, 'AttackClear')
                    self.click(ARENA, 'TradeSelectButton' + str(trade + 1))
                    self.snap(index + '-profession')
                    self.click('UIArenaHero', 'Choose', options.hero)
                    self.snap(index + '-picked')
                    if options.toggle:
                        time.sleep(1.1)
                        self.click('UIArenaHero', 'Choose', options.hero)
                        self.snap(index + '-unpicked')
                        time.sleep(1.1)
                        self.click('UIArenaHero', 'Choose', options.hero)
                        time.sleep(1.1)
                        self.snap(index + '-repicked')
                        self.note(index + '-toggle', audit(before, self.ledger(index + '-toggle'), 'arena', 0))
                    self.note(index + '-selection', dict(hero=options.hero, trade=trade, growth=growth))
                elif options.team:
                    self.click(ARENA, 'AttackClear')
                    for slot in options.team:
                        self.click('UIArenaHero', 'Choose', roster=slot)
                self.click(ARENA, 'AttackConfirm')
        replay = options.action == 'arena-replay'
        settled = self.ledger(index + '-submitted')
        self.note(index + '-receipt', audit(before, settled, 'arena', int(not replay)))
        if options.hero:
            assert settled[1]['arena']['attack'] == [options.hero], settled[1]['arena']['attack']
        if not replay:
            assert settled[1]['arena']['pending'] == settled[1]['arena']['participation']
        if options.pending:
            return
        self.finish_arena(index)
        after = self.ledger(index + '-ack')
        assert not after[1]['arena']['pending']
        self.note(index + '-ack-proof', audit(before, after, 'arena', int(not replay)))

    def finish_arena(self, index):
        self.wait(lambda: self.visible(ARENA, 'Skip') or self.visible(ARENA, 'ResultExit'), 'playback', 45)
        time.sleep(2)
        if self.visible(ARENA, 'Skip') and not self.visible(ARENA, 'ResultExit'):
            self.click(ARENA, 'Skip')
        self.wait(lambda: self.visible(ARENA, 'ResultExit'), 'result', 115)
        self.snap(index + '-outcome')
        self.click(ARENA, 'ResultExit')
        time.sleep(.65)
        if self.visible(ARENA, 'HistoryExit'):
            self.click(ARENA, 'HistoryExit')

    def forge(self, index, options):
        if not self.visible(FORGE):
            self.jump('forge')
            self.wait(lambda: self.visible(FORGE, 'RecipesClick'), 'forge page', 60)
        if index == '01':
            self.click(FORGE, 'TierFilter')
            self.click(FORGE, 'TierChoice' + str(table('BlacksmithRecipe')[str(options.recipe)]['Tier']))
        self.click('UIBlacksmithEntry', 'SelectClick', options.recipe)
        self.snap(index + '-confirm')
        before = self.ledger(index + '-before')
        cancel = options.action == 'forge-cancel'
        self.click(CONFIRM, 'CancelClick' if cancel else 'ConfirmClick')
        time.sleep(2)
        after = self.ledger(index + '-after')
        self.note(index + '-receipt', audit(before, after, 'forge', int(not cancel)))
        if not cancel:
            self.snap(index + '-piece')
            self.click(FORGE, 'DetailClose',u=.15,v=.06)

    def play(self, options):
        with self.record() as self.recorder:
            self.call('System.Reflection.Assembly', 'LoadFrom', str(work / 'OrderPointer.dll'))
            try:
                initial = self.ledger('start')
                self.note('initial', {name: get(initial, name) for name in rules})
                for number in range(1, options.count + 1):
                    index = f'{number:02}'
                    if options.action == 'call-ack':
                        self.ack_call(index)
                    elif options.action == 'arena-ack':
                        self.finish_arena(index)
                    elif options.action.startswith('call'):
                        self.draw(index, options)
                    elif options.action.startswith('arena'):
                        self.arena(index, options)
                    else:
                        self.forge(index, options)
                if options.close:
                    owner, button = {'call': (CALL, 'CloseClick'), 'arena': (ARENA, 'RankExit'),
                                     'forge': (FORGE, 'CloseClick')}[options.action.split('-')[0]]
                    self.click(owner, button)
            finally:
                self.snap('end')
                self.ledger('end')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('mode')
    parser.add_argument('action', choices=['call', 'call-cancel', 'call-ack', 'arena', 'arena-guide',
                        'arena-cancel', 'arena-replay', 'arena-ack', 'forge', 'forge-cancel'])
    parser.add_argument('--count', type=int, choices=range(1, 5), default=1)
    parser.add_argument('--offer', type=int, choices=range(5), default=4)
    parser.add_argument('--team', type=int, nargs='+', help='zero-based roster positions')
    parser.add_argument('--hero', type=int, help='filter by profession and select this exact owned hero')
    parser.add_argument('--level', type=int, help='require the selected hero to be at this level')
    parser.add_argument('--multiplier', type=int, choices=[1, table('RecruitCallSetting')['1']['Multiple']])
    parser.add_argument('--recipe', type=int, default=110001)
    parser.add_argument('--toggle', action='store_true')
    parser.add_argument('--pending', action='store_true')
    parser.add_argument('--close', action='store_true')
    options = parser.parse_args()
    if options.count > 1:
        assert options.action in rules
    if options.team:
        assert options.action == 'arena' and 0 < len(set(options.team)) == len(options.team) <= 5 and min(options.team) >= 0
    if options.hero is not None or options.level is not None:
        assert options.action == 'arena' and options.hero and not options.team
    if options.pending:
        assert not options.close and options.count == 1 and options.action in ('arena', 'arena-guide', 'call')
    Player(options.mode).play(options)

