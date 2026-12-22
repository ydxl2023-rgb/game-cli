"""Exercise abrupt exits inside staging and immediately after publish on fresh copies."""
from pathlib import Path
import os, sys, subprocess, shutil, time, sqlite3, hashlib

root = Path(__file__).resolve().parents[2]
work = root/'client/Library/MW-DB-20261222'
checked = work/sys.argv[1]
editor = Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
assembly = work/'delivery'
print('assembly',hashlib.sha256((assembly/'Assembly-CSharp.dll').read_bytes()).hexdigest())
managed = editor/'Managed'
env = dict(os.environ, MONO_PATH=os.pathsep.join(map(str,[
    assembly, next((root/'client/Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime')),
    managed/'UnityEngine', managed])), PATH=str(assembly)+os.pathsep+os.environ['PATH'])
cmd = [sys.executable,'-B',str(root/'tools/save-db/mono64.py'),str(editor/'MonoBleedingEdge'),str(checked/'check.exe'),'compare']
def hashes(where):
    return [hashlib.sha256((where/f).read_bytes()).hexdigest() for f in keys]
keys = ['home.homeentity.village.json','task.taskcollectionentity.chapterid.json','home.homeentity.opening.txt']
for mode in ('journal','published'):
    dest = work/(mode+'-'+str(time.time_ns()))
    dest.mkdir()
    env['MINIWOW_SAVE_DIR'] = str(dest)
    for file in keys:
        shutil.copyfile(checked/'livecopy'/file, dest/file)
    db = dest/'miniwow.db'
    with subprocess.Popen(cmd,env=env,stdout=subprocess.DEVNULL) as child:
        while child.poll() is None:
            if mode == 'journal':
                if not any(f.stat().st_size >= 65536 for f in dest.glob('*.import')) or not list(dest.glob('*.import-journal')):
                    continue
            elif not db.is_file():
                continue
            child.kill()
            break
        assert child.wait() != 0 and db.exists() == (mode == 'published')
    print(mode,dest.name,'files',sorted(f.suffix for f in dest.iterdir()))
    for i in range(2):
        result = subprocess.run(cmd,env=env,stdout=subprocess.PIPE,check=True).stdout
        assert b'PASS all tasks' in result and b'PASS cold histories' in result
        assert hashes(dest) == hashes(checked/'livecopy')
        with sqlite3.connect(db.as_uri()+'?mode=ro',uri=True) as connection:
            assert connection.execute('pragma integrity_check').fetchall() == [('ok',)]
            assert connection.execute('select count(*) from reports').fetchone() == (4,)
        connection.close()
        print(i, result.splitlines()[0].decode('utf-8-sig'), 'PASS integrity, all fields, tasks, opening, 4 reports, unchanged inputs')
