using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;

/// <summary>Checks the exact source animation contract before native exploration-page authoring.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Checks every actual hero, hunting monster and typed event model against its source consumers.</summary>
    /// <param name="models">Actual source configuration model identities.</param>
    /// <returns>Exact native asset identities and the source actions validated on each one.</returns>
    private static JArray ValidateEventAnimations(JArray models)
    {
        var evidence = new JArray();
        foreach (var model in models)
        {
            string name = (string)model["name"];
            string[] required;
            if (model["heroId"] != null)
                required = new[] { ExploreEventAnimationNames.walk, ExploreEventAnimationNames.jump,
                    ExploreEventAnimationNames.death, ExploreEventAnimationNames.collect,
                    ExploreEventAnimationNames.mining, ExploreEventAnimationNames.fishingStart,
                    ExploreEventAnimationNames.fishingLoop, ExploreEventAnimationNames.fishingEnd };
            else if (model["monsterId"] != null)
                required = new[] { ExploreEventAnimationNames.battleIdle };
            else if (name == "caiji_cao" || name == "caiji_kuang")
                required = new[] { ExploreEventAnimationNames.idle, ExploreEventAnimationNames.hit,
                    ExploreEventAnimationNames.death };
            else if (name == "e_zhandou_somke_1")
                required = new[] { ExploreEventAnimationNames.smoke };
            else if (name == "e_tansuo_yun_1")
                required = new[] { ExploreCloudAnimationNames.sweep };
            else
                throw new InvalidDataException("Unreviewed source event model category " + name);

            var asset = Model(model);
            if (!asset)
                throw new InvalidDataException("Actual native exploration skeleton missing " + name);

            var skeleton = asset.GetSkeletonData(true);
            if (skeleton == null)
                throw new InvalidDataException("Actual native exploration skeleton failed to load " + name);

            foreach (string animation in required)
            {
                if (skeleton.FindAnimation(animation) == null)
                    throw new InvalidDataException("Source action missing " + name + ": " + animation);
            }
            evidence.Add(new JObject
            {
                ["model"] = name,
                ["path"] = AssetDatabase.GetAssetPath(asset),
                ["guid"] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)),
                ["requiredAnimations"] = new JArray(required),
                ["availableAnimations"] = new JArray(skeleton.Animations.Select(animation => animation.Name))
            });
        }

        return evidence;
    }
}
