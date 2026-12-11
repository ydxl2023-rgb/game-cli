using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Spine;

/// <summary>Loads atlas metadata without creating GPU resources.</summary>
internal sealed class IndependentMetadataLoader : TextureLoader
{
    /// <summary>Retains the dimensions already present in source atlas text.</summary>
    public void Load(AtlasPage page, string path) { }
    /// <summary>No native texture is allocated.</summary>
    public void Unload(object texture) { }
}

/// <summary>Independently compares preserved runtime observations to original skeletal inputs.</summary>
internal static class OfflineHitCompare
{
    /// <summary>Reads only isolated original inputs and writes only the requested evidence output.</summary>
    private static void Main(string[] args)
    {
        string input = Path.GetFullPath(args[0]);
        var sources = new Dictionary<string,SkeletonData>();
        var sourceInfo = new List<object>();
        foreach (string folder in Directory.GetDirectories(input).OrderBy(value=>value))
        {
            string model = Path.GetFileName(folder);
            string binary = Path.Combine(folder,model+".skel.bytes");
            string atlas = Path.Combine(folder,model+".atlas.txt");
            var parser = new SkeletonBinary(new Atlas(atlas,new IndependentMetadataLoader()));
            var data = parser.ReadSkeletonData(binary);
            sources.Add(model,data);
            sourceInfo.Add(new { model, binarySha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(binary))).ToLowerInvariant(),
                spineVersion=data.Version, battleIdle=data.FindAnimation("battle_idle")!=null,
                townIdle=data.FindAnimation("idle")!=null,
                hitDuration=data.FindAnimation("hit")?.Duration,
                hitTimelineTypes=data.FindAnimation("hit")?.Timelines.GroupBy(t=>t.GetType().Name)
                    .ToDictionary(group=>group.Key,group=>group.Count()) });
        }
        using var document=JsonDocument.Parse(File.ReadAllBytes(args[1]));
        var count=new Dictionary<string,int>();
        var maximum=new Dictionary<string,double>();
        int slots=0;
        int tinted=0;
        int actorsObserved=0;
        var firstErrors=new List<object>();
        foreach (var frame in document.RootElement.EnumerateArray())
            foreach (var actor in frame.GetProperty("actors").EnumerateArray())
            {
                actorsObserved++;
                if (actor.GetProperty("skeletonRGBA").EnumerateArray().Any(v=>v.GetDouble()!=1)) tinted++;
                if (actor.GetProperty("track").GetString()!="hit") continue;
                string model=Path.GetFileName(Path.GetDirectoryName(actor.GetProperty("model").GetString()));
                var data=sources[model];
                var expected=new Skeleton(data);
                expected.SetToSetupPose();
                float time=actor.GetProperty("trackTime").GetSingle();
                data.FindAnimation("hit").Apply(expected,0,time,false,null,1,MixBlend.Replace,MixDirection.In);
                if (!count.ContainsKey(model)) {count.Add(model,0);maximum.Add(model,0);}
                count[model]++;
                foreach (var row in actor.GetProperty("hitSlots").EnumerateArray())
                {
                    string name=row.GetProperty("name").GetString();
                    var slot=expected.FindSlot(name);
                    float[] reference={slot.R,slot.G,slot.B,slot.A};
                    float[] observed=row.GetProperty("rgba").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
                    double error=reference.Zip(observed,(a,b)=>Math.Abs((double)a-b)).Max();
                    maximum[model]=Math.Max(maximum[model],error);
                    slots++;
                    if (error>.001 && firstErrors.Count<12) firstErrors.Add(new {model,name,time,error,reference,observed});
                }
            }
        var result=new { status=tinted==0 && maximum.Count>0 && maximum.Values.All(v=>v<.001)?"passed":"requires-review",
            sourceInfo, rawInputSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant(),
            actorsObserved,hitObservationCounts=count,slotsCompared=slots,maximumSlotErrors=maximum,
            globallyTintedSkeletonObservations=tinted,firstErrors,
            scope="Independent source-data comparison at actual captured AnimationTime; no original-DLL or video pixel identity" };
        File.WriteAllText(args[2],JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
}
