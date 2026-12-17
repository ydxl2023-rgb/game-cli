"""Recover only missing hero business identities into a separate Library staging folder."""
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[2]
WORK=ROOT/'client/Library/GameCLI/MW049Heroes'
sys.path.insert(0,str(ROOT/'tools/hero-system/completion'))
import prepare_resources as native
from prepare_playback_config import original

ids=sorted(set(range(125,182))-{125,127,129,132,133,135,137,138,139,141,143,145,152,153})
heroes=original('hero')

def recover():
    keys=sorted(set(range(125,182))-set(ids)) if '--previous' in sys.argv else range(125,182)
    models=[heroes[k]['FightModel'][0].split('/')[0] for k in keys]
    assert len(set(models))==len(keys)
    tool=native.module('hero_resource_recovery',ROOT/'tools/prebattle-fidelity/recover-assets.py')
    tool.ROOT=Path('\\\\?\\'+str(WORK/'recovery'))
    sys.argv=['recover-assets.py','--manifest',
              str(ROOT/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
              '--base-url','https://res-xqsccc.hy11g.com/WeChat_106_Release',
              *['assets_data_spines_'+name+'.bundle' for name in models]]
    loader=native.UnityPy.load
    def load_verified(*paths):
        env=loader(*[Path(p).read_bytes() for p in paths])
        seen=set()
        while set(env.cabs)-seen:
            for key,cab in list(env.cabs.items()):
                if key not in seen and hasattr(cab,'container'):
                    cab.container.parse_preload_table()
                seen.add(key)
        return env
    native.UnityPy.load=load_verified
    try:
        tool.main()
    finally:
        native.UnityPy.load=loader

if __name__=='__main__':
    recover()

