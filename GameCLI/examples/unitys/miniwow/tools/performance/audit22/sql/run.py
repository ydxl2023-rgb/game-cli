"""Fresh, isolated Mono ledger experiments. Run with python -B run.py [new-output-directory]."""
from pathlib import Path
import csv, datetime, hashlib, json, math, os, shutil, subprocess, sys, tempfile
from collections import defaultdict

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CLIENT = ROOT / 'client'
TOOLS = ROOT / 'tools/save-db'
sys.path.insert(0, str(TOOLS))
import history, save_db
EDITOR = Path(os.environ.get('UNITY_EDITOR_DATA', 'D:/Program Files/Unity 2022.3.61f1/Editor/Data'))
OUT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else HERE / ('run-' + datetime.datetime.now().strftime('%Y%m%d-%H%M%S'))
WORK = None
digest = save_db.digest
require = save_db.require

def csvout(name, rows):
    with (OUT / name).open('x', encoding='utf-8', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=rows[0], lineterminator='\n')
        writer.writeheader()
        writer.writerows(rows)

def compile_ledger(extra=None, transform=None):
    sql = CLIENT / 'LocalPackages/com.oathx.sql'
    native = sql / 'Plugins/x86_64/sqlite3.dll'
    shutil.copyfile(native, WORK / native.name)
    runtime = CLIENT / 'Library/ScriptAssemblies'
    for path in runtime.glob('*.dll'):
        if path.name not in ['Assembly-CSharp.dll', 'Oathx.Sql.dll']:
            shutil.copyfile(path, WORK / path.name)
    dotnet = [EDITOR/'NetCoreRuntime/dotnet.exe', EDITOR/'DotNetSdkRoslyn/csc.dll']
    clr = EDITOR/'UnityReferenceAssemblies/unity-4.8-api'
    inputs = sorted((sql/'Runtime').glob('*.cs'))
    subprocess.run([*dotnet, '/nologo','/target:library', '/out:' + str(WORK/'Oathx.Sql.dll'), '/nostdlib',
                    *['/r:' + str(clr/x) for x in ['mscorlib.dll','System.dll','System.Core.dll']], *inputs], check=True, cwd=WORK)
    rsp = CLIENT/'Library/Bee/artifacts/1300b0aE.dag/Assembly-CSharp.rsp'
    options = [s for s in rsp.read_text(encoding='utf-8-sig').splitlines()
               if not s.startswith(('-target:', '-out:', '-refout:', '"Assets/Scripts/')) and 'Oathx.Sql.ref.dll' not in s]
    sources = sorted((CLIENT/'Assets/Scripts').rglob('*.cs'))
    store = CLIENT / 'Assets/Scripts/Systems/Home/Storage/MiniwowStore.cs'
    text = store.read_text(encoding='utf-8-sig')
    require(text.count('Validate(staged);') == 1, 'Storage implementation changed')
    if transform:
        text = transform(text)
    (WORK / store.name).write_text(text.replace('Validate(staged);','Validate(staged); importCounter = staged;'),encoding='utf-8')
    executable = WORK/'Assembly-CSharp.exe'
    options += ['-target:exe', '-main:LedgerProfile', f'-out:"{executable}"', f'-r:"{WORK / "Oathx.Sql.dll"}"',
                '-define:MINIWOW_OFFLINE', f'"{HERE / "LedgerProfile.cs"}"']
    options.extend('"' + str(WORK / store.name if file == store else file) + '"' for file in sources)
    if extra:
        options[options.index('-main:LedgerProfile')] = '-main:ReplayLedger'
        options.append(chr(34)+str(extra)+chr(34))
        inputs.append(extra)
    rsp_out = WORK / 'ledger.rsp'
    rsp_out.write_text('\n'.join(options),encoding='utf-8')
    manifest = {str(f.relative_to(ROOT)):digest(f) for f in [*sources,*inputs,native,rsp,HERE / 'LedgerProfile.cs',HERE / 'run.py']}
    result = subprocess.run([*dotnet, '@'+str(rsp_out)],cwd=CLIENT,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
    (OUT / 'compile.log').write_bytes(result.stdout)
    if result.returncode:
        print(result.stdout.decode(errors='replace')[-3500:])
        result.check_returncode()
    require(all(digest(ROOT / f) == h for f,h in manifest.items()),'Sources changed during compilation')
    meta = dict(start=datetime.datetime.now().astimezone().isoformat(),work=str(WORK), unity=EDITOR.as_posix(),
                exe=digest(executable), sql=digest(WORK/'Oathx.Sql.dll'), sources=manifest,
                dependencies={f.name:digest(f) for f in WORK.glob('*.dll')})
    (OUT / 'build.json').write_text(json.dumps(meta,indent=1),encoding='utf-8')
    return executable

def validate():
    allowed = {'chapter-1', 'dispatch', 'healing', 'chapter-27', 'accepted-event', 'chapter-113'}
    rows = []
    for folder in ['chaptersA','statesA']:
        path = ROOT / 'outputs/save-db-20261222' / folder / 'manifest.jsonl'
        for line in path.read_text(encoding='utf-8').splitlines():
            item = json.loads(line)
            if item['case'] not in allowed:
                continue
            source = ROOT/item['source']
            journal = ROOT/item['journal']
            require(source.resolve().is_relative_to(history.CONTINUOUS.resolve()), 'Outside historical copy')
            require(journal.resolve().parent == source.resolve().parent.parent,'Mismatched journal')
            previous = None
            for entry in journal.read_bytes().splitlines():
                record = json.loads(entry)
                if previous:
                    require(record['parent'] == previous, 'Broken chain')
                previous = record['sha256']
                if Path(record['path']).resolve() == source.resolve():
                    require(item['parent'] == record['parent'] and previous == item['sha256'], 'Checkpoint changed')
                    break
            else:
                raise RuntimeError('Missing journal row')
            history.read(item)
            rows.append({k:item[k] for k in ['case','chapter','journal','source','sha256','label','parent']})
    require(len(rows) == len(allowed),'Missing inputs')
    return sorted(rows,key=lambda row:row['chapter'])

def measure(exe, rec, samples, cache, sections):
    source = ROOT / rec['source']
    case = rec['case']
    work = WORK / case
    rec['stage'] = save_db.stage(source,work,rec['sha256'])['files']
    (work/'audit-only').touch(exist_ok=False)
    package = next((CLIENT/'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime'))
    env = os.environ.copy()
    env.update(MINIWOW_SAVE_DIR=str(work), MONO_PATH=os.pathsep.join(map(str,(WORK,package,EDITOR/'Managed/UnityEngine',EDITOR/'Managed'))),
               PATH=str(WORK)+os.pathsep+env['PATH'])
    db = work / 'miniwow.db'
    for phase in ['import','restart']:
        print(case, phase, flush=True)
        rec[phase+'_start'] = datetime.datetime.now().astimezone().isoformat()
        result = subprocess.run([sys.executable,'-B', TOOLS/'mono64.py',EDITOR/'MonoBleedingEdge',exe,phase],env=env,cwd=work,
                                timeout=120, stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
        (OUT/f'{case}-{phase}.log').write_bytes(result.stdout)
        rec[phase+'_end'] = datetime.datetime.now().astimezone().isoformat()
        if result.returncode:
            print(result.stdout.decode(errors='replace')[-1800:])
            result.check_returncode()
        for line in result.stdout.decode().lstrip("\ufeff").splitlines():
            tag,*values = line.split(',')
            if tag == 'sample':
                name,*numbers = values
                cols = ['i','ticks','freq','bytes','gc','queries','writes','commit_ticks']
                samples.append(dict(chapter=rec['chapter'],name=name, **dict(zip(cols,map(int,numbers),strict=True))))
            elif tag == 'cache':
                cache.append(dict(chapter=rec['chapter'],phase=phase,at=values[0],page_cache=values[1],schema=values[2],statements=values[3]))
        if phase == 'import':
            rec['backup'] = save_db.backup(db,work/'a',work/'b')
            require(rec['backup']['isolated'],'Not a sandbox')
            rec['before'] = digest(db)
    rec['after'] = digest(db)
    require(rec['before'] == rec['after'] and digest(source) == rec['sha256'], 'Unexpected ledger change')
    rec['size'] = db.stat().st_size
    with save_db.reader(db) as conn:
        rec['reports'] = conn.execute('SELECT format,count(*),sum(length(payload)),max(length(payload)) FROM reports GROUP BY format').fetchall()
        for name,payload in conn.execute('SELECT name,payload FROM section'):
            obj = json.loads(payload)
            sections.append(dict(chapter=rec['chapter'],section=name,utf8=len(payload.encode())))
            if name == 'explore':
                rec['explore'] = {k:len(json.dumps(v,ensure_ascii=False,separators=(',',':')).encode()) for k,v in obj.items()}
                rec['dispatches'] = len(obj.get('dispatches') or {})
            if name == 'recruit':
                rec['heroes'] = len(obj['heroes'])
            if name in ['hospital','inn','graveyard']:
                rec[name] = len(obj['visits'])
    (OUT / (case+'.json')).write_text(json.dumps(rec,indent=1),encoding='utf-8')

def summarize(samples):
    groups = defaultdict(list)
    for s in samples:
        groups[s['chapter'],s['name']].append(s)
    rows = []
    for (chapter,name),g in groups.items():
        n = len(g)
        row = dict(chapter=chapter,name=name,n=n)
        for label,func in [('us',lambda x:x['ticks']*1e6/x['freq']),('B',lambda x:x['bytes']),
                           ('commit_us',lambda x:x['commit_ticks']*1e6/x['freq'])]:
            data = sorted(map(func,g))
            for p in [50,95,99,100]:
                row[label+str(p)] = round(data[math.ceil(p*n/100)-1],4)
        for k in ['queries','writes','gc']:
            row[k+'_sum'] = sum(x[k] for x in g)
        rows.append(row)
    return rows

if __name__ == '__main__':
    WORK = Path(tempfile.mkdtemp(prefix='ledger-audit-', dir=ROOT.anchor))
    print(WORK,OUT,flush=True)
    OUT.mkdir(exist_ok=False)
    samples,cache,sections = [],[],[]
    inputs = validate()
    exe = compile_ledger()
    for rec in inputs:
        measure(exe,rec,samples,cache,sections)
    csvout('samples.csv',samples)
    csvout('summary.csv',summarize(samples))
    csvout('cache.csv',cache)
    csvout('sections.csv',sections)
