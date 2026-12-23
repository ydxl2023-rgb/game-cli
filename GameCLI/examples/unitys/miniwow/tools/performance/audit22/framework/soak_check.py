"""Read-only second reduction, independent of core and pandas. Run with python -B soak_check.py."""
import csv, json, struct, hashlib
from statistics import mean, median, quantiles, linear_regression
from pathlib import Path
from collections import defaultdict

here=Path(__file__).resolve().parent
raw=Path("C:/MWPerf22/soak113")
core=here.parent/"core"
tables=core/"data/soak113"
MiB=2**20

def rows(file):
    with file.open(encoding="utf-8-sig",newline="") as f:
        return list(csv.DictReader(f))

def j(file):
    return json.loads(file.read_bytes())

def verify(row, values):
    for key, val in values.items():
        assert abs(float(row[key])-val) <= .00000051,(key,row[key],val)

def timing(g):
    d=sorted(f[3] for f in g)
    q=quantiles(d,n=100,method="inclusive")
    return dict(n=len(g),elapsed=sum(d)/1000,fps=1000/mean(d),max=d[-1],
                p50=median(d),p95=q[94],p99=q[98],gt50=sum(v>50 for v in d),
                focus=mean(f[4] for f in g),gc=sum(f[5]-frames[f[0]-2][5] for f in g),
                wait=mean(f[31] for f in g)/1e6,main=mean(f[11] for f in g)/1e6)

launch=j(raw/"launch.json")
pid=launch[3]
frames=list(struct.iter_unpack("<iiddii28qdd",(raw/"frames.bin").read_bytes()))
notes=[line.split("\t") for line in (raw/"notes.tsv").read_text(encoding="utf-8-sig").splitlines()]
actions={int(r[1]):r for r in notes if r[0]=="action"}
checkpoints=[r for r in actions.values() if r[4]=="count" and int(r[1])<next(int(t[1]) for t in actions.values() if t[4]=="ReturnToLogin")]
for step,row in actions.items():
    frame=frames[int(row[3])-1]
    assert abs(frame[2]-float(row[2]))<1e-6 and frame[1]==step-1
start,stop=map(lambda r:int(r[3]),(checkpoints[0],checkpoints[-1]))
window=frames[start:stop]
osdata=[{k:float(v) for k,v in row.items()} for row in rows(raw/"system.csv")]
for prev,row in zip(osdata,osdata[1:]):
    row["dCPU"]=(row["cpu"]-prev["cpu"])/(row["sec"]-prev["sec"])
offset=osdata[-1]["sec"]-frames[-1][2]
t0,t1=float(checkpoints[0][2])+offset,float(checkpoints[-1][2])+offset
report={"hashes":{file.name:hashlib.sha256(file.read_bytes()).hexdigest() for file in
        [core/'details.py',core/'run.py',raw/'threads.csv',raw/'names.json',*sorted(raw.glob("objects*.tsv"))]},
        "start_exclusive":start,"end_inclusive":stop,"offset":offset}
for name,commands in [('all',{'left','right','count','stop'}),('move',{'left','right'}),('idle',{'stop'}),('count',{'count'})]:
    group=[f for f in window if actions[f[1]][4] in commands]
    report[name]=timing(group)
    if name!="count":
        verify(j(tables/(name+".json"))[0],report[name])
report["focus_groups"]={i:timing([f for f in window if f[4]==i]) for i in [0,1]}
report["slow"]=[dict(frame=f[0],ms=f[3],frame_since_count=f[0]-int(actions[f[1]][3]),main_next=frames[f[0]][11]/1e6,wait_next=frames[f[0]][31]/1e6,focus=f[4]) for f in window if f[3]>50]
report["focus_transitions"]=[f[2] for f in window if frames[f[0]-2][4]!=f[4]]
report["os_transitions"]=[r["sec"]-offset for p,r in zip(osdata,osdata[1:]) if (r["foreground"]==pid)!=(p["foreground"]==pid) and t0<=r["sec"]<t1]
times=[row for row in osdata if t0<=row["sec"]<t1]
span=times[-1]["sec"]-times[0]["sec"]
cpu=times[-1]["cpu"]-times[0]["cpu"]
report["os"]=dict(samples=len(times),foreground=sum(r["foreground"]==pid for r in times),span=span,cpu=cpu,cores=cpu/span)
threads=defaultdict(list)
with (raw/"threads.csv").open() as f:
    for sec,tid,user,kernel in csv.reader(f):
        if t0<=float(sec)<t1:
            threads[tid].append(float(user)+float(kernel))
names=j(raw/"names.json")
thread_totals={key:vals[-1]-vals[0] for key,vals in threads.items()}
thread_rows=rows(tables/"threads.csv")
assert set(threads)==set(r['tid'] for r in thread_rows)
for row in thread_rows:
    tid=row['tid']
    value=thread_totals[tid]
    assert all(p<=q for p,q in zip(threads[tid],threads[tid][1:])),tid
    if names.get(tid):assert names[tid]==row["name"]
    verify(row,dict(cpu=value,msFrame=value*1000/len(window),cores=value/span))
report["thread"]=dict(n=len(threads),seconds=sum(thread_totals.values()),one_sample=sum(len(v)==1 for v in threads.values()),
    main=thread_totals["73576"],worker=thread_totals["63936"],jobs=sum(v for k,v in thread_totals.items() if names.get(k,"").startswith("Job.Worker ")),
    main_samples=len(threads["73576"]),gfx_samples=len(threads["63936"]))
report["offset_sensitivity"]={}
for shift in [-1,0,1]:
    vals=[r for r in osdata if t0+shift<=r['sec']<t1+shift]
    report["offset_sensitivity"][shift]=(vals[-1]['cpu']-vals[0]['cpu'])/(vals[-1]['sec']-vals[0]['sec'])
def object_values(step):
    counts={r[1].removeprefix("UnityEngine."):int(r[2]) for ln in (raw/f"objects{step}.tsv").read_text(encoding="utf-8-sig",errors="replace").splitlines() if (r:=ln.split("\t"))[0]=='COUNT'}
    result={k:counts.get(k,0) for k in "GameObject Texture2D Material AssetBundle Mesh AudioClip Animator Shader RenderTexture Sprite".split()}
    for r in notes:
        if r[0] in ("objects","active","cache") and r[1]==str(step):
            result.update(zip({"objects":["objects","components","ids"],"active":["active"],"cache":["cache","refs"]}[r[0]],map(int,r[2:])))
    return result
minutes=rows(tables/"minutes.csv")
assert len(minutes)==len(checkpoints)-1==31
records=[]
for left,right,row in zip(checkpoints,checkpoints[1:],minutes):
    t,u=float(left[2]),float(right[2])
    g=frames[int(left[3]):int(right[3])]
    o=[r for r in osdata if t+offset<=r["sec"]<u+offset]
    measured=dict(start=t,**timing(g),ws=median(r["ws"] for r in o)/MiB,private=median(r["private"] for r in o)/MiB,
        db=max(r["db"] for r in o),foreground=mean(r["foreground"]==pid for r in o),cores=mean(r["dCPU"] for r in o),
        accepted=int(right[8])-int(left[8]),rejected=int(right[9])-int(left[9]),**object_values(right[1]))
    for idx,name in enumerate(("mono","heap","used","reserved"),7):
        measured[name]=g[-1][idx]/MiB
        measured[name+"Peak"]=max(f[idx] for f in g)/MiB
    verify(row,measured)
    measured["monoMin"]=min(f[7] for f in g)/MiB
    measured["monoMedian"]=median(f[7] for f in g)/MiB
    records.append(measured)
report["object_checks"]={i:object_values(i) for i in [13,16,106,110]}
report["inputs"]=dict(accepted=sum(r["accepted"] for r in records),rejected=sum(r["rejected"] for r in records))
report["slopes"]={}
for row in rows(tables/"slopes.csv")+[{"metric":"monoMin"},{"metric":"monoMedian"}]:
    name=row["metric"]
    values={}
    for prefix,run in [("all",records),("warm",records[5:])]:
        xs=[r["start"]/60 for r in run]
        ys=[r[name] for r in run]
        slope=linear_regression(xs,ys).slope
        values.update({prefix+k:v for k,v in dict(SlopeMin=slope,First=ys[0],Last=ys[-1],Min=min(ys),Max=max(ys)).items()})
    if len(row)>1:
        verify(row,values)
    report["slopes"][name]=values
(here/"soak_check.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
print("passed")
