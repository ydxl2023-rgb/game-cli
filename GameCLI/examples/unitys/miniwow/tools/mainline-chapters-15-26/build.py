"""Compile alongside the unchanged legacy native probes, outside Assets."""
from pathlib import Path
import sys
local = Path(__file__).resolve().parent
sys.path.insert(0, str(local.parent/'continuous-01-14'))
from preflight_chain import HERE, LEGACY, ROOT, read, digest
import json, sys
import prepare_route

label = sys.argv[1]
assert __debug__ and label.isalnum()
prepare_route.build(label)
stage = LEGACY/'cache'/(label+'-sources')
sources = [local.parent/'explore-system/acceptance/ExploreReviewObserver.cs',local.parent/'tower-system/TowerObservation.cs',local.parent/'statue-system/StatueObservation.cs',local.parent/'arena-system/ArenaObservation.cs', HERE/'MiniwowPointerProbe.cs', HERE/'MiniwowProgressProbe.cs']
for source in sources:
    payload=source.read_bytes()
    if source.name=='ExploreReviewObserver.cs':
        # Reuse only the historical read-only route and its two local dependencies.
        code=payload.decode('utf-8-sig')
        subset=code[:code.index('    /// <summary>')]
        for signature in ('public static string SanctuaryNavigation()', 'private static object Field(', 'private static float[] Vector('):
            start=code.index('    '+signature)
            subset+=code[start:code.index('\n    }',start)+6]+'\n'
        payload=(subset+'}\n').encode('utf8')
    if source.name=='MiniwowPointerProbe.cs':
        key=b'case VMForgeStock stock: return stock.identity;'
        assert payload.count(key)==1
        payload=payload.replace(key,key+b'\n            case VMStatueItem seal: return seal.instanceId;\n            case VMArenaHero card: return card.heroId;')
    (stage/source.name).write_bytes(payload)
def extend_arena(stage):
        # Only the staged observer is extended. Exact UI rows still pass the shared raycast gate.
        probe = stage / 'MiniwowPointerProbe.cs'
        code = probe.read_text(encoding='utf-8-sig')
        anchor = '        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
        assert code.count(anchor) == 1
        probe.write_text(code.replace(anchor, '''        string field = request.Value<string>("arenaField");
        if (field != null)
        {
            var arena = button.GetComponentInParent<UIArena>();
            if (!arena || !(field == "goodsButtons" || field == "offerButtons" || field == "rewardTabs"
                || field == "statTabs" || field == "sideButtons" || field == "metricButtons"))
                return false;

            if (Read<Button[]>(arena, field).ElementAtOrDefault(request.Value<int>("slot")) != button)
                return false;
        }
        if (request.Value<bool>("leadingHero"))
        {
            var hero = button.GetComponentInParent<UIArenaHero>();
            if (!hero || !hero.vm)
                return false;

            var first = UnityEngine.Object.FindObjectsOfType<UIArenaHero>()
                .OrderByDescending(item => item.transform.position.y).ThenBy(item => item.transform.position.x).First();
            if (first != hero)
                return false;

            result["hero"] = hero.vm.heroId;
        }
''' + anchor), encoding='utf8')
extend_arena(stage)
dll = prepare_route.gear.compile_observer.build(label+'New-route')
data = read(dll.with_name('compile.json'))
with dll.with_name('review.json').open('x') as out:
    json.dump(dict(references=data['references'],dll=str(dll),sha256=digest(dll),
                   sources={str(p.relative_to(ROOT)):digest(p) for p in [*stage.glob('*.cs'),*sources]}),out,indent=2)
