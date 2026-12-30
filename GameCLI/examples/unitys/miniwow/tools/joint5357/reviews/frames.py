import bisect,io,csv,hashlib,json,imageio_ffmpeg,subprocess,sys,concurrent.futures
from pathlib import Path
from PIL import Image,ImageDraw
read=lambda n:list(csv.DictReader(open(n+'.csv',encoding='utf-8-sig')))
M,H,L=map(read,['movies','hits','ledger'])
root=Path('../../client/Library/GameCLI/Joint5357')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def run(i):
 m=M[i]; d=root/m['run']; f=d/'capture'; video=f/'capture.mp4'; pts=f/'video-timestamps.tsv'
 ts=[float(x.split()[0]) for x in pts.read_text().splitlines()]
 assert sha(video)==m['video'] and sha(pts)==m['pts'] and len(ts)==int(m['frames']) and all(a<b for a,b in zip(ts,ts[1:]))
 for l in L:
  if l['run']==d.name:
   assert sha(d/l['file'])==l['sha256']
   t=json.loads(json.loads((d/l['file']).read_bytes())['task.taskcollectionentity.chapterid'])
   assert str(t['chapterId'])==l['chapter'] and all(l[str(x['id'])]==str(x['progress'])+'/'+str(x['status']) for x in t['tasks'] if str(x['id']) in l)
 picks={0,len(ts)-1,len(ts)//2}
 for h in H:
  if h['run']!=d.name: continue
  x=json.loads((d/h['request']).read_bytes())
  if h['ok']=='True':
   z=(x['stamp']-621355968000000000)/1e7-json.loads((f/'clock.json').read_bytes())['inputStartUnix']
   k=bisect.bisect_right(ts,z)-1
   assert k==int(h['frame']) and x['accepted'] and x['dispatched'] and x['handler']==h['handler'] and x['hit']==h['hit']
   picks.update([k,min(len(ts)-1,k+19)])
 if i in [7,65]:picks.update(range(0,len(ts),27))
 if i in [9,10,12,16,23,43,46,53,56,57,64,66]:picks.update(range(0,len(ts),max(1,len(ts)//13)))
 if i in [6,64,65,66]: 
  for h in H:
   if h['run']==d.name and h['frame']:picks.update(int(h['frame'])+n for n in [-1,1,2,5,9] if 0<=int(h['frame'])+n<len(ts))
 picks=sorted(picks); w=172;ht=382
 filt='+'.join('eq(n\\,%s)'%n for n in picks)
 data=subprocess.check_output([imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-threads','3','-i',str(video),'-vf','select='+filt+',scale=172:382:force_original_aspect_ratio=decrease,pad=172:382:(ow-iw)/2:0','-fps_mode','passthrough','-pix_fmt','rgb24','-f','rawvideo','-'])
 b=w*ht*3; assert len(data)==b*len(picks)
 out=Image.new('RGB',(w*len(picks),ht+18))
 for n,k in enumerate(picks):
  out.paste(Image.frombytes('RGB',(w,ht),data[n*b:(n+1)*b]),(w*n,18));ImageDraw.Draw(out).text((w*n,1),f'{i} / {k} / {ts[k]:.3f}')
 out.save('reviews/%s.jpg'%i,quality=90)
 return [i,d.name,len(ts),max(b-a for a,b in zip(ts,ts[1:])),','.join('%.3f'%ts[k] for k in picks)]
if __name__=='__main__':
 with concurrent.futures.ThreadPoolExecutor(4) as pool,open('reviews/review.csv','w',newline='') as fp:
  writer=csv.writer(fp);writer.writerow(['index','run','frames','maxInterval','localSeconds'])
  for row in pool.map(run,[64,65,66,67,6,7]+[i for i in range(64) if i not in (6,7)]):writer.writerow(row);fp.flush()
