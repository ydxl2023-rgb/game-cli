using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Spine;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Independent tools-only observation of room phases, per-actor mix ownership and UI timers.</summary>
public static class IndependentEntranceAudit19
{
    private const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static JArray frames,events,shots;
    private static int lastFrame,errors;
    private static string prefix,closePhase;
    private static JObject closed;
    private static HashSet<string> captured=new HashSet<string>();
    private static T Read<T>(object owner,string field){return (T)owner.GetType().GetField(field,flags).GetValue(owner);}
    private static JArray V(Vector3 p){return new JArray(p.x,p.y,p.z);}
    private static int Identity(object o){return o==null?0:RuntimeHelpers.GetHashCode(o);}
    private static JToken Mix(AnimationStateData data,string from,string to)
    {
        var a=data.SkeletonData.FindAnimation(from);var b=data.SkeletonData.FindAnimation(to);
        return a==null||b==null ? JValue.CreateNull() : new JValue(data.GetMix(a,b));
    }
    private static JObject Pairs(AnimationStateData d)
    {
        return new JObject{["run-idle"]=Mix(d,"run","battle_idle"),["jump-idle"]=Mix(d,"jump","battle_idle"),
            ["death-idle"]=Mix(d,"death","battle_idle"),["idle-jump"]=Mix(d,"battle_idle","jump"),["birth-idle"]=Mix(d,"birth","battle_idle")};
    }
    private static JObject Track(TrackEntry t,int depth=0)
    {
        if(t==null)return null;
        return new JObject{["identity"]=Identity(t),["name"]=t.Animation.Name,["time"]=t.TrackTime,["animationTime"]=t.AnimationTime,
            ["duration"]=t.Animation.Duration,["loop"]=t.Loop,["delay"]=t.Delay,["mixDuration"]=t.MixDuration,["mixTime"]=t.MixTime,
            ["next"]=depth<3?Track(t.Next,depth+1):null,["mixingFrom"]=depth<3?Track(t.MixingFrom,depth+1):null};
    }
    public static string Begin(string name)
    {
        frames=new JArray();events=new JArray();shots=new JArray();captured.Clear();lastFrame=-1;errors=0;prefix=name;closePhase=null;closed=null;
        EditorApplication.update+=Record;return "independent entrance observing";
    }
    public static string End(string folder)
    {
        EditorApplication.update-=Record;
        File.WriteAllText(Path.Combine(folder,"independent-entrance-frames.json"),frames.ToString());
        File.WriteAllText(Path.Combine(folder,"independent-entrance-events.json"),events.ToString());
        File.WriteAllText(Path.Combine(folder,"independent-entrance-images.json"),shots.ToString());
        return new JObject{["frames"]=frames.Count,["events"]=events.Count,["errors"]=errors,["images"]=shots.Count}.ToString();
    }
    public static string Snapshot(){return Inspect().ToString();}
    public static string ArmClose(string phase){closePhase=phase;closed=null;return "armed actual "+phase;}
    public static string Closed(){return closed==null?"{\"status\":\"waiting\"}":closed.ToString();}
    private static JObject Actor(SkeletonAnimation actor,int instance,int model,bool hero)
    {
        var data=actor.AnimationState.Data;var cached=actor.skeletonDataAsset.GetAnimationStateData();
        return new JObject{["id"]=actor.GetInstanceID(),["instanceId"]=instance,["modelId"]=model,["hero"]=hero,
            ["renderer"]=actor.GetComponent<MeshRenderer>().enabled,["active"]=actor.gameObject.activeInHierarchy,["speed"]=actor.timeScale,
            ["track"]=Track(actor.AnimationState.GetCurrent(0)),["dataId"]=Identity(data),["cachedDataId"]=Identity(cached),
            ["usesSharedData"]=ReferenceEquals(data,cached),["defaultMix"]=data.DefaultMix,["mixes"]=Pairs(data),["cachedMixes"]=Pairs(cached),
            ["source"]=AssetDatabase.GetAssetPath(actor.skeletonDataAsset),["localPosition"]=V(actor.transform.parent.parent.localPosition),["rendererLocalPosition"]=V(actor.transform.localPosition),["rendererScale"]=V(actor.transform.localScale)};
    }
    private static JObject Inspect()
    {
        var runtime=RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var owners=runtime==null?null:Read<BattleLaneView[]>(runtime,"lanes");var lanes=new JArray();
        foreach(var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var definition=Read<FightLane>(lane,"formation");if(definition==null)continue;
            var actors=Read<Dictionary<int,SkeletonAnimation>>(lane,"actors");var models=Read<Dictionary<int,int>>(lane,"modelKeys");var hero=Read<SkeletonAnimation>(lane,"hero");
            var action=Read<FightAction>(lane,"playing");var entering=Read<SkeletonAnimation>(lane,"enteringBoss");var small=Read<List<BattleHealthIndicator>>(lane,"enemyBars");
            var rows=new JArray();foreach(var pair in actors)if(pair.Value&&pair.Value.Skeleton!=null)rows.Add(Actor(pair.Value,pair.Key,models[pair.Key],pair.Value==hero));
            lanes.Add(new JObject{["id"]=lane.GetInstanceID(),["index"]=owners==null?-1:Array.IndexOf(owners,lane),["displayOrder"]=definition.displayOrder,
                ["cursor"]=Read<int>(lane,"cursor"),["wave"]=Read<int>(lane,"wave"),["bossPresent"]=lane.bossPresent,["bossHealth"]=lane.bossHealth,
                ["enterTime"]=Read<float>(lane,"enterTime"),["hold"]=Read<float>(lane,"roomPause"),["bossBirthDelay"]=Read<float>(lane,"bossBirthDelay"),
                ["enteringBoss"]=entering?entering.GetInstanceID():0,["actionTime"]=Read<float>(lane,"actionTime"),["caster"]=action==null?0:action.casterId,
                ["playId"]=action==null?0:action.playId,["finished"]=lane.IsFinished(),["actors"]=rows,
                ["enemySmallBarInstances"]=small.Count(t=>t),["activeEnemySmallBars"]=small.Count(t=>t&&t.gameObject.activeInHierarchy)});
        }
        var passages=new JArray();
        foreach(var p in UnityEngine.Object.FindObjectsOfType<BattlePassageView>())
        {
            var warning=Read<GameObject[]>(p,"warnings");var hud=Read<GameObject[]>(p,"bossBars");var detail=Read<GameObject[]>(p,"routeDetails");
            if(warning==null||hud==null||detail==null)continue;
            passages.Add(new JObject{["id"]=p.GetInstanceID(),["bossTimes"]=JArray.FromObject(Read<float[]>(p,"bossTime")),["detailTime"]=Read<float>(p,"detailTime"),
                ["warning"]=new JArray(warning.Select(o=>o&&o.activeInHierarchy)),["bossHud"]=new JArray(hud.Select(o=>o&&o.activeInHierarchy)),
                ["details"]=new JArray(detail.Select(o=>o&&o.activeInHierarchy))});
        }
        var town=new JArray();
        foreach(var actor in UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>())
        {
            if(!actor.skeletonDataAsset||actor.Skeleton==null||actor.GetComponentInParent<BattleLaneView>())continue;
            var data=actor.AnimationState.Data;var cached=actor.skeletonDataAsset.GetAnimationStateData();
            town.Add(new JObject{["id"]=actor.GetInstanceID(),["source"]=AssetDatabase.GetAssetPath(actor.skeletonDataAsset),["dataId"]=Identity(data),["cachedDataId"]=Identity(cached),
                ["defaultMix"]=data.DefaultMix,["mixes"]=Pairs(data),["cachedMixes"]=Pairs(cached)});
        }
        return new JObject{["frame"]=Time.frameCount,["uiTime"]=Time.unscaledTimeAsDouble,["engineTime"]=Time.timeAsDouble,["rawDelta"]=Time.deltaTime,
            ["unscaledDelta"]=Time.unscaledDeltaTime,["speed"]=runtime==null?0:Read<int>(runtime,"speed"),["lanes"]=lanes,["passages"]=passages,["townActors"]=town};
    }
    private static void Record()
    {
        if(!EditorApplication.isPlaying||Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        try
        {
            var state=Inspect();frames.Add(state);bool screenshot=false;string path="Library/MW024/"+prefix+"-frame-"+Time.frameCount+".png";
            foreach(JObject lane in (JArray)state["lanes"])
            foreach(JObject actor in (JArray)lane["actors"])
            {
                var track=actor["track"] as JObject;if(track==null)continue;var mixing=track["mixingFrom"] as JObject;string phase=null;int model=(int)actor["modelId"];
                if(model==50001)
                {
                    if(!(bool)actor["renderer"]&&(int)lane["enteringBoss"]==(int)actor["id"])phase="hidden";
                    else if((bool)actor["renderer"]&&(string)track["name"]=="birth")phase="birth";
                    else if((string)mixing?["name"]=="birth")phase="birth-mix";
                    else if((bool)actor["renderer"]&&(string)track["name"]=="battle_idle")phase="boss-idle";
                }
                else if((bool)actor["hero"]&&(string)track["name"]=="battle_idle"&&(string)mixing?["name"]=="run")phase="hero-run-idle";
                string key=phase+"/"+(int)actor["id"];
                if(phase!=null&&captured.Add(key))
                {
                    if(!screenshot){ScreenCapture.CaptureScreenshot(path);screenshot=true;}
                    shots.Add(new JObject{["frame"]=Time.frameCount,["path"]=path,["phase"]=phase,["actor"]=actor["id"],["modelId"]=model});
                }
                bool shouldClose=closePhase=="hidden"&&phase=="hidden"&&(float)lane["bossBirthDelay"]<.75f;
                shouldClose|=closePhase=="mix"&&phase=="birth-mix"&&(float)track["mixTime"]>0&&(float)track["mixTime"]<(float)track["mixDuration"];
                if(shouldClose)
                {
                    closed=new JObject{["status"]="closed",["phase"]=closePhase,["frame"]=Time.frameCount,["uiTime"]=Time.unscaledTimeAsDouble,
                        ["actorId"]=actor["id"],["laneId"]=lane["id"],["beforeClose"]=state.DeepClone()};
                    closePhase=null;MiniwowBattleSessionProbe.Close();events.Add(closed.DeepClone());return;
                }
            }
        }
        catch(Exception error){errors++;events.Add(new JObject{["observerError"]=error.ToString(),["frame"]=Time.frameCount});EditorApplication.update-=Record;}
    }
    public static string TestHeroMixes(string path)
    {
        var result=new JArray();
        foreach(var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var live=Read<SkeletonAnimation>(lane,"hero");var saved=live.AnimationState.GetCurrent(0);var cached=live.skeletonDataAsset.GetAnimationStateData();var before=Pairs(cached);
            var clone=(SkeletonAnimation)typeof(BattleLaneView).GetMethod("Spawn",flags).Invoke(lane,new object[]{live.skeletonDataAsset,Vector3.zero,1.3f,true});
            clone.enabled=false;clone.GetComponent<MeshRenderer>().enabled=false;clone.transform.SetParent(null,false);clone.gameObject.name="IndependentSyntheticMixOnly";
            try
            {
                foreach(var pair in new[]{new[]{"run","battle_idle"},new[]{"jump","battle_idle"},new[]{"death","battle_idle"},new[]{"battle_idle","jump"}})
                {
                    clone.AnimationState.ClearTracks();clone.AnimationState.SetAnimation(0,pair[0],true);clone.Update(.01f);
                    var to=clone.AnimationState.SetAnimation(0,pair[1],true);clone.Update(0);
                    var samples=new JArray{new JObject{["elapsed"]=0,["track"]=Track(to)}};
                    for(int i=1;i<=18;i++){clone.Update(.025f);samples.Add(new JObject{["elapsed"]=i*.025f,["track"]=Track(clone.AnimationState.GetCurrent(0))});}
                    result.Add(new JObject{["syntheticOnly"]=true,["asset"]=AssetDatabase.GetAssetPath(live.skeletonDataAsset),["from"]=pair[0],["to"]=pair[1],
                        ["usesSharedData"]=ReferenceEquals(clone.AnimationState.Data,cached),["configuredMix"]=Mix(clone.AnimationState.Data,pair[0],pair[1]),["samples"]=samples,
                        ["realTrackRetained"]=ReferenceEquals(saved,live.AnimationState.GetCurrent(0)),["sharedMixesBefore"]=before.DeepClone(),["sharedMixesAfter"]=Pairs(cached)});
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(clone.gameObject);}
        }
        File.WriteAllText(path,result.ToString());return new JObject{["cases"]=result.Count,["syntheticOnly"]=true}.ToString();
    }
}
