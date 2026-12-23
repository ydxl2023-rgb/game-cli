"""Independent Editor timeline, read-only. Run after Unity has exited."""
from pathlib import Path
from statistics import median,quantiles
import csv,struct,json,hashlib
here=Path(__file__).resolve().parent
root=Path("C:/MWPerf22/editorPlay")
launch=json.loads((root/'launch.json').read_bytes())
v=json.loads((root/'verified.json').read_bytes())
assert v["isolated"] and v["integrity"]=="ok"
frames=list(struct.iter_unpack("<iiddii28qdd",(root/"frames.bin").read_bytes()))
assert all(f[0]==i+1 and abs(f[2]-(frames[i-1][2] if i else 0)-f[3]/1000)<1e-7 for i,f in enumerate(frames))
notes=(root/"notes.tsv").read_text(encoding='utf-8-sig').splitlines()
actions={int(r[1]):r for ln in notes if (r:=ln.split('\t'))[0]=='action'}
wnd=[x for x in notes if x.startswith("window ")]
assert len(actions)==len(wnd)==21 and 'check\t12\tcheck Home\tTrue' in notes
with (root/"system.csv").open() as f: osdata=list(csv.DictReader(f))
out=dict(pid=launch[3],os_samples=len(osdata),os_fg=sum(int(r['foreground'])==launch[3] for r in osdata),frames=len(frames),
         elapsed=frames[-1][2],mono_max=max(f[7] for f in frames),heap_max=max(f[8] for f in frames),
         max_mono_frame=max(frames,key=lambda f:f[7])[0],periods={})
for step in range(1,21):
    start=int(actions[step][3])
    end=int(actions[step+1][3])
    g=frames[start:end]
    assert all(f[1]==step for f in g)
    def report(h):
        d=[f[3] for f in h]
        return dict(n=len(h),sec=sum(d)/1000,fps=len(d)*1000/sum(d),median=median(d),p95=quantiles(d,n=100,method='inclusive')[94],max=max(d),
                   mono_min=min(f[7] for f in h),mono_peak=max(f[7] for f in h),heap=max(f[8] for f in h),
                   focus=sum(f[4] for f in h),gc=h[-1][5]-frames[h[0][0]-2][5],main_median=median(f[11] for f in h)/1e6,
                   editor_median=median(f[29] for f in h)/1e6)
    result=dict(cmd=actions[step][4],ending_window=wnd[step],**report(g))
    if 14<=step<=18:
        result['interior']=report([f for f in g if f[2]-frames[start-1][2]>1 and frames[end-1][2]-f[2]>1])
    out['periods'][step]=result
    if step>=14:print(step,result)
out["hashes"]={file:hashlib.sha256((root/file).read_bytes()).hexdigest() for file in ['game.log','notes.tsv','launch.json','system.csv','steps.tsv','verified.json','frames.bin']}
print({k:v for k,v in out.items() if k not in ['periods','hashes']})
(here/'editor_check.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
table=here.parent/'core/data/editorPlay/steps.csv'
with table.open(encoding='utf-8-sig') as file:
    published={int(r['step']):r for r in csv.DictReader(file)}
for i,result in out['periods'].items():
    checked={key:result[key] for key in ('n','fps','max','gc','p95')}
    checked.update(elapsed=result['sec'],p50=result['median'],focus=result['focus']/result['n'],
                   monoPeak=result['mono_peak']/2**20,heapPeak=result['heap']/2**20)
    for col,value in checked.items():
        assert abs(float(published[i][col])-value)<.0000051,(i,col,value)
out['hashes']['steps.csv']=hashlib.sha256(table.read_bytes()).hexdigest()
out['checked_periods']=len(out['periods'])
(here/'editor_check.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
