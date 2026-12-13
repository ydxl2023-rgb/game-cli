using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;

var definition = JsonConvert.DeserializeObject<SkillPresentationDefinition>(
    "{\"events\":[{\"time\":0.5,\"kind\":0,\"dataId\":8,\"checkType\":1},{\"time\":0.2,\"kind\":0,\"dataId\":7,\"checkType\":0}]}");
var timeline = new SkillTimeline(f64.One, definition.events.Select(value =>
    new SkillFrameEvent(f64.FromDouble(value.time), value.kind, value.dataId, value.checkType)));
if (timeline.events[0].checkType != SkillAttackCheckType.Normal || timeline.events[0].dataId != 7
    || timeline.events[1].checkType != SkillAttackCheckType.Bullet || timeline.events[1].dataId != 8)
    throw new Exception("Authored dispatch metadata lost during JSON/timeline ordering.");
var restored = JsonConvert.DeserializeObject<SkillPresentationDefinition>(JsonConvert.SerializeObject(definition));
if (restored.events[0].checkType != SkillAttackCheckType.Bullet)
    throw new Exception("Serialization lost projectile dispatch.");
var legacy = JsonConvert.DeserializeObject<SkillPresentationEvent>("{\"kind\":0,\"dataId\":2}");
if (legacy.checkType != SkillAttackCheckType.Normal)
    throw new Exception("Missing serialized checkType must retain original Normal field default.");
Console.WriteLine("PASS JSON -> detached timeline preserves Normal/Bullet through stable ordering.");
Console.WriteLine("PASS serialization roundtrip preserves Bullet.");
Console.WriteLine("PASS missing serialized checkType defaults Normal for actual frame objects.");
namespace UnityEngine { }
namespace Oathx.Battle.Render { public sealed class BattlePresentationCatalog { } }
