using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Routes newly imported particles without editing shared legacy materials.</summary>
public static partial class MiniwowBattleFoundationAssetsSetup
{
    /// <summary>Installs the original dissolve and mask channel variants on five new effects.</summary>
    /// <param name="dryRun">Inspect the material slots without creating or saving assets.</param>
    /// <returns>The native slots found for each selected particle.</returns>
    private static JObject RepairFixedMaterials(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string input = "Library/GameCLI/DFIX500Assets/repair-effects.json";
        VerifyHash(input, "794ef27e8916ae01fdc113cb6cf0b71c7ec572b7591a2fa677110bb868256e68");
        var results = new JObject();
        foreach (var row in JArray.Parse(File.ReadAllText(input)))
        {
            var original = Required<Material>(effects + (string)row["original"] + ".mat");
            var source = row["source"];
            string target = effects + (string)source["material"]["m_Name"] + ".mat";
            if (!dryRun && !File.Exists(target))
            {
                var node = MiniwowOpeningEffectsSetup.CreateEffect(source);
                Object.DestroyImmediate(node);
            }

            var variant = AssetDatabase.LoadAssetAtPath<Material>(target);
            if (!dryRun && (!variant || !variant.shader || ShaderUtil.ShaderHasError(variant.shader)))
                throw new InvalidDataException("Invalid fixed particle material: " + target);

            foreach (string name in row["prefabs"].Values<string>())
            {
                string path = effects + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int count = 0;
                    foreach (var renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        if (renderer.sharedMaterial == original)
                        {
                            if (!dryRun)
                                renderer.sharedMaterial = variant;

                            count++;
                        }
                        else if (variant && renderer.sharedMaterial == variant)
                            count++;
                    }

                    if (count == 0)
                        throw new InvalidDataException("Missing source particle material: " + path);
                    if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidDataException("Could not save fixed particle: " + path);

                    results[name] = new JObject { ["material"] = target, ["slots"] = count };
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        if (!dryRun)
            AssetDatabase.SaveAssets();

        return results;
    }
}
