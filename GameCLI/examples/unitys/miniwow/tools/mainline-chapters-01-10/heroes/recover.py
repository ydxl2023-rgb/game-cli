"""Stage the chapter 9 first-pool resources via the existing verified MW-070 recovery tool."""
from pathlib import Path
import sys
ROOT=Path(__file__).resolve().parents[3]
WORK=ROOT/'client/Library/GameCLI/MW054/heroes'
BASE=ROOT/'tools/hero-system/completion'
sys.path.insert(0,str(BASE))
import prepare_resources as native

def recover():
    models = ['hero_20041', 'hero_20037']
    names = {'skill/e_skill_fs_pugong_fashe_1','skill/e_skill_fs_pugong_zidan_1'}
    tool = native.module('hero_resource_recovery', ROOT / 'tools/prebattle-fidelity/recover-assets.py')
    recovery = WORK / 'recovery'
    tool.ROOT = Path('\\\\?\\' + str(recovery))
    sys.argv = ['recover-assets.py', '--manifest',
                str(ROOT / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
                '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_spines_' + name + '.bundle' for name in models],
                *['assets_data_effects_prefabs_' + name.replace('/', '_') + '.bundle' for name in sorted(names)]]
    loader = native.UnityPy.load
    def load_verified(*paths):
        environment = loader(*[Path(path).read_bytes() for path in paths])
        seen = set()
        while set(environment.cabs) - seen:
            for key, cab in list(environment.cabs.items()):
                if key not in seen and hasattr(cab, 'container'):
                    cab.container.parse_preload_table()
                seen.add(key)
        return environment
    native.UnityPy.load = load_verified
    try:
        tool.main()
    finally:
        native.UnityPy.load = loader
if __name__=='__main__': recover()
