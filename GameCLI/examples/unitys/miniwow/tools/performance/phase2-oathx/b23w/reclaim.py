"""Read per-bundle ownership samples, native object counts and warmed query results."""
from refs import *
def snapshots(tag):
 folder=live/tag
 result=[]
 for f in sorted(folder.glob('bundles*.tsv'),key=lambda x:int(x.stem[7:])):
  step=f.stem[7:]
  state=list(csv.reader(f.open(encoding='utf-8-sig'),delimiter='\t'))
  assert {s[0] for s in state}=={v['bundle'] for v in rows(b/'bundles.csv')}|{'xappconfigure','xbundlesheet'}
  active=[s for s in state if s[4]=='True']
  expired=[s for s in active if s[7]=='True']
  blocked=[s for s in expired if s[8]]
  census={v[1]:int(v[2]) for v in csv.reader((folder/f'objects{step}.tsv').open(encoding='utf-8-sig'),delimiter='\t') if v[0]=='COUNT'}
  entry=next(s for s in state if s[0]=='miniwow_ui_hero')
  cache=list(csv.reader((folder/f'cache{step}.tsv').open(encoding='utf-8-sig'),delimiter='\t'))
  hero=next((s[-1] for s in cache if s[0].endswith('/uihero.prefab')),None)
  result.append(dict(tag=tag,step=step,time=entry[1],active=len(active),expired=len(expired),blocked=len(blocked),
   inflight=sum(s[5]=='True' for s in state),refs=sum(int(s[6]) for s in active),heroRead=entry[2],heroDone=entry[4],
   heroTemplate=hero,heroObjects=census.get('UIHero',0),objects=census.get('UnityEngine.GameObject',0),
   sprites=census.get('UnityEngine.Sprite',0),textures=census.get('UnityEngine.Texture2D',0),cacheKeys=len(cache)))
 return result
if __name__=='__main__':
 q=[]
 for f in sorted((live/'scalar').glob('micro*.tsv')):
  data=list(csv.DictReader(f.open(encoding='utf-8-sig'),delimiter='\t'))
  assert data[0]['bytes']==data[-1]['bytes']=='4128'
  assert all(row['bytes']=='0' and row['gc']=='0' and row['n']=='10000' for row in data[1:-1])
  q.extend(dict(file=f.name,**row) for row in data)
 assert len(q)==36
 write('scalars.csv',q)
 result=snapshots('idle')
 assert result[-2]['active']==0
 if (live/'reload/verified.json').exists():result.extend(snapshots('reload'))
 write('reclaim.csv',result)
