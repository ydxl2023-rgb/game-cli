"""Compile the protected observer with a single additional discovery identity filter."""
from pathlib import Path
import sys,json
folder=Path(__file__).resolve().parent
sys.path.insert(0,str(folder.parent/'continuous-01-14'))
from preflight_chain import HERE, LEGACY, ROOT, read, digest
import prepare_route
label=sys.argv[1]
assert __debug__ and label.isalnum()
prepare_route.build(label)
stage=LEGACY/'cache'/(label+'-sources')
sources=[folder/'SkillWheelReview.cs',folder/'WaitingBoundsReview.cs',HERE/'followup/WaitingCaptionProbe.cs',HERE/'MiniwowPointerProbe.cs',HERE/'MiniwowProgressProbe.cs']
for source in sources:
    target=stage/source.name
    if source.name!='MiniwowPointerProbe.cs':
        target.write_bytes(source.read_bytes())
        continue
    old=source.read_text(encoding='utf-8-sig')
    key='bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
    assert old.count(key)==1
    extra='''string discovery = request.Value<string>("discovery");
        if (!string.IsNullOrEmpty(discovery))
        {
            var cell = button.GetComponentInParent<BattleRandomMapCellView>();
            if (!cell || button.name != "RandomEventClick")
                return false;

            var field = typeof(BattleRandomMapCellView).GetField("eventId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if ((string)field.GetValue(cell) != discovery)
                return false;
        }

        '''
    target.write_text(old.replace(key,extra+key),encoding='utf-8')
dll=prepare_route.gear.compile_observer.build(label+'New-route')
data=read(dll.with_name('compile.json'))
with dll.with_name('review.json').open('x') as out:
    json.dump(dict(references=data['references'],dll=str(dll),sha256=digest(dll),
        sources={str(p.relative_to(ROOT)):digest(p) for p in [*stage.glob('*.cs'),*sources,Path(__file__).resolve()]}),out,indent=2)




