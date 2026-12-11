import json,hashlib,subprocess,sys
from pathlib import Path
ROOT=Path('D:/sv_client/game-cli/GameCLI');P=ROOT/'examples/unitys/miniwow';OUT=P/'client/Library/GameCLI/HospitalSystem/media-r2/candidate09';FF=ROOT/'.codex/skills/analyze-video/bin/ffmpeg.exe'
sys.path.insert(0, str(P / 'tools/editor-background'))
from window_recording import reuse_video
for stamp,label in [x.split(':') for x in sys.argv[1:]]:
 run=P/f'client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-{stamp}-party-hospital-boundary';man=next(run.glob('*raw-manifest.json'));d=json.loads(man.read_text(encoding='utf-8'));source=Path(d['source']);assert(source/'done').exists();bad=[]
 if d.get('captureKind') == 'window-video':
  meta = reuse_video(man, OUT / f'candidate09-{label}.mp4')
  meta.update(candidate='candidate09', run=str(run), orientation='upright direct window capture; no vflip', verifiedSourceFiles=len(d['files']), sourceMismatches=[])
  (OUT / f'candidate09-{label}-encode.json').write_text(json.dumps(meta, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
  print(label, meta['frames'], meta['seconds'])
  continue
 for f in d['files']:
  p=source/f['name'];b=p.read_bytes()
  if len(b)!=f['size'] or hashlib.sha256(b).hexdigest()!=f['sha256']:bad.append(f['name'])
 assert not bad,bad
 frames=[x.split('\t') for x in (source/'frames.tsv').read_text().splitlines() if x.strip()];entries=[]
 for i,row in enumerate(frames):
  entries.append("file '"+(source/row[1]).as_posix().replace("'","'\\''")+"'");entries.append('duration '+str(max(.001,float(frames[i+1][0])-float(row[0])) if i+1<len(frames) else .05))
 concat=OUT/f'candidate09-{label}-vfr.txt';concat.write_text('\n'.join(entries)+'\n',encoding='utf-8');video=OUT/f'candidate09-{label}.mp4'
 subprocess.run([str(FF),'-y','-v','error','-f','concat','-safe','0','-i',str(concat),'-vf','vflip','-fps_mode','vfr','-c:v','libx264','-bf','0','-preset','fast','-crf','23','-pix_fmt','yuv420p',str(video)],check=True)
 probe=json.loads(subprocess.check_output([str(FF.with_name('ffprobe.exe')),'-v','error','-show_entries','format=duration:stream=width,height,nb_frames','-of','json',str(video)]));meta=dict(candidate='candidate09',run=str(run),source=str(source),sourceManifest=str(man),verifiedSourceFiles=len(d['files']),sourceMismatches=bad,frames=len(frames),sourceIndexSHA256=hashlib.sha256((source/'frames.tsv').read_bytes()).hexdigest(),video=str(video),sha256=hashlib.sha256(video.read_bytes()).hexdigest(),probe=probe,orientation='vflip only; originals preserved',timeModel='TSV VFR, B frames disabled, no gaps omitted')
 (OUT/f'candidate09-{label}-encode.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(label,len(frames),probe['format']['duration'])
