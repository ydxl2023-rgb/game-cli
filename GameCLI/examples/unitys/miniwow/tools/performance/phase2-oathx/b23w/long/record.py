"""Run from miniwow with the audit22/core and isolated Python libraries on PYTHONPATH."""
from pathlib import Path
import os,sys,time,json,subprocess as sp,ctypes,csv,psutil,shutil
import run,safety
base=Path(__file__).resolve().parent
safety.here=base
def guard(label):
    safety.protect(label)
    if not json.loads((base/(label+'.json')).read_bytes())['match']:raise RuntimeError('save mismatch')
def record(tag,mode):
    assert tag.isalnum() and mode in ['verify','cross','town']
    d=Path('D:/mwb23w/lf22')
    root=Path('C:/MWB23w')/tag
    assert not root.exists() and not any(p.name()=='Audit.exe' for p in psutil.process_iter())
    assert d.resolve()==d and root.parent.resolve()==root.parent
    assert 'player-connection' not in (d/'Audit_Data/boot.config').read_text()
    assert 'MWB23w' in (d/'Audit_Data/app.info').read_text()
    assert safety.sha(d/'Audit.exe')==safety.sha(Path('D:/mwb23w/Y6/Audit.exe'))
    if mode=='town':
        ok=json.loads((base/'approved.json').read_text())
        assert ok['passed'] and ok['hashes']==fingerprint(d)
    guard(tag+'before')
    tool=[sys.executable,'-B','tools/save-db/save_db.py']
    src,key=run.cases['chapter-113']
    data=sp.check_output(tool+['stage',src,root,key])
    (root/'provenance.json').write_bytes(data)
    shutil.copy(base/'map.tsv',root)
    plan=[(6,'wait'),(.5,'check Login'),(10,'login'),(1,'home'),(1,'home'),(1,'popup'),(1,'check FirstRecharge'),(1,'signoff'),(.5,'check SevenDaySign'),(1,'popup'),(.5,'check FirstRecharge'),(1,'check Home')]
    if mode=='cross':plan += [(3,'calibrate')]+[(10,cmd) for cmd in ['disable','enable','disable','enable','enable','disable','enable','disable','disable','enable','disable','enable']]
    elif mode=='verify':plan += [(3,'calibrate')]+[(30,cmd) for cmd in ['enable','disable','disable','enable','enable','disable','disable','enable','disable','enable']]
    else:
        for i in range(30):plan.extend([(28,'count'),(6,'left' if i%2==0 else 'right'),(26,'stop')])
    plan.extend([(2,'count'),(0,'exit')])
    (root/'steps.tsv').write_text(''.join(f'{t}\t{cmd}\n' for t,cmd in plan))
    (root/'hashes.json').write_text(json.dumps(fingerprint(d)))
    args=[str(d/'Audit.exe'),'-screen-fullscreen','0','-screen-width','1080','-screen-height','1920','-logFile',str(root/'game.log')]
    si=sp.STARTUPINFO();si.dwFlags=sp.STARTF_USESHOWWINDOW;si.wShowWindow=4
    p=sp.Popen(args,env=dict(os.environ,MINIWOW_SAVE_DIR=str(root)),startupinfo=si)
    proc=psutil.Process(p.pid)
    (root/'launch.json').write_text(json.dumps([args,'chapter-113',mode,p.pid,time.time()]))
    watcher=sp.Popen(['pwsh.exe','-NoProfile','-File',base/'thread.ps1','-Player',str(p.pid),'-Tag',tag],creationflags=sp.CREATE_NO_WINDOW)
    start=time.perf_counter()
    try:
        with (root/'os.csv').open('w',newline='') as f:
            out=csv.writer(f)
            out.writerow('qpcNs sec cpu ws private read written diskRead diskWrite readTime writeTime foreground visible'.split())
            i=0
            while p.poll() is None:
                now=time.perf_counter()
                try:
                    if now-start<12 and i%10==0:run.viewport(p.pid)
                    m=proc.memory_info();c=proc.cpu_times();io=proc.io_counters();disk=psutil.disk_io_counters()
                    fg=ctypes.c_ulong()
                    ctypes.windll.user32.GetWindowThreadProcessId(ctypes.windll.user32.GetForegroundWindow(),ctypes.byref(fg))
                    out.writerow([time.perf_counter_ns(),round(now-start,5),c.user+c.system,m.rss,m.private,io.read_bytes,io.write_bytes,disk.read_bytes,disk.write_bytes,disk.read_time,disk.write_time,fg.value,int(run.viewport(p.pid,False))])
                    if i%10==0:f.flush()
                    i+=1
                except psutil.NoSuchProcess:break
                time.sleep(.1)
        watcher.wait(timeout=15)
        if p.wait()!=0:raise RuntimeError('player failed')
        (root/'verified.json').write_bytes(sp.check_output(tool+['check',root/'miniwow.db']))
    finally:
        guard(tag+'after')
    sp.run([sys.executable,'-B',base/'analyze.py',tag],check=True)
def fingerprint(d):
    return {s:safety.sha(d/s) for s in ['Audit.exe','AuditAlloc.dll','Audit_Data/boot.config']+['Audit_Data/Managed/'+n+'.dll' for n in ['Assembly-CSharp','Oathx.Sql','Oathx.Bundle','Oathx.Core','Oathx.Entity','Oathx.Widget','Oathx.Widget.Extension','LongTrace']]}
if __name__=='__main__':record(*sys.argv[1:])
