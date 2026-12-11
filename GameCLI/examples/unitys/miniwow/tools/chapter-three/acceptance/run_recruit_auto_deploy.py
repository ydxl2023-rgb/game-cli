"""Independent scoped first-call acceptance with existing protected sessions and recording."""
import argparse
import base64
import hashlib
import json
from pathlib import Path
import time
import traceback

from run_natural import Review, ROOT, namespace
from s2_runner import check_manifest, open_recruit, assert_draw, wait_button


class RecruitReview(Review):
    def auto(self, label=None):
        value = json.loads(self.call('RecruitAutoDeployReview', 'Snapshot'))
        if label:
            self.save(label, value)
        return value

    def same_recruit(self, before, after):
        for name in ['items', 'recruit', 'deployment', 'heroGold', 'heroGoldById', 'receipts', 'passedStages', 'fightReceipts', 'lastFight']:
            assert before.get(name) == after.get(name), name

    def cases(self):
        self.begin_recording('AD01-first-real-ui-call')
        self.walk_to(60004)
        open_recruit(self, ['HornClick'])
        before = self.auto('AD01-before-first-call')
        assert before['save']['recruit']['regularCount'] == 0
        old_slots = before['projected']['slots']
        assert len(old_slots) == 3
        self.click('DrawClick')
        committed = self.auto('AD01-first-call-before-result-ack')
        ledger = assert_draw(before, committed)
        self.save('AD01-first-call-ledger', ledger)
        assert ledger['resultHero'] == 139 and ledger['newHero']
        slots = committed['save']['deployment']['slots']
        assert slots[:3] == old_slots
        assert slots[3] == {'ownedHeroId': 139, 'lane': 1, 'slot': 1}
        assert committed['save'] == committed['persisted']
        token = committed['save']['recruit']['pendingCallReceipt']
        duplicate = json.loads(self.call('RecruitAutoDeployReview', 'Duplicate', token))
        self.save('AD03-live-duplicate-and-pending-refusal', duplicate)
        self.same_recruit(committed['save'], duplicate['save'])
        wait_button(self, 'ResultCloseClick', 45)
        self.capture('AD01-first-result-naturally-ready')
        self.console('AD01-first-result-natural-finish-original-play-console')
        self.end_recording()
        self.full_restart()
        self.load_observer()
        restored = self.auto('AD02-pending-full-stop-play')
        self.same_recruit(committed['save'], restored['save'])
        self.console('AD02-pending-restarted-console')
        self.begin_recording('AD02-restored-result-and-real-roster')
        # Existing recovery automatically presents the saved paid result and
        # correctly locks world input; no redundant world navigation is needed.
        wait_button(self, 'ResultCloseClick', 45)
        self.capture('AD02-recovered-result')
        self.console('AD02-recovered-animation-natural-finish-console')
        self.click('ResultCloseClick')
        self.wait(lambda: self.auto()['save']['recruit']['pendingCall'] == 0, 'actual result acknowledgement', 15)
        acknowledged = self.auto('AD02-actual-result-acknowledged')
        assert acknowledged['save']['deployment'] == committed['save']['deployment']
        assert acknowledged['save']['items'] == committed['save']['items']
        self.click('CloseClick')
        self.wait(lambda: self.state()['input'], 'actual recruitment Home input', 20)
        self.open_deployment()
        page = self.deployment('AD02-actual-four-member-roster')
        assert page['savedDeployment'] == committed['save']['deployment']
        self.capture('AD02-actual-four-member-roster')
        self.click('CloseClick')
        self.click('MapClick')
        self.click('StageClick')
        self.click('SelectClick')
        self.click('GatherClick')
        ready = self.wait(lambda: value if (value := self.parsed('Gathering')) and value['ready']
            and value['depart']['hitOwnsCenter'] else None, 'actual four members gather naturally', 75)
        self.save('AD02-actual-ready-gathering', ready)
        assert {m['ownedHeroId'] for m in ready['members']} == {125, 129, 133, 139}
        member = next(m for m in ready['members'] if m['ownedHeroId'] == 139)
        assert member['modelId'] == 139 and member['actorInstance'] and member['source'] and member['arrived']
        self.capture('AD02-four-gathered-models')
        back = self.parsed('ClickGatheringBack')
        self.save('AD02-actual-gathering-back-pointer', back)
        self.wait(lambda: self.state()['input'] and self.state()['runtime'] is None, 'gathering cancel returns Home', 40)
        self.console('AD02-gather-cancel-original-play-console')
        self.open_deployment()
        result = self.parsed('ClickDeploymentRemove', 139)
        self.save('AD06-actual-manual-remove139-pointer', result)
        removed = self.auto('AD06-manual139-down')
        assert len(removed['save']['deployment']['slots']) == 3
        assert all(s['ownedHeroId'] != 139 for s in removed['save']['deployment']['slots'])
        self.click('CloseClick')
        self.end_recording()
        self.full_restart()
        self.load_observer()
        after = self.auto('AD06-manual-removal-after-full-stop-play')
        assert after['save']['deployment'] == removed['save']['deployment']
        self.begin_recording('AD06-manual-down-repeat-recruit')
        self.walk_to(60004)
        open_recruit(self, ['HornClick'])
        no_repair = self.auto('AD06-reopen-no-automatic-fill')
        assert no_repair['save']['deployment'] == removed['save']['deployment']
        self.click('DrawClick')
        repeated = self.auto('AD06-real-second-call-unchanged-roster')
        self.save('AD06-second-call-ledger', assert_draw(no_repair, repeated))
        assert repeated['save']['deployment'] == removed['save']['deployment']
        wait_button(self, 'ResultCloseClick', 45)
        self.console('AD06-second-call-animation-finished-original-play-console')
        self.click('ResultCloseClick')
        assert self.auto()['save']['deployment'] == removed['save']['deployment']
        self.click('CloseClick')
        self.end_recording()
        self.detached()
        self.save('runtime-result', {'passed': True, 'scopedOnly': True, 'naturalFirstUI': True,
            'pendingFullStopPlay': True, 'realFourModelsGathered': True, 'fourthChapterOrFullChapterRun': False,
            'manualRemovalAndRealSecondDrawPreserved': True, 'detachedRulesDeclared': True})

    def detached(self):
        detached = json.loads(self.call('RecruitAutoDeployReview', 'DetachedCases', str(self.arguments.input.resolve())))
        self.save('AD03-06-declared-detached-actual-aggregate-transactions', detached)
        assert detached['livePreferenceUnchanged'] and detached['liveEntityUnchanged'] and detached['temporaryKeyAbsent']
        for row in detached['results']:
            assert row['persistedEquals'] and not row['duplicateAccepted']
            self.same_recruit(row['committed'], row['afterDuplicate'])
            if row['kind'] in ['insufficient', 'prerequisite', 'already-owned']:
                assert not row['accepted'] and row['before'] == row['committed']
            else:
                assert row['accepted'] and row['committed']['recruit']['pendingCall'] == 139
                assert row['committed']['recruit']['regularCount'] == 1
            if row['kind'] in ['full', 'ineligible']:
                assert row['committed'].get('deployment') == row['before'].get('deployment')
            if row['kind'] == 'repeat-and-manual-remove':
                assert row['removed'] == 0
                for repeat in row['repeat']:
                    assert repeat['after']['deployment'] == row['removedDeployment']
        self.console('AD07-final-scoped-original-play-console')
        self.save('detached-runtime-result', {'passed': True, 'scope': 'Isolated rule transactions only; no natural claim'})

    def restore_latest(self):
        self.end_recording()
        if self.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true':
            assert self.call('MiniwowSessionProbe', 'Return').lower() == 'true'
            self.wait_read(lambda: self.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() == 'true', 'Login before final exact restore', 45)
        target = json.loads((self.arguments.protection.parent / 'full-native-namespace-stopped.json').read_text(encoding='utf-8'))
        for name, row in target.items():
            if name.startswith('unity.player_session'):
                value = base64.b64decode(row['value']).rstrip(b'\0').decode('utf-8')
                key = name.rsplit('_h', 1)[0]
                self.call('UnityEngine.PlayerPrefs', 'SetString', key, value)
                assert self.call('UnityEngine.PlayerPrefs', 'GetString', key) == value
        self.call('UnityEngine.PlayerPrefs', 'Save')
        self.finish()
        actual = namespace()
        self.save('full-native-namespace-final', actual)
        self.save('restoration-summary', {'exactSevenNativeValues': actual == target, 'values': len(actual),
            'target': str(self.arguments.protection.parent / 'full-native-namespace-stopped.json'),
            'sourceArchiveSha256': json.loads(self.arguments.protection.read_text())['sha256'],
            'stopped': True, 'activeBackup': (ROOT / 'client/Library/MW024-player-backup.json').exists()})
        assert actual == target


parser = argparse.ArgumentParser(description=__doc__)
for name in ['manifest', 'observer', 'protection', 'input']:
    parser.add_argument('--' + name, type=Path, required=True)
parser.add_argument('--run', action='store_true')
parser.add_argument('--scope', choices=['natural-and-detached', 'detached-only'], default='natural-and-detached')
args = parser.parse_args()
args.mode = 'recruit-auto-deploy-independent' + ('-detached-only' if args.scope == 'detached-only' else '')
args.stage = 101001
args.speed = 2
args.expected_win = 'yes'
args.input_kind = 'natural-checkpoint'
args.input_origin = 'R retained natural chapter2 candidate04/fresh-final-01 first-call-unpaid checkpoint, original unmodified bytes'
assert hashlib.sha256(args.input.read_bytes()).hexdigest() == '52f1093fbd323096d222ebf5514e621dac7badeacc7505a12a04b395a73ad267'
assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == '8968d1a4b213fbc8a43b510a94cc9d69d67957c6151fb6e0269eca174a34ad4d'
if not args.run:
    print(json.dumps({'candidate': check_manifest(args.manifest), 'offlineOnly': True}))
    raise SystemExit(0)
s = RecruitReview(args)
print(s.output, flush=True)
try:
    s.save('candidate-before', check_manifest(args.manifest))
    s.save('full-native-namespace-before', namespace())
    s.start()
    if args.scope == 'detached-only':
        s.call('MiniwowSessionProbe', 'ClickStart')
        s.wait_read(lambda: s.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true', 'real Home before isolated fixtures', 45)
        s.load_observer()
        s.detached()
    else:
        s.install_exact_input()
        s.cases()
except Exception:
    s.save('failure', {'traceback': traceback.format_exc()})
    try:
        s.save('original-play-error-before-teardown', s.cli('console', '--type', 'error', '--count', '100'))
        s.capture('failure')
    except Exception:
        s.save('failure-read', {'traceback': traceback.format_exc()})
    raise
finally:
    status = s.wait_read(lambda: s.cli('run', 'status'), 'stable status before protected restoration', 90)
    if status['isPlaying']:
        s.restore_latest()
    s.save('console-after-final-stop', s.cli('console', '--type', 'error', '--count', '100'))
    s.save('candidate-after', check_manifest(args.manifest))
