"""Stage additional counters only in an idle, disposable copy. No package changes."""
from pathlib import Path
import sys

root = Path(sys.argv[1]).resolve(strict=True)
assert root == Path('D:/MWBuild-20261222/client') and not (root/'Temp/UnityLockfile').exists()
assert 'companyName: MWStorageIsolated' in (root/'ProjectSettings/ProjectSettings.asset').read_text('utf8')
home = root/'Assets/Scripts/Systems/Home'
storage = home/'Storage'
frame = root/'Assets/Editor/FrameRun.cs'
def replace(file, old, new):
    src=file.read_text('utf-8-sig')
    assert src.count(old)==1, (file, old)
    file.write_text(src.replace(old,new),'utf8')

replace(home/'HomeVillageEntity.cs','var copy = CaptureActivity();',
        'MiniwowStore.snapshots++;\n        var copy = CaptureActivity();')
for path in storage.glob('MiniwowStore*.cs'):
    src = path.read_text('utf-8-sig')
    if 'JsonConvert.SerializeObject(' in src:
        path.write_text(src.replace('JsonConvert.SerializeObject(', 'MeasuredJson('),'utf8')
store = storage/'MiniwowStore.cs'
replace(store, 'return Initialize(path);', '''long beginOpen = System.Diagnostics.Stopwatch.GetTimestamp();
            var connection = Initialize(path);
            openTicks += System.Diagnostics.Stopwatch.GetTimestamp() - beginOpen;
            return connection;''')
replace(store,'Validate(staged);','''Validate(staged);
                startupQ = staged.queryCount;
                startupW = staged.writeCount;
                startupTicks = staged.commitTicks;''')
replace(store,'private static SqlDatabase database;', '''private static SqlDatabase database;
    public static long snapshots, jsonCalls, openTicks, startupQ, startupW, startupTicks;
    public static string Measurements()
    {
        return string.Join(",", System.Diagnostics.Stopwatch.Frequency, openTicks, snapshots, jsonCalls,
            (database?.queryCount ?? 0) + startupQ, (database?.writeCount ?? 0) + startupW,
            (database?.commitTicks ?? 0) + startupTicks);
    }
    private static string MeasuredJson(object source)
    {
        jsonCalls++;
        return JsonConvert.SerializeObject(source);
    }''')
replace(frame, 'Debug.Log("MW_FRAME_PHASE " + step);',
        '''Debug.Log("MW_OPS " + step + "," + MiniwowStore.Measurements());
            Debug.Log("MW_FRAME_PHASE " + step);''')
