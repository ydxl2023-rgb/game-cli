from pathlib import Path
import sys,csv,json,re,hashlib
from PIL import Image
here=Path(__file__).resolve().parent
root=here.parents[1]
sys.path.insert(0,str(here.parent/'first-battle/fidelity/exact'))
import decode_ui as d
def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def guid(p):
    return re.search(r'^guid: (\w+)',Path(str(p)+'.meta').read_text(),re.M)[1]
base=root/'client/Assets/Data'
call=(base/'Widgets/Recruit/UIRecruitCall.prefab').read_text()
heroes=json.loads((here.parent/'continuous-01-14/results/recruit-assets.json').read_bytes())['heroes']
pool=json.loads((base/'Jsons/Excels/RecruitCallPoolConfig.bytes').read_bytes())['data']
assert {v['HeroID'] for v in pool.values()}==set(map(int,heroes))
with (here/'assets.csv').open('w',newline='',encoding='utf-8-sig') as f:
    w=csv.writer(f)
    w.writerow(['id','file','sha256','match','atlasAlphaBounds','metaSHA','referenceChain'])
    for k,v in heroes.items():
        folder=root/'client'/v['path']
        chain=[folder/(v['model']+'.png'),folder/'Skeleton.mat',folder/'Atlas.asset',folder/'Skeleton.asset']
        ok=all(guid(p) in q.read_text() for p,q in zip(chain,chain[1:])) and guid(chain[-1]) in call
        for name,h in v['hashes'].items():
            p=folder/name
            source=root/'client/Library/GameCLI/Continuous/cache106/selected/extracted-resources/assets/data/spines'/v['model']/name
            assert sha(source)==h and (sha(p)==h or (name.endswith('.txt') and source.read_text()==p.read_text()))
            b=Image.open(p).convert('RGBA').getchannel('A').getbbox() if name.endswith('.png') else ''
            w.writerow([k,name,sha(p),sha(p)==h,b,sha(Path(str(p)+'.meta')),ok])
with (here/'fairy.csv').open('w',newline='',encoding='utf-8-sig') as f:
    w=csv.writer(f)
    w.writerow(['package','sha256','name','id','width','height','children','controllers','transitions'])
    for package in ('common','level','building','groupbattle','main','activity','fund','consumable','hero','task','shop','forge','mall','tax','guide','login','loading','commonbattle'):
        if not (root/f'extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes').exists():continue
        i=d.load_package(package)
        for row in d.ITEMS[i].values():
            if row['kind']!=3:continue
            c=d.component(row)
            w.writerow([package,d.PACKAGES[i]['sha256'],row['name'],row['id'],row['width'],row['height'],*[len(c[t]) for t in ('children','controllers','transitions')]])

