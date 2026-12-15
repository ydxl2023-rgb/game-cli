"""Recover only first-recharge dependencies using the existing product tools."""
import hashlib
import importlib.util
import struct
import subprocess
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
root = here.parents[2]
tool = root / 'tools/prebattle-fidelity/recover-assets.py'
spec = importlib.util.spec_from_file_location('recover', tool)
recover = importlib.util.module_from_spec(spec)
spec.loader.exec_module(recover)
recover.ROOT = here
manifest = root / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
raw = manifest.read_bytes()
base = 'https://res-xqsccc.hy11g.com/WeChat_106_Release'
bundles = here / 'research/downloaded-bundles'
bundles.mkdir(parents=True, exist_ok=True)
names = ['assets_data_ui_atlas_lord.bundle', 'assets_data_effects_prefabs_e_ui_daoju_saoguang_1.bundle',
         'assets_data_effects_prefabs_e_ui_shouchong_icon_1.bundle', 'assets_data_spines_e_ui_shouchong_1.bundle']
for name in names:
    key = name.encode()
    ix = raw.index(struct.pack('<H', len(key)) + key) + 2 + len(key) + 6
    digest = raw[ix:ix + 32].decode()
    dest = bundles / (name[:-7] + '_' + digest + '.bundle')
    if not dest.exists():
        subprocess.run(['curl.exe', '--silent', '--show-error', '--fail', '--retry', '2', '--retry-all-errors',
                        '--max-time', '25', base + '/StreamingAssets/' + dest.name, '-o', str(dest)], check=True)
    assert hashlib.md5(dest.read_bytes()).hexdigest() == digest
    sys.argv = [str(tool), '--manifest', str(manifest), '--base-url', base, name]
    recover.main()

for suffix in ('.png', '.skel.bytes', '.atlas.txt'):
    local = Path('extracted-resources/assets/data/spines/e_ui_shouchong_1/e_ui_shouchong_1' + suffix)
    assert (here / local).read_bytes() == (root / local).read_bytes()
subprocess.run([sys.executable, 'tools/prebattle-fidelity/collect-effects.py', 'e_ui_daoju_saoguang_1',
                '--folder', 'Assets/Data/Widgets/FirstRecharge/Effects', '--mesh-identity-paths',
                '--bundle-directory', str(bundles), '--output-root', str(here),
                '--evidence-prefix', str(here / 'shine')], cwd=root, check=True)
