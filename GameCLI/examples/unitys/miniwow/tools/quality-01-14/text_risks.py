import re,json,pathlib
from collections import Counter
import csv,math,ast
widgets=pathlib.Path(__file__).resolve().parents[2]/'client/Assets/Data/Widgets'
def walk(p):
 global get
 chunks=re.split(r'^--- !u!\d+ &(-?\d+)\n',p.read_text(encoding='utf8'),flags=re.M)
 obj=dict(zip(chunks[1::2],chunks[2::2]))
 def get(s,key):
    x=re.search(r'  '+key+r': (.*)',s);return x[1] if x else ''
 def fid(s,key):return get(s,key)[9:-1]
 names={k:get(s,'m_Name') for k,s in obj.items() if s.startswith('GameObject:')}
 tr={k:s for k,s in obj.items() if s.startswith('RectTransform:')}
 for k,s in tr.items():
    nm=names.get(fid(s,'m_GameObject'),'')
    parent=names.get(fid(tr.get(fid(s,'m_Father'),''),'m_GameObject'))
    if not nm: continue
    yield nm,parent,s,[o for o in (obj[g] for g in re.findall('component: {fileID: (\\d+)}',obj[fid(s,'m_GameObject')])) if 'm_FontData:' in o or 'm_Sprite:' in o]

def xy(v):
 return tuple(map(float,re.findall(r'[: ](-?[\d.]+)',v)))
entries=[]
count=Counter()
for p in sorted(widgets.rglob('*.prefab')):
 count['files']+=1
 for nm,pa,s,cc in walk(p):
  if not cc:continue
  w=xy(get(s,'m_SizeDelta'))
  if len(w)!=2:continue
  x,y=w
  for o in cc:
   if 'm_FontData:' not in o:continue
   count['text']+=1
   text=get(o,'m_Text')
   if text.startswith('"') and text.endswith('"'):
    try:text=json.loads(text)
    except ValueError:continue
   if not text or '\n' in text or len(text)>27 or not re.search('[\u4e00-\u9fff]',text):continue
   f=int(get(o,'  m_FontSize'))
   if get(o,'  m_BestFit')=='1':continue
   a,b=xy(get(s,'m_AnchorMin')),xy(get(s,'m_AnchorMax'))
   if not a or not b:continue
   units=sum(.52 if ord(c)<128 else 1 for c in re.sub('<[^>]+>','',text))
   issue=[]
   if a[1]==b[1] and 0<y<.97*f:issue.append('字高大于框高')
   if a[0]==b[0] and 0<x<units*f*.94 and 0<y<1.85*f and a[1]==b[1]:
     issue.append('估算单行超宽' if get(o,'  m_HorizontalOverflow')=='1' else '可能折行')
   if issue:entries.append([p.relative_to(widgets).as_posix(),pa,nm,text,f,x,y,','.join(issue)])
print(count,len(entries))
with pathlib.Path(__file__).with_suffix('.csv').open('w',encoding='utf-8-sig',newline='') as stream:
 w=csv.writer(stream);w.writerow(['页面','父层','控件','预制文本','字号','宽','高','静态风险，需实机判断']);w.writerows(entries)
