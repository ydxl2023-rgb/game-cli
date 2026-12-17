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
if label.startswith("Plunder"):
    # Hauling points move continuously. Keep the same root and raycast surface, allow
    # translation within a small fraction of its bounds over the 80 ms observation.
    start=code.index("        if (hitId != surface")
    end=code.index("        {",start)
    code=code[:start]+"""        bool hauling = selected.GetComponentInParent<UIManor>() && selected.name.StartsWith("res_");
        float tolerance = hauling ? Mathf.Max(.5f, Mathf.Min(bounds.width, bounds.height) * .15f) : .5f;
        if (hitId != surface || (geometry.min - bounds.min).sqrMagnitude > tolerance * tolerance
            || (geometry.max - bounds.max).sqrMagnitude > tolerance * tolerance)
"""+code[end:]
    code = code.replace(key, key + """
            case VMManorRival rival: return rival.uid;
            case VMManorQueue job: return job.resourceId;
            case VMHeroCard heroCard: return heroCard.heroId;""")
    code = code.replace(anchor, """        if (owner == "UIManorRival")
        {
            var row = button.GetComponentsInParent<IWidget>().Select(w => w.GetVM())
                .OfType<VMManorRival>().FirstOrDefault();
            if (row == null || (row.sourceIndex < 0) != (button.name == "TopClick")
                || request["neighborIndex"] != null && row.sourceIndex != request.Value<int>("neighborIndex"))
                return false;
        }
""" + anchor)
code = code.replace(anchor, '''        string field = request.Value<string>("manorField");
        if (field != null)
        {
            var page = button.GetComponentInParent<UIManor>();
            if (!page || !(field == "locations" || field == "actions" || field == "dismiss" || field == "recalls"
                || field == "plunderButtons")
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
