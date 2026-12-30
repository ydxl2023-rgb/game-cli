import json,csv,subprocess,pathlib
for i,m in enumerate(csv.DictReader(open('movies.csv',encoding='utf-8-sig'))):
 if i<64:continue
 d=pathlib.Path('../../client/Library/GameCLI/Joint5357')/m['run']
 a=[float(x.split()[0]) for x in (d/'capture/video-timestamps.tsv').read_text().splitlines()]
 b=sorted(float(x) for x in subprocess.check_output(['../../../../../.codex/skills/analyze-video/bin/ffprobe.exe','-v','error','-select_streams','v:0','-show_entries','packet=pts_time','-of','csv=p=0',str(d/'capture/capture.mp4')]).decode().splitlines())
 print(i,len(b),a==b,max(abs(x-y) for x,y in zip(a,b)))
 if i in [72,70]:
  for f in sorted(d.glob('ledger*.json')):
   print(f.name,[v[:125] for k,v in json.loads(f.read_bytes()).items() if 'arena' in k])
