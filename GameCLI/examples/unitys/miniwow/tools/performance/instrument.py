"""Run from client in Edit Mode. Stage disposable sampling hooks outside tracked product changes."""
from pathlib import Path
import sys
base = Path('Assets/Scripts/Systems')
home = base/'Home/HomeVillageEntity.cs'
root = Path('Library/MWPerf')
root.mkdir(exist_ok=True, parents=True)
paths = [home, base/'Task/TaskCollectionEntity.cs', base/'Opening/HomeOpening.cs']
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
    src = src.replace('(storageKey', '(VillagePerf.Key(storageKey)')
    if path==home:
        src = src.replace('return JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(state));','''VillagePerf.Trace();
        VillagePerf.f.copies++;
        long begin = VillagePerf.Now;
        string text = JsonConvert.SerializeObject(state);
        long mid = VillagePerf.Now;
        var result = JsonConvert.DeserializeObject<HomeVillageSave>(text);
        VillagePerf.f.copy += VillagePerf.Now - begin;
        VillagePerf.f.read += VillagePerf.Now - mid;
        return result;''')
        setting = ', saveSettings' if 'SerializeObject(next, saveSettings)' in src else ''
        src = src.replace('SerializeObject(next, saveSettings)', 'SerializeObject(next)')
        src = src.replace('PlayerPrefs.SetString(VillagePerf.Key(storageKey), JsonConvert.SerializeObject(next));\n        PlayerPrefs.Save();','''VillagePerf.f.saves++;
        long begin = VillagePerf.Now;
        string data = JsonConvert.SerializeObject(next);
        long mid = VillagePerf.Now;
        PlayerPrefs.SetString(VillagePerf.Key(storageKey), data);
        PlayerPrefs.Save();
        VillagePerf.f.writes++;
        VillagePerf.f.serial += mid - begin;
        VillagePerf.f.write += VillagePerf.Now - mid;
        VillagePerf.f.bytes = data.Length;''')
        src = src.replace('return JsonConvert.DeserializeObject<ExploreDispatchSave[]>(\n            JsonConvert.SerializeObject(state.explore.dispatches.Values));', '''long begin = VillagePerf.Now;
        var dispatches = JsonConvert.DeserializeObject<ExploreDispatchSave[]>(
            JsonConvert.SerializeObject(state.explore.dispatches.Values));
        VillagePerf.f.capture += VillagePerf.Now - begin;
        VillagePerf.f.dispatch++;
        return dispatches;''')
        src = src.replace('string json = JsonConvert.SerializeObject(state, activitySettings);', '''VillagePerf.f.activities++;
        long start = VillagePerf.Now;
        string json = JsonConvert.SerializeObject(state, activitySettings);
        long mid = VillagePerf.Now;''').replace('return JsonConvert.DeserializeObject<HomeVillageSave>(json, activitySettings);', '''var result = JsonConvert.DeserializeObject<HomeVillageSave>(json, activitySettings);
        VillagePerf.f.activity += VillagePerf.Now - start;
        VillagePerf.f.activityRead += VillagePerf.Now - mid;
        return result;''')
        src = src.replace('var routes = new (int, string, ExploreDispatchPhase)', '''long start = VillagePerf.Now;
        var routes = new (int, string, ExploreDispatchPhase)''').replace('return routes;', '''VillagePerf.f.dispatch++;
        VillagePerf.f.capture += VillagePerf.Now - start;
        return routes;''')
        src = src.replace('string data = JsonConvert.SerializeObject(next);',
                          'string data = JsonConvert.SerializeObject(next'+setting+');')
        assert 'f.writes++' in src
    prepared[path] = src.encode('utf8')
prepared[probe] = Path(__file__).with_name(probe.name).read_bytes()
for path in paths:
    (root/(path.name+'.orig')).write_bytes(path.read_bytes())
for path, data in prepared.items():
    (root/path.name).write_bytes(data)
    path.write_bytes(data)
