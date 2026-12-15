"""Select the actual summon pool from the installed 106 package. No generic import of cached bundles."""
from pathlib import Path
import hashlib,json,sys,shutil,importlib.util,contextlib
root=Path(__file__).resolve().parents[3]
cache=root/'client/Library/GameCLI/Continuous/cache106'
stage=cache/'selected'
manifest=root/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
def read(p):return json.loads(p.read_bytes())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def config(n):return read(root/f'client/Assets/Data/Jsons/Excels/{n}Config.bytes')['data']
ids={r['HeroID'] for r in config('RecruitCallPool').values()}
heroes={h['ID']:h['FightModel'][0].split('/')[0] for h in read(root/'research/config-study/tables/tbhero.json') if h['ID'] in ids}
assert len(heroes)==len(set(heroes.values()))==41
dest=stage/'research/downloaded-bundles'
dest.mkdir(parents=True,exist_ok=True)
names=[]
for model in heroes.values():
    file,=cache.glob('assets_data_spines_'+model+'_*.bundle')
    names.append('assets_data_spines_'+model+'.bundle')
    if not (dest/file.name).exists():shutil.copyfile(file,dest/file.name)
spec=importlib.util.spec_from_file_location('recover',root/'tools/prebattle-fidelity/recover-assets.py')
tool=importlib.util.module_from_spec(spec)
spec.loader.exec_module(tool)
tool.ROOT=stage
loader=tool.UnityPy.load
tool.UnityPy.load=lambda p:loader(Path(p).read_bytes())
apply='--import' in sys.argv
sys.argv=['recover-assets.py','--manifest',str(manifest),'--base-url','https://res-xqsccc.hy11g.com/WeChat_106_Release',*names]
with (stage/'recovery.log').open('w') as log,contextlib.redirect_stdout(log):tool.main()
rows={}
for i,model in sorted(heroes.items()):
    folder=stage/'extracted-resources/assets/data/spines'/model
    assert (folder/(model+'.atlas.txt')).read_text().strip().splitlines()[0]==model+'.png'
    sources=[folder/(model+s) for s in ['.png','.skel.bytes','.atlas.txt']]
    target=next((p for p in [root/'client/Assets/Data/Scenes'/d/model for d in ('Town/Spine','FirstBattle')] if (p/'Skeleton.asset').is_file()),root/'client/Assets/Data/Scenes/Town/Spine'/model)
    row=dict(model=model,path=target.relative_to(root/'client').as_posix(),hashes={f.name:sha(f) for f in sources})
    rows[i]=row
    if target.exists():
        for f in sources:
            assert sha(target/f.name)==sha(f) or (f.suffix=='.txt' and (target/f.name).read_text()==f.read_text()),f.name
    elif apply:
        target.mkdir()
        for f in sources:shutil.copyfile(f,target/f.name)
    else:print('new',i)
Path(__file__).with_name('recruit-assets.json').write_text(json.dumps(dict(manifest=sha(manifest),heroes=rows),indent=2)+'\n')
print('verified',len(rows))
