"""Screen raw recorder checksums. Long identical runs require visual review, never auto-pass."""
import csv,re,sys
from pathlib import Path
from itertools import groupby
here=Path(__file__).resolve().parent
root=here.parents[1]/'client/Library/GameCLI/Continuous'
rows=[]
for run in sorted(root.glob('quality-qa[34]*-*/*')):
    if not (run/'duration.json').exists():continue
    for log in sorted(run.rglob('ffmpeg.log')):
        pairs=re.findall(r'pts_time:([\d.]+)[^\n]*? checksum:([0-9A-F]+)',log.read_text(errors='replace'))
        if not pairs:continue
        groups=[list(g) for _,g in groupby(pairs,key=lambda p:p[1])]
        duration=lambda g:float(g[-1][0])-float(g[0][0])
        longest=max(groups,key=duration)
        row=[run.parent.name,log.parent.name,len(pairs),len(set(p[1] for p in pairs)),
             longest[0][0],longest[-1][0],round(duration(longest),3)]
        rows.append(row)
        if row[-1]>=3:print(*row)
with (here/'batch-frame-audit.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['mode','clip','frames','distinctChecksums','staticStart','staticEnd','seconds'])
    w.writerows(rows)

