"""Select the original particle nodes whose existing materials lose source channels."""
import json
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parents[3]
work = root / 'client/Library/GameCLI/DFIX500Assets'
folder = 'client/Assets/Data/Widgets/Battle/RecoveredSkills/'
routes = {'moster_60_bao_07_zhb': 66, 'hero_20063_09': 66,
          'hero_20058_dg_04': 163, 'moster_67_glow_04': 36}


def walk(node):
    yield node
    for child in node['children']:
        yield from walk(child)


def prepare():
    old = set(subprocess.check_output(['git', 'ls-tree', '-r', '--name-only', '9421c12bc', folder],
                                      cwd=root, encoding='utf8').splitlines())
    items = json.loads((work/'shader-audit.json').read_bytes())['materials']
    particles = json.loads((work/'effects-source.json').read_bytes())
    repairs = []
    for name, program in routes.items():
        record, = (m for m in items if m['name'] == name)
        assert record['programs'] == [program]
        assert folder + name + '.mat' in old
        targets = sorted({c['effect'] for c in record['consumers']})
        assert all(folder + t + '.prefab' not in old for t in targets)
        matches = [(p['name'], n) for p in particles for n in walk(p) if n.get('material', {}).get('m_Name') == name]
        assert sorted({p for p, _ in matches}) == targets
        source = min(matches, key=lambda pair: (pair[0], pair[1]['name']))[1]
        assert source['material'] == record['raw'] and source['reuseDependencies']
        assert source['textures'] == record['textures']
        source['children'] = []
        source['material']['m_Name'] = name + '_SourceProgram' + str(program)
        repairs.append(dict(original=name, program=program, prefabs=targets, source=source))
    assert len({t for row in repairs for t in row['prefabs']}) == 5
    (work/'repair-effects.json').write_text(json.dumps(repairs, indent=2, sort_keys=True), encoding='utf8')


if __name__ == '__main__':
    prepare()

