using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors original exploration scenes and native UI through AssetDatabase without serialized YAML edits.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Reviewed source inputs kept outside Unity Assets.</summary>
    private const string inputs = "../tools/explore-system/world-ui/";

    /// <summary>Native exploration asset owner.</summary>
    private const string folder = "Assets/Data/Widgets/Explore/";

    /// <summary>Existing source small-map page whose GUID must remain stable.</summary>
    private const string smallMap = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";

    /// <summary>Loads reviewed source inputs and previews or installs the original scene/model dependencies.</summary>
    /// <param name="dryRun">Whether to inspect inputs without creating native assets.</param>
    /// <returns>Exact source dependency and native GUID evidence.</returns>
    public static string InstallMapDetails(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration authoring requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "source-inputs.json"));
        var scenes = JObject.Parse(File.ReadAllText(inputs + "scene-inputs.json"));
        var models = Models();
        foreach (var asset in source["maps"])
        {
            if (!File.Exists("../" + (string)asset["source"]))
                throw new FileNotFoundException("Missing original area map.", (string)asset["source"]);
        }
        if (dryRun)
            return new JObject
            {
                ["dryRun"] = true,
                ["maps"] = source["maps"].Count(),
                ["scenes"] = scenes["scenes"].Count(),
                ["models"] = models.Count,
                ["assetsWritten"] = false
            }.ToString();

        foreach (var asset in source["maps"].GroupBy(item => (string)item["destination"])
            .Select(group => group.First()))
            ImportImage("../" + (string)asset["source"], (string)asset["destination"]);
        foreach (var asset in source["images"].GroupBy(item => (string)item["destination"])
            .Select(group => group.First()))
            ImportImage("../" + (string)asset["padded"], (string)asset["destination"]);

        RestoreScenes(scenes);
        foreach (var model in models)
            ImportSkeleton((string)model["name"]);

        ValidateEventAnimations(models);
        InstallSmallMap(source, models);
        AssetDatabase.SaveAssets();
        var report = new JObject
        {
            ["maps"] = new JArray(source["maps"].Select(asset => Identity((string)asset["destination"]))),
            ["scenes"] = new JArray(scenes["scenes"].Select(scene =>
                Identity(folder + "Scenes/" + (string)scene["name"] + ".prefab"))),
            ["models"] = new JArray(models.Select(model => Identity(folder + "Models/"
                + (string)model["name"] + "/Skeleton.asset"))),
            ["page"] = Identity(smallMap),
            ["metadata"] = "Regenerate VMBattleEntry and bind appended map/preview fields with formal CLI."
        };

        Directory.CreateDirectory("Library/GameCLI/ExploreSystem/world-ui");
        File.WriteAllText("Library/GameCLI/ExploreSystem/world-ui/map-details-native.json", report.ToString());

        return report.ToString();
    }

    /// <summary>Rebinds only the existing small map after dependency imports, preserving their native GUIDs.</summary>
    /// <param name="dryRun">Whether to validate actual targets and dependencies without saving the page.</param>
    /// <returns>Exact target and source input evidence.</returns>
    public static string RebindMapDetails(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Map detail binding requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "source-inputs.json"));
        var models = Models();
        var animations = ValidateEventAnimations(models);
        var root = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            string[] required = { "MapBackground", "RegionLabel", "MapMotion_EventCom", "AreaLandscape",
                "RestBoard", "RestCaption" };
            var names = root.GetComponentsInChildren<Transform>(true).Select(item => item.name).ToArray();
            foreach (string name in required)
            {
                if (!names.Contains(name))
                    throw new InvalidDataException("Actual small-map target missing " + name);
            }
            foreach (var model in models)
            {
                if (!Model(model))
                    throw new InvalidDataException("Native exploration skeleton missing " + (string)model["name"]);
            }
            if (dryRun)
                return new JObject
                {
                    ["dryRun"] = true,
                    ["targets"] = new JArray(required),
                    ["nativeModels"] = models.Count,
                    ["animations"] = animations,
                    ["importsRepeated"] = false
                }.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        InstallSmallMap(source, models);
        AssetDatabase.SaveAssets();

        return Identity(smallMap).ToString();
    }

    /// <summary>Restores the original scene meshes/materials and all thirteen AreaDetailScene prefabs.</summary>
    /// <param name="source">Verified original room object graph.</param>
    private static void RestoreScenes(JObject source)
    {
        foreach (var asset in source["imports"])
        {
            string path = (string)asset["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy("../" + (string)asset["source"], path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if ((string)asset["kind"] == "Texture2D")
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }
        }
        var materials = new Dictionary<string, Material>();
        foreach (var row in source["materials"])
        {
            string path = folder + "Scenes/Dependencies/" + (string)row["name"] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Miniwow/SourceMapUnlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            var values = row["raw"]["m_SavedProperties"];
            foreach (var property in values["m_Floats"])
            {
                if (material.HasProperty((string)property[0]))
                    material.SetFloat((string)property[0], (float)property[1]);
            }
            foreach (var property in values["m_Colors"])
            {
                if (material.HasProperty((string)property[0]))
                    material.SetColor((string)property[0], ColorValue(property[1]));
            }
            foreach (var property in row["textures"].Children<JProperty>())
            {
                var original = values["m_TexEnvs"].Single(item => (string)item[0] == property.Name)[1];
                material.SetTexture(property.Name,
                    AssetDatabase.LoadAssetAtPath<Texture2D>((string)property.Value["destination"]));
                material.SetTextureScale(property.Name, Vector2Value(original["m_Scale"]));
                material.SetTextureOffset(property.Name, Vector2Value(original["m_Offset"]));
            }
            material.shaderKeywords = row["raw"]["m_ValidKeywords"].Select(item => (string)item).ToArray();
            EditorUtility.SetDirty(material);
            materials[(string)row["id"]] = material;
        }
        foreach (var row in source["scenes"])
        {
            var root = RestoreSceneNode(row, null, materials);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, folder + "Scenes/" + (string)row["name"] + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }

    /// <summary>Creates one original scene node with its native mesh and exact renderer ordering.</summary>
    /// <param name="row">Original object and component data.</param>
    /// <param name="parent">Original parent, absent only for the prefab root.</param>
    /// <param name="materials">Original material identity map.</param>
    /// <returns>Native source scene node.</returns>
    private static GameObject RestoreSceneNode(JToken row, Transform parent, Dictionary<string, Material> materials)
    {
        var node = new GameObject((string)row["name"]);
        node.layer = 28;
        node.transform.SetParent(parent, false);
        ApplyTransform(node.transform, row["transform"]);
        if (row["mesh"] != null)
        {
            var mesh = row["mesh"].Type == JTokenType.String
                ? Resources.GetBuiltinResource<Mesh>("Plane.fbx")
                : AssetDatabase.LoadAllAssetsAtPath((string)row["mesh"]["destination"]).OfType<Mesh>().First();
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
        }
        if (row["renderer"] != null)
        {
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = row["materials"].Select(value => materials[(string)value]).ToArray();
            renderer.sortingOrder = (int)row["renderer"]["m_SortingOrder"];
            renderer.enabled = (bool)row["renderer"]["m_Enabled"];
        }
        foreach (var child in row["children"])
            RestoreSceneNode(child, node.transform, materials);

        node.SetActive((bool)row["active"]);

        return node;
    }

    /// <summary>Reads original configured hero and monster model identities from source tables and formal exports.</summary>
    /// <returns>Actual identity/model pairs needed by the delivered exploration consumers.</returns>
    private static JArray Models()
    {
        var heroes = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbhero.json"));
        var monsters = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbmonster.json"));
        var events = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbadventureevent.json"));
        var actual = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FightModelConfig.bytes"))["data"];
        var result = new JArray();
        foreach (var hero in heroes.Where(row => actual[(string)row["ID"]] != null))
            result.Add(new JObject
            {
                ["heroId"] = (int)hero["ID"],
                ["name"] = ((string)hero["FightModel"][0]).Split('/')[0]
            });

        foreach (int id in events.Where(row => (int)row["EventType"]["value"] == 1)
            .Select(row => (int)row["TypeEffect"]["MonsterId"]).Distinct())
        {
            var original = monsters.Single(row => (int)row["ID"] == id);
            result.Add(new JObject
            {
                ["monsterId"] = id,
                ["name"] = ((string)original["Model"][0]).Split('/')[0]
            });
        }
        foreach (string name in new[] { "caiji_cao", "caiji_kuang", "e_zhandou_somke_1", "e_tansuo_yun_1" })
            result.Add(new JObject { ["name"] = name });

        return result;
    }

    /// <summary>Imports one original Spine model into its actual exploration asset owner.</summary>
    /// <param name="name">Original source skeleton name.</param>
    /// <returns>Native original skeleton data.</returns>
    private static SkeletonDataAsset ImportSkeleton(string name)
    {
        string original = "../extracted-resources/assets/data/spines/" + name + "/";
        if (!File.Exists(original + name + ".skel.bytes"))
            original = inputs + "recovery/extracted-resources/assets/data/spines/" + name + "/";

        string directory = folder + "Models/" + name + "/";
        Directory.CreateDirectory(directory);
        foreach (string suffix in new[] { ".png", ".atlas.txt", ".skel.bytes" })
        {
            File.Copy(original + name + suffix, directory + name + suffix, true);
            AssetDatabase.ImportAsset(directory + name + suffix, ImportAssetOptions.ForceSynchronousImport);
        }
        string page = File.ReadLines(directory + name + ".atlas.txt")
            .First(line => !string.IsNullOrWhiteSpace(line)).Trim();
        string texturePath = directory + page;
        if (texturePath != directory + name + ".png")
        {
            File.Copy(original + name + ".png", texturePath, true);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        string materialPath = directory + "Skeleton.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Spine/Skeleton"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        EditorUtility.SetDirty(material);
        var atlas = AssetDatabase.LoadAssetAtPath<SpineAtlasAsset>(directory + "Atlas.asset");
        if (!atlas)
        {
            atlas = SpineAtlasAsset.CreateRuntimeInstance(
                AssetDatabase.LoadAssetAtPath<TextAsset>(directory + name + ".atlas.txt"), new[] { material }, true);
            AssetDatabase.CreateAsset(atlas, directory + "Atlas.asset");
        }
        var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(directory + "Skeleton.asset");
        if (!skeleton)
        {
            skeleton = SkeletonDataAsset.CreateRuntimeInstance(
                AssetDatabase.LoadAssetAtPath<TextAsset>(directory + name + ".skel.bytes"), atlas, true);
            AssetDatabase.CreateAsset(skeleton, directory + "Skeleton.asset");
        }

        return skeleton;
    }

    /// <summary>Imports the exact reviewed bitmap while preserving a previously authored GUID.</summary>
    /// <param name="source">Actual original image path.</param>
    /// <param name="destination">Formal owning path.</param>
    /// <returns>Native imported sprite.</returns>
    private static Sprite ImportImage(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(source, destination, true);
        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(destination);
    }

    /// <summary>Applies only the recovered original transform values.</summary>
    /// <param name="target">Native target.</param>
    /// <param name="source">Original serialized transform data.</param>
    private static void ApplyTransform(Transform target, JToken source)
    {
        target.localPosition = VectorValue(source["m_LocalPosition"]);
        target.localScale = VectorValue(source["m_LocalScale"]);
        var rotation = source["m_LocalRotation"];
        target.localRotation = new Quaternion((float)rotation["x"], (float)rotation["y"],
            (float)rotation["z"], (float)rotation["w"]);
    }

    /// <summary>Reads an original serialized vector.</summary>
    /// <param name="value">Original serialized value.</param>
    /// <returns>Native vector.</returns>
    private static Vector3 VectorValue(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Reads an original serialized texture transform.</summary>
    /// <param name="value">Original serialized value.</param>
    /// <returns>Native vector.</returns>
    private static Vector2 Vector2Value(JToken value)
    {
        return new Vector2((float)value["x"], (float)value["y"]);
    }

    /// <summary>Reads an original serialized material tint.</summary>
    /// <param name="value">Original serialized value.</param>
    /// <returns>Native color.</returns>
    private static Color ColorValue(JToken value)
    {
        return new Color((float)value["r"], (float)value["g"], (float)value["b"], (float)value["a"]);
    }

    /// <summary>Records the current native GUID and file hash for one saved asset.</summary>
    /// <param name="path">Actual saved native asset.</param>
    /// <returns>Current asset identity.</returns>
    private static JObject Identity(string path)
    {
        using (var algorithm = System.Security.Cryptography.SHA256.Create())
        {
            return new JObject
            {
                ["path"] = path,
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["sha256"] = BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))
                    .Replace("-", string.Empty).ToLowerInvariant()
            };
        }
    }
}
