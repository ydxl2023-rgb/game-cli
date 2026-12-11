"""Observe real playback while the user brings the existing Editor to the foreground."""
from pathlib import Path
import json
import time
from run_development import ChapterSession

root = Path(__file__).resolve().parents[2]
folder = root / 'client/Library/GameCLI/ChapterTwo/video-diagnosis'
session = ChapterSession('paid-video-foreground')
print(session.output, flush=True)
try:
    session.start()
    session.call('System.Reflection.Assembly', 'LoadFrom', str(folder / 'VideoEditorInspection2.dll'))
    session.call('MiniwowPrebattleProbe', 'RestoreUser', str(root / 'tools/chapter-two/acceptance/fresh-05-skip-confirm/fixture-preferences-before-restore.json'))
    session.call('MiniwowSessionProbe', 'ClickStart')
    for index in range(60):
        editor = json.loads(session.call('VideoEditorInspection2', 'Read'))
        video = json.loads(session.call('MiniwowChapterProbe', 'ObserveMovies'))
        session.save('sample-' + str(index), {'editorActive': editor['active'], 'video': video})
        print(json.dumps({'sample': index, 'active': editor['active'], 'video': [
            [m['name'], m['frame'], m['isPlaying']] for m in video['movies']]}), flush=True)
        if index > 12 and not any(m['name'] == 'UIRecruit' for m in video['movies']):
            session.save('actual-completed-state', session.observe())
            break
        time.sleep(1)
finally:
    session.finish()
