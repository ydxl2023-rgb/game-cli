"""Run the protected MW-042 locked path. The shared preflight owns all backup and cleanup steps."""
import json
from pathlib import Path
import sys
import time
import traceback

HERE = Path(__file__).resolve().parent
BASE = HERE.parent / 'continuous-01-14'
sys.path.insert(0, str(BASE))
from preflight_chain import execute, LEGACY, ROOT, digest, read, Timed
from continuous import Continuous
import prepare_route


def build(label, arena_rows=False):
    prepare_route.build(label)
    stage = LEGACY / 'cache' / (label + '-sources')
    sources = [BASE / 'MiniwowPointerProbe.cs', BASE / 'MiniwowProgressProbe.cs', HERE / 'ArenaObservation.cs']
    for source in sources:
        (stage / source.name).write_bytes(source.read_bytes())
    if arena_rows:
        # Only the staged observer is extended. Exact UI rows still pass the shared raycast gate.
        probe = stage / 'MiniwowPointerProbe.cs'
        code = probe.read_text(encoding='utf-8-sig')
        anchor = '        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
        assert code.count(anchor) == 1
        probe.write_text(code.replace(anchor, '''        string field = request.Value<string>("arenaField");
        if (field != null)
        {
            var arena = button.GetComponentInParent<UIArena>();
            if (!arena || !(field == "goodsButtons" || field == "offerButtons" || field == "rewardTabs"
                || field == "statTabs" || field == "sideButtons" || field == "metricButtons"))
                return false;

            if (Read<Button[]>(arena, field).ElementAtOrDefault(request.Value<int>("slot")) != button)
                return false;
        }
        if (request.Value<bool>("leadingHero"))
        {
            var hero = button.GetComponentInParent<UIArenaHero>();
            if (!hero || !hero.vm)
                return false;

            var first = UnityEngine.Object.FindObjectsOfType<UIArenaHero>()
                .OrderByDescending(item => item.transform.position.y).ThenBy(item => item.transform.position.x).First();
            if (first != hero)
                return false;

            result["hero"] = hero.vm.heroId;
        }
''' + anchor), encoding='utf8')
    dll = prepare_route.gear.compile_observer.build(label + 'New-route')
    data = read(dll.with_name('compile.json'))
    with dll.with_name('review.json').open('x') as out:
        json.dump(dict(references=data['references'], dll=str(dll), sha256=digest(dll),
                       sources={str(p.relative_to(ROOT)): digest(p) for p in [*stage.glob('*.cs'), *sources]}),
                  out, indent=2)


class Locked(Continuous):
    def enter(self, path):
        self.login()
        self.call('MiniwowPrebattleProbe', 'RestoreUser', str(path.resolve()))
        self.full_restart()
        self.load_observer()
        self.home()

    def home(self):
        def visible():
            current = json.loads(self.call('MiniwowProgressProbe', 'Read'))
            if current['top'] == 'UIFirstRecharge':
                return 'offer' if any(b['name'] == 'ChargeClick' for b in current['buttons']) else None
            return 'town' if current['input'] else None
        if self.wait_read(visible, 'Home or daily offer', 45) == 'offer':
            with self.video('dismiss-automatic'):
                time.sleep(.8)
                self.close_first()
        super().home()

    def representative(self):
        if self.arguments.case in ('arena-preflight', 'arena-R1'):
            Timed.representative(self)
        else:
            self.enter(self.arguments.source)
            self.home()
        before, wallet = self.mark('locked')
        assert before['chapterId'] < 15 and 61501 not in wallet['receipts']
        failures = []
        try:
            native = self.note('native', json.loads(self.call('ArenaObservation', 'Native')))
            self.save('native', native)
            assert native['fields'] and native['count'] and not native['errors'], native['errors']
        except Exception:
            failures.append(('native', traceback.format_exc()))
        try:
            self.note('isolated', json.loads(self.call('ArenaObservation', 'Rules')))
        except Exception:
            failures.append(('isolated', traceback.format_exc()))
        sizes = [(1920, False, True)]
        if self.arguments.case != 'arena-preflight':
            sizes += [(2160, False, False), (2340, False, False), (2400, False, True), (2400, True, True)]
        with self.video('arena-locked', True):
            try:
                for height, safe, click in sizes:
                    label = str(height) + ('-safe' if safe else '')
                    try:
                        self.call('MiniwowHomeProbe', 'SetResolution', 1080, height)
                        self.note('insets-' + label, json.loads(self.call('EquipmentReviewObserver', 'ApplySafeArea', safe)))
                        time.sleep(.7)
                        result = self.pointer('OpenClick', owner='UIHomeEntry', identity=404, click=click, timeout=7)
                        time.sleep(.35)
                        visible = self.note('gate-' + label, json.loads(self.call('ArenaObservation', 'Gate')))
                        self.cli('screenshot', '--dst', str(self.output / (label + '.png')))
                        self.media.event('locked-' + label, frame=visible['frame'], stamp=visible['stamp'])
                        assert result['dispatched'] == click and not visible['arenaUnlocked'] and not visible['open']
                        assert visible['route'] == 'Locked' and visible['destination'] == 'PlayMode'
                        assert not visible['receipt'] and not visible['claimed'] and (not click or visible['feedback'])
                        assert visible['height'] == height and visible['width'] == 1080
                        assert all(-1 <= pos['x'] <= 1081 and -1 <= pos['y'] <= height + 1 for pos in visible['bounds'])
                        if click:
                            time.sleep(1.85)
                            released = self.note('released-' + label, json.loads(self.call('ArenaObservation', 'Gate')))
                            assert not released['feedback'] and not released['open']
                    except Exception:
                        failures.append((label, traceback.format_exc()))
            finally:
                self.call('EquipmentReviewObserver', 'ApplySafeArea', False)
                self.call('MiniwowHomeProbe', 'SetResolution', 1080, 1920)
                time.sleep(.6)
        after, end = self.mark('terminal')
        assert before == after and wallet.get('arena') == end.get('arena') == None
        for key in ('70041', '70042', '70008'):
            assert wallet['items'].get(key) == end['items'].get(key)
        self.note('checks', dict(failures=failures, cases=sizes))
        assert not failures, failures


if __name__ == '__main__':
    mode, label = sys.argv[1:]
    assert __debug__ and label.isalnum()
    if mode in ('build', 'build-rows'):
        build(label, mode == 'build-rows')
    else:
        assert mode in ('preflight', 'R1', 'R2', 'R3')
        execute(Locked, 'arena-' + mode, label + 'New')
