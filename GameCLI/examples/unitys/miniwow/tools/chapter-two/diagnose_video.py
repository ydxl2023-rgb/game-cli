"""Observe an actual retained unpaid-result movie in a protected development session; never forge completion."""
from pathlib import Path
import argparse
import json
import sys
import time

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from run_development import ChapterSession

class VideoSession(ChapterSession):
    def call(self, owner, member, *values):
        for attempt in range(4):
            try:
                return super().call(owner, member, *values)
            except RuntimeError as error:
                # Resolution is idempotent; never repeat gameplay mutations on an unknown outcome.
                if owner != 'MiniwowHomeProbe' or member != 'SetResolution' or attempt == 3:
                    raise
                time.sleep(.5)

session = VideoSession('paid-video-diagnosis')
parser = argparse.ArgumentParser()
parser.add_argument('--background', action='store_true')
parser.add_argument('--diagnostic-play', action='store_true')
args = parser.parse_args()
original_background = None
observer_loaded = False
observer = ROOT / 'client/Library/GameCLI/ChapterTwo/video-diagnosis/VideoLifecycleRecorder2.dll'
recorder = 'VideoDiagnostics2.VideoLifecycleRecorder'
fixture = ROOT / 'tools/chapter-two/acceptance/fresh-05-skip-confirm/fixture-preferences-before-restore.json'
print(str(session.output), flush=True)
try:
    session.start()
    session.call('System.Reflection.Assembly', 'LoadFrom', str(observer))
    observer_loaded = True
    original_background = session.call(recorder, 'ReadBackground')
    session.save('original-runtime-background', original_background)
    if args.background:
        session.call(recorder, 'ConfigureBackground', True)
    session.call(recorder, 'Start', str(session.output / 'video-events.json'))
    session.call('MiniwowPrebattleProbe', 'RestoreUser', str(fixture))
    session.call('MiniwowSessionProbe', 'ClickStart')
    for index in range(20):
        if index == 7 and args.diagnostic_play:
            session.call(recorder, 'DiagnosePlay')
        movies = json.loads(session.call('MiniwowChapterProbe', 'ObserveMovies'))
        session.save('sample-' + str(index), movies)
        print(json.dumps({'sample': index, 'players': [(m['name'], m['frame'], m['isPlaying'])
                           for m in movies['movies']]}), flush=True)
        time.sleep(1)
    session.capture('actual-paid-film')
    session.save('actual-state', session.observe())
finally:
    try:
        if observer_loaded:
            session.call(recorder, 'Stop')
    finally:
        if original_background is not None:
            session.call(recorder, 'ConfigureBackground', original_background.lower() == 'true')
        session.finish()
