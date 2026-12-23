from protect import *
from collections import Counter
import statistics
live=Path('C:/MWB23w')
def write(name,records):
 with (b/name).open('w',newline='') as f:
  out=csv.DictWriter(f,fieldnames=records[0]);out.writeheader();out.writerows(records)
def main(final=False):
 diffs=[];objects=[]
 for n in ('30','100'):
  d=b/(('final' if final else 'ui')+n)
  if not (d/'summary.json').exists():continue
  def keys(folder):return {(v['page'],v['path'],v['type']):v for v in rows(folder/'keys.csv')}
  old=keys(a/'A2'/('final'+n));new=keys(d)
  for key in sorted(old.keys()|new):
   diffs.append(dict(rounds=n,page=key[0],path=key[1],type=key[2],**{label+'_'+k:int(data.get(key,{}).get(k,0)) for data,label in [(old,'A'),(new,'B')] for k in ('first','last','net')}))
  run=live/(('final' if final else 'u')+n)
  base=set((run/'warm13.tsv').read_text(encoding='utf-8-sig').splitlines())
  if final:
   base.remove('assets/data/widgets/login/uilogin.prefab')
  assert base=={'assets/data/widgets/common/icons/'+k+'.png' for k in ['big_gold','common_bg_23']}
  names='UnityEngine.GameObject UnityEngine.Texture2D UnityEngine.Sprite UnityEngine.AssetBundle'.split()
  for row in rows(d/'census.csv'):
   if row['state']!='close' or row['page'] not in ['Hero','BattleDeployment']:continue
   step=row['step']
   with (run/('objects'+step+'.tsv')).open(encoding='utf-8-sig') as f:
    values={v[1]:int(v[2]) for v in csv.reader(f,delimiter='\t') if v[0]=='COUNT'}
   warm=set((run/('warm'+step+'.tsv')).read_text(encoding='utf-8-sig').splitlines())
   if final:base.add('assets/data/widgets/login/uilogin.prefab')
   assert len(warm-base)==133 and base<=warm
   cache=[s.split('\t') for s in (run/('cache'+step+'.tsv')).read_text(encoding='utf-8-sig').splitlines()]
   assert len(cache)==142+int(final) and all(int(x[1])==1 and (x[0] in warm or x[2]=='GameObject') for x in cache)
   objects.append(dict(rounds=n,**row,**{k.split('.')[-1]:values.get(k,0) for k in names}))
  for page in ('Hero','BattleDeployment'):
   g=[row for row in diffs if row['rounds']==n and row['page']==page]
   print(n,page,len(g),sum(row['A_net'] for row in g),sum(row['B_net'] for row in g))
 prefix='final-' if final else ''
 write(prefix+'references.csv',diffs);write(prefix+'closed.csv',objects)
if __name__=='__main__':main('final' in sys.argv)
