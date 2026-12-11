"""Exercise the original candidate reveal using a retained naturally played chapter checkpoint."""
import json
import argparse
import time
from pathlib import Path
from run_development import ChapterSession

root = Path(__file__).resolve().parents[2]
fixture = root / 'client/Library/GameCLI/ChapterTwo/runs/20261203-170105-development/fixture-preferences.json'

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--mode', choices=['normal', 'skip', 'interrupt', 'all'], default='all')
arguments = parser.parse_args()
for mode in (['normal', 'skip', 'interrupt'] if arguments.mode == 'all' else [arguments.mode]):
    session = ChapterSession('calling-' + mode)
    print(session.output, flush=True)
    try:
        session.start()
        session.call('MiniwowPrebattleProbe', 'RestoreUser', str(fixture))
        session.call('MiniwowSessionProbe', 'ClickStart')
        session.wait_read(lambda: session.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true', 'Home ready')
        session.click('TaskClick')
        deadline = time.monotonic() + 60
        while time.monotonic() < deadline:
            if session.call('MiniwowIncomeRecruitProbe', 'IsButtonReady', 'DrawClick').lower() == 'true':
                break
            state = session.observe()
            names = {b['name'] for b in state['buttons']}
            for name in ['RecruitCloseClick', 'RecruitClick', 'ContinueClick']:
                if name in names:
                    session.call('MiniwowChapterProbe', 'ClickButton', name)
                    break
            time.sleep(.35)
        else:
            raise RuntimeError('Original call page did not become ready.')
        before = session.observe()
        session.capture('before-call')
        session.click('DrawClick')
        initial = session.observe()
        assert initial['save']['recruit']['regularCount'] == 1
        assert initial['save']['items']['81001'] == before['save']['items']['81001'] - 1
        assert json.loads(session.call('MiniwowIncomeRecruitProbe', 'Observe'))['calling']
        session.capture('calling-start')
        if mode == 'normal':
            for index, delay in enumerate([2, 3, 3]):
                time.sleep(delay)
                session.capture('calling-timeline-' + str(index))
                session.save('timeline-' + str(index), json.loads(session.call('MiniwowIncomeRecruitProbe', 'Observe')))
            session.wait(lambda: not json.loads(session.call('MiniwowIncomeRecruitProbe', 'Observe'))['calling'], 'source animation end', 25)
        elif mode == 'skip':
            session.click('CallingSkipClick')
        else:
            session.call('MiniwowSessionProbe', 'Return')
            session.wait_read(lambda: session.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() == 'true', 'returned Login')
            session.call('MiniwowSessionProbe', 'ClickStart')
            session.wait_read(lambda: session.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true', 'Home restored')
        session.wait(lambda: json.loads(session.call('MiniwowIncomeRecruitProbe', 'Observe'))['resultSprite'], 'saved result visible')
        final = session.observe()
        assert final['save']['recruit']['pendingCall'] == 139
        assert final['save']['recruit']['regularCount'] == 1
        assert final['save']['items']['81001'] == initial['save']['items']['81001']
        session.capture('actual-result')
        session.save('result', {'passed': True, 'mode': mode, 'before': before, 'initial': initial, 'after': final})
        errors = session.cli('console', '--type', 'error', '--count', '40')
        session.save('console', errors)
        assert errors['totalCount'] == 0
    finally:
        session.finish()
