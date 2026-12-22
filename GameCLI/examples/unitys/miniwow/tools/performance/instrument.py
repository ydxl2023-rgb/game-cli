"""Run from client in Edit Mode. Stage disposable sampling hooks outside tracked product changes."""
from pathlib import Path
import sys
base = Path('Assets/Scripts/Systems')
home = base/'Home/HomeVillageEntity.cs'
root = Path('Library/MWPerf')
root.mkdir(exist_ok=True, parents=True)
ledger = base/'Home/Storage/MiniwowStore.Ledger.cs'
paths = [home, ledger]
probe = base/'Home/VillagePerf.cs'
if not __debug__ or sys.argv[1:] not in (['add'], ['remove']):
    raise SystemExit('Use python instrument.py add or remove with assertions enabled')
if sys.argv[1]=='remove':
    for path in paths+[probe]:
        assert path.read_bytes()==(root/path.name).read_bytes(), f'Changed during profiling: {path}'
        if path != probe:
            assert (root/(path.name+'.orig')).is_file()
    for path in paths:
        saved = root/(path.name+'.orig')
        path.write_bytes(saved.read_bytes())
        saved.unlink()
    probe.unlink()
    sys.exit()
assert not probe.exists()
assert all(not (root/(path.name+'.orig')).exists() for path in paths)
prepared = {}
for path in paths:
    saved = root/(path.name+'.orig')
    src = path.read_text(encoding='utf-8-sig')
    if path == home:
        assert src.count('var copy = CaptureActivity();') == 1
        assert src.count('VillageCopy.Copy(state);') >= 1
        src = src.replace('var copy = CaptureActivity();', """VillagePerf.Trace();
        VillagePerf.f.copies++;
        long begin = VillagePerf.Now;
        var copy = CaptureActivity();""")
        src = src.replace('MiniwowStore.RestoreReports(copy);', """MiniwowStore.RestoreReports(copy);
        VillagePerf.f.copy += VillagePerf.Now - begin;""")
        src = src.replace('VillageCopy.Copy(state);', 'VillagePerf.Copy(state);')
    else:
        assert src.count('string attempt = next.lastFight?.attemptId;') == 1
        assert src.count('if (attempt != null)') == 1
        src = src.replace('string attempt = next.lastFight?.attemptId;', """VillagePerf.f.saves++;
        long begin = VillagePerf.Now;
        string attempt = next.lastFight?.attemptId;""")
        src = src.replace('if (attempt != null)', """VillagePerf.f.writes++;
        VillagePerf.f.write += VillagePerf.Now - begin;
        if (attempt != null)""")
        assert src.count('name, JsonConvert.SerializeObject(value));') == 1
        src = src.replace('name, JsonConvert.SerializeObject(value));',
                          'name, JsonConvert.SerializeObject(value));\n        VillagePerf.f.sections++;')
    prepared[path] = src.encode('utf8')
prepared[probe] = Path(__file__).with_name(probe.name).read_bytes()
for path in paths:
    (root/(path.name+'.orig')).write_bytes(path.read_bytes())
for path, data in prepared.items():
    (root/path.name).write_bytes(data)
    path.write_bytes(data)
