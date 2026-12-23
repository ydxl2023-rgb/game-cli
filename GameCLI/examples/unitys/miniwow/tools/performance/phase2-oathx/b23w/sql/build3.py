"""S3 uses only the isolated S2 inputs and local Roslyn. No Unity or Player launch."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import sys
import tempfile

here = Path(__file__).resolve().parent
root = Path('D:/mwb23w')
base = root/'client'
prior = root/'S2'
dry = sys.argv[1:] == ['check']
assert not sys.flags.optimize and (dry or len(sys.argv) == 1)
out = Path(tempfile.mkdtemp(prefix='sql3-')) if dry else root/'S3'
print(out, flush=True)
managed = out/'Audit_Data/Managed' if not dry else out
editor = Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
dotnet = editor/'NetCoreRuntime/dotnet.exe'
compiler = editor/'DotNetSdkRoslyn/csc.dll'
bee = next((base/'Library/Bee/artifacts').glob('*P.dag/Oathx.Sql.rsp'))
source = base/'LocalPackages/com.oathx.sql/Runtime'

def sha(file):
    return hashlib.sha256(Path(file).read_bytes()).hexdigest()

def replace(text, old, new, n=1):
    assert text.count(old) == n, old
    return text.replace(old,new)

def compile_dll(name, lines):
    rsp = out/(name+'.rsp')
    rsp.write_text('\n'.join(lines + ['-out:'+str(managed/(name+'.dll'))]),encoding='utf-8')
    with (out/(name+'.log')).open('x') as log:
        status = subprocess.run([dotnet,compiler,'@'+str(rsp)],cwd=base,
                                stdout=log,stderr=subprocess.STDOUT)
    print((out/(name+'.log')).read_text(errors='replace')[-1800:])
    status.check_returncode()

previous = json.loads((here/'build2.json').read_bytes())
assert all(sha(k)==v for k,v in previous.items())
assert 'MWB23w' in (prior/'Audit_Data/app.info').read_text()
assert 'player-connection' not in (prior/'Audit_Data/boot.config').read_text().lower()
if not dry:
    assert not out.exists() and not (here/'build3.json').exists()
    shutil.copytree(prior,out,ignore=shutil.ignore_patterns('*.cs','*.log','*.rsp','*.pdb','sandbox'))
for file in prior.glob('*.cs'):
    shutil.copyfile(file,out/file.name)

# Native calls and ordering stay unchanged. Only the original capture installs the thread-local recorder.
db = (source/'SqlDatabase.cs').read_text(encoding='utf-8-sig')
db = replace(db,'        private readonly object gate = new object();','''        private readonly object gate = new object();

        /// <summary>Diagnostic-only observer, installed while a successful source transaction is recorded.</summary>
        [ThreadStatic]
        public static Action<string, int, long, long, long, long> observer;''')
db = replace(db, 'var statement = Prepare(sql, parameters);', '''long start = Stopwatch.GetTimestamp();
                var statement = Prepare(sql, parameters, out long binding, out long bound);''',2)
db = replace(db,'private IntPtr Prepare(string sql, object[] parameters)',
             'private IntPtr Prepare(string sql, object[] parameters, out long binding, out long bound)')
db = replace(db,'                for (var index = 0; index < parameters.Length; index++)',
             '                binding = Stopwatch.GetTimestamp();\n                for (var index = 0; index < parameters.Length; index++)')
db = replace(db,'                return statement;','                bound = Stopwatch.GetTimestamp();\n                return statement;')
for start,end in [('ExpectDone(SqliteNative.Step(statement));','ExpectDone(SqliteNative.Step(statement));'),
                  ('var result = SqliteNative.Step(statement);','ExpectDone(result);')]:
    db = replace(db,start,'long executing = Stopwatch.GetTimestamp();\n                    '+start)
    db = replace(db,end,end+'''
                    observer?.Invoke(sql, parameters.Length, binding - start, bound - binding,
                        executing - bound, Stopwatch.GetTimestamp() - executing);''')
(out/'SqlDatabase.cs').write_text(db,encoding='utf8')
lines = [line for line in bee.read_text(encoding='utf-8-sig').splitlines()
         if not line.startswith(('-out:', '-refout:'))]
lines[lines.index('"LocalPackages/com.oathx.sql/Runtime/SqlDatabase.cs"')] = '"'+str(out/'SqlDatabase.cs')+'"'
compile_dll('Oathx.Sql',lines)

# Keep historical S2 sources and evidence readable and hash-verifiable.
capture = (here/'SqlCapture.cs').read_text()
for name, marker in [('HomeVillageEntity.cs', 'heroes.Restore(state);'),
                     ('MiniwowStore.Ledger.cs', 'SqlCapture.Published();')]:
    path = out/name
    path.write_text(replace(path.read_text(encoding='utf-8-sig'),marker,marker+'\n        SqlCapture.Restored();'),encoding='utf-8')
capture = replace(capture, 'row + "," + publication', 'row + "," + publication + "," + restored')
capture = replace(capture,'sealed class SqlCapture','sealed partial class SqlCapture')
capture = replace(capture,'        database.Transaction(sql =>','        item.Observe(database, sql =>')
capture = replace(capture,'        var args = Freeze(parameters);\n\n        writes.Add(db =>\n        {\n            if (db.Execute',
                  '        var args = Freeze(parameters);\n        Project(sql, args);\n\n        writes.Add(db =>\n        {\n            if (db.Execute')
(out/'SqlCapture.cs').write_text(capture,encoding='utf8')
replay = (here/'Replay.cs').read_text()
replay = replay[:replay.index('    /// <summary>Run identical')] + replay[replay.index('    /// <summary>Roll back'):]
(out/'Replay.cs').write_text(replay,encoding='utf8')
rsp = (prior/'game.rsp').read_text()
rsp = rsp.replace(str(prior)+'\\',str(out)+'\\')
for name in ['SqlCapture.cs','Replay.cs']:
    rsp = replace(rsp,str(here/name),str(out/name))
lines = [line for line in rsp.splitlines() if not line.startswith('-out:')]
refs = [i for i,x in enumerate(lines) if x.endswith('/Oathx.Sql.ref.dll"')]
assert len(refs)==1
lines[refs[0]] = '-r:"'+str(managed/'Oathx.Sql.dll')+'"'
sources = sorted((here/'S3').glob('*.cs'))
lines.extend('"'+str(path)+'"' for path in sources)
compile_dll('Assembly-CSharp',lines)

if not dry:
    files = [managed/'Assembly-CSharp.dll',managed/'Oathx.Sql.dll',out/'AuditAlloc.dll',
             out/'Audit_Data/Plugins/x86_64/sqlite3.dll',*out.glob('*.rsp'),*out.glob('*.cs'),
             *sources,*source.glob('*.cs'),here/'WriteLane.cs',here/'build2.json',Path(__file__),bee]
    with (here/'build3.json').open('x') as report:
        json.dump({str(path):sha(path) for path in files},report,indent=2)
