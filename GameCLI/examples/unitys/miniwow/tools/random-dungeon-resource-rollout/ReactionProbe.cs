using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>External Play Mode observer. No live combat or persistence input is written.</summary>
public static class ReactionProbe
{
    private static readonly List<GameObject> pending = new List<GameObject>();
    private static readonly HashSet<int> heard = new HashSet<int>();
    private static int samples;

    private static T Field<T>(BattleLaneEffects fx, string name)
    {
        return (T)typeof(BattleLaneEffects).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fx);
    }

    public static string Sample(string path, string ids)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var room = Object.Instantiate(prefab, Vector3.up * 10000, Quaternion.identity);
        pending.Add(room);
        var fx = room.GetComponent<BattleLaneEffects>();
        try
        {
            var audio = Field<AudioSource>(fx, "battleAudio");
            var results = new JObject();
            var cases = new Dictionary<string, FightTarget> {
                {"old", JsonConvert.DeserializeObject<FightTarget>("{\"delta\":-5,\"health\":4}")},
                {"zero", new FightTarget()},
                {"block", new FightTarget {blocked=true}},
                {"evade", new FightTarget {evaded=true}},
                {"miss", new FightTarget {missed=true}},
                {"critical", new FightTarget {critical=true}},
                {"priority", new FightTarget {blocked=true, evaded=true, critical=true}},
                {"missBeforeCrit", new FightTarget {missed=true, critical=true}}
            };
            foreach (var item in cases)
            {
                audio.Stop();
                var clip = fx.PlayReaction(item.Value);
                results[item.Key] = new JObject {
                    ["clip"] = clip ? clip.name : "",
                    ["playing"] = audio.isPlaying,
                    ["samples"] = clip ? clip.samples : 0
                };
            }
            results["gain"] = Field<float>(fx,"reactionVolume");
            results["muted"] = audio.mute;
            results["sourceVolume"] = audio.volume;
            var bullets = new JObject();
            foreach (int id in JsonConvert.DeserializeObject<int[]>(ids))
            {
                var play = Config.Excel.fightPlayConfig[id];
                var def = Config.Excel.fightProjectileConfig[id];
                if (!fx.Select(play,true))
                    throw new InvalidOperationException("Absent play "+id);

                var start = room.transform.Find("team_1").localPosition;
                var end = room.transform.Find("team_0").localPosition;
                fx.QueueProjectiles(def,start,new[]{end},-1,1);
                var list = Field<IList>(fx,"frozenProjectiles");
                var shot = list[0];
                var prop = shot.GetType().GetProperty("effect");
                fx.Tick(def.FireTimes[0]+def.MoveTime*.2f);
                var view = (Component)prop.GetValue(shot);
                var a = view.transform.localPosition;
                fx.Tick(def.MoveTime*.5f);
                var b = view.transform.localPosition;
                fx.Tick(Mathf.Max(def.TotalTime,def.MoveTime)+.1f);
                bullets[id.ToString()] = new JObject {
                    ["moved"] = Vector3.Distance(a,b), ["remaining"] = list.Count
                };
            }
            results["bullets"] = bullets;
            fx.Close();
            results["stopped"] = !audio.isPlaying;
            return results.ToString(Formatting.None);
        }
        finally
        {
            Object.Destroy(room);
        }
    }

    public static string Clean()
    {
        int alive = pending.Count(item => item);
        pending.Clear();
        return alive.ToString();
    }

    private static void Observe()
    {
        samples++;
        foreach (var fx in Object.FindObjectsOfType<BattleLaneEffects>())
        {
            var source = Field<AudioSource>(fx,"battleAudio");
            if (source && source.isPlaying)
                heard.Add(source.GetInstanceID());
        }
    }

    public static string Listen(bool enable)
    {
        EditorApplication.update -= Observe;
        if (enable)
        {
            samples = 0;
            heard.Clear();
            EditorApplication.update += Observe;
        }
        return JsonConvert.SerializeObject(new { samples, playingSources=heard.Count });
    }
}
