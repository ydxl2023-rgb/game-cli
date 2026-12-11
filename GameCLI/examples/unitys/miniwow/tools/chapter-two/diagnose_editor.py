"""Read the actual Editor environment around native video playback; do not change product assets."""
from pathlib import Path
import json
import subprocess
import time
from run_development import ChapterSession

root = Path(__file__).resolve().parents[2]
folder = root / 'client/Library/GameCLI/ChapterTwo/video-diagnosis'
command = json.loads((folder / 'compile-corrected.json').read_text())['command']
command[-2:] = ['/reference:D:/Program Files/Unity 2022.3.61f1/Editor/Data/Managed/UnityEngine/UnityEngine.ImageConversionModule.dll',
                '/out:' + str(folder / 'VideoEditorInspection3.dll'), str(folder / 'VideoEditorInspection.cs')]
compiled = subprocess.run(command, capture_output=True, text=True)
assert compiled.returncode == 0, compiled.stdout + compiled.stderr
session = ChapterSession('video-editor-inspection')
print(session.output, flush=True)
try:
    session.start()
    session.call('MiniwowPrebattleProbe', 'RestoreUser', str(root / 'tools/chapter-two/acceptance/fresh-05-skip-confirm/fixture-preferences-before-restore.json'))
    session.call('MiniwowSessionProbe', 'ClickStart')
    session.wait(lambda: json.loads(session.call('MiniwowChapterProbe', 'ObserveMovies'))['movies'], 'actual player')
    session.call('System.Reflection.Assembly', 'LoadFrom', str(folder / 'VideoEditorInspection3.dll'))
    actual = json.loads(session.call('VideoEditorInspection3', 'Read'))
    session.save('editor', actual)
    print(json.dumps(actual), flush=True)
    session.call('VideoEditorInspection3', 'Capture', str(session.output / 'native-editor.png'))
    time.sleep(4)
    session.save('video', json.loads(session.call('MiniwowChapterProbe', 'ObserveMovies')))
finally:
    session.finish()
