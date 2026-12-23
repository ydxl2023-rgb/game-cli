"""Run from miniwow with PYTHONPATH=D:/mwb23w/py. No write to original project."""
from pathlib import Path
import sys,os,subprocess as sp,json,time,hashlib,ctypes,csv
import psutil
D=Path('D:/mwb23w')
unity='D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe'
source=Path('client/Library/GameCLI/Continuous')
cases={x['case']:(x['source'],x['sha256']) for group in ['chaptersA','statesA'] for x in map(json.loads,Path('outputs/save-db-20261222',group,'manifest.jsonl').read_text().splitlines())}
cases['late']=(source/'MW052-R1C/20261218-095525-6b75b908/checkpoints/00001.json','8a5b5fcfb9dd668294d3483a6507c37e96e42ad8072e15c72f736352b6b9d859')
cases['trade']=(source/'Joint057-R1sign/20261218-104758-45b93046/checkpoints/00006.json','ff2ecdd97676be148fa3664b40157bf65a461c13ac17be50d3ae00e26b20a494')
cases.update(json.loads(Path(__file__).with_name('extra.json').read_text()))
def viewport(pid, adjust=True):
    from ctypes import wintypes as wt
    user=ctypes.windll.user32
    user.SetProcessDPIAware()
    status=[]
    @ctypes.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
    def check(hwnd,lparam):
        proc=wt.DWORD()
        user.GetWindowThreadProcessId(hwnd,ctypes.byref(proc))
        if proc.value==pid:
            name=ctypes.create_unicode_buffer(160)
            user.GetClassNameW(hwnd,name,160)
            if name.value=='UnityWndClass':
                status.append(user.IsWindowVisible(hwnd) and not user.IsIconic(hwnd))
                r=wt.RECT();inner=wt.RECT()
                user.GetWindowRect(hwnd,ctypes.byref(r));user.GetClientRect(hwnd,ctypes.byref(inner))
                if not adjust:return True
                if inner.right!=1080 or inner.bottom!=1920 or not user.IsWindowVisible(hwnd) or user.GetForegroundWindow()==hwnd:
                    user.SetWindowPos(hwnd,1,0,0,1080+r.right-r.left-inner.right,1920+r.bottom-r.top-inner.bottom,0x10|0x40)
        return True
    user.EnumWindows(check,0)
    return bool(status and status[0])
def run(tag,mode,case,scenario):
    assert tag.isalnum() and mode in ['F26Checks','R24','R24Checks','R24Film','R23','R23Checks','R23Film','FG','G6','FY','FA','YL','YD','YW','YN','Y6','Y2','Y3','YV','Z6','Z2','Z3','ZV','T6','T2','T3','TW','TD','TV','TA','WD','TL','DW','J6','J2','J3','I6','H6','L6','JW','N2','N3','N4','N6','C6','VA','VB','F6','D6','R6','K6','FW','F3','F2','C1','C2','C3','C4','C5','S1','S2','S3','W1','B1','B6','A1','A2','A3','A4','A5','A6','M1','M2','M3','M4','M5','M6','V1','V2','V3','V6']
    # The T revision superseded J after independent visual review. Preserve the first pair.
    if scenario=='rapid':
        mode={'YV':'FY','TA':'FA'}.get(mode,mode)
        print('Frame recording',tag,mode,flush=True)
    if scenario=='paired':
        scheduled=json.loads(Path(__file__).with_name('paired-builds.json').read_bytes())
        mode=scheduled.get(tag,mode)
        print('Actual player',tag,mode,flush=True)
    folder=Path('C:/MWB23w')/tag
    tool=[sys.executable,'-B','tools/save-db/save_db.py']
    import safety
    assert not any(x.name()=='Audit.exe' for x in psutil.process_iter())
    assert folder.parent.resolve()==folder.parent and D.resolve()==D
    assert scenario.isalnum() and case!='blank'
    assert 'MWB23w' in (D/mode/'Audit_Data/app.info').read_text()
    assert (D/mode/'MonoBleedingEdge').is_dir()
    assert 'player-connection' not in (D/mode/'Audit_Data/boot.config').read_text().lower()
    label=tag+('hot' if case=='restart' else '')
    safety.protect(label+'before')
    assert json.loads((safety.here/(label+'before.json')).read_text())['match']
    if False:pass
    elif case=='restart':
        assert folder.is_dir() and (folder/'miniwow.db').exists()
        sp.run(tool+['check',folder/'miniwow.db'],check=True)
        prev=folder/'previous'
        prev.mkdir()
        for name in ['launch.json','names.json','provenance.json','task.taskcollectionentity.chapterid.json','verified.json']:
            if (folder/name).exists():(prev/name).write_bytes((folder/name).read_bytes())
        for file in folder.iterdir():
            if file.suffix in ['.tsv','.bin','.log','.csv']:file.rename(prev/file.name)
    else:
        src,key=cases[case]
        result=sp.check_output(tool+['stage',src,folder,key])
        (folder/'provenance.json').write_bytes(result)
    steps=[]
    def add(cmd,t=1):steps.append(f'{t}\t{cmd}\n')
    add('wait',46 if mode in ('C3','N3') else 6)
    add('check Login',.5)
    add('login',10)
    add('home',1)
    add('home',1)
    add('popup',1)
    add('check FirstRecharge',1)
    add('signoff',1)
    add('check SevenDaySign',.5)
    add('popup',1)
    add('check FirstRecharge',.5)
    add('check Home',1)
    if scenario=='long':
        for i in range(31):
            add('count',28)
            add('left' if i%2==0 else 'right',6)
            add('stop',26)
        add('count',1)
        add('full',2)
        add('ReturnToLogin',5)
        add('check Login',1)
        add('count',1)
    elif scenario=='base':
        add('wait',20)
        add('left',5)
        add('stop',3)
        add('full',2)
    else:
        for line in ((Path(__file__).parent/'sql' if scenario.startswith('sql') else Path(__file__).parent if Path(__file__).with_name(scenario+'.tsv').exists() else Path(__file__).resolve().parents[2]/'phase1-game/p123a')/(scenario+'.tsv')).read_text().splitlines():
            t,cmd=line.split('\t')
            add(cmd,t)
    if tag=='advanced' and case=='restart':
        for i in range(4):
            add('route Heroes',1.4)
            add('check Hero',.1)
            add('count',.4)
            add('ReqHeroClose',1)
            add('check Hero',.1)
            add('count',.4)
        add('ReturnToLogin',4)
        add('check Login',1)
        add('count',1)
        add('login',9)
        add('home',2)
        add('count',1)
    add('exit',0)
    assert not any(x.split('\t')[1].strip() in ('collect','snap','attach','detach','skip') for x in steps)
    (folder/'steps.tsv').write_text(''.join(steps))
    args=[unity,'-projectPath',str(D/'client'),'-executeMethod','AuditBuild.Play'] if mode=='editor' else [str(D/mode/'Audit.exe'),'-screen-fullscreen','0','-screen-width','1080','-screen-height','1920']
    if 'player-connection' in (D/mode/'Audit_Data/boot.config').read_text():raise RuntimeError('Profiler connection disallowed')
    args+=['-logFile',str(folder/'game.log')]
    env=dict(os.environ,MINIWOW_SAVE_DIR=str(folder))
    si=sp.STARTUPINFO();si.dwFlags=sp.STARTF_USESHOWWINDOW;si.wShowWindow=0 if mode=='editor' else 4
    p=sp.Popen(args,env=env,startupinfo=si)
    proc=psutil.Process(p.pid)
    (folder/'launch.json').write_text(json.dumps([args,case,scenario,p.pid,time.time()]))
    recorder=None
    capture=tag.startswith('film')
    with (folder/'system.csv').open('w',newline='') as f,(folder/'threads.csv').open('w',newline='') as g:
        out=csv.writer(f);threads=csv.writer(g)
        out.writerow('sec ws private cpu cpuPercent diskRead diskWrite db foreground visible written'.split())
        start=time.monotonic()
        while p.poll() is None:
            try:
                t=time.monotonic()-start
                if mode!='editor' and t<12: viewport(p.pid)
                if capture and recorder is None and t>=9:
                    sys.path.insert(0,str(Path('tools/editor-background').resolve()))
                    from window_recording import WindowRecording,window_state
                    if window_state(p.pid)['clientSize']==[1080,1920]:
                        recorder=WindowRecording(folder/'video',p.pid,[0,0,1080,1920])
                        recorder.start()
                if recorder and (folder/'notes.tsv').exists() and 'check Home' in (folder/'notes.tsv').read_text(encoding='utf-8-sig') and t>98:
                    recorder.stop()
                    recorder=None
                    capture=False
                m=proc.memory_info();cpu=proc.cpu_times();io=psutil.disk_io_counters()
                fg=ctypes.c_ulong()
                ctypes.windll.user32.GetWindowThreadProcessId(ctypes.windll.user32.GetForegroundWindow(),ctypes.byref(fg))
                db=folder/'miniwow.db'
                out.writerow([round(t,3),m.rss,m.private,cpu.user+cpu.system,psutil.cpu_percent(),io.read_bytes,io.write_bytes,db.stat().st_size if db.exists() else 0,fg.value,int(viewport(p.pid,False)),proc.io_counters().write_bytes])
                for x in proc.threads():threads.writerow([round(t,3),x.id,x.user_time,x.system_time])
                f.flush()
            except psutil.NoSuchProcess:break
            if 14<t<17:
                from threadnames import names
                (folder/'names.json').write_text(json.dumps(names(p.pid)))
            time.sleep(1)
    if p.wait()!=0 or not (folder/'frames.bin').exists():raise RuntimeError(tag)
    if (folder/'miniwow.db').exists():
        (folder/'verified.json').write_bytes(sp.check_output(tool+['check',folder/'miniwow.db']))
    assert (folder/'verified.json').is_file()
    assert 'Isolated database ' in (folder/'game.log').read_text(errors='replace')
    safety.protect(label+'after')
    assert json.loads((safety.here/(label+'after.json')).read_text())['match']
if __name__=='__main__':
    while any(x.name()=='Audit.exe' for x in psutil.process_iter()):time.sleep(2)
    for job in sys.argv[1:]:
        if (Path(__file__).parent/'raw'/('cancel-'+job.split(',')[0])).exists():
            sys.exit('Queue item cancelled before launch: '+job)
        run(*job.split(','))
