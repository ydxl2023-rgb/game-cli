using Newtonsoft.Json.Linq;
using UnityEngine;
/// <summary>Independent actual scene ownership of effects after real reentry.</summary>
public static class IndependentEffectOwner19
{
    public static string Snapshot()
    {
        var rows=new JArray();
        foreach(var effect in Object.FindObjectsOfType<BattleEffectView>())
        {
            if(!effect)continue;
            var owner=effect.GetComponentInParent<BattleLaneView>();
            rows.Add(new JObject{["id"]=effect.GetInstanceID(),["name"]=effect.name,["ownerLaneId"]=owner?owner.GetInstanceID():0});
        }
        return rows.ToString();
    }
}
