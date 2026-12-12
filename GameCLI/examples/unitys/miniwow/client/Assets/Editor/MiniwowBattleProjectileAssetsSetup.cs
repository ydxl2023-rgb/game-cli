using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Authors exact projectile visual fixtures and original independent trail components.</summary>
[InitializeOnLoad]
public static class MiniwowBattleProjectileAssetsSetup
{
    /// <summary>Independent source delta, leaving the earlier battle asset manifests immutable.</summary>
    private const string folder = "../tools/battle-system/assets/projectile-inputs/";

    /// <summary>Existing native source particle owner.</summary>
    private const string effects = "Assets/Data/Widgets/Battle/RecoveredSkills/";

    /// <summary>Explicit idle EditMode operation request.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/projectile-assets.request.json";

    /// <summary>Actual result or original exception of the consumed request.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/projectile-assets.result.json";

    /// <summary>Registers the established request-file route without making assets during reload.</summary>
    static MiniwowBattleProjectileAssetsSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Validates or installs the bounded original Curve and Scattered visual resource delta.</summary>
    /// <param name="dryRun">Whether to inspect without importing or saving assets.</param>
    /// <returns>Original identities and actual resulting native GUID mappings.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Projectile authoring requires exclusive edit mode.");

        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var imports = JObject.Parse(File.ReadAllText(folder + "imports.json"));
        var sources = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        var shaders = JObject.Parse(File.ReadAllText(folder + "shader-audit.json"));
        Validate(bindings, imports, shaders);

        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["scope"] = bindings["scope"].DeepClone(),
            ["playIds"] = new JArray(bindings["plays"].Select(row => row["id"].DeepClone())),
            ["sourceEffects"] = sources.Count,
            ["imports"] = imports["assets"].Count(),
            ["nativeTrails"] = sources.SelectMany(source => ((JContainer)source).DescendantsAndSelf())
                .OfType<JProperty>().Count(property => property.Name == "trailRenderer"),
            ["legacyShaderGuid"] = AssetDatabase.AssetPathToGUID(
                "Assets/Data/Widgets/Battle/SourceBattleParticle.shader")
        };

        if (dryRun)
            return report.ToString();

        ImportInputs(imports, shaders);
        foreach (var source in sources)
            CreateEffect(source);
        foreach (string path in bindings["roomPaths"].Values<string>())
            BindRoom(path, bindings);

        BindRandomRoom((string)bindings["randomRoom"]);
        AssetDatabase.SaveAssets();
        report["nativeEffects"] = new JArray(sources.Select(source => Identity(effects
            + (string)source["name"] + ".prefab")));
        report["roomGuids"] = new JArray(bindings["roomPaths"].Values<string>().Select(Identity));
        report["materials"] = new JArray(shaders["materials"].Select(row =>
            Identity(effects + "Projectile_" + (string)row["name"] + ".mat")));

        return report.ToString();
    }

    /// <summary>Consumes only explicit plan/apply work after Play and imports have become idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
        }
        catch (IOException exception) when ((exception.HResult & 0xffff) == 32)
        {
            return;
        }
        File.Delete(requestPath);
        var result = new JObject();
        try
        {
            string operation = (string)JObject.Parse(request)["operation"];
            if (operation != "plan" && operation != "apply")
                throw new InvalidDataException("Unknown projectile asset operation: " + operation);

            result["operation"] = operation;
            result["result"] = JObject.Parse(Install(operation == "plan"));
            result["ok"] = true;
        }
        catch (Exception exception)
        {
            result["ok"] = false;
            result["exception"] = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            File.WriteAllText(resultPath, result.ToString());
        }
    }

    /// <summary>Checks exact source bytes and all concrete room consumers before the first asset write.</summary>
    /// <param name="bindings">Bounded original play and existing-room identities.</param>
    /// <param name="imports">Raw original dependency source/destination hashes.</param>
    /// <param name="shaders">Exact original material keyword/program matches.</param>
    private static void Validate(JObject bindings, JObject imports, JObject shaders)
    {
        if (shaders["unresolved"].Any() || shaders["selectedPrograms"].Values<int>().Any(program => program != 1))
            throw new InvalidDataException("Projectile fixtures require an unreviewed original shader program.");
        if (!Shader.Find("Miniwow/SourceBattleParticle"))
            throw new InvalidDataException("Missing installed original particle program 1.");

        foreach (var row in imports["assets"])
        {
            VerifyHash((string)row["source"], (string)row["sha256"]);
            string path = (string)row["destination"];
            if (File.Exists(path))
                VerifyHash(path, (string)row["sha256"]);
        }
        foreach (string path in bindings["roomPaths"].Values<string>())
        {
            if (AssetDatabase.AssetPathToGUID(path) != (string)bindings["roomGuids"][path])
                throw new InvalidDataException("Existing battle room GUID changed: " + path);

            var root = Required<GameObject>(path);
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
            int count = data.FindProperty("sourceEffectKeys").arraySize;
            foreach (string field in new[] { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" })
            {
                if (data.FindProperty(field).arraySize != count)
                    throw new InvalidDataException("Existing projectile catalog lengths disagree: " + path);
            }
        }
        var page = Required<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var fields = new SerializedObject(page.GetComponent<UIFight>());
        var random = fields.FindProperty("randomRoom").objectReferenceValue;
        if (AssetDatabase.GetAssetPath(random) != (string)bindings["randomRoom"])
            throw new InvalidDataException("Existing random room differs from its original map_11 identity.");
        if (fields.FindProperty("roomPaths").arraySize != fields.FindProperty("stageRooms").arraySize)
            throw new InvalidDataException("Existing frozen room path catalog lengths disagree.");
    }

    /// <summary>Imports exact binary dependencies and restores the source texture samplers.</summary>
    /// <param name="imports">Original dependency byte hashes and selected destinations.</param>
    /// <param name="shaders">Original material texture sampler settings.</param>
    private static void ImportInputs(JObject imports, JObject shaders)
    {
        foreach (var row in imports["assets"])
        {
            string path = (string)row["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
                File.Copy((string)row["source"], path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        foreach (var row in shaders["samplers"])
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["destination"]);
            var sampler = row["settings"];
            importer.wrapModeU = (TextureWrapMode)(int)sampler["m_WrapU"];
            importer.wrapModeV = (TextureWrapMode)(int)sampler["m_WrapV"];
            importer.wrapModeW = (TextureWrapMode)(int)sampler["m_WrapW"];
            importer.filterMode = (FilterMode)(int)sampler["m_FilterMode"];
            importer.anisoLevel = (int)sampler["m_Aniso"];
            importer.SaveAndReimport();
        }
    }

    /// <summary>Reuses native particle hierarchy creation and adds the original independent trail components.</summary>
    /// <param name="source">Original effect hierarchy including source trail renderer data.</param>
    private static void CreateEffect(JToken source)
    {
        var native = source.DeepClone();
        foreach (var property in ((JContainer)native).DescendantsAndSelf().OfType<JProperty>()
            .Where(property => property.Name == "material"))
        {
            property.Value["m_Name"] = "Projectile_" + (string)property.Value["m_Name"];
        }
        string path = effects + (string)source["name"] + ".prefab";
        var root = MiniwowOpeningEffectsSetup.CreateEffect(native);
        try
        {
            RestoreTrails(root.transform, native);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Restores exact trail serialization on existing source nodes rather than substituting particles.</summary>
    /// <param name="node">Native node made by the established hierarchy importer.</param>
    /// <param name="source">Corresponding original node with its renderer, curve and gradient.</param>
    private static void RestoreTrails(Transform node, JToken source)
    {
        if (source["trailRenderer"] != null)
        {
            var renderer = node.gameObject.AddComponent<TrailRenderer>();
            var tree = (JObject)source["trailRenderer"].DeepClone();
            tree.Remove("m_GameObject");
            foreach (var pointer in tree.Descendants().OfType<JObject>()
                .Where(value => value["m_PathID"] != null).ToArray())
            {
                pointer.RemoveAll();
                pointer["instanceID"] = 0;
            }

            var serialized = new JObject { ["TrailRenderer"] = tree };

            EditorJsonUtility.FromJsonOverwrite(serialized.ToString(), renderer);
            renderer.sharedMaterial = CreateTrailMaterial(source["trail"]);
            renderer.Clear();
        }
        foreach (var child in source["children"])
            RestoreTrails(node.Find((string)child["name"]), child);
    }

    /// <summary>Authors the source trail's program-1 material in a separate native material identity.</summary>
    /// <param name="source">Exact original material uniforms, keywords, texture slots and ST values.</param>
    /// <returns>The persistent source-equivalent material without changing existing v3 materials.</returns>
    private static Material CreateTrailMaterial(JToken source)
    {
        var raw = source["material"];
        string path = effects + (string)raw["m_Name"] + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/SourceBattleParticle"));
            AssetDatabase.CreateAsset(material, path);
        }
        var values = raw["m_SavedProperties"];
        foreach (var pair in values["m_Floats"])
        {
            if (material.HasProperty((string)pair[0]))
                material.SetFloat((string)pair[0], (float)pair[1]);
        }
        foreach (var pair in values["m_Colors"])
        {
            var value = pair[1];
            if (material.HasProperty((string)pair[0]))
                material.SetColor((string)pair[0], new Color((float)value["r"], (float)value["g"],
                    (float)value["b"], (float)value["a"]));
        }
        foreach (var texture in ((JObject)source["textures"]).Properties())
        {
            if (!material.HasProperty(texture.Name))
                continue;

            var slot = values["m_TexEnvs"].Single(pair => (string)pair[0] == texture.Name)[1];
            material.SetTexture(texture.Name, Required<Texture2D>((string)texture.Value));
            material.SetTextureScale(texture.Name, new Vector2((float)slot["m_Scale"]["x"],
                (float)slot["m_Scale"]["y"]));
            material.SetTextureOffset(texture.Name, new Vector2((float)slot["m_Offset"]["x"],
                (float)slot["m_Offset"]["y"]));
        }
        material.shaderKeywords = raw["m_ValidKeywords"].Values<string>().ToArray();
        material.renderQueue = (int)raw["m_CustomRenderQueue"];
        EditorUtility.SetDirty(material);

        return material;
    }

    /// <summary>Appends exact new play mappings on each room while retaining all existing catalog entries.</summary>
    /// <param name="path">Existing native room prefab path.</param>
    /// <param name="bindings">Source play identities and particle names.</param>
    private static void BindRoom(string path, JObject bindings)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
            var keys = data.FindProperty("sourceEffectKeys");
            foreach (var row in bindings["plays"])
            {
                int id = (int)row["id"];
                int index = Enumerable.Range(0, keys.arraySize)
                    .Where(slot => keys.GetArrayElementAtIndex(slot).intValue == id).DefaultIfEmpty(-1).First();
                if (index < 0)
                {
                    index = keys.arraySize++;
                    keys.GetArrayElementAtIndex(index).intValue = id;
                }
                string[] fields = { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" };
                string[] sourceFields = { "cast", "hit", "bullet" };
                for (int field = 0; field < fields.Length; field++)
                {
                    var values = data.FindProperty(fields[field]);
                    values.arraySize = keys.arraySize;
                    string name = (string)row[sourceFields[field]];
                    values.GetArrayElementAtIndex(index).objectReferenceValue = string.IsNullOrEmpty(name)
                        ? null : Required<GameObject>(effects + name.Split('/').Last() + ".prefab");
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Registers the existing original random room for new frozen report paths without replacing prior maps.</summary>
    /// <param name="path">Exact already-authored random room path.</param>
    private static void BindRandomRoom(string path)
    {
        const string page = "Assets/Data/Widgets/Battle/UIFight.prefab";
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var data = new SerializedObject(root.GetComponent<UIFight>());
            var keys = data.FindProperty("roomPaths");
            var rooms = data.FindProperty("stageRooms");
            int index = Enumerable.Range(0, keys.arraySize)
                .Where(slot => keys.GetArrayElementAtIndex(slot).stringValue == path).DefaultIfEmpty(-1).First();
            if (index < 0)
                index = keys.arraySize++;

            rooms.arraySize = keys.arraySize;
            keys.GetArrayElementAtIndex(index).stringValue = path;
            rooms.GetArrayElementAtIndex(index).objectReferenceValue = Required<GameObject>(path)
                .GetComponent<BattleLaneView>();
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reads an exact required native asset.</summary>
    /// <typeparam name="T">Expected native object type.</typeparam>
    /// <param name="path">Exact persistent asset destination.</param>
    /// <returns>The required original asset.</returns>
    private static T Required<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidDataException("Missing source projectile dependency: " + path);

        return asset;
    }

    /// <summary>Returns the actual persistent identity saved by the native operation.</summary>
    /// <param name="path">Exact native destination.</param>
    /// <returns>Native path and GUID evidence.</returns>
    private static JObject Identity(string path)
    {
        return new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path) };
    }

    /// <summary>Rejects altered source or existing destination bytes before the native delta is applied.</summary>
    /// <param name="path">Exact source or existing destination file.</param>
    /// <param name="expected">Reviewed SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException("Original projectile input hash changed: " + path);
        }
    }
}
