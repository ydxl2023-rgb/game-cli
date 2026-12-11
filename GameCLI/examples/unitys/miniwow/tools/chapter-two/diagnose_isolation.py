"""Compare real native VideoPlayer sources without modifying product assets or receipts."""
from pathlib import Path
import json
import subprocess
import time
from run_development import ChapterSession

root = Path(__file__).resolve().parents[2]
folder = root / 'client/Library/GameCLI/ChapterTwo/video-diagnosis'
command = json.loads((folder / 'compile-corrected.json').read_text())['command']
command[-2:] = ['/out:' + str(folder / 'VideoIsolation2.dll'), str(folder / 'VideoIsolation.cs')]
compiled = subprocess.run(command, capture_output=True, text=True)
assert compiled.returncode == 0, compiled.stdout + compiled.stderr
session = ChapterSession('video-source-isolation')
print(session.output, flush=True)
try:
    session.start()
    session.call('MiniwowPrebattleProbe', 'RestoreUser', str(root / 'tools/chapter-two/acceptance/fresh-05-skip-confirm/fixture-preferences-before-restore.json'))
    session.call('MiniwowSessionProbe', 'ClickStart')
    session.wait(lambda: json.loads(session.call('MiniwowChapterProbe', 'ObserveMovies'))['movies'], 'retained real movie')
    session.call('System.Reflection.Assembly', 'LoadFrom', str(folder / 'VideoIsolation2.dll'))
    for mode in ['opening', 'compatible']:
        session.call('VideoIsolationDiagnostics2.VideoIsolation', 'Begin', mode)
        for index in range(4):
            time.sleep(2)
            actual = json.loads(session.call('VideoIsolationDiagnostics2.VideoIsolation', 'Read'))
            session.save(mode + '-' + str(index), actual)
            print(json.dumps(actual), flush=True)
        session.call('VideoIsolationDiagnostics2.VideoIsolation', 'Clear')
finally:
    session.finish()
