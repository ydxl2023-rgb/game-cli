using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tools-only independent action/title/font/retired-death observation.</summary>
public static class IndependentSkillAudit15b
{
    private const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static JArray frames, meshes, events;
    private static int lastFrame;
    private static string prefix;
    private static HashSet<string> captured=new HashSet<string>();
    private static bool closeBoss;
    private static JObject closed;
    private static int rebuilds;
    private static T Read<T>(object o,string n) { return (T)o.GetType().GetField(n,flags).GetValue(o); }
    private static JArray V(Vector3 p) { return new JArray(p.x,p.y,p.z); }
    private static JArray V2(Vector2 p) { return new JArray(p.x,p.y); }
    public static string Begin(string name)
    {
        frames=new JArray();meshes=new JArray();events=new JArray();captured.Clear();prefix=name;
        closed=null;closeBoss=false;lastFrame=-1;rebuilds=0;
        EditorApplication.update+=Record;Font.textureRebuilt+=Rebuilt;
        return "independent observing";
    }
    private static void Rebuilt(Font font)
    {
        rebuilds++;
        events.Add(new JObject{["event"]="font-rebuilt",["frame"]=Time.frameCount,["font"]=AssetDatabase.GetAssetPath(font),["textureId"]=font.material.mainTexture.GetInstanceID()});
    }
    public static string End(string folder)
    {
        EditorApplication.update-=Record;Font.textureRebuilt-=Rebuilt;
        File.WriteAllText(Path.Combine(folder,"independent-skill-frames.json"),frames.ToString());
        File.WriteAllText(Path.Combine(folder,"independent-skill-meshes.json"),meshes.ToString());
        File.WriteAllText(Path.Combine(folder,"independent-skill-events.json"),events.ToString());
        return new JObject{["frames"]=frames.Count,["meshes"]=meshes.Count,["events"]=events.Count,["rebuilds"]=rebuilds}.ToString();
    }
    public static string Snapshot() { return Inspect().ToString(); }
    public static string ArmBossClose() { closeBoss=true;return "armed first visible actual Boss death"; }
    public static string BossClosed() { return closed==null ? "{\"status\":\"waiting\"}" : closed.ToString(); }
    private static JObject Inspect()
    {
        var runtime=RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var lanes=new JArray();
        foreach(var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var definition=Read<FightLane>(lane,"formation");if(definition==null)continue;
            var action=Read<FightAction>(lane,"playing");
            var choreography=Read<object>(lane,"choreography");
            var actors=Read<Dictionary<int,SkeletonAnimation>>(lane,"actors");
            var models=Read<Dictionary<int,int>>(lane,"modelKeys");
            var points=Read<Vector3[]>(lane,"textPoints");var buff=Read<Vector3[]>(lane,"buffPoints");var keys=Read<int[]>(lane,"textModelIds");
            var camera=Read<Camera>(lane,"laneCamera");var surface=Read<RectTransform>(lane,"surface");
            if(!camera||!surface)continue;
            var a=new JArray();
            foreach(var pair in actors)
            {
                var actor=pair.Value;if(!actor)continue;
                int idx=Array.IndexOf(keys,models[pair.Key]);
                var p=points[idx];p.x*=Mathf.Sign(actor.Skeleton.ScaleX);
                var b=buff[idx];b.x*=Mathf.Sign(actor.Skeleton.ScaleX);
                Vector3 title=actor.transform.position+lane.transform.TransformVector(p+Vector3.up*.2f);
                Vector3 benefit=actor.transform.position+lane.transform.TransformVector(b);
                a.Add(new JObject{["id"]=actor.GetInstanceID(),["instanceId"]=pair.Key,["modelId"]=models[pair.Key],
                    ["world"]=V(actor.transform.position),["facing"]=actor.Skeleton.ScaleX,["textPoint"]=V(p),["buffPoint"]=V(b),
                    ["skillWorld"]=V(title),["buffWorld"]=V(benefit),["skillScreen"]=V(Project(camera,surface,title)),["buffScreen"]=V(Project(camera,surface,benefit))});
            }
            var dying=Read<SkeletonAnimation>(lane,"dyingBoss");
            lanes.Add(new JObject{["id"]=lane.GetInstanceID(),["lane"]=definition.displayOrder,["cursor"]=Read<int>(lane,"cursor"),
                ["actionTime"]=Read<float>(lane,"actionTime"),["castPlayed"]=Read<bool>(lane,"castPlayed"),
                ["caster"]=action==null?0:action.casterId,["playId"]=action==null?0:action.playId,
                ["castDelay"]=choreography==null ? JValue.CreateNull():JToken.FromObject(choreography.GetType().GetProperty("CastDelay").GetValue(choreography)),
                ["dyingBoss"]=dying?dying.GetInstanceID():0,["bossDeathRemaining"]=Read<float>(lane,"bossDeathTime"),["actors"]=a});
        }
        var items=new JArray();
        foreach(var indicator in UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>(true))
        {
            var title=Read<BattleDynamicText>(indicator,"title");var number=Read<BattleBitmapText>(indicator,"number");
            var content=Read<RectTransform>(indicator,"content");var motion=(RectTransform)content.parent;
            var opacity=Read<CanvasGroup>(indicator,"opacity");
            var row=new JObject{["id"]=indicator.GetInstanceID(),["active"]=indicator.gameObject.activeInHierarchy,
                ["style"]=Read<AnimationClip>(indicator,"transition").name,["born"]=Read<double>(indicator,"born"),
                ["value"]=title?Read<string>(title,"value"):number?Read<string>(number,"value"):null,
                ["alpha"]=opacity.alpha,["xy"]=V2(motion.anchoredPosition),["scale"]=V(content.localScale),["size"]=V2(content.sizeDelta),
                ["contentXY"]=V2(content.anchoredPosition),["world"]=V(indicator.transform.position),["owner"]=indicator.transform.parent.GetInstanceID()};
            if(title)
            {
                var font=Read<Font>(title,"font");var background=indicator.GetComponentsInChildren<RawImage>(true).FirstOrDefault();
                row["font"]=AssetDatabase.GetAssetPath(font);row["fontTexture"]=font.material.mainTexture.GetInstanceID();row["fontRebuildCount"]=rebuilds;
                row["requestedSize"]=Read<int>(title,"requestedSize");row["rasterScale"]=Read<float>(title,"rasterScale");row["canvasScale"]=title.canvas?title.canvas.scaleFactor:0;
                row["background"]=background ? new JObject{["colorAlpha"]=background.color.a,["inheritedAlpha"]=background.canvasRenderer.GetInheritedAlpha(),
                    ["size"]=V2(background.rectTransform.sizeDelta),["texture"]=AssetDatabase.GetAssetPath(background.texture),["uv"]=new JArray(background.uvRect.x,background.uvRect.y,background.uvRect.width,background.uvRect.height)}:null;
            }
            items.Add(row);
        }
        return new JObject{["frame"]=Time.frameCount,["uiTime"]=Time.unscaledTimeAsDouble,["speed"]=runtime==null?0:Read<int>(runtime,"speed"),["lanes"]=lanes,["items"]=items};
    }
    private static Vector3 Project(Camera camera,RectTransform surface,Vector3 world)
    {
        var v=camera.WorldToViewportPoint(world);var r=surface.rect;
        return surface.TransformPoint(new Vector3(r.xMin+v.x*r.width,r.yMin+v.y*r.height));
    }
    private static void Record()
    {
        if(!EditorApplication.isPlaying||Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        frames.Add(Inspect());
        string path="Library/MW024/"+prefix+"-frame-"+Time.frameCount+".png";bool shot=false;
        foreach(var item in UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>())
        {
            var title=Read<BattleDynamicText>(item,"title");if(!title)continue;
            var age=Time.unscaledTimeAsDouble-Read<double>(item,"born");string value=Read<string>(title,"value");
            string key=value+"/"+rebuilds;
            if(age<.25||age>.5||captured.Contains(key))continue;
            var mesh=title.canvasRenderer.GetMesh();if(!mesh||mesh.vertexCount==0)continue;
            captured.Add(key);if(!shot){ScreenCapture.CaptureScreenshot(path);shot=true;}
            meshes.Add(ReadMesh(title,mesh,path));
        }
        if(closeBoss)
        {
            foreach(var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
            {
                var boss=Read<SkeletonAnimation>(lane,"dyingBoss");if(!boss||!boss.GetComponent<MeshRenderer>().enabled)continue;
                float remain=Read<float>(lane,"bossDeathTime");
                if(remain>.35f)continue;
                closeBoss=false;
                closed=new JObject{["status"]="closed",["frame"]=Time.frameCount,["uiTime"]=Time.unscaledTimeAsDouble,
                    ["remaining"]=remain,["laneId"]=lane.GetInstanceID(),["bossId"]=boss.GetInstanceID(),["track"]=boss.AnimationState.GetCurrent(0).Animation.Name,
                    ["beforeClose"]=Inspect()};
                MiniwowBattleSessionProbe.Close();events.Add(closed.DeepClone());break;
            }
        }
    }
    private static JObject ReadMesh(BattleDynamicText title,Mesh mesh,string path)
    {
        var font=Read<Font>(title,"font");int size=Read<int>(title,"requestedSize");string value=Read<string>(title,"value");var glyphs=new JArray();
        foreach(char c in value)
        {
            CharacterInfo g;if(!font.GetCharacterInfo(c,out g,size,FontStyle.Normal))throw new InvalidOperationException("Missing independent glyph");
            glyphs.Add(new JObject{["char"]=(int)c,["advance"]=g.advance,["bounds"]=new JArray(g.minX,g.minY,g.maxX,g.maxY),
                ["uv"]=new JArray(V2(g.uvBottomLeft),V2(g.uvTopLeft),V2(g.uvTopRight),V2(g.uvBottomRight))});
        }
        var v=mesh.vertices;var uv=mesh.uv;var co=mesh.colors32;var rect=title.rectTransform.rect;var outline=Read<Color>(title,"outlineColor");
        return new JObject{["frame"]=Time.frameCount,["path"]=path,["value"]=value,["requestedSize"]=size,["rasterScale"]=Read<float>(title,"rasterScale"),
            ["rect"]=new JArray(rect.x,rect.y,rect.width,rect.height),["color"]=new JArray(title.color.r,title.color.g,title.color.b,title.color.a),
            ["outlineWidth"]=Read<float>(title,"outlineWidth"),["outlineColor"]=new JArray(outline.r,outline.g,outline.b,outline.a),
            ["directions"]=new JArray(Read<Vector2[]>(title,"outlineDirections").Select(d=>V2(d))),["font"]=AssetDatabase.GetAssetPath(font),
            ["fontSize"]=font.fontSize,["rebuilds"]=rebuilds,["textureId"]=font.material.mainTexture.GetInstanceID(),["glyphs"]=glyphs,
            ["mesh"]=new JArray(Enumerable.Range(0,v.Length).Select(i=>new JArray(v[i].x,v[i].y,uv[i].x,uv[i].y,co[i].r,co[i].g,co[i].b,co[i].a)))};
    }
    public static string RebuildSharedFont()
    {
        var title=UnityEngine.Object.FindObjectsOfType<BattleDynamicText>().First();var font=Read<Font>(title,"font");
        int before=rebuilds;int texture=font.material.mainTexture.GetInstanceID();
        var chars=new string(Enumerable.Range(0x4e00,2200).Select(i=>(char)i).ToArray());
        font.RequestCharactersInTexture(chars,61,FontStyle.Normal);
        return new JObject{["syntheticOnly"]=true,["before"]=before,["after"]=rebuilds,["textureBefore"]=texture,["textureAfter"]=font.material.mainTexture.GetInstanceID(),["frame"]=Time.frameCount}.ToString();
    }
    public static string TestFacingProjection()
    {
        foreach(var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var actors=Read<Dictionary<int,SkeletonAnimation>>(lane,"actors");var models=Read<Dictionary<int,int>>(lane,"modelKeys");
            var points=Read<Vector3[]>(lane,"textPoints");var keys=Read<int[]>(lane,"textModelIds");
            foreach(var pair in actors)
            {
                if(pair.Value.Skeleton.ScaleX>=0)continue;
                int index=Array.IndexOf(keys,models[pair.Key]);var mount=points[index];if(Mathf.Abs(mount.x)<.001f)continue;
                var state=UnityEngine.Random.state;float x=UnityEngine.Random.Range(-.25f,.25f);float y=UnityEngine.Random.Range(0,.3f);UnityEngine.Random.state=state;
                Vector3 offset=new Vector3(-mount.x+x,mount.y+y,mount.z);
                var world=pair.Value.transform.position+lane.transform.TransformVector(offset);
                var camera=Read<Camera>(lane,"laneCamera");var surface=Read<RectTransform>(lane,"surface");
                var data=new JObject{["syntheticOnly"]=true,["value"]="-777",["frame"]=Time.frameCount,["actorId"]=pair.Value.GetInstanceID(),["modelId"]=models[pair.Key],
                    ["mount"]=V(mount),["facing"]=-1,["worldJitter"]=new JArray(x,y),["expectedWorld"]=V(world),["expectedScreen"]=V(Project(camera,surface,world))};
                typeof(BattleLaneView).GetMethod("ShowNumber",flags).Invoke(lane,new object[]{pair.Key,BattleNumberKind.Damage,"-777"});events.Add(data);return data.ToString();
            }
        }
        return "{\"status\":\"waiting-nonzero-left-mount\"}";
    }
    public static string ReadNativeAssets(string path)
    {
        var result=new JArray();
        foreach(string name in new[]{"SkillName","BattleText_Buff"})
        {
            var root=PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/BattleEntry/Numbers/"+name+".prefab");
            try
            {
                var indicator=root.GetComponent<BattleNumberIndicator>();var clip=Read<AnimationClip>(indicator,"transition");
                var content=Read<RectTransform>(indicator,"content");var motion=(RectTransform)content.parent;var opacity=Read<CanvasGroup>(indicator,"opacity");
                var samples=new JArray();
                for(int i=0;i<=1000;i++)
                {
                    float time=clip.length*i/1000;indicator.Sample(time);
                    samples.Add(new JObject{["time"]=time,["xy"]=V2(motion.anchoredPosition),["scale"]=V2(content.localScale),["alpha"]=opacity.alpha});
                }
                result.Add(new JObject{["name"]=name,["duration"]=clip.length,["samples"]=samples,
                    ["positionTweened"]=Read<bool>(indicator,"positionTweened"),["pivotAsAnchor"]=Read<bool>(indicator,"pivotAsAnchor"),
                    ["originalSize"]=V2(Read<Vector2>(indicator,"originalSize")),["originalScale"]=V2(Read<Vector2>(indicator,"originalScale")),
                    ["bindings"]=new JArray(AnimationUtility.GetCurveBindings(clip).Select(b=>new JObject{["path"]=b.path,["type"]=b.type.Name,["property"]=b.propertyName}))});
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        File.WriteAllText(path,result.ToString());return "independent assets retained";
    }
}
