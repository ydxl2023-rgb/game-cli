"""Read-only batch cross-check of every authored widget referencing a bordered sprite."""
import csv,re,sys,json
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]/'client'
manifest=json.loads((here.parent/'ui-polish/slice-borders.json').read_bytes())
paths={r['path'] for r in manifest}
out=[]
sprites={}
for path in (root/'Assets/Data/Widgets').rglob('*.png.meta'):
    raw=path.read_text(encoding='utf-8-sig')
    border=re.search(r'spriteBorder: \{(.+?)\}',raw)
    if border and any(float(x) for x in re.findall(r': (-?[\d.]+)',border[1])):
        sprites[re.search(r'guid: (\w+)',raw)[1]]=path.with_suffix('').relative_to(root).as_posix()
for path in sorted((root/'Assets/Data/Widgets').rglob('*.prefab')):
    s=path.read_text(encoding='utf-8-sig')
    objs=re.split(r'^--- !u!',s,flags=re.M)
    names={o.splitlines()[0].split('&')[-1]:re.search('  m_Name: (.*)',o)[1] for o in objs if o.startswith('1 &') and '  m_Name: ' in o}
    for o in objs:
        m=re.search(r'm_Sprite: \{fileID: \d+, guid: (\w+), type: \d+\}\s+m_Type: (\d+)',o)
        if not m or m[1] not in sprites:continue
        guid=m[1]
        name=names[re.search(r'm_GameObject: \{fileID: (\d+)',o)[1]]
        ppu=re.search(r'm_PixelsPerUnitMultiplier: ([\d.]+)',o)
        out.append([path.stem,name,sprites[guid],m[2],ppu[1] if ppu else '',int(sprites[guid] in paths)])
with (here/('slices-'+sys.argv[1]+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['widget','node','path','type','multiplier','manifest'])
    w.writerows(out)
print(len(out),sum(r[3]=='0' for r in out))

