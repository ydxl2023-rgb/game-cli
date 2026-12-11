"""Prepare distinct external final19 observers; no compilation or Unity operations."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
OLD = HERE.parent / "independent-final18-speed-authoring"

hit = (OLD / "IndependentHitAudit.cs").read_text(encoding="utf8")
hit = hit.replace("IndependentHitAudit", "IndependentHitAudit19")
hit = hit.replace("Dictionary<int,Transform>", "Dictionary<int,BattleHealthIndicator>")
hit = hit.replace("List<Transform>", "List<BattleHealthIndicator>")
hit = hit.replace("Transform bar;", "BattleHealthIndicator bar;")
hit = hit.replace("bar.parent.gameObject", "bar.gameObject")
hit = hit.replace("item.parent.gameObject", "item.gameObject")
hit = hit.replace("int oldHealth = Mathf.RoundToInt(bar.localScale.x / .94f * maxima[id]);",
                  'int oldHealth = Mathf.RoundToInt(Read<float>(bar,"displayedHealth"));')
hit = hit.replace('["position"] = new JArray(actor.transform.localPosition.x,actor.transform.localPosition.y,actor.transform.localPosition.z),',
'''["position"] = new JArray(actor.transform.localPosition.x,actor.transform.localPosition.y,actor.transform.localPosition.z),
                    ["logicalPosition"] = new JArray(actor.transform.parent.parent.localPosition.x,
                        actor.transform.parent.parent.localPosition.y,actor.transform.parent.parent.localPosition.z),
                    ["rendererScale"] = new JArray(actor.transform.localScale.x,actor.transform.localScale.y,actor.transform.localScale.z),''')
assert ".94f" not in hit
(HERE / "IndependentHitAudit19.cs").write_text(hit, encoding="utf8")

entrance = (OLD / "IndependentEntranceAudit16.cs").read_text(encoding="utf8")
entrance = entrance.replace("IndependentEntranceAudit16", "IndependentEntranceAudit19")
entrance = entrance.replace("List<Transform>", "List<BattleHealthIndicator>")
entrance = entrance.replace("t.parent.gameObject", "t.gameObject")
entrance = entrance.replace('["localPosition"]=V(actor.transform.localPosition)',
                           '["localPosition"]=V(actor.transform.parent.parent.localPosition),["rendererLocalPosition"]=V(actor.transform.localPosition),["rendererScale"]=V(actor.transform.localScale)')
(HERE / "IndependentEntranceAudit19.cs").write_text(entrance, encoding="utf8")

for before, after in (("IndependentSpeedAudit18", "IndependentSpeedAudit19"),
                      ("IndependentLoadingAudit16", "IndependentLoadingAudit19"),
                      ("IndependentEffectOwner16", "IndependentEffectOwner19")):
    text = (OLD / (before + ".cs")).read_text(encoding="utf8").replace(before, after)
    (HERE / (after + ".cs")).write_text(text, encoding="utf8")
print("Prepared distinct external hit/entrance/speed/loading/effect19 observer source; not compiled or loaded.")
