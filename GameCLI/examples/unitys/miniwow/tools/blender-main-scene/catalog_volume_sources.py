from pathlib import Path
import json, numpy as np
from PIL import Image,ImageDraw
OUT=Path(__file__).resolve().parent;P=OUT.parent/'main-scene'
D=json.loads((P/'scene.json').read_text(encoding='utf8'));N={n['id']:n for n in D['nodes']};M={m['id']:json.loads((P/m['file']).read_text()) for m in D['meshes']};MAT={m['id']:m for m in D['materials']};T={t['id']:t for t in D['textures']};cache={}
def world(i):
 if i in cache:return cache[i]
 n=N[i];q=n['rotation'];x,y,z,w=[q[k] for k in 'xyzw'];a=np.eye(4);a[:3,:3]=np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],[2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],[2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])@np.diag([n['scale'][k] for k in 'xyz']);a[:3,3]=[n['position'][k] for k in 'xyz'];cache[i]=world(n['parent'])@a if n['parent'] in N else a;return cache[i]
def active(i):return N[i]['active'] and (active(N[i]['parent']) if N[i]['parent'] in N else True)
rows=[];unique={};images={};(OUT/'volume-reference').mkdir(exist_ok=True)
for n in N.values():
 if not active(n['id']) or n.get('mesh') not in M or not n.get('rendererEnabled',True):continue
 mesh=M[n['mesh']];v=np.array(mesh['vertices']).reshape(-1,3);v=(world(n['id'])@np.column_stack([v,np.ones(len(v))]).T).T[:,:3];lo=v.min(0);hi=v.max(0);c=(lo+hi)/2
 if c[1]<29 or c[1]>90:continue
 if not (-85<c[0]<25 and -35<c[2]<80) and n['id'] not in ['854','846']:continue
 mat=MAT[n['materials'][0]];tex=T.get(mat.get('texture'))
 if not tex:continue
 uv=np.array(mesh['uv']).reshape(-1,2);mn=uv.min(0);mx=uv.max(0);key=n['mesh']+'_'+mat['texture']
 if key not in unique:
  unique[key]=len(unique);im=Image.open(P/tex['file']);rect=(int(mn[0]*im.width),int((1-mx[1])*im.height),int(mx[0]*im.width),int((1-mn[1])*im.height));crop=im.crop(rect);crop.save(OUT/'volume-reference'/f'{unique[key]:03}.png');images[unique[key]]=crop
 rows.append({'node':n['id'],'name':n['name'],'mesh':n['mesh'],'material':n['materials'][0],'catalog':unique[key],'worldMatrix':world(n['id']).tolist(),'minUnity':lo.tolist(),'maxUnity':hi.tolist(),'sizeUnity':(hi-lo).tolist(),'uvMin':mn.tolist(),'uvMax':mx.tolist(),'textureFile':str(P/tex['file'])})
(OUT/'volume-source-catalog.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
for page in range((len(unique)+47)//48):
 canvas=Image.new('RGB',(1200,900),'#777777');dr=ImageDraw.Draw(canvas)
 for idx in range(page*48,min((page+1)*48,len(unique))):
  im=images[idx].copy();im.thumbnail((140,125));x=(idx%48)%8*150;y=(idx%48)//8*150;canvas.paste(im,(x,y+23),im if im.mode=='RGBA' else None);row=next(r for r in rows if r['catalog']==idx);dr.text((x+3,y+3),str(idx)+' | '+row['node'][:14],fill='white')
 canvas.save(OUT/f'volume-catalog-{page}.png')
print('instances',len(rows),'unique',len(unique))
