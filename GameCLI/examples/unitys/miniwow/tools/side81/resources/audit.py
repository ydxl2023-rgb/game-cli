"""Verify the real Android manifest, dependency closures, and target prefab membership."""
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
from probes import OLD, WORK, PAGES, ART, ROOT

if not __debug__:
    raise RuntimeError('Enable assertions')
spec = importlib.util.spec_from_file_location('resource_contract', OLD / 'check.py')
contract = importlib.util.module_from_spec(spec)
spec.loader.exec_module(contract)


def audit(token):
    assert re.fullmatch('[0-9a-f]{32}', token)
    directory = (WORK / ('bundle-check-' + token)).resolve(strict=True)
    assert directory.parent == WORK
    out = directory / 'verified'
    out.mkdir(exist_ok=True)
    contract.HERE, contract.RUNS = out, WORK
    contract.build(directory)
    inputs = json.loads((out / 'inputs.json').read_bytes())
    members = {item: name for name, paths in inputs['map'].items() for item in paths}
    import csv
    with (out / 'bundle-dependencies.csv').open(encoding='utf-8-sig') as file:
        reports = {r['bundle']:r for r in csv.DictReader(file)}
    graph = {name: set(filter(None, row['direct'].split(' | '))) for name,row in reports.items()}
    assert set(reports) == set(inputs['map'])
    targets, hashes = {}, {}
    def verify(asset, group):
        assert members.get(asset) == group, (asset, members.get(asset), group)
        hashes[asset] = hashlib.sha256((ROOT / 'client' / asset).read_bytes()).hexdigest()
    for page in PAGES:
        asset = 'Assets/Data/Widgets/' + page + '.prefab'
        group = 'miniwow_ui_' + ('guide' if page.startswith('Task/') else page.split('/')[0].lower())
        verify(asset, group)
        links = set(inputs['links'][asset])
        assert asset in links
        reach = contract.closure(graph, group) | {group}
        explicit = {members[x] for x in links if x in members}
        assert explicit <= reach, (page, explicit - reach)
        targets[page] = dict(roots=sorted(explicit), loadSet=sorted(reach),
                             unassigned=sorted(x for x in links if x not in members),
                             bytes=int(reports[group]['closureBytes']))
    for key in ART:
        item = 'Assets/Data/Widgets/Home/TaskBar/' + key + '.png'
        verify(item, 'miniwow_ui_home')
        assert item in inputs['links']['Assets/Data/Widgets/Home/UIHome.prefab'], item
    panel = ROOT / 'client/Assets/Data/Widgets/Home/TaskBar'
    links = set(inputs['links']['Assets/Data/Widgets/Home/UIHome.prefab'])
    for source in panel.iterdir():
        if source.suffix in ('.meta', '.prefab') or not source.is_file():
            continue
        item = source.relative_to(ROOT / 'client').as_posix()
        verify(item, 'miniwow_ui_home')
        if source.name not in ('hub_bg_5.png', 'hub_button_14.png'):
            assert item in links, item
    for key in ('TaskUnlock', 'Task', 'TaskGuide'):
        verify('Assets/Data/Jsons/Excels/' + key + 'Config.bytes', 'miniwow_config')
    assert 'miniwow_ui_common' in reports
    summary = dict(pages=targets, hashes=hashes, common=reports['miniwow_ui_common'])
    contract.save('side-pages.json', summary)
    print(out, len(targets), 'pages,', len(hashes), 'source files verified')


if __name__ == '__main__':
    audit(sys.argv[1])
