"""Compare actual 720 and1080 rendering of the same source-derived map without changing delivery assets."""
from pathlib import Path
import importlib.util
import json
import shutil
import subprocess
import sys
import time

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, 'resolution']
spec = importlib.util.spec_from_file_location('route_helpers', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
r.start_play()
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.call('MiniwowExploreDispatchProbe', 'Prepare')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(2)
    r.click('TaskClick')
    time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe', 'ClickGuide', 'Main/MainPage/ExploreBtn').lower() == 'true'
    time.sleep(1.5)
    r.shot('720-map')
    r.save('720-items', json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit')))
    r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
    time.sleep(.5)
    name = 'native1080-' + str(time.monotonic_ns())
    r.independent('Capture', name)
    source = r.CLIENT / 'Library/MW024' / (name + '.png')
    deadline = time.monotonic() + 8
    while not source.exists() and time.monotonic() < deadline:
        time.sleep(.1)
    with Image.open(source) as image:
        image.load()
        assert image.size == (1080, 2400), image.size
        shutil.copyfile(source, HERE / 'native1080-map.png')
        for label, mode in [('bilinear', Image.Resampling.BILINEAR), ('bicubic', Image.Resampling.BICUBIC),
                            ('lanczos', Image.Resampling.LANCZOS)]:
            image.resize((720, 1600), mode).save(HERE / ('1080-to720-' + label + '.png'))
    r.save('1080-items', json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit')))
    console = r.cli('console', '--type', 'error', '--count', '10')
    r.save('console', console)
    assert console['totalCount'] == 0
finally:
    try:
        r.call('MiniwowHomeProbe', 'SetResolution', 720, 1600)
    finally:
        r.restore(checkpoint)
        subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                        'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                        str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                        '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'],
                       check=True)
print(json.dumps({'renderPairs': [[720, 1600], [1080, 2400]], 'deliveryAssetsModified': False,
                  'nativeInputsPreserved': True, 'consoleErrors': 0}))
