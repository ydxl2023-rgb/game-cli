"""Read measured text bounds; a clear label rectangle alone is not visual acceptance."""
import itertools, csv,json
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]/'client/Library/GameCLI/Continuous'
def bound(rect,wh):
    l,b,r,t=rect
    return (max(0,l),max(0,b),min(r,wh[0]),min(t,wh[1]))
def area(a,b):
    return max(0,min(a[2],b[2])-max(a[0],b[0]))*max(0,min(a[3],b[3])-max(a[1],b[1]))
with (here/'r5-labels.csv').open('w',encoding='utf-8-sig',newline='') as fp:
    w=csv.writer(fp)
    w.writerow(['run','frame','height','waiting','active','onScreen','clipped','intersectingPairs','peakPixels','mountError'])
    for p in sorted(root.glob('quality-qa5*-*/*/positions.jsonl')):
        if not (p.parent/'restoration.json').exists():continue
        samples=[]
        for line in p.read_bytes().splitlines():
            frame=json.loads(line)
            waiting=[x for x in frame['rows'] if x['waiting']]
            if not waiting:continue
            wh=waiting[0]['screen']
            active=[x for x in waiting if x['visible'] and x['ink']]
            rects=[bound(x['labelBox'],wh) for x in active]
            intersections=[area(a,b) for a,b in itertools.combinations(rects,2)]
            clipped=sum(0<area(a,a)<area(x['labelBox'],x['labelBox'])-.01 for a,x in zip(rects,active))
            hits=sum(x>1 for x in intersections)
            samples.append(hits)
            w.writerow([p.parent.parent.name,frame['frame'],wh[1],len(waiting),len(active),
                sum(area(a,a)>0 for a in rects),clipped,hits,max(intersections,default=0),
                max((x['error'] for x in active),default=None)])
        print(p.parent.parent.name,len(samples),sum(n>0 for n in samples),max(samples,default=0))
