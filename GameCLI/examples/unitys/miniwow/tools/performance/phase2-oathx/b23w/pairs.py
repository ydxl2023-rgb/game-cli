"""Match by checkpoint, setup, popup, cache, focus, foreground and actual presentation, never timing."""
from pathlib import Path
import json,sys,hashlib
import summary
from summary import pd,report,root
here=Path(__file__).resolve().parent
def inspect(tag):
 folder=root/tag
 notes=(folder/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()
 start=next(i for i in notes if i.startswith('setup'))
 checks=[s for s in notes if s.startswith('check\t')]
 assert checks[-2].endswith('Hero\tTrue') and checks[-1].endswith('BattleDeployment\tTrue')
 cache=sorted(line.split('\t')[:3] for line in (folder/'cache13.tsv').read_text(encoding='utf-8-sig').splitlines())
 digest=lambda data:hashlib.sha256(data).hexdigest()
 proc=json.loads((folder/'launch.json').read_text())[3]
 f,s=report.read(folder)
 mode=Path(json.loads((folder/'launch.json').read_text())[0][0]).parent.name
 revision={'Y6':'Y','YW':'Y','YN':'Y','YD':'Y','TW':'T','T6':'T','WD':'T','TD':'T'}.get(mode,mode)
 context=[revision,start,json.loads((folder/'provenance.json').read_bytes())['source_sha256'],digest((folder/'steps.tsv').read_bytes()),[i for i in notes if i.startswith('popup ')],digest(json.dumps(cache).encode()),checks]
 for l,h in [(14,16),(17,23)]:
  g=f[f.step.between(l,h)]
  times=s.sec-s.sec.max()+f.sec.max()
  v=s[times.between(g.sec.min(),g.sec.max())]
  assert len(v)>0 and g.draw.median()>0
  context.append([sorted(g.focus.unique().tolist()),sorted((v.foreground==proc).unique().tolist()),sorted(v.visible.unique().tolist())])
 return context
def eligible(tag,excluded):
 try:
  key=inspect(tag)
  list(summary.read(tag))
  for flags in key[-2:]:
   assert all(len(flag)==1 for flag in flags),('focus/foreground/visibility transition',flags)
   assert flags[2]==[1],('not visible',flags)
  return key
 except (AssertionError,StopIteration,IndexError,FileNotFoundError) as error:
  excluded[tag]=type(error).__name__+' '+str(error)
  return None
def compare(old,new):
 tags=lambda prefix:sorted(f.name for f in root.glob(prefix+'*') if f.name[len(prefix):].isdigit() and (f/'verified.json').exists())
 left=tags(old);right=tags(new)
 excluded={}
 keys={tag:k for tag in left+right if (k:=eligible(tag,excluded)) is not None}
 left=[t for t in left if t in keys];right=[t for t in right if t in keys]
 pair=[]
 for tag in left:
  for candidate in right:
   if keys[candidate]==keys[tag]:
    pair.append((tag,candidate))
    right.remove(candidate)
    break
 (here/(old+'-matches.json')).write_text(json.dumps(dict(keys=keys,pairs=pair,excluded=excluded,unmatched=[k for k in keys if not any(k in pairrow for pairrow in pair)]),indent=1))
 frame=pd.DataFrame(row for tag in keys for row in summary.read(tag) if row['step']==-1 and row['cmd'] in ('pages','town'))
 frame.to_csv(here/(old+'-windows.csv'),index=False)
 print(old,pair)
 for i in range(2):
  g=frame[frame.tag.isin([p[i] for p in pair[:3]])]
  print(g.groupby('cmd')[['fps','p95','p99','max','threadDelta','draw']].mean().round(3))
if __name__=='__main__':compare(*sys.argv[1:])
