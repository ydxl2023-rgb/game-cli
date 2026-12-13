"""Recover the eight missing original recruitment quality effects with existing tools."""
import json
import sys
from pathlib import Path
from prepare_resources import ROOT, WORK, digest, module

HERE = Path(__file__).resolve().parent


def main():
    names = [prefix + str(quality) for prefix in ['e_zhaomu_beiguang_', 'e_zhaomu_chouzhongguang_']
             for quality in [0, 1, 3, 4]]
    recovery = WORK / 'recruit-recovery'
    tool = module('recruit_quality_recovery', ROOT / 'tools/prebattle-fidelity/recover-assets.py')
    tool.ROOT = Path('\\\\?\\' + str(recovery))
    sys.argv = ['recover-assets.py', '--manifest',
                str(ROOT / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
                '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_effects_prefabs_' + name + '.bundle' for name in names]]
    import UnityPy
    loader = UnityPy.load
    UnityPy.load = lambda *paths: loader(*[Path(path).read_bytes() for path in paths])
    try:
        tool.main()
    finally:
        UnityPy.load = loader
    collector = ROOT / 'tools/prebattle-fidelity/collect-effects.py'
    code = collector.read_text(encoding='utf8').replace(
        'path=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest()',
        'path=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest()')
    sys.argv = [str(collector), *names, '--folder', 'Assets/Data/Widgets/Recruit/Calling/Effects',
                '--mesh-identity-paths', '--bundle-directory', str(recovery / 'research/downloaded-bundles'),
                '--output-root', str(WORK / 'recruit-staging'), '--evidence-prefix', str(WORK / 'recruit-effects')]
    exec(compile(code, str(collector), 'exec'), {'__file__': str(collector), '__name__': '__main__'})
    imports = json.loads((WORK / 'recruit-effects-imports.json').read_bytes())
    for row in imports['assets']:
        row['source'] = str(WORK / 'recruit-staging/client' / row['destination'])
        current = ROOT / 'client' / row['destination']
        assert not current.exists() or digest(current) == row['sha256'], row['destination']
    path = HERE / 'representative-resources.json'
    value = json.loads(path.read_bytes())
    value['recruitEffectImports'] = imports
    value['recruitEffectSource'] = str(WORK / 'recruit-effects-source.json')
    value['recruitEffectSourceSha256'] = digest(WORK / 'recruit-effects-source.json')
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(effects=names, imports=len(imports['assets']))))


if __name__ == '__main__':
    main()
