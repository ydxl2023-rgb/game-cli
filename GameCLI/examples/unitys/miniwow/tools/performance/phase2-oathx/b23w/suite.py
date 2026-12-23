"""Serial runner. A failed group retains its artifacts. A new launch always rechecks save protection."""
from pathlib import Path
import subprocess as sp,sys,json,os,time
from protect import b,a,r,sha
import psutil
w=Path('D:/mwb23w')
root=Path('C:/MWB23w')
def invoke(script,*args):
 assert not any(p.name()=='Audit.exe' for p in psutil.process_iter())
 print(time.strftime('%H:%M:%S'),script,*args,flush=True)
 sp.run([sys.executable,'-B','-X','utf8',b/script,*args],check=True)
def play(tag,mode,scenario,case='chapter-113'):
 invoke('run.py',','.join([tag,mode,case,scenario]))
 path=root/tag
 assert 'Isolated database '+str(path/'miniwow.db') in (path/'game.log').read_text(errors='replace')
 note=(path/'notes.tsv').read_text(encoding='utf-8-sig')
 assert 'FAIL ' not in note and 'check Login\tTrue' in note
 assert json.loads((path/'verified.json').read_bytes())['integrity']=='ok'
def suites(test):
 if test=='config':
  for tag,mode in zip('cfgs1 cfga1 cfga2 cfgs2 cfgs3 cfga3 cfgfault cfgalloca cfgallocs cfgfilm'.split(),'C1 C2 C2 C1 C1 C2 C3 C4 C5 C2'.split()):
   play(tag,mode,'boot')
  for tag,mode in [('cfgs3','C1'),('cfga3','C2')]:play(tag,mode,'boot','restart')
 elif test=='sql':
  for tag in 'sqltask sqlclaim sqltrade sqlinn sqlheal sqldispatch sqlfault'.split():invoke('sql/player.py',tag)
 elif test=='ownership':
  for tag in 'cfgs4 cfgn1 cfgn2 cfgs5 cfgs6 cfgn3 cfgn4 cfgs7 cfgn5'.split():
   play(tag,'C1' if tag.startswith('cfgs') else 'N2','boot')
  play('cfgfaultn','N3','boot')
  play('cfgallocn','N4','boot')
  play('cfgfilmn','N6','boot')
  play('cfgfilms','C6','boot')
  play('cfgn5','N2','boot','restart')
  play('owners','J3','widget')
  play('faultui','J3','widgeterror')
 elif test=='ui':
  for n in ['30','100']:
   play('u'+n,'J6','ui'+n)
   invoke(a/'A2/ownership.py',str(root/('u'+n)),n,str(b/('ui'+n)))
 elif test=='visual':
  for tag,mode in [('va','VA'),('vb','VB')]:play(tag,mode,'cinema')
 elif test=='business':
  for tag,mode,scenario,case in [('up','L6','improve','chapter-113'),('up','L6','recheck','restart'),('quest','J6','task','late'),('quest','J6','quick','restart'),('deal','J6','deal','trade'),('deal','J6','quick','restart'),('early','J6','quick','chapter-1'),('mid','J6','quick','chapter-10')]:play(tag,mode,scenario,case)
 elif test=='resources':
  play('idle','J2','idle')
  play('scalar','I6','scalars')
 elif test=='soak':
  invoke('long/build.py')
  invoke('long/record.py','cal','cross')
  invoke('long/record.py','town','town')
 elif test in ('normal','diagnostic'):
  old,new,code=('pre','post','A') if test=='normal' else ('diag','after','M')
  for i in range(1,4):
   modes=[(old,'1'),(new,'6')]
   for tag,n in modes[::(-1 if i==2 else 1)]:play(tag+str(i),code+n if n=='1' else ('J6' if code=='A' else 'I6'),'paired')
  invoke('pairs.py',old,new)
 else:raise ValueError(test)
if __name__=='__main__':
 for test in sys.argv[1:]:
  try:suites(test)
  except Exception:
   import traceback
   traceback.print_exc()
   if any(p.name()=='Audit.exe' for p in psutil.process_iter()):raise
