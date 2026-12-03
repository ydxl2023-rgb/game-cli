"""Offline read-only event alignment and contact sheets from preserved raw capture."""
from pathlib import Path
from PIL import Image, ImageDraw
import json
import io
import zipfile

here = Path(__file__).resolve().parent
reference = Path('D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261201-210408')
events = json.loads((here/'events.json').read_text(encoding='utf8'))
logs = [json.loads(x) for x in (here/'route.jsonl').read_text(encoding='utf8').splitlines()]
begin = next(x for x in logs if 'MiniwowBattleVisualCapture' in x['args'] and 'Begin' in x['args'])
begin_reply = json.loads(begin['stdout'])['data']['respondedAtUtc']
offset = events[0]['wallTime']-begin['time']
frames = [(float(t),name) for t,name in (line.split('\t') for line in (here/'frames.tsv').read_text(encoding='utf8').splitlines())]
archive = zipfile.ZipFile(here/'raw-frames.zip')
names = {Path(n).name:n for n in archive.namelist()}
mapping = {'captureBeginRespondedAtUtc':begin_reply,'captureBeginCliCompletedWallTime':begin['time'],
 'firstSnapshotWallTime':events[0]['wallTime'],'estimatedCaptureOffset':offset,
 'uncertainty':'CLI completed clocks give approximate offset; match visible event phases, not pixel-exact animation phase.', 'frames':[]}

def frame(t,label):
    actual,name=min(frames,key=lambda p:abs(p[0]-t))
    im=Image.open(io.BytesIO(archive.read(names[name]))).convert('RGB').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    im.save(here/(label+'.png'))
    mapping['frames'].append({'label':label,'targetSeconds':t,'rawSeconds':actual,'rawName':name})
    return im

def sheet(items,path,width=240):
    height=round(width*1600/720)
    out=Image.new('RGB',(width*len(items),height+38),'#222222')
    draw=ImageDraw.Draw(out)
    for n,(label,im) in enumerate(items):
        out.paste(im.resize((width,height)),(n*width,38))
        draw.text((n*width+4,8),label,fill='white')
    out.save(here/path)

timeline=[]
for t in [4.6,5.0,5.6,6.2,7.0,7.8,8.4,8.9,9.4,9.9,10.4,10.9]:
    timeline.append((f'{t:.1f}s',frame(t,'current-'+str(t))))
sheet(timeline[:6],'gather-atlas.png')
sheet(timeline[6:],'departure-atlas.png')
for start,fn in [(58.0,'result-atlas.png'),(61.7,'return-atlas.png'),(35.5,'boss-atlas.png')]:
    sheet([(f'{t:.2f}s',frame(t,'current-'+str(round(t,2)))) for t in [start+i*.15 for i in range(8)]],fn)

for label,sec,current_t in [('map',243724,2.8),('gather',252322,7.9),('result',306283,58.55),('loading',308000,62.4)]:
    ref=Image.open(reference/f'full-frame-000{sec}ms.png').convert('RGB')
    cur=frame(current_t,'paired-'+label)
    sheet([(f'Reference {sec/1000}s',ref),(f'Current {current_t}s',cur)],'pair-'+label+'.png',360)
    if label in ['gather','result']:
        for kind,box in ([('profession',(10,1260,710,1390))] if label=='gather' else [('profession',(10,840,710,1005)),('reward',(30,1070,690,1225))]):
            a=ref.crop(box);b=cur.crop(box)
            out=Image.new('RGB',(a.width,a.height*2+36),'#222222');out.paste(a,(0,18));out.paste(b,(0,a.height+36));d=ImageDraw.Draw(out);d.text((0,0),'Reference',fill='white');d.text((0,a.height+18),'Current',fill='white');out.save(here/f'roi-{label}-{kind}.png')
(here/'event-alignment.json').write_text(json.dumps(mapping,indent=2),encoding='utf8')
print(json.dumps({'offset':offset,'frames':len(mapping['frames'])}))
