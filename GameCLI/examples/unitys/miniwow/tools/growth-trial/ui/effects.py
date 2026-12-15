"""Recover original activity and bag emitters via existing product tools."""
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import subprocess
import csv

art = Path(__file__).resolve().parent
root = art.parents[2]
names = ['e_ui_baoxiang_guangxiao_1', 'e_ui_daoju_saoguang_1', 'e_ui_kelingqu_saoguang_1']
tool = root/'tools/prebattle-fidelity/recover-assets.py'
spec = importlib.util.spec_from_file_location("recover", tool)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)
module.ROOT = art/'original'
sys.argv = [str(tool), '--manifest', str(root/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
            '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
            *['assets_data_effects_prefabs_'+name+'.bundle' for name in names]]
module.main()
bundles = module.ROOT/'research/downloaded-bundles'
snapshot = {Path(row[0]).name:row[2] for row in csv.reader((root/'wxecf0e106809a477d/resources.csv').read_text('utf8').splitlines())}
for file in bundles.glob('*.bundle'):
    if file.name in snapshot: assert snapshot[file.name]==hashlib.sha256(file.read_bytes()).hexdigest()
subprocess.run([sys.executable,str(root/'tools/prebattle-fidelity/collect-effects.py'), *names, 'e_ui_wuping_huode_1',
                '--folder','Assets/Data/Widgets/GrowthTrial/Effects','--mesh-identity-paths',
                '--bundle-directory',str(bundles),'--output-root',str(art),'--evidence-prefix',str(art/'effects')],check=True)


