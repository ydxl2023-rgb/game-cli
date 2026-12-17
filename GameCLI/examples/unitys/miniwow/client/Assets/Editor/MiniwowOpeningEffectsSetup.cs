using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Rebuilds the recovered opening particle hierarchies through native Unity serialization.</summary>
public static class MiniwowOpeningEffectsSetup
{
    /// <summary>Selected original textures, meshes and rebuilt native assets.</summary>
    private const string folder = "Assets/Data/Scenes/Home/Opening/Recovered";

    /// <summary>Creates persistent prefabs from the downloaded, hash-verified source evidence.</summary>
    public static void Install()
    {
        InstallSource("../tools/prebattle-fidelity/effects-source.json");
    }

    /// <summary>Rebuilds only the explicitly selected effect evidence.</summary>
    /// <param name="path">Source hierarchy and native particle modules.</param>
    public static void InstallSource(string path)
    {
        var sources = JArray.Parse(File.ReadAllText(path));
        foreach (var source in sources)
        {
            var root = CreateNode(source, null);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + root.name + ".prefab");
                var particles = root.GetComponentsInChildren<ParticleSystem>(true).Select(item => new {
                    item.name,
                    duration = item.main.duration,
                    loop = item.main.loop,
                    lifetime = item.main.startLifetime.constantMax,
                    size = item.main.startSize.constantMax,
                    emission = item.emission.enabled,
                    custom = item.customData.enabled
                });

                File.WriteAllText("../tools/prebattle-fidelity/" + root.name + "-native.json",
                    Newtonsoft.Json.JsonConvert.SerializeObject(particles));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        AssetDatabase.SaveAssets();
    }

    /// <summary>Reuses the native source hierarchy importer for a product-owned effect prefab.</summary>
    /// <param name="source">Recovered transforms, particle modules and material dependencies.</param>
    /// <returns>An unsaved hierarchy owned by the caller.</returns>
    public static GameObject CreateEffect(JToken source)
    {
        return CreateNode(source, null);
    }

    /// <summary>Assigns persistent prefab instances and removes the obsolete generated water line.</summary>
    /// <param name="parent">The Home scene's effect owner.</param>
    /// <param name="binding">The opening component's serialized references.</param>
    public static void Bind(Transform parent, SerializedObject binding)
    {
        foreach (var old in parent.GetComponentsInChildren<LineRenderer>(true)
            .Where(item => item.name == "WaterStream").ToArray())
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        var water = Place("e_jiaoshui_1", parent);
        binding.FindProperty("waterEffect").objectReferenceValue = water.transform;
        var particles = water.GetComponentsInChildren<ParticleSystem>(true);
        var references = binding.FindProperty("waterParticles");
        references.arraySize = particles.Length;
        for (int index = 0; index < particles.Length; index++)
            references.GetArrayElementAtIndex(index).objectReferenceValue = particles[index];

        var point = Place("e_scene_xinshou_point_1", parent);
        binding.FindProperty("guidePoint").objectReferenceValue = point.GetComponent<ParticleSystem>();
        BindFires(parent, binding);
        BindClearing(parent, binding);
    }

    /// <summary>Replaces the obsolete placeholder with the original world-authored construction effect.</summary>
    /// <param name="parent">Opening scene owner.</param>
    /// <param name="binding">Serialized presentation references.</param>
    public static void BindClearing(Transform parent, SerializedObject binding)
    {
        var old = parent.Find("ClearingSmoke");
        if (old)
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        var effect = Place("e_jianzhu_jiesuo_priest_smoke_1", parent);
        effect.transform.position = Vector3.zero;
        binding.FindProperty("clearingSmoke").objectReferenceValue = effect.GetComponent<ParticleSystem>();
    }

    /// <summary>Restores model-owned fire mounts and the original world-space perimeter.</summary>
    /// <param name="parent">Home scene owner.</param>
    /// <param name="binding">Opening component references.</param>
    private static void BindFires(Transform parent, SerializedObject binding)
    {
        var old = (GameObject)binding.FindProperty("auctionFire").objectReferenceValue;
        if (old)
            UnityEngine.Object.DestroyImmediate(old);

        var references = binding.FindProperty("secondFires");
        for (int index = 0; index < references.arraySize; index++)
        {
            old = (GameObject)references.GetArrayElementAtIndex(index).objectReferenceValue;
            if (old)
                UnityEngine.Object.DestroyImmediate(old);
        }

        var auction = (GameObject)binding.FindProperty("auctionDamaged").objectReferenceValue;
        var hotel = (GameObject)binding.FindProperty("hotelModels").GetArrayElementAtIndex(0).objectReferenceValue;
        var hospital = (GameObject)binding.FindProperty("hospitalModels")
            .GetArrayElementAtIndex(0).objectReferenceValue;

        binding.FindProperty("auctionFire").objectReferenceValue = Place("e_scene_jianzhu_fire_auction_1",
            auction.transform);

        references.arraySize = 2;
        references.GetArrayElementAtIndex(0).objectReferenceValue = Place("e_scene_jianzhu_fire_hotel_1",
            hotel.transform);
        references.GetArrayElementAtIndex(1).objectReferenceValue = Place("e_scene_jianzhu_fire_priest_1",
            hospital.transform);

        var perimeter = Place("e_guide1_initial_1_fire", parent);
        perimeter.transform.position = Vector3.zero;
        var nodes = parent.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        string[] names = { "guide1_initial_1", "guide2_initial_1", "guide3_initial_1", "Blocks" };
        var areas = binding.FindProperty("fireAreas");
        areas.arraySize = names.Length + 1;
        areas.GetArrayElementAtIndex(0).objectReferenceValue = perimeter;
        for (int index = 0; index < names.Length; index++)
            areas.GetArrayElementAtIndex(index + 1).objectReferenceValue = nodes
                .Single(node => node.name == names[index]).gameObject;
    }

    /// <summary>Instantiates or refreshes one explicitly owned recovered effect.</summary>
    /// <param name="name">Original effect prefab name.</param>
    /// <param name="parent">Owner in the Home scene.</param>
    /// <returns>The inactive authored instance.</returns>
    private static GameObject Place(string name, Transform parent)
    {
        var existing = parent.Find(name);
        if (existing)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + name + ".prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.SetActive(false);

        return instance;
    }

    /// <summary>Recreates source hierarchy, transforms and all serialized native particle modules.</summary>
    /// <param name="source">Original node and component evidence.</param>
    /// <param name="parent">Parent in the rebuilt prefab, or null for its root.</param>
    /// <returns>The authored object.</returns>
    private static GameObject CreateNode(JToken source, Transform parent)
    {
        var node = new GameObject((string)source["name"]);
        node.transform.SetParent(parent, false);
        var transform = source["transform"];
        node.transform.localPosition = transform["m_LocalPosition"].ToObject<Vector3>();
        node.transform.localRotation = transform["m_LocalRotation"].ToObject<Quaternion>();
        node.transform.localScale = transform["m_LocalScale"].ToObject<Vector3>();
        if (source["particles"] != null)
        {
            var particles = node.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Overwrite(particles, source["particles"]);
            BindSprites(particles, source["sprites"]);
            var renderer = node.GetComponent<ParticleSystemRenderer>();
            Overwrite(renderer, source["renderer"]);
            renderer.sharedMaterial = source["material"] != null ? CreateMaterial(source) : null;
            if (source["trail"] != null)
                renderer.trailMaterial = CreateMaterial(source["trail"]);

            if (source["builtinMesh"] != null)
                renderer.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            if (source["mesh"] != null)
                renderer.mesh = AssetDatabase.LoadAllAssetsAtPath((string)source["mesh"]).OfType<Mesh>().Single();
        }

        if (source["spriteRenderer"] != null)
        {
            var spriteData = source["toolSprite"];
            string path = (string)spriteData["path"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = (float)spriteData["pixelsPerUnit"];
            importer.spritePivot = spriteData["pivot"].ToObject<Vector2>();
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var renderer = node.AddComponent<SpriteRenderer>();
            Overwrite(renderer, source["spriteRenderer"]);
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        }

        foreach (var child in source["children"])
            CreateNode(child, node.transform);

        node.SetActive((bool)source["active"]);

        return node;
    }

    /// <summary>Restores source sprite references used by the particle texture sheet module.</summary>
    /// <param name="particles">Native particle component.</param>
    /// <param name="sources">Original sprite slots with extracted images.</param>
    private static void BindSprites(ParticleSystem particles, JToken sources)
    {
        var sheet = particles.textureSheetAnimation;
        for (int index = 0; index < sources.Count(); index++)
        {
            if (sources[index].Type == JTokenType.Null)
                continue;

            string path = (string)sources[index]["path"];
            if ((bool?)sources[index]["reuseSprite"] == true)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite)
                    throw new InvalidDataException("Missing shared particle sprite " + path);

                sheet.SetSprite(index, sprite);
                continue;
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            sheet.SetSprite(index, AssetDatabase.LoadAssetAtPath<Sprite>(path));
        }
    }

    /// <summary>Transfers native fields while excluding foreign asset and scene instance identities.</summary>
    /// <param name="component">New native component with its own scene identity.</param>
    /// <param name="source">Recovered component serialized fields.</param>
    private static void Overwrite(Component component, JToken source)
    {
        var data = (JObject)source.DeepClone();
        data.Remove("m_GameObject");
        foreach (var pointer in data.Descendants().OfType<JObject>()
            .Where(item => item["m_PathID"] != null).ToArray())
        {
            pointer.RemoveAll();
            pointer["instanceID"] = 0;
        }

        var native = new JObject {
            [component.GetType().Name] = data
        };

        EditorJsonUtility.FromJsonOverwrite(native.ToString(), component);
        if (component.name == "shuizhu")
            File.WriteAllText("../tools/prebattle-fidelity/native-" + component.GetType().Name + ".json",
                EditorJsonUtility.ToJson(component, true));
    }

    /// <summary>Restores the exact material parameters used by the recovered shader variants.</summary>
    /// <param name="source">Original renderer, material and exported texture references.</param>
    /// <returns>The persistent material.</returns>
    private static Material CreateMaterial(JToken source)
    {
        var data = source["material"];
        bool standard = (string)data["m_Name"] == "Default-ParticleSystem";
        string destination = (string)source["outputFolder"] ?? folder;
        bool battle = destination == "Assets/Data/Widgets/Battle/RecoveredSkills";
        string shaderName = standard ? "Particles/Standard Unlit"
            : battle ? "Miniwow/SourceBattleParticle" : "Miniwow/RecoveredOpeningParticle";
        var shader = Shader.Find(shaderName);
        if (!shader)
            throw new InvalidOperationException("Missing recovered particle shader: " + shaderName);

        string path = destination + "/" + (string)data["m_Name"] + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool reuse = (bool?)source["reuseDependencies"] == true;
        if (reuse && material)
            return material;

        if (!material)
        {
            material = new Material(shader);

            AssetDatabase.CreateAsset(material, path);
        }

        if (reuse && battle && !standard)
            MiniwowBattleProjectileShaderSetup.Route(material, data);
        else if (standard || battle)
            material.shader = shader;

        var properties = data["m_SavedProperties"];
        if (reuse)
        {
            foreach (var pair in properties["m_Ints"])
            {
                if (material.HasProperty((string)pair[0]))
                    material.SetInt((string)pair[0], (int)pair[1]);
            }
        }

        foreach (var pair in properties["m_Floats"])
        {
            string key = (string)pair[0];
            if (material.HasProperty(key))
                material.SetFloat(key, (float)pair[1]);
        }

        foreach (var pair in properties["m_Colors"])
        {
            string key = (string)pair[0];
            if (material.HasProperty(key))
                material.SetColor(key, pair[1].ToObject<Color>());
        }

        foreach (var texture in ((JObject)source["textures"]).Properties())
        {
            if (!material.HasProperty(texture.Name))
                continue;

            string texturePath = (string)texture.Value;
            if (!reuse)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            material.SetTexture(texture.Name, AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            var reference = properties["m_TexEnvs"].Single(pair => (string)pair[0] == texture.Name)[1];
            material.SetTextureScale(texture.Name, reference["m_Scale"].ToObject<Vector2>());
            material.SetTextureOffset(texture.Name, reference["m_Offset"].ToObject<Vector2>());
        }

        if (((string)data["m_Name"]).StartsWith("mat_ui_jiantou_"))
        {
            bool additive = material.GetFloat("_BlendModeDst") == 1f;
            material.SetFloat("_AlphaBlendSrc", additive ? 0f : 1f);
            material.SetFloat("_AlphaBlendDst", additive ? 1f : 10f);
        }

        if (!reuse || standard || !battle)
            material.shaderKeywords = data["m_ValidKeywords"].Values<string>().ToArray();

        material.renderQueue = (int)data["m_CustomRenderQueue"];
        EditorUtility.SetDirty(material);

        return material;
    }
}
