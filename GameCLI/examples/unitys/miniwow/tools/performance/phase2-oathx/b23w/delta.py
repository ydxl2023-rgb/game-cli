"""Seal source deltas against the working tree at start. No writes to source trees."""
from protect import *
import difflib,subprocess
src=m/'client'
ref=m.parent/'development/client'
def compare():
 inventory=json.loads((r/'G6-inputs.json').read_bytes())
 rows=[['group','side','path','opening','candidate','built']]
 patches={}
 for side,base in [('project',src),('maintenance',ref)]:
  before=json.loads((r/(side+'before.json')).read_bytes())
  for k,v in before.items():
   if not (k.endswith('.cs') and k.startswith(('Assets/Scripts/','LocalPackages/com.oathx.'))):continue
   f=base/k
   after=sha(f)
   if after==v:continue
   original=r/'mirror'/side/k
   assert sha(original)==v
   if side=='project':
    assert after==inventory.get(k),(k,'rebuild required')
    assert sha(Path('D:/mwb23w/G6/changes')/k)==after,k
   group='B3' if k.endswith('/GamePlugin.cs') else 'B1'
   rows.append([group,side,k,v,after,inventory.get(k,'') if side=='project' else ''])
   diff=difflib.diff_bytes(difflib.unified_diff,original.read_bytes().splitlines(True),f.read_bytes().splitlines(True),('a/'+k).encode(),('b/'+k).encode())
   patches.setdefault((group,side),[]).extend(line if line.endswith(b'\n') else line+b'\n\\ No newline at end of file\n' for line in diff)
 for (group,side),lines in patches.items():
  output=r/(group+'-'+side+'.patch')
  output.write_bytes(b''.join(lines))
  subprocess.run(['git','apply','--no-index','--reverse','--check',str(output)],cwd=src if side=='project' else ref,check=True)
 with (b/'sources.csv').open('w',newline='') as f:csv.writer(f).writerows(rows)
 for row in rows[1:]:print(*row[:3])
if __name__=='__main__':compare()
