import csv, hashlib, importlib.util, json, subprocess, sys, zipfile
from pathlib import Path

out = Path(__file__).resolve().parent
root = out.parents[2]
sys.path.insert(0, str(root / 'tools'))
from fairy_catalog import parse

def read(path):
    return json.loads(path.read_text(encoding='utf-8'))

def table(name):
    return read(root / f'research/config-study/tables/tb{name}.json')

def study_assets():
    source = root / 'research/chapter-two-original'
    url = read(source / 'manifest-downloads.json')['records'][0]['url'].split('/StreamingAssets/')[0]
    tool = root / 'tools/prebattle-fidelity/recover-assets.py'
    spec = importlib.util.spec_from_file_location('recover', tool)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.ROOT = out
    manifests = []
    for manifest in sorted(source.glob('DefaultPackage_106.*.bytes')):
        sys.argv = [str(tool), '--manifest', str(manifest), '--base-url', url, 'assets_data_ui_atlas_guide.bundle']
        module.main()
        provenance = read(next((out / 'research/downloaded-bundles').glob('*.provenance.json')))
        assert provenance['manifest'] == manifest.name
        for asset in provenance['assets']:
            assert hashlib.sha256((root / asset['output']).read_bytes()).hexdigest() == asset['sha256']
        manifests.append(provenance)
    assert len(manifests) == 2 and manifests[0]['md5'] == manifests[1]['md5']
    paths = subprocess.check_output(['rg', '--files', '--no-ignore', '.', '-g', '*.zip', '-g', '*.rar', '-g', '*.7z'], cwd=root, encoding='utf8').splitlines()
    hits, unreadable = [], []
    for path in sorted(paths):
        try:
            with zipfile.ZipFile(root / path) as archive:
                for name in archive.namelist():
                    if any(key in name.lower() for key in ('hub_bg_29', 'hub_bg_30', 'guide_fui.bytes', 'assets_data_ui_atlas_guide')):
                        hits.append([path, name])
        except zipfile.BadZipFile:
            unreadable.append(path)
    package = parse(next((out / 'extracted-resources').rglob('guide_fui.bytes')))
    result = dict(manifests=manifests, bundle_sha256=hashlib.sha256(next(out.rglob('*.bundle')).read_bytes()).hexdigest(),
                  package=package, archives=len(paths), hits=hits, unreadable=unreadable,
                  references={x['ID']:x['ExImage'] for x in table('conversation') if x['ExImage'].startswith('ui://Guide/hub_bg_')})
    (out / 'guide.json').write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding='utf8')
    print(len(paths), hits, unreadable, len(package['items']))

def study_targets():
    guide = {x['ID']:x for x in table('guidetask')}
    tasks = {x['TaskID']:x for x in table('task')}
    with (out.parent / 'matrix/targets.csv').open(encoding='utf-8-sig') as stream:
        indices = {int(i):r['path'] for r in csv.DictReader(stream) if r['match']=='missing' and
                   (r['path'].startswith('Main/MainPage') or 'DifficultPage' in r['path']) for i in r['ids'].split()}
    owners = {1055005:'036',1055001:'039',1055003:'040',1026002:'044/076',1026003:'044/076',
              1027001:'045',1027002:'045',1031001:'044',1031002:'044',1025003:'042',1035001:'043',
              1035006:'043',1054001:'047',1058002:'048',1059002:'049',1060002:'049',1061002:'050',
              1071002:'048/049',1073002:'053',9014002:'050'}
    rows = []
    for chapter in table('chaptertask'):
        for tid in chapter['TaskId']:
            task = tasks[tid]
            i = task['JumpType']
            chain = {}
            while i > 0 and i in guide and i not in chain:
                g = guide[i]
                chain[i] = str(i) + ' ' + g['Action'] + ' ' + str(g['ActionParam'])
                i = g['NextID']
            for node in chain:
                if node not in indices:
                    continue
                path = indices[node]
                assert path in guide[node]['ActionParam']
                if 'DifficultPage' in path:
                    assert guide[node]['NextID'] == -1 and guide[node]['FNextID'] == 0
                    method, status = 'UIExploreBigMapAreaCom.OnClickArea', '真实选区，原代码直接请求，未见确认页调用'
                elif 'Activities' in path:
                    method, status = 'UIMainActivitiesCom.OpenActivity', '动态活动位，无业务订阅'
                else:
                    method, status = 'UIMainTabsCom.OnInitialize / InitMansionFuncBtnsPanel', '锁定，无对应业务页'
                owner = '042/053' if tid == 64226 else owners.get(node,'041/066/076')
                rows.append([chapter['ID'], tid, task['TaskDescription'], task['FinishConditionType']['name'],
                             json.dumps(task['FinishConditionValues']), task['FinishValue'], task['JumpType'], node, path,
                             method, status, ' '.join('MW-'+x for x in owner.split('/')), ' → '.join(chain.values())])
    assert len(set(r[7] for r in rows)) == len(indices) == 39
    with (out / 'targets.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.writer(stream)
        writer.writerow('chapter task description condition params goal entry node path method status tickets successChain'.split())
        writer.writerows(rows)
    print(len(rows), len(set(r[1] for r in rows)))

if __name__ == '__main__':
    study_targets()
    study_assets()
