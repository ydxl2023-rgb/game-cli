"""Use the existing window recorder and raycast probe only on an explicit isolated copy."""
from contextlib import contextmanager
import json
from pathlib import Path
import re
import sys
import time
import uuid

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'relic-system'))
import window
from window import base

work = base.parent / 'Joint5357'
preview = base.parent / 'Joint83030' / 'OpeningPreview.dll'
pointer_dll = base.parent / 'Joint4282' / 'Pointer.dll'


class Run(window.Window):
    def __init__(self, mode=None):
        self.folder = None
        if mode is not None:
            if not re.fullmatch('[a-zA-Z0-9_-]+', mode):
                raise ValueError(mode)
            self.folder = work / ('isolated-closeout-' + mode)
            if self.folder.resolve(strict=True) != self.folder or not self.folder.is_dir():
                raise RuntimeError(self.folder)
        self.output = work / (time.strftime('%H%M%S') + '-' + uuid.uuid4().hex[:8])
        self.output.mkdir(parents=True)
        print(self.output, flush=True)

    def call(self, owner, member, *args):
        if owner == 'System.Reflection.Assembly' and args == (str(base / 'RelicSafePreview.dll'),):
            args = (str(preview),)
        if owner == 'System.Reflection.Assembly' and args == (str(base / 'RelicGestures.dll'),):
            args = (str(work / 'ChapterInput.dll'),)
        if owner == 'RelicGestures':
            owner = 'ChapterInput'
        if owner == 'RelicSafePreview':
            owner = 'OpeningPreview'
        if owner == 'RelicReviewPointer':
            if member == 'Begin':
                super().call('System.Reflection.Assembly', 'LoadFrom', str(pointer_dll))
            owner = 'TrialReviewPointer'
        return super().call(owner, member, *args)

    def inspect(self):
        state = json.loads(self.call('RelicWindowProbe', 'Inspect'))
        if not state['playing'] or state['busy'] or Path(state['sandbox'] or '') != self.folder:
            raise RuntimeError(('Unexpected editor state', state['sandbox'], state['playing'], state['busy']))
        return state

    def prepare(self):
        self.call('System.Reflection.Assembly', 'LoadFrom', str(base / 'RelicReviewV2.dll'))
        self.inspect()
        self.call('System.Reflection.Assembly', 'LoadFrom', str(preview))

    def ledger(self, label):
        self.inspect()
        raw = json.loads(self.call('MiniwowChapterProbe', 'CapturePreferences'))
        self.save('ledger-' + str(label), raw)
        return json.loads(raw['task.taskcollectionentity.chapterid']), json.loads(raw['home.homeentity.village'])

    def pointer(self, recorder, owner, name, identity=0):
        self.inspect()
        return super().pointer(recorder, owner, name, identity)

    @contextmanager
    def record(self):
        self.prepare()
        self.snap('before')
        recorder = window.start_capture(self.cli, self.output / 'capture', True)
        try:
            time.sleep(.7)
            yield recorder
        finally:
            window.finish_capture(recorder, self.output / 'manifest.json')


if __name__ == '__main__':
    op, *args = sys.argv[1:]
    runner = Run(args.pop(0) if op == 'run' else None)
    if op == 'run':
        runner.run(args)
    elif op == 'cli':
        print(runner.cli(*args))
    elif op == 'call':
        print(runner.call(*args))
    elif op == 'inspect':
        runner.call('System.Reflection.Assembly', 'LoadFrom', str(base / 'RelicReviewV2.dll'))
        state = json.loads(runner.call('RelicWindowProbe', 'Inspect'))
        runner.save('inspect', state)
        print({k: v for k, v in state.items() if k != 'controls'})
        print([(x['owner'], x['name']) for x in state['controls'] if x['enabled']][-24:])
    else:
        raise ValueError(op)


