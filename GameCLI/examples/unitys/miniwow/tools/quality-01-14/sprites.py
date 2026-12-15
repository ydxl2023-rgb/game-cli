"""Check serialized Sprite references, import mode and nine-slice bounds."""
from pathlib import Path
import csv,re,hashlib,sys
from PIL import Image
here=Path(__file__).parent
assets=here.parents[1]/'client/Assets'
meta={}
for p in assets.rglob('*.meta'):
    with p.open(encoding='utf-8-sig',errors='replace') as f:
        m=re.search(r'guid: (\w+)',f.read(180))
        if m:meta[m[1]]=p
data=[]
cache={}
for p in sorted((assets/'Data/Widgets').rglob('*.prefab')):
    s=p.read_text(encoding='utf-8-sig')
    for guid,t in re.findall(r'  m_Sprite: \{fileID: \d+, guid: (\w+), type: \d+\}\s+m_Type: (\d+)',s):
        if guid not in cache:
            fields=['']*7
            if guid in meta:
                f=meta[guid].with_suffix('')
                raw=meta[guid].read_text()
                fields[0]=f.relative_to(assets).as_posix()
                if f.suffix.lower() in ('.png','.jpg','.jpeg'):
                    with Image.open(f) as im:
                        fields[1]=im.size
                        fields[2]=im.convert('RGBA').getchannel('A').getbbox()
                    fields[3]=hashlib.sha256(f.read_bytes()).hexdigest()
                    fields[4]=re.search(r'spriteMode: (\d+)',raw)[1]
                    fields[5]=re.search(r'maxTextureSize: (\d+)',raw)[1]
                    border=re.search(r'spriteBorder: \{(.*?)\}',raw)
                    if border:fields[6]=list(map(float,re.findall(r': (-?[\d.]+)',border[1])))
            cache[guid]=fields
        path,size,alpha,h,mode,limit,b=cache[guid]
        reason=''
        if not path:reason='外部或未定位'
        elif not size:reason='非独立位图'
        elif not alpha:reason='全透明'
        elif mode=='1' and t=='1':
            if not b or not any(b):reason='九宫格无边界'
            elif b[0]+b[2]>size[0] or b[1]+b[3]>size[1]:reason='边界超图'
        data.append([p.stem,guid,t,*cache[guid],reason])
with (here/('sprites-after.csv' if '--after' in sys.argv else 'sprites.csv')).open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['widget','guid','type','path','pixels','alpha','sha256','mode','limit','border','flag'])
    w.writerows(data)
print(len(data),len(cache))
