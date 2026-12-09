"""Exercise the actual second chapter from retained natural first-chapter bytes in a protected session."""
from pathlib import Path
import datetime
import hashlib
import json
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/chapter-one-closeout'))
from session import Session


class ChapterSession(Session):
    def __init__(self, label):
        self.output = ROOT / 'client/Library/GameCLI/ChapterTwo/runs' / (
            datetime.datetime.now().strftime('%Y%m%d-%H%M%S') + '-' + label)
        self.output.mkdir(parents=True, exist_ok=False)
        self.protection = json.loads((ROOT / 'client/Library/GameCLI/ChapterTwo/active-protection.json').read_text())
        self.backup = None


def run(s, call_only=False):
    fixture = ROOT / 'client/Library/GameCLI/ChapterOneCloseout/20261202-234142-natural-development/fixture-preferences.json'
    original = json.loads(fixture.read_text(encoding='utf8'))
    task_save = json.loads(original['task.taskcollectionentity.chapterid'])
    assert task_save['chapterId'] == 2
    assert len([task for task in task_save['tasks'] if task['status'] == 2]) == 18
    s.save('fixture-source', {'path': str(fixture), 'sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
                            'origin': 'retained actual natural first-chapter development route; no synthetic progress'})
    s.call('MiniwowPrebattleProbe', 'RestoreUser', str(fixture))
    s.call('MiniwowSessionProbe', 'ClickStart')
    s.wait_read(lambda: s.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true', 'actual Home readiness')

    def state():
        return s.observe()

    def task(expected):
        value = s.wait(lambda: (v if (v := state())['tracked'] == expected else None), 'task ' + str(expected), 60)
        s.save('task-' + str(expected), value)
        print('Task ' + str(expected), flush=True)
        return value

    def names():
        return {button['name'] for button in state()['buttons'] if button['interactable']}

    def close_if_open():
        if 'CloseClick' in names():
            s.click('CloseClick')

    def completed():
        return s.wait(lambda: (v if (v := state())['status'] == 'Completed' else None), 'real completion', 60)

    def claim(expected):
        before = completed()
        assert before['tracked'] == expected
        s.save('before-claim-' + str(expected), before)
        close_if_open()
        s.click('TaskClick')
        s.save('after-claim-' + str(expected), state())

    def conversation(expected):
        task(expected)
        s.click('TaskClick')
        deadline = time.monotonic() + 60
        while time.monotonic() < deadline:
            value = state()
            if expected == 60218 and 'FractureClick' in names():
                s.capture('original-whistle-idle')
                s.click('FractureClick')
                s.capture('original-whistle-fracture')
                return
            if expected == 60219 and 'DrawClick' in names():
                return
            receipt = next(row for row in value['tasks'] if row['id'] == expected)
            if receipt['status'] in ['Completed', 'Claimed']:
                return
            for button in ['RecruitCloseClick', 'RecruitClick', 'ContinueClick']:
                if button in names() and s.call('MiniwowChapterProbe', 'ClickButton', button).lower() == 'true':
                    break
            time.sleep(.35)
        raise RuntimeError('Actual conversation did not finish: ' + str(expected))

    initial = task(60212)
    assert initial['save']['hospitalRevenue'] > 0
    s.click('TaskClick')
    income = completed()
    assert income['save']['hospitalRevenue'] == 0
    assert income['save']['hospitalCollections'] == 1
    s.capture('hospital-collected')
    claim(60212)
    conversation(60217)
    claim(60217)
    conversation(60218)
    task(60219)
    conversation(60219)
    s.wait(lambda: s.call('MiniwowIncomeRecruitProbe', 'IsButtonReady', 'DrawClick').lower() == 'true',
           'original summon-door animation completed and actual draw button ready', 30)
    s.save('detached-first-call-rules', json.loads(s.call('MiniwowIncomeRecruitProbe', 'CheckFirstCallCandidates')))
    s.capture('original-call-page')
    s.save('call-presentation', json.loads(s.call('MiniwowIncomeRecruitProbe', 'Observe')))
    if call_only:
        return
    before = state()
    s.click('DrawClick')
    result = completed()
    assert result['save']['recruit']['regularCount'] == 1
    assert result['save']['recruit']['pendingCall'] == 139
    assert 139 in result['save']['recruit']['heroes']
    assert result['save']['items']['81001'] == before['save']['items']['81001'] - 1
    s.wait(lambda: json.loads(s.call('MiniwowIncomeRecruitProbe', 'Observe'))['resultSprite'],
           'actual original result sprite loaded', 30)
    s.capture('original-call-result')
    s.click('ResultCloseClick')
    claim(60219)
    task(60220)
    s.click('MapClick')
    s.click('StageClick')
    s.click('OldRoadClick')
    s.capture('old-road-selected')
    s.click('GatherClick')
    gathered = completed()
    assert len(gathered['save']['assemblies']['101002']) == 1
    assert 101002 not in gathered['save']['passedStages']
    s.capture('old-road-actual-assembly')
    before_swap = json.loads(s.call('MiniwowIncomeRecruitProbe', 'ObserveAssembly'))
    s.click('Member0')
    s.click('HeroSwap')
    after_swap = s.wait(lambda: (v if (v := json.loads(s.call('MiniwowIncomeRecruitProbe', 'ObserveAssembly')))
                                ['remaining'] == before_swap['remaining'] - 1 else None), 'real assembly exchange', 30)
    assert before_swap['heroes'] != after_swap['heroes']
    assert before_swap['attemptId'] == after_swap['attemptId']
    assert after_swap['stageId'] == 101002 and after_swap['noBattleInputs'] and after_swap['rooms'] == 0
    s.save('assembly-exchange', {'before': before_swap, 'after': after_swap})
    s.capture('old-road-actual-exchange')
    s.save('gathering-buttons', sorted(names()))
    for button in ['BackClick', 'GatherBack', 'GatherCancel', 'GatherBackClick', 'CancelClick']:
        if button in names() and s.call('MiniwowChapterProbe', 'ClickButton', button).lower() == 'true':
            break
    else:
        raise RuntimeError('No actual original gathering return button: ' + repr(sorted(names())))
    s.wait(lambda: state()['input'], 'actual Home input restored', 30)
    claim(60220)
    final = task(60321)
    assert final['chapter'] == 3
    assert 101002 not in final['save']['passedStages']
    s.save('second-chapter-complete', final)
    s.save('second-chapter-preferences', json.loads(s.call('MiniwowChapterProbe', 'CapturePreferences')))
    s.capture('third-chapter-boundary')


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--call-only', action='store_true')
    arguments = parser.parse_args()
    session = ChapterSession('development')
    print('Evidence: ' + str(session.output), flush=True)
    try:
        session.start()
        run(session, arguments.call_only)
        errors = session.cli('console', '--type', 'error', '--count', '80')
        session.save('console-before-stop', errors)
        assert errors['totalCount'] == 0, 'Runtime Console errors prevent development acceptance.'
        session.save('result', {'passed': True, 'scope': 'development test, not independent acceptance'})
    except Exception:
        session.save('failure', {'traceback': traceback.format_exc()})
        try:
            session.save('failure-state', session.observe())
            session.capture('failure')
        except Exception:
            pass
        raise
    finally:
        session.finish()
        errors = session.cli('console', '--type', 'error', '--count', '80')
        session.save('console-after-stop', errors)
        assert errors['totalCount'] == 0, 'Stop/cleanup Console errors prevent development acceptance.'
