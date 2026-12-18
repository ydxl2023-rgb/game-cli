from pathlib import Path
import win32service,win32process,win32event,win32con,win32gui
import datetime,shutil,sys,time,subprocess
run=Path(r'D:\ArenaRecovery_20261218_1654')
out=Path(__file__).resolve().parent
assert 'companyName: ArenaRecovery_20261218_1654' in (run/'ProjectSettings/ProjectSettings.asset').read_text()
assert not (run/'ProjectSettings/GameCLIProject.json').exists()
unity=r'D:\Program Files\Unity 2022.3.61f1\Editor\Unity.exe'
private='ArenaRecoveryDesktop1654'
desktop=win32service.CreateDesktop(private,0,0x1ff,None)
def note(value):
    line=f'{datetime.datetime.now().astimezone().isoformat()} {role} {value}'
    print(line,flush=True)
    with (run/'process.txt').open('a') as f:
        print(line,file=f)
shutil.copyfile(out/'ArenaRecoveryProbe.cs.txt',run/'Assets/Editor/ArenaRecoveryProbe.cs')
for role in sys.argv[1:]:
    assert role in ['interrupt','resume','verify']
    (run/'role.txt').write_text(role)
    startup=win32process.STARTUPINFO()
    startup.lpDesktop=private
    startup.dwFlags=win32con.STARTF_USESHOWWINDOW
    startup.wShowWindow=win32con.SW_HIDE
    args=[unity,'-projectPath',str(run),'-job-worker-count','3','-executeMethod','ArenaRecoveryProbe.Start','-logFile',str(run/(role+'.log'))]
    proc,thread,pid,tid=win32process.CreateProcess(unity,subprocess.list2cmdline(args),None,None,False,0,None,str(run),startup)
    note(f'start {pid}')
    start=time.monotonic()
    while win32event.WaitForSingleObject(proc,300)==win32con.WAIT_TIMEOUT:
        if role=='interrupt' and (run/'events.txt').exists() and any(f'{pid} interrupt' in row and row.endswith(' battle') for row in (run/'events.txt').read_text().splitlines()):
            win32process.TerminateProcess(proc,99)
            note(f'killed {pid}')
            win32event.WaitForSingleObject(proc,15000)
            break
        if time.monotonic()-start>240:
            win32process.TerminateProcess(proc,98)
            note(f'tool timeout {pid}')
            sys.exit(98)
    code=win32process.GetExitCodeProcess(proc)
    note(f'exited {pid} code {code}')
    assert code==(99 if role=='interrupt' else 0)
    time.sleep(1)
desktop.CloseDesktop()
