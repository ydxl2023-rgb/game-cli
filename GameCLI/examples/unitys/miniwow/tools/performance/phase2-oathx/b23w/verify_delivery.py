"""Verify delivery against the opening working tree. Never reset working files."""
from protect import *
import subprocess
from collections import Counter
if __name__=='__main__':
 changes=rows(b/'sources.csv')
 for side,base in [('project',m/'client'),('maintenance',m.parent/'development/client')]:
  first,last=[json.loads((r/(side+state+'.json')).read_bytes()) for state in ('before','end')]
  changed={k for k in first.keys()|last.keys() if first.get(k)!=last.get(k)}
  own={v['path'] for v in changes if v['side']==side}
  print(side,len(changed),len(own),'other',sorted(changed-own))
  for v in changes:
   if v['side']!=side:continue
   assert first[v['path']]==v['opening'] and last[v['path']]==v['candidate']==sha(base/v['path'])
  for group in ['B1','B3'] if side=='project' else ['B1']:
   subprocess.run(['git','apply','--no-index','--reverse','--check',str(r/(group+'-'+side+'.patch'))],cwd=base,check=True)
 for n in ['code','architecture']:
  def read(f):
   result=json.loads(f.read_text(encoding='utf-8-sig'))
   print(f.name,result['passed'],Counter(i['severity'] for i in result['issues']))
   return Counter((i['file'],i['severity'],i['rule'],i['message']) for i in result['issues'])
  old=read(a/('A6b-'+n+'.json'));current=read(r/('accepted-'+n+'.json'))
  assert not current-old
 assert json.loads((r/'confirmed.json').read_bytes())['match']
 for tag in ['G6','FG']:
  manifest=json.loads((r/(tag+'-inputs.json')).read_bytes())
  for entry in changes:
   if entry['side']=='project' and entry['path'] in manifest:assert manifest[entry['path']]==entry['candidate']
  for k,v in manifest.items():
   if k.endswith('.dll'):assert sha(Path('D:/mwb23w')/tag/'Audit_Data/Managed'/k)==v
 vault=Path('D:/mwb23w')
 snapshots={f.relative_to(r).as_posix():sha(f) for f in r.rglob('*') if f.is_file() and f.name!='local-hashes.json'}
 extras={f.relative_to(vault).as_posix():sha(f) for f in vault.glob('*/**/*.log') if f.relative_to(vault).parts[0]!='client'}
 name='local-hashes.json' if not (r/'local-hashes.json').exists() else 'close-hashes.json'
 save(name,dict(evidence=snapshots,buildLogs=extras))
 print('artifacts',len(snapshots),len(extras))
