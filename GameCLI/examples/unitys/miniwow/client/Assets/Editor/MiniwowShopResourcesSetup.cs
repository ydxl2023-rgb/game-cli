using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Imports the reviewed shop resource dependencies without editing pages or business data.</summary>
[InitializeOnLoad]
public static class MiniwowShopResourcesSetup
{
    /// <summary>Reviewed source evidence owned by the resource preparation task.</summary>
    private const string sourceFolder = "../tools/shop-market-system/resources/";

    /// <summary>Explicit authoring request consumed only in stopped edit mode.</summary>
    private const string request = "Library/GameCLI/ShopMarket/resources/native.request";

    /// <summary>Raw native authoring result retained outside formal system acceptance.</summary>
    private const string response = "Library/GameCLI/ShopMarket/resources/native.response";

    /// <summary>Product-owned arrival particle destination.</summary>
    private const string effectsFolder = "Assets/Data/Widgets/Shop/Resources/Effects/";

    /// <summary>Registers the explicit resource request consumer.</summary>
    static MiniwowShopResourcesSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Checks resource inputs and optionally authors their native import settings and particles.</summary>
    /// <param name="dryRun">Whether to validate without writing native assets.</param>
    /// <returns>Native identities and dependency verification results.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Shop resource preparation requires stopped edit mode.");

        var manifest = JObject.Parse(File.ReadAllText(sourceFolder + "manifest.json"));
        var dependencies = JObject.Parse(File.ReadAllText(sourceFolder + "dependencies.json"));
        Verify("../" + (string)dependencies["effectSource"], (string)dependencies["effectSourceSha256"]);
        foreach (var row in dependencies["reused"])
            Verify((string)row["path"], (string)row["sha256"]);

        var files = dependencies["textures"].Concat(new[] { dependencies["audio"] }).ToArray();
        foreach (var row in files)
        {
            Verify((string)row["source"], (string)row["sha256"]);
            if (File.Exists((string)row["path"]))
                Verify((string)row["path"], (string)row["sha256"]);
        }

        foreach (var row in manifest["images"])
        {
            Verify("../" + (string)row["source"], (string)row["sourceSha256"]);
            if (!File.Exists((string)row["path"]))
                throw new FileNotFoundException((string)row["path"]);
        }

        if (dryRun)
            return new JObject { ["ok"] = true, ["dryRun"] = true, ["imageReferences"] =
                manifest["images"].Count(), ["dependencyFiles"] = files.Length }.ToString();

        foreach (var row in files)
        {
            string path = (string)row["path"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
                File.Copy((string)row["source"], path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        foreach (var group in manifest["images"].GroupBy(row => (string)row["path"]))
        {
            var row = group.First();
            if ((string)row["action"] != "import")
                continue;

            string path = (string)row["path"];
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp;
            var border = row["border"];
            importer.spriteBorder = new Vector4((float)border[0], (float)border[1],
                (float)border[2], (float)border[3]);
            importer.SaveAndReimport();
        }

        foreach (var row in dependencies["textures"])
            ConfigureTexture(row);

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(
            "Assets/Data/Widgets/Battle/SourceBattleParticle.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("The installed exact particle program port is unavailable.");

        var original = JArray.Parse(File.ReadAllText("../" + (string)dependencies["effectSource"])).Single();
        var root = MiniwowOpeningEffectsSetup.CreateEffect(original);
        try
        {
            RestoreParticles(root.transform, original, shader);
            if (!PrefabUtility.SaveAsPrefabAsset(root, effectsFolder + root.name + ".prefab"))
                throw new InvalidDataException("Arrival particle prefab could not be saved.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        AssetDatabase.SaveAssets();
        var result = Inspect(manifest, dependencies);

        return result.ToString();
    }

    /// <summary>Inspects already imported resources without reauthoring them.</summary>
    /// <returns>Saved native resource identities and dependency checks.</returns>
    public static string InspectResources()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Resource inspection requires stopped edit mode.");

        var manifest = JObject.Parse(File.ReadAllText(sourceFolder + "manifest.json"));
        var dependencies = JObject.Parse(File.ReadAllText(sourceFolder + "dependencies.json"));

        return Inspect(manifest, dependencies).ToString();
    }

    /// <summary>Restores original native streams and the reviewed basic UberParticle shader program.</summary>
    /// <param name="node">Temporary native particle hierarchy.</param>
    /// <param name="source">Matching original serialized node.</param>
    /// <param name="shader">Existing exact program port shared by the product.</param>
    internal static void RestoreParticles(Transform node, JToken source, Shader shader)
    {
        if (source["renderer"] != null)
        {
            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.SetActiveVertexStreams(source["renderer"]["m_VertexStreams"].Values<int>()
                .Select(value => (ParticleSystemVertexStream)value).ToList());
            var material = renderer.sharedMaterial;
            material.shader = shader;
            var properties = source["material"]["m_SavedProperties"];
            foreach (var pair in properties["m_Floats"])
            {
                if (material.HasProperty((string)pair[0]))
                    material.SetFloat((string)pair[0], (float)pair[1]);
            }

            foreach (var pair in properties["m_Colors"])
            {
                if (material.HasProperty((string)pair[0]))
                    material.SetColor((string)pair[0], pair[1].ToObject<Color>());
            }

            material.shaderKeywords = source["material"]["m_ValidKeywords"].Values<string>().ToArray();
            EditorUtility.SetDirty(material);
        }

        for (int index = 0; index < source["children"].Count(); index++)
            RestoreParticles(node.GetChild(index), source["children"][index], shader);
    }

    /// <summary>Consumes a bounded explicit preview or apply request without opening gameplay.</summary>
    private static void Poll()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (operation != "preview" && operation != "apply" && operation != "inspect")
                throw new InvalidDataException("Unknown shop resource operation.");

            string result = operation == "inspect" ? InspectResources() : Build(operation == "preview");

            File.WriteAllText(response, result);
        }
        catch (Exception exception)
        {
            File.WriteAllText(response, new JObject { ["ok"] = false,
                ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Verifies a reviewed source or immutable reused asset.</summary>
    /// <param name="path">Exact file to read.</param>
    /// <param name="expected">Reviewed SHA256 digest.</param>
    private static void Verify(string path, string expected)
    {
        using (var algorithm = SHA256.Create())
        {
            string actual = BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException("Resource input changed: " + path);
        }
    }

    /// <summary>Restores the original particle texture sampler and declared mip use.</summary>
    /// <param name="row">Original texture identity and sampler values.</param>
    private static void ConfigureTexture(JToken row)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["path"]);
        var settings = row["settings"];
        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = (bool)row["mipmaps"];
        importer.filterMode = (FilterMode)(int)settings["m_FilterMode"];
        importer.anisoLevel = (int)settings["m_Aniso"];
        importer.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
        importer.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
        importer.SaveAndReimport();
    }

    /// <summary>Reads saved sprite, sound, skeleton and particle identities without executing business flows.</summary>
    /// <param name="manifest">Prepared image mappings.</param>
    /// <param name="dependencies">Prepared non-image dependencies.</param>
    /// <returns>Native resource evidence.</returns>
    private static JObject Inspect(JObject manifest, JObject dependencies)
    {
        var images = new JArray();
        foreach (var row in manifest["images"])
        {
            string path = (string)row["path"];
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.width != (int)row["width"] || sprite.rect.height != (int)row["height"])
                throw new InvalidDataException("Sprite import does not match original dimensions: " + path);

            var border = sprite.border;
            var expected = row["border"];
            if (border != new Vector4((float)expected[0], (float)expected[1],
                (float)expected[2], (float)expected[3]))
                throw new InvalidDataException("Sprite border differs from original scale9Grid: " + path);

            images.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["itemId"] = row["itemId"].DeepClone(),
                ["border"] = new JArray(border.x, border.y, border.z, border.w) });
        }

        string audioPath = (string)dependencies["audio"]["path"];
        var audio = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
        if (!audio || audio.length <= 0)
            throw new InvalidDataException("Original button sound is unavailable.");

        string effectPath = effectsFolder + "e_ui_wuping_huode_1.prefab";
        var effect = AssetDatabase.LoadAssetAtPath<GameObject>(effectPath);
        if (!effect || effect.GetComponentsInChildren<ParticleSystem>(true).Length != 4)
            throw new InvalidDataException("Original arrival particle hierarchy is incomplete.");

        var particles = new JArray();
        foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            var material = renderer.sharedMaterial;
            if (!material || !material.mainTexture || ShaderUtil.ShaderHasError(material.shader))
                throw new InvalidDataException("Arrival particle material dependency is unavailable.");

            particles.Add(new JObject { ["node"] = renderer.name,
                ["material"] = AssetDatabase.GetAssetPath(material), ["shader"] = material.shader.name,
                ["texture"] = AssetDatabase.GetAssetPath(material.mainTexture) });
        }

        var reused = new JArray();
        foreach (var row in dependencies["reused"])
        {
            string path = (string)row["path"];
            Verify(path, (string)row["sha256"]);
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (!asset)
                throw new InvalidDataException("Reused native resource is unavailable: " + path);

            if (asset is SkeletonDataAsset skeleton && skeleton.GetSkeletonData(false) == null)
                throw new InvalidDataException("Reused original skeleton dependencies failed: " + path);

            reused.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["dependencies"] = new JArray(AssetDatabase.GetDependencies(path)) });
        }

        return new JObject { ["ok"] = true, ["dryRun"] = false, ["images"] = images,
            ["audio"] = new JObject { ["path"] = audioPath, ["seconds"] = audio.length,
                ["guid"] = AssetDatabase.AssetPathToGUID(audioPath) }, ["effect"] = effectPath,
            ["effectGuid"] = AssetDatabase.AssetPathToGUID(effectPath), ["particles"] = particles,
            ["reused"] = reused,
            ["systemAcceptance"] = false };
    }
}
