"""Incremental compile for private, non-Development Windows Mono diagnostic runs."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

here = Path(__file__).resolve().parent
stage = here.parent
phase1 = stage.parents[1] / 'phase1-game/p123a'
work = Path('D:/mwb23w')
source = work / 'client'
data = Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
check = sys.argv[1:] == ['check']
base = Path('D:/mwcfg23a/client') if check else source
target = Path(tempfile.mkdtemp(prefix='sql-compile-')) if check else work / 'S2'
assert check or not target.exists()
assert json.loads((stage/'snapshot.json').read_bytes())['delta'] == []
if not check:
    player = work / 'A1'
    assert 'MWB23w' in (player/'Audit_Data/app.info').read_text()
    assert 'player-connection' not in (player/'Audit_Data/boot.config').read_text().lower()
    assert (player/'MonoBleedingEdge').is_dir()
    shutil.copytree(player, target, ignore=shutil.ignore_patterns('bundles','sandbox','log.txt','*.pdb'))
    shutil.copyfile(work/'AuditAlloc.dll',target/'AuditAlloc.dll')
bee = next((base/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
lines = [line for line in bee.read_text(encoding='utf-8-sig').splitlines() if not line.startswith(('-out:', '-refout:'))]
assert all('DEVELOPMENT_BUILD' not in x for x in lines)

def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()

def inject(path, *patches):
    text = (source/path).read_text(encoding='utf-8-sig')
    for old, new in patches:
        assert text.count(old) == 1, old
        text = text.replace(old, new)
    dest = target / Path(path).name
    dest.write_text(text,encoding='utf8')
    lines[lines.index('"'+path+'"')] = str(dest)

home = 'Assets/Scripts/Systems/Home/'
storage = home + 'Storage/'
inject(home+'HomeVillageEntity.Candidate.cs',
       ('var next = state.Fork();','var watch = System.Diagnostics.Stopwatch.StartNew();\n        var next = state.Fork();'),
       ('return next;', 'SqlCapture.Prepared(next, watch);\n\n        return next;'))
inject(home+'HomeVillageEntity.cs',
       ('MiniwowStore.SaveVillage(', 'SqlCapture.Commit(next);\n        MiniwowStore.SaveVillage('),
       ('        state = next;', '        state = next;\n        SqlCapture.Published();'))
inject(storage+'MiniwowStore.Ledger.cs',
       ('Open().Transaction(sql =>\n', 'SqlCapture.Record(Open(), sql =>\n'),
       ('Open().Transaction(sql => WriteTasks','SqlCapture.Record(Open(), sql => WriteTasks'),
       ('committedTasks = next;', 'committedTasks = next;\n        SqlCapture.Published();'),
       ('JsonConvert.SerializeObject(value)', 'SqlCapture.Encode(value)'),
       ('JsonConvert.SerializeObject(next.guideGroups)', 'SqlCapture.Encode(next.guideGroups)'),
       ('JsonConvert.SerializeObject(next.pendingDialogues)', 'SqlCapture.Encode(next.pendingDialogues)'))
inject(storage+'MiniwowStore.Reports.cs',
       ('JsonConvert.SerializeObject(next.lastFight)', 'SqlCapture.Encode(next.lastFight)'),
       ('JsonConvert.SerializeObject(row.assembly)', 'SqlCapture.Encode(row.assembly)'))
inject('Assets/Scripts/AuditProbe.cs',
       ('            case "upgrade":', (phase1/'Upgrade.cs.inc').read_text()+'            case "upgrade":'),
       ('            case "claim":', '''            case "claimFirst":
            case "claimSecond":
            {
                int id = cmd == "claimFirst" ? 60974 : 60979;
                bool before = h.village.HasTaskReceipt(id);
                XPluginUtility.FireEvent(new TaskClaimRequested { taskId = id });
                notes.WriteLine($"receipt {id} {before} {h.village.HasTaskReceipt(id)}");
                break;
            }
            case "claim":'''),
       ('    private void LateUpdate()', '''    private IEnumerator replay;

    private void LateUpdate()'''),
       ('        if (now<next || step>=commands.Length) return;', '''        if (replay != null)
        {
            try
            {
                if (replay.MoveNext())
                    return;

                notes.WriteLine("SQL COMPLETE");
            }
            catch (Exception error)
            {
                notes.WriteLine("FAIL SQL " + error);
            }

            replay = null;
        }

        if (now<next || step>=commands.Length) return;'''),
       ('            case "exit":','''            case "sqlReplay":
                replay = MiniwowStore.Replay();
                return;
            case "exit":'''))
for filename in ['Replay.cs','WriteLane.cs','SqlCapture.cs']:
    lines.append('"'+str(here/filename)+'"')
dll = target/('Assembly-CSharp.dll' if check else 'Audit_Data/Managed/Assembly-CSharp.dll')
rsp = target/'game.rsp'
rsp.write_text('\n'.join(lines+['-define:AUDIT_ALLOC',f'-out:{dll}']))
with (target/'compile.log').open('x') as log:
    cmd = [data/'NetCoreRuntime/dotnet.exe', data/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)]
    status = subprocess.run(cmd, cwd=base, stdout=log, stderr=subprocess.STDOUT)
print(target, (target/'compile.log').read_text(errors='replace')[-1200:])
status.check_returncode()
if not check:
    native = target/'Audit_Data/Plugins/x86_64/sqlite3.dll'
    assert sha(native) == json.loads((source/'LocalPackages/com.oathx.sql/native-provenance.json').read_bytes())['binarySha256']
    files = [dll,native,rsp,bee,target/'AuditAlloc.dll',*target.glob('*.cs'),*here.glob('*.cs'),Path(__file__)]
    with (here/'build2.json').open('x') as report:
        json.dump({str(path):sha(path) for path in files},report,indent=2)
