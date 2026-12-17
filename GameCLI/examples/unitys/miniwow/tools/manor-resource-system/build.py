"""Compile the external observer with stable worker and button selection. No changes in Assets."""
from pathlib import Path
import json
import sys

here = Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'continuous-01-14'))
from preflight_chain import HERE, LEGACY, ROOT, read, digest
import prepare_route

label, = sys.argv[1:]
assert __debug__ and label.isalnum()
prepare_route.build(label)
stage = LEGACY/'cache'/(label+'-sources')
sources = [HERE/'MiniwowPointerProbe.cs', HERE/'MiniwowProgressProbe.cs', here/'ManorObservation.cs']
for source in sources:
    (stage/source.name).write_bytes(source.read_bytes())
probe = stage/sources[0].name
code = probe.read_text(encoding='utf-8-sig')
if label.startswith("Mystic"):
    anchor = '        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
    assert code.count(anchor) == 1
    code = code.replace(anchor, """        if (request["dismissRow"] != null)
        {
            var widgets = button.GetComponentsInParent<IWidget>();
            var row = widgets.Select(w => w.GetVM()).OfType<VMManorDungeonDismiss>().FirstOrDefault();
            var host = widgets.Select(w => w.GetVM()).OfType<VMManorDungeonDialogs>().FirstOrDefault();
            int selected = request.Value<int>("dismissRow");
            if (row == null || host == null || selected < 0 || selected >= host.Dismissals.Count
                || !ReferenceEquals(host.Dismissals[selected], row))
                return false;
        }
        if (request["realmGrid"] != null)
        {
            var map = button.GetComponentInParent<UIManorDungeonMain>();
            if (!map || Read<Button[]>(map, "grids").ElementAtOrDefault(request.Value<int>("realmGrid")) != button)
                return false;
        }
""" + anchor)
anchor = '        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
key = '            case VMHomeEntry entry: return entry.entryId;'
assert code.count(anchor) == code.count(key) == 1
code = code.replace(key, key + '\n            case VMManorWorker worker: return worker.identity;')
code = code.replace(anchor, '''        string field = request.Value<string>("manorField");
        if (field != null)
        {
            var page = button.GetComponentInParent<UIManor>();
            if (!page || !(field == "locations" || field == "actions" || field == "dismiss" || field == "recalls")
                || Read<Button[]>(page, field).ElementAtOrDefault(request.Value<int>("slot")) != button)
                return false;
        }
''' + anchor)
probe.write_text(code, encoding='utf8')
dll = prepare_route.gear.compile_observer.build(label+'New-route')
data = read(dll.with_name('compile.json'))
with dll.with_name('review.json').open('x') as out:
    json.dump(dict(references=data['references'],dll=str(dll),sha256=digest(dll),
                   sources={str(p.relative_to(ROOT)):digest(p) for p in [*stage.glob('*.cs'),*sources]}),out,indent=2)
print(dll)
