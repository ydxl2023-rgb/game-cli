"""Check the isolated release runs and archive only explicitly allowed telemetry."""
from pathlib import Path
import sys,json,csv,hashlib
here=Path(__file__).resolve().parent
b=here.parent
sys.path.insert(0,str(b))
from archive_runs import archive
def read(f):return json.loads(f.read_text(encoding='utf-8-sig'))
root=Path('C:/MWB23w')
runs={'trimowners':'R23Checks','trimui':'R23','trimfinal':'R24Checks','trimfilm':'R24Film'}
data=[]
for tag,build in runs.items():
 d=root/tag
 assert Path(read(d/'launch.json')[0][0]).parent.name==build
 for part in ('before','after'):
  assert read(b/'raw'/(tag+part+'.json'))['match']
 result=read(d/'verified.json')
 assert result['integrity']=='ok' and result['isolated']
 notes=(d/'notes.tsv').read_text(encoding='utf-8-sig')
 assert 'FAIL' not in notes and '\texit\t' in notes
 log=(d/'game.log').read_text(errors='replace')
 assert 'Isolated database '+str(d/'miniwow.db') in log
 assert 'Exception:' not in log
 if tag in ('trimfinal','trimowners'):
  assert 'widget\tfinished' in notes and 'first=1\tsecond=0' in notes
  checks=[row for row in notes.splitlines() if row.startswith('widget\t') and '\tPASS\t' in row]
  print(tag,len(checks))
  if tag=='trimfinal':
   assert len(checks)==23 and 'cache\t16\t143\t143' in notes
   (here/'checks.tsv').write_text('test\tstatus\tframe\taddress\trefs\tpending\n'+'\n'.join(r.split('\t',1)[1] for r in checks)+'\n')
 if tag=='trimui':
  check=read(here/'ui30/summary.json')
  assert check['fullCensus'] and not check['pageIssues']
  assert all(v['changedKeys']==v['growth']==0 and v['hotCycles']==30 for v in check['summary'])
 if tag=='trimfilm':
  pts=[int(line.split('\t')[2]) for line in (d/'pts.tsv').read_text(encoding='utf-8-sig').splitlines()]
  assert pts==list(range(pts[0],pts[-1]+1))
  assert f'video\t{len(pts)}\t0' in notes and 'check\t56\tcheck Home\tTrue' in notes
  assert notes.count('singleFilter ')==12 and notes.count('scroll\tHeroes')==6
  print(tag,'frames',len(pts))
 data.extend(archive(d))
with (here/'measurements.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['tag','file','bytes','sha256']);w.writerows(data)
print('files and archives',len(data))
