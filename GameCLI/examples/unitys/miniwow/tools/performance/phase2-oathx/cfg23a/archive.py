from pathlib import Path
import csv,json,hashlib,zipfile
q=Path(__file__).resolve().parent
root=Path('C:/MWCfg23a')
z=Path('D:/mwcfg23a')
def sha(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
def raw():
    files={'game.log','config.tsv','tables.tsv','notes.tsv','steps.tsv','frames.bin','system.csv','launch.json','provenance.json','verified.json'}
    dest=q/'raw'
    dest.mkdir(exist_ok=True)
    for p in sorted(root.iterdir()):
        if not p.is_dir() or not (p/'verified.json').exists():continue
        with zipfile.ZipFile(dest/(p.name+'.zip'),'x',zipfile.ZIP_DEFLATED) as out:
            for d in [p,p/'previous']:
                if not d.exists():continue
                assert 'FAIL' not in (d/'notes.tsv').read_text('utf-8-sig')
                v=json.loads((d/'verified.json').read_bytes())
                assert v['isolated'] and v['integrity']=='ok'
                for name in sorted(files):out.write(d/name,(d/name).relative_to(p))
        with zipfile.ZipFile(dest/(p.name+'.zip')) as fp:assert fp.testzip() is None
def verify():
    original=json.loads(Path('tools/performance/phase1-game/p123a/projectfinal.json').read_bytes())
    selected=[k for k in original if k.startswith(('Assets/Data/Jsons/Excels/','Assets/Scripts/Config/','LocalPackages/')) or k=='Assets/Scripts/GamePlugin.cs']
    assert all(sha(Path('client')/k)==original[k] for k in selected)
    cfg=[Path('D:/mwp123a/A6/Audit_Data/StreamingAssets/miniwow_config')]+[z/name/'Audit_Data/StreamingAssets/miniwow_config' for name in ['A1','A2','A3','A4']]
    assert len(set(map(sha,cfg)))==1
    guards=[p for p in q.glob('*.json') if p.name.endswith(('before.json','after.json','final.json'))]
    assert all(json.loads(p.read_bytes())['match'] for p in guards)
    print('unchanged',len(selected),'guards',len(guards),'bundle',sha(cfg[0]))
    with (q/'manifest.csv').open('x',encoding='utf8',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(['file','bytes','sha256'])
        for f in sorted(q.rglob('*')):
            if f.is_file() and f.name!='manifest.csv':w.writerow([f.relative_to(q).as_posix(),f.stat().st_size,sha(f)])
if __name__=='__main__':raw();verify()
