"""Run from miniwow. Read only. YooAsset record format per tools/prebattle-fidelity/recover-assets.py, FGUI per tools/home-ui/analyze.py."""
from pathlib import Path as P
from collections import Counter,defaultdict
import sys,struct,re,hashlib,csv,json,subprocess
sys.path.insert(0,'tools')
from fairy_catalog import Reader
O=P(__file__).resolve().parent
def write(name,fields,rows):
 with (O/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
  w=csv.writer(f);w.writerow(fields.split());w.writerows(rows)
def rg(roots,patterns):
 return sorted(P(x) for x in subprocess.check_output(['rg','--files','--no-ignore',*roots,*sum((['-g',p] for p in patterns),[])],encoding='utf8').splitlines())
def manifest(p):
 d=p.read_bytes();m={}
 for match in re.finditer(rb'[\w./-]+\.bundle',d):
  e=match.end()
  if d[e+4:e+6]!=b'\x20\0':continue
  n=struct.unpack_from('<H',d,match.start()-2)[0]
  key=d[e-n:e].decode()
  assert n==len(match.group()) and key not in m
  m[key]=(d[e+6:e+38].decode(),struct.unpack_from('<q',d,e+48)[0])
 return m
def components(b,p):
 r=Reader(b);assert r.read('I')==0x46475549
 ver=r.read('I');assert not r.read('B')
 pid,name=r.string(),r.string();r.pos+=20;st=r.pos
 r.seek(st,4);r.strings=[r.string() for _ in range(r.read('I'))]
 if r.seek(st,5):
  for _ in range(r.read('I')):
   i=r.read('H');r.strings[i]=r.string(r.read('I'))
 r.seek(st,1)
 for _ in range(r.read('H')):
  length=r.read('I');end=r.pos+length
  k,ii,n=r.read('B'),r.s(),r.s();r.s();r.s();r.read('B')
  w,h=r.read('i'),r.read('i');u='ui://'+pid+ii
  assert u not in items
  items[u]=[name,n,'ui://'+name+'/'+str(n),k,w,h,p.as_posix()]
  if k==3:
   ext=r.read('B');size=r.read('I');q=Reader(b[r.pos:r.pos+size]);q.strings=r.strings
   ctrl=[];children=[];refs=set();trans=[]
   if q.seek(0,1):
    for j in range(q.read('H')):
     sz=q.read('H');cs=q.pos;q.seek(cs,0);cn=q.s();q.seek(cs,1)
     pages=[(q.s(),q.s()) for z in range(q.read('H'))]
     ctrl.append([cn,pages]);q.pos=cs+sz
   if q.seek(0,2):
    for j in range(q.read('H')):
     sz=q.read('H');cs=q.pos;q.seek(cs,0)
     t,src,pk,id_,cn=q.read('B'),q.s(),q.s(),q.s(),q.s()
     xy=[q.read('i'),q.read('i')];link='ui://'+(pk or pid)+src if src else None
     if link:refs.add(link)
     def url(x):
      if x and x.startswith('ui://'):refs.add(x)
     if t in [4,6,7,8] and q.seek(cs,5):url(q.s())
     if t==10 and q.seek(cs,8):
      url(q.s())
      for l in range(q.read('H')):
       sl=q.read('H');last=q.pos+sl;url(q.s());q.s();q.s();url(q.s());url(q.s());q.pos=last
     children.append([cn,t,xy,link]);q.pos=cs+sz
   if q.seek(0,5):
    for j in range(q.read('H')):
     sz=q.read('H');cs=q.pos;trans.append(q.s());q.pos=cs+sz
   comp[u]=[name,n,w,h,ctrl,children,trans,sorted(refs)]
  r.pos=end
def js(x):return json.dumps(x,ensure_ascii=False,separators=(',',':'))
if __name__=='__main__':
 import UnityPy
 roots=['tools','research','extracted-resources','client/Library/GameCLI']
 idx=defaultdict(list)
 for p in rg(roots,['*.bundle']):idx[p.name].append(p)
 a,b=map(manifest,sorted(P('research/chapter-two-original').glob('DefaultPackage_106.*.bytes')))
 items={};comp={};bundles=[];ui=Counter()
 for name,(md,size) in a.items():
  fn=name[:-7]+'_'+md+'.bundle';ps=idx[fn];ok=False
  for p in ps:
   raw=p.read_bytes()
   if len(raw)==size and hashlib.md5(raw).hexdigest()==md:ok=True;break
  group=name.split('_')[2] if name.count('_')>=2 else 'misc'
  count=0
  if ok and name.startswith('assets_data_ui_atlas_'):
   for obj in UnityPy.load(raw).objects:
    if obj.type.name!='TextAsset':continue
    z=obj.read().m_Script
    data=z.encode('utf8','surrogateescape') if isinstance(z,str) else bytes(z)
    if data.startswith(b'FGUI'):components(data,p);count+=1
   ui[count]+=1
  bundles.append([name,group,md,size,b.get(name,('',))[0],int(ok),len(ps),p.as_posix() if ok else '',count])
 for name in sorted(set(b)-set(a)):bundles.append([name,'新版增量','',0,b[name][0],'','', '', ''])
 first=next(P('extracted-resources/_unmapped').glob('*/TextAsset/FirstPackage_fui*.bytes'));components(first.read_bytes(),first)
 print(len(a),len(b),Counter(x[5] for x in bundles),ui,len(items),len(comp),len(set(x[0] for x in items.values())))
 write('asset-bundles','bundle group md5_1278 bytes md5_1075 verified copies path fgui',bundles)
 aliases={x[2]:u for u,x in items.items()}
 write('asset-fgui','url package name alias type width height source',([u,*x] for u,x in items.items()))
 write('asset-components','url package name width height controllers children transitions references unresolved',([u,*x[:4],*map(js,x[4:]),js([z for z in x[-1] if z not in aliases and z not in items])] for u,x in comp.items()))
 urls=[]
 def walk(v,field):
  if isinstance(v,dict):
   for k,x in v.items():walk(x,field+'.'+k)
  elif isinstance(v,list):
   for i,x in enumerate(v):walk(x,field+'['+str(i)+']')
  elif isinstance(v,str) and v.startswith('ui://'):
   url=aliases.get(v,v);urls.append([tab.stem,key,field,v,url if url in items else ''])
 for tab in sorted(P('research/config-study/tables').glob('*.json')):
  for i,x in enumerate(json.loads(tab.read_text(encoding='utf-8-sig'))):
   key=x.get('ID',x.get('TaskID','index:'+str(i))) if isinstance(x,dict) else 'index:'+str(i)
   walk(x,'')
 write('asset-config-links','table key field raw resolved',urls)
 print('unresolved',Counter(x[0] for x in urls if not x[-1]))

