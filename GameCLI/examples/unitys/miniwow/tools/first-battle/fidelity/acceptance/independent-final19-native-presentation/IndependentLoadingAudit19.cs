using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Read-only supplementary fade observation, joined offline to entrance frames.</summary>
public static class IndependentLoadingAudit19
{
    private const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static JArray frames,errors;
    private static int last;
    public static string Begin(){frames=new JArray();errors=new JArray();last=-1;EditorApplication.update+=Record;return "loading observing";}
    public static string End(string folder)
    {
        EditorApplication.update-=Record;
        File.WriteAllText(Path.Combine(folder,"independent-loading-frames.json"),frames.ToString());
        File.WriteAllText(Path.Combine(folder,"independent-loading-errors.json"),errors.ToString());
        return new JObject{["frames"]=frames.Count,["errors"]=errors.Count}.ToString();
    }
    private static void Record()
    {
        if(!EditorApplication.isPlaying||Time.frameCount==last)return;last=Time.frameCount;
        try
        {
            var rows=new JArray();
            foreach(var p in UnityEngine.Object.FindObjectsOfType<BattlePassageView>())
            {
                var image=(Image)typeof(BattlePassageView).GetField("entryLoadingFade",flags).GetValue(p);
                if(!image)continue;
                rows.Add(new JObject{["id"]=p.GetInstanceID(),["fadeId"]=image.GetInstanceID(),["activeSelf"]=image.gameObject.activeSelf,
                    ["activeInHierarchy"]=image.gameObject.activeInHierarchy,["alpha"]=image.color.a,["inheritedAlpha"]=image.canvasRenderer.GetInheritedAlpha()});
            }
            frames.Add(new JObject{["frame"]=Time.frameCount,["uiTime"]=Time.unscaledTimeAsDouble,["passages"]=rows});
        }
        catch(Exception error){errors.Add(error.ToString());EditorApplication.update-=Record;}
    }
}
