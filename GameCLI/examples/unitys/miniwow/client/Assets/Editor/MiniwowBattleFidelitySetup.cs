using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Inspects native particle serialization before restoring the recovered battle effects.</summary>
public static class MiniwowBattleFidelitySetup
{
    /// <summary>Checks whether the extracted particle modules round-trip through the current Unity editor.</summary>
    /// <returns>The file containing source and imported module evidence.</returns>
    public static string InspectParticle()
    {
        var source = Directory.GetFiles("../extracted-resources/assets/data/effects/prefabs/_subassets/ParticleSystem",
            "-7642207897193890005*.json")[0];
        var root = new GameObject("RecoveredParticleInspection");
        try
        {
            var particle = root.AddComponent<ParticleSystem>();
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var original = JObject.Parse(File.ReadAllText(source));
            original.Remove("m_GameObject");
            CopyVersions(original, JObject.Parse(EditorJsonUtility.ToJson(particle))["ParticleSystem"]);
            EditorJsonUtility.FromJsonOverwrite(new JObject { ["ParticleSystem"] = original }.ToString(), particle);
            File.WriteAllText("Library/fidelity-particle-roundtrip.json", EditorJsonUtility.ToJson(particle, true));
            return "Library/fidelity-particle-roundtrip.json";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>Restores the four recovered native effect hierarchies and their dependencies.</summary>
    /// <returns>The import report path.</returns>
    public static string RestoreEffects()
    {
        const string folder = "Assets/Data/Scenes/FirstBattle/Effects/";
        var data = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/strict/effects.json"));
        AssetDatabase.Refresh();
        var references = new Dictionary<string, UnityEngine.Object>();
        foreach (var row in data["textures"])
        {
            string path = (string)row["path"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            references[(string)row["id"]] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        foreach (var row in data["meshes"])
            references[(string)row["id"]] = AssetDatabase.LoadAllAssetsAtPath((string)row["path"]).OfType<Mesh>().First();

        foreach (var row in data["materials"])
        {
            string path = folder + (string)row["name"] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Miniwow/RecoveredEffect"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Miniwow/RecoveredEffect");
            var properties = row["data"]["m_SavedProperties"];
            foreach (var pair in properties["m_Floats"])
                if (material.HasProperty((string)pair[0]))
                    material.SetFloat((string)pair[0], (float)pair[1]);

            foreach (var pair in properties["m_Colors"])
                if (material.HasProperty((string)pair[0]))
                {
                    var color = pair[1];
                    material.SetVector((string)pair[0], new Vector4(
                        (float)color["r"], (float)color["g"], (float)color["b"], (float)color["a"]));
                }

            foreach (var pair in properties["m_TexEnvs"])
            {
                string property = (string)pair[0];
                string key = (string)row["textures"][property];
                if (!material.HasProperty(property) || string.IsNullOrEmpty(key))
                    continue;

                material.SetTexture(property, (Texture)references[key]);
                material.SetTextureScale(property, new Vector2((float)pair[1]["m_Scale"]["x"],
                    (float)pair[1]["m_Scale"]["y"]));
                material.SetTextureOffset(property, new Vector2((float)pair[1]["m_Offset"]["x"],
                    (float)pair[1]["m_Offset"]["y"]));
            }
            if (row["textures"]["_BaseMap"] != null)
            {
                material.shader = Shader.Find("Sprites/Default");
                material.mainTexture = (Texture)references[(string)row["textures"]["_BaseMap"]];
                var texture = properties["m_TexEnvs"].First(pair => (string)pair[0] == "_BaseMap")[1];
                material.mainTextureScale = new Vector2((float)texture["m_Scale"]["x"],
                    (float)texture["m_Scale"]["y"]);
            }
            references[(string)row["id"]] = material;
            EditorUtility.SetDirty(material);
        }
        MiniwowBattleMapSetup.RestoreMapShader();
        var report = new JArray();
        foreach (var effect in data["effects"])
        {
            var local = new Dictionary<string, UnityEngine.Object>(references);
            var objects = new Dictionary<string, GameObject>();
            foreach (var node in effect["nodes"])
            {
                var instance = new GameObject((string)node["name"]);
                instance.SetActive(false);
                objects[(string)node["id"]] = instance;
                local[(string)node["id"]] = instance;
                local[(string)node["transformId"]] = instance.transform;
            }
            GameObject root = null;
            try
            {
                foreach (var node in effect["nodes"])
                {
                    var instance = objects[(string)node["id"]];
                    var transform = node["transform"];
                    string parent = (string)transform["m_Father"]["m_PathID"];
                    if (local.TryGetValue(parent, out var ancestor))
                        instance.transform.SetParent((Transform)ancestor, false);
                    else
                        root = instance;

                    instance.transform.localPosition = Vector(transform["m_LocalPosition"]);
                    instance.transform.localScale = Vector(transform["m_LocalScale"]);
                    var rotation = transform["m_LocalRotation"];
                    instance.transform.localRotation = new Quaternion((float)rotation["x"], (float)rotation["y"],
                        (float)rotation["z"], (float)rotation["w"]);
                    foreach (var component in node["components"])
                    {
                        string type = (string)component["type"];
                        Component target = type == "ParticleSystemRenderer"
                            ? instance.GetComponent<ParticleSystemRenderer>()
                            : instance.AddComponent(Type.GetType("UnityEngine." + type + ", UnityEngine"));
                        local[(string)component["id"]] = target;
                    }
                }
                foreach (var node in effect["nodes"])
                {
                    foreach (var component in node["components"])
                    {
                        var target = local[(string)component["id"]];
                        string type = (string)component["type"];
                        var native = (JObject)component["data"].DeepClone();
                        native.Remove("m_GameObject");
                        if (target is ParticleSystem particle)
                        {
                            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                            var emission = particle.emission;
                            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 1) });
                        }
                        CopyVersions(native, JObject.Parse(EditorJsonUtility.ToJson(target))[type]);
                        ReplacePointers(native, local);
                        EditorJsonUtility.FromJsonOverwrite(new JObject { [type] = native }.ToString(), target);
                        if (target is Renderer renderer)
                            renderer.sharedMaterials = component["materials"].Select(key =>
                                key.Type == JTokenType.Null ? null : (Material)references[(string)key]).ToArray();

                        string meshId = (string)component["mesh"];
                        if (!string.IsNullOrEmpty(meshId))
                        {
                            var mesh = meshId == "builtin:Plane" ? Resources.GetBuiltinResource<Mesh>("Plane.fbx")
                                : (Mesh)references[meshId];
                            if (target is MeshFilter filter) filter.sharedMesh = mesh;
                            if (target is ParticleSystemRenderer particles) particles.mesh = mesh;
                        }
                    }
                    objects[(string)node["id"]].SetActive((bool)node["active"]);
                }
                PrefabUtility.SaveAsPrefabAsset(root, folder + (string)effect["name"] + ".prefab");
                report.Add(new JObject { ["effect"] = (string)effect["name"],
                    ["nodes"] = objects.Count, ["particles"] = root.GetComponentsInChildren<ParticleSystem>(true).Length });
            }
            finally
            {
                if (root) UnityEngine.Object.DestroyImmediate(root);
            }
        }
        AssetDatabase.SaveAssets();
        RestorePortalShader();
        File.WriteAllText("Library/fidelity-effects-import.json", report.ToString());
        return "Library/fidelity-effects-import.json";
    }


    /// <summary>Restores the portal's exact original GLSL variant selection and native material inputs.</summary>
    /// <returns>The original-program and restored-material evidence report.</returns>
    public static string RestorePortalShader()
    {
        const string folder = "Assets/Data/Scenes/FirstBattle/Effects/";
        var shader = Shader.Find("Miniwow/SourcePortal");
        if (!shader)
            throw new InvalidOperationException("Import the source portal shader before restoring its materials.");

        var study = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/exact/source-portal-shader/index.json"));
        var data = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/strict/effects.json"));
        var definitions = data["materials"].ToDictionary(row => (string)row["id"]);
        var textures = data["textures"].ToDictionary(row => (string)row["id"],
            row => AssetDatabase.LoadAssetAtPath<Texture2D>((string)row["path"]));
        var report = new JArray();
        foreach (var match in study["materials"].Where(row => row["programs"].Any()))
        {
            var row = definitions[(string)match["id"]];
            string path = folder + (string)row["name"] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
                throw new InvalidOperationException("Recovered source material is missing: " + path);

            material.shader = shader;
            material.shaderKeywords = match["keywords"].Values<string>().ToArray();
            material.renderQueue = (int)row["data"]["m_CustomRenderQueue"];
            var properties = row["data"]["m_SavedProperties"];
            foreach (var pair in properties["m_Floats"])
                if (material.HasProperty((string)pair[0]))
                    material.SetFloat((string)pair[0], (float)pair[1]);

            foreach (var pair in properties["m_Colors"])
                if (material.HasProperty((string)pair[0]))
                {
                    var color = pair[1];
                    material.SetVector((string)pair[0], new Vector4((float)color["r"], (float)color["g"],
                        (float)color["b"], (float)color["a"]));
                }

            foreach (var pair in properties["m_TexEnvs"])
            {
                string property = (string)pair[0];
                string textureId = (string)row["textures"][property];
                if (!material.HasProperty(property) || string.IsNullOrEmpty(textureId))
                    continue;

                material.SetTexture(property, textures[textureId]);
                material.SetTextureScale(property, new Vector2((float)pair[1]["m_Scale"]["x"],
                    (float)pair[1]["m_Scale"]["y"]));
                material.SetTextureOffset(property, new Vector2((float)pair[1]["m_Offset"]["x"],
                    (float)pair[1]["m_Offset"]["y"]));
            }
            EditorUtility.SetDirty(material);
            report.Add(new JObject { ["material"] = path, ["sourcePrograms"] = match["programs"].DeepClone(),
                ["keywords"] = new JArray(material.shaderKeywords), ["shader"] = material.shader.name });
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Library/source-portal-materials.json", report.ToString());

        return "Library/source-portal-materials.json";
    }

    /// <summary>Rebuilds the missing skill layers from recovered texture sheets and reference motion.</summary>
    /// <returns>The number of reconstructed effect prefabs.</returns>
    public static int BuildChoreographyEffects()
    {
        string[] textures = {
            "ef_tex_daoguang_2x2_03", "ef_tex_spark_01", "ef_tex_stone_sequence_01",
            "ef_tex_smoke_sequence_4x4_01", "portal_circular", "ef_tex_bullet_01", "portal_glow",
            "ef_tex_guangquan_00", "circle_soft02", "circle_soft01"
        };
        const string folder = "Assets/Data/Scenes/FirstBattle/Effects/";
        foreach (string texture in textures)
            File.Copy("../extracted-resources/assets/data/effects/textures/" + texture + ".png",
                folder + texture + ".png", true);

        File.Copy("../extracted-resources/fairygui/BuffIcon/icons/buff_23.png", folder + "buff_23.png", true);
        AssetDatabase.Refresh();
        var imported = new Dictionary<string, Material>();
        foreach (string texture in textures)
        {
            string path = folder + texture + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Miniwow/RecoveredEffect"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(texture.Contains("smoke") || texture.Contains("stone") || texture == "circle_soft01"
                ? "Legacy Shaders/Particles/Alpha Blended" : "Legacy Shaders/Particles/Additive");
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + texture + ".png");
            material.SetFloat("_BlendModeDst", texture.Contains("smoke") ? 10 : 1);
            imported[texture] = material;
        }
        var star = AssetDatabase.LoadAssetAtPath<Mesh>(folder + "HitStar.asset");
        if (!star)
        {
            star = new Mesh { name = "ReferenceHitStar" };
            var vertices = new Vector3[9];
            var colors = new Color[9];
            var triangles = new int[24];
            colors[0] = Color.white;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                float radius = i % 2 == 0 ? .5f : .055f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                colors[i + 1] = new Color(1, 1, 1, i % 2 == 0 ? 0 : .9f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % 8 + 1;
            }
            star.vertices = vertices;
            star.colors = colors;
            star.triangles = triangles;
            star.RecalculateBounds();
            AssetDatabase.CreateAsset(star, folder + "HitStar.asset");
        }
        var starMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "HitStar.mat");
        if (!starMaterial)
        {
            starMaterial = new Material(Shader.Find("Miniwow/HitStar"));
            AssetDatabase.CreateAsset(starMaterial, folder + "HitStar.mat");
        }
        starMaterial.shader = Shader.Find("Miniwow/HitStar");
        starMaterial.SetColor("_TintColor", new Color(1f, .9f, .5f, 1f));
        starMaterial.mainTexture = Texture2D.whiteTexture;
        string[] names = { "DaggerCast", "GunCast", "HitSpark", "DaggerHit", "ShadowCast", "BossWarning",
            "BossImpact", "BossFinish", "Bullet", "DefeatDebris" };
        foreach (string name in names)
        {
            var root = new GameObject(name);
            try
            {
                if (name == "DaggerCast" || name == "BossFinish")
                {
                    var arc = Layer(root, "SlashArc", imported["ef_tex_daoguang_2x2_03"],
                        name == "DaggerCast" ? new Color(1, .18f, .04f) : new Color(1, .88f, .48f));
                    var main = arc.main;
                    main.startSize = name == "DaggerCast" ? 1.5f : 2.7f;
                    main.startLifetime = .22f;
                    var sheet = arc.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.numTilesX = 2;
                    sheet.numTilesY = 2;
                    arc.transform.localPosition = new Vector3(.35f, .6f, 0);
                }
                if (name == "HitSpark" || name == "DaggerHit" || name == "GunCast" || name.StartsWith("Boss"))
                {
                    var flash = Layer(root, "HitFlash", starMaterial, new Color(1, .9f, .48f));
                    var main = flash.main;
                    main.startSize = name == "BossImpact" || name == "BossFinish" ? 2.6f
                        : name.StartsWith("Boss") ? 1.55f : name == "GunCast" ? .55f : 1.25f;
                    main.startLifetime = name == "DaggerHit" ? .28f : .25f;
                    main.startDelay = name == "DaggerHit" ? .18f : 0;
                    main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                    var renderer = flash.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode = ParticleSystemRenderMode.Mesh;
                    renderer.mesh = star;
                    flash.transform.localPosition = Vector3.up * .35f;
                    var flare = Layer(root, "WhiteHitCore", imported["circle_soft02"], Color.white);
                    var flareMain = flare.main;
                    flareMain.startSize = name == "BossImpact" || name == "BossFinish" ? 1.9f
                        : name.StartsWith("Boss") ? .85f : .55f;
                    flareMain.startLifetime = .23f;
                    flareMain.startDelay = name == "DaggerHit" ? .18f : 0;
                    flare.transform.localPosition = Vector3.up * .35f;

                }
                if (name == "ShadowCast")
                {
                    var core = Layer(root, "ShadowCore", imported["circle_soft01"], new Color(.015f,.015f,.015f,.95f));
                    var main = core.main;
                    main.startLifetime = .7f;
                    main.startSize = 1.6f;
                    core.transform.localPosition = Vector3.up * .58f;
                }
                if (name == "ShadowCast" || name == "DefeatDebris" || name == "BossImpact" || name == "BossFinish")
                {
                    bool smoke = name == "ShadowCast";
                    var cloud = Layer(root, smoke ? "ShadowSmoke" : "FlyingStones",
                        imported[smoke ? "ef_tex_smoke_sequence_4x4_01" : "ef_tex_stone_sequence_01"],
                        smoke ? new Color(.15f, .14f, .15f, .95f) : new Color(.9f, .85f, .7f));
                    var main = cloud.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(smoke ? .8f : .3f, smoke ? 1.1f : .6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(smoke ? 1.4f : .16f, smoke ? 1.9f : .36f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(smoke ? .05f : 5.5f, smoke ? .4f : 7f);
                    main.gravityModifier = smoke ? 0 : 1.5f;
                    var emission = cloud.emission;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(smoke ? 9 : 32)) });
                    var shape = cloud.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = smoke ? 35 : 48;
                    shape.radius = smoke ? .4f : .3f;
                    cloud.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                    cloud.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.View;
                    cloud.transform.localPosition = Vector3.up * (smoke ? .55f : .2f);
                    if (!smoke)
                    {
                        var velocity = cloud.velocityOverLifetime;
                        velocity.enabled = true;
                        velocity.space = ParticleSystemSimulationSpace.Local;
                        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                        velocity.y = new ParticleSystem.MinMaxCurve(2.5f, 4f);
                        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                    }
                    var sheet = cloud.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.numTilesX = smoke ? 4 : 2;
                    sheet.numTilesY = smoke ? 4 : 2;
                    if (!smoke)
                    {
                        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0);
                        sheet.startFrame = new ParticleSystem.MinMaxCurve(0, .99f);
                    }
                }
                if (name.StartsWith("Boss"))
                {
                    var glow = Layer(root, "GroundAfterglow", imported["ef_tex_guangquan_00"], new Color(1, .48f, .05f, .6f));
                    var main = glow.main;
                    main.startSize3D = true;
                    main.startSizeX = name == "BossFinish" ? 2.1f : 1.5f;
                    main.startSizeY = .6f;
                    main.startSizeZ = 1;
                    main.startLifetime = name == "BossFinish" ? .9f : .55f;
                    glow.transform.localPosition = new Vector3(.2f, .06f, 0);
                    var core = Layer(root, "GroundLightCore", imported["circle_soft02"], new Color(1,.7f,.05f));
                    var coreMain = core.main;
                    coreMain.startSize3D = true;
                    coreMain.startSizeX = name == "BossFinish" ? 1.55f : 1f;
                    coreMain.startSizeY = .4f;
                    coreMain.startSizeZ = 1;
                    coreMain.startLifetime = name == "BossFinish" ? .75f : .35f;
                    core.transform.localPosition = new Vector3(.2f,.06f,0);

                }
                if (name == "Bullet")
                {
                    var bullet = Layer(root, "Projectile", imported["ef_tex_bullet_01"], new Color(1, .86f, .45f));
                    var main = bullet.main;
                    main.startSize = .22f;
                    main.startLifetime = .5f;
                }
                PrefabUtility.SaveAsPrefabAsset(root, folder + name + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        AssetDatabase.SaveAssets();

        return names.Length;
    }

    /// <summary>Creates a deterministic one-shot layer for authored skill effects.</summary>
    /// <param name="root">Owning effect hierarchy.</param>
    /// <param name="name">Layer name.</param>
    /// <param name="material">Recovered texture and reconstructed blending.</param>
    /// <param name="color">Reference effect tint.</param>
    /// <returns>The editable particle layer.</returns>
    private static ParticleSystem Layer(GameObject root, string name, Material material, Color color)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        var particle = child.AddComponent<ParticleSystem>();
        var main = particle.main;
        main.loop = false;
        main.duration = 1;
        main.startSpeed = 0;
        main.startLifetime = .3f;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 64;
        main.playOnAwake = false;
        var emission = particle.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, 1) });
        var shape = particle.shape;
        shape.enabled = false;
        var fade = particle.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.9f, .4f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 75;
        particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        return particle;
    }

    /// <summary>Authors the original camera target on the existing camp scene.</summary>
    public static void BindGatheringCamera()
    {
        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = (string)scenes["data"]["10002"]["Path"];
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
        BindGatheringCamera(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
    }

    /// <summary>Captures actual text values and geometry during deployment.</summary>
    /// <returns>Read-only diagnostic data from the active group-battle overlay.</returns>
    public static string InspectTexts()
    {
        return Newtonsoft.Json.JsonConvert.SerializeObject(
            UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Text>()
                .Where(text => text.name.Contains("Gather") || text.name.StartsWith("Power")
                    || text.name.StartsWith("Result") || text.name.StartsWith("Team"))
                .Select(text => new {
                    text.name, text.text, text.fontSize, active = text.isActiveAndEnabled,
                    font = text.font ? text.font.name : null,
                    size = text.rectTransform.rect.size.ToString(),
                    position = text.transform.position.ToString()
                }));
    }

    /// <summary>Applies the actual FGUI nine-slice borders to selected UI textures.</summary>
    public static void ApplyBorders()
    {
        var rows = (JArray)MiniwowBattleAuthoring.ReadSource("../tools/first-battle/fidelity/strict/slice-borders.json");
        foreach (var row in rows)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["path"]);
            var border = row["border"].ToObject<float[]>();
            importer.spriteBorder = new Vector4(border[0], border[1], border[2], border[3]);
            importer.SaveAndReimport();
        }
    }

    /// <summary>Renders authored hit layers at exact simulation times for material diagnosis.</summary>
    /// <returns>The diagnostic image directory.</returns>
    public static string PreviewImpacts()
    {
        const string folder = "Assets/Data/Scenes/FirstBattle/Effects/";
        Directory.CreateDirectory("Library/ImpactPreview");
        var camera = new GameObject("ImpactPreviewCamera").AddComponent<Camera>();
        var target = new RenderTexture(512, 512, 16);
        camera.transform.position = new Vector3(8000, 8000, -10);
        camera.orthographic = true;
        camera.orthographicSize = 2;
        camera.backgroundColor = new Color(.15f, .15f, .15f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.targetTexture = target;
        try
        {
            foreach (string name in new[] { "HitSpark", "BossImpact", "BossFinish", "ShadowCast" })
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab"));
                root.transform.position = new Vector3(8000, 8000, 0);
                try
                {
                    foreach (float time in new[] { .05f, .15f, .3f, .5f })
                    {
                        foreach (var particle in root.GetComponentsInChildren<ParticleSystem>())
                            particle.Simulate(time, false, true, false);
                        camera.Render();
                        var image = new Texture2D(512, 512, TextureFormat.RGB24, false);
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                        image.Apply();
                        File.WriteAllBytes("Library/ImpactPreview/" + name + "-" + time.ToString("F2",
                            System.Globalization.CultureInfo.InvariantCulture) + ".png", image.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(image);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }

        return "Library/ImpactPreview";
    }

    /// <summary>Renders the recovered portal layers independently to locate unsupported material boundaries.</summary>
    /// <returns>The directory of per-layer render evidence.</returns>
    public static string PreviewPortal()
    {
        Directory.CreateDirectory("Library/PortalLayers");
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Scenes/FirstBattle/Effects/e_chuansongmen_1.prefab"));
        var camera = new GameObject("PortalLayerCamera").AddComponent<Camera>();
        var target = new RenderTexture(420, 600, 16);
        root.transform.position = new Vector3(8000,8000,0);
        camera.transform.position = root.transform.position + Vector3.back * 15 + Vector3.left * 1.8f + Vector3.up;
        camera.orthographic = true;
        camera.orthographicSize = 3.2f;
        camera.backgroundColor = new Color(.15f,.15f,.15f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.targetTexture = target;
        try
        {
            foreach (var particle in root.GetComponentsInChildren<ParticleSystem>())
                particle.Simulate(1, false, true, false);
            var renderers = root.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                foreach (var other in renderers) other.enabled = other == renderer;
                camera.Render();
                var image = new Texture2D(420,600,TextureFormat.RGB24,false);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,420,600),0,0);
                image.Apply();
                File.WriteAllBytes("Library/PortalLayers/"+renderer.name+".png",image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(root);
        }

        return "Library/PortalLayers";
    }

    /// <summary>Bakes the original three-plane exploration environment for the map's landscape band.</summary>
    /// <returns>The imported landscape image path.</returns>
    public static string BakeMapLandscape()
    {
        return MiniwowBattleMapSetup.BakeSourceLandscape();
    }

    /// <summary>Reads a recovered native vector.</summary>
    /// <param name="value">Serialized vector object.</param>
    /// <returns>The Unity vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Replaces source pointer identities with actual editor object references.</summary>
    /// <param name="value">Native object data.</param>
    /// <param name="objects">Resolved source identities.</param>
    private static void ReplacePointers(JToken value, Dictionary<string, UnityEngine.Object> objects)
    {
        if (value is JObject item)
        {
            if (item["m_PathID"] != null)
            {
                string id = (string)item["m_PathID"];
                item.RemoveAll();
                item["instanceID"] = objects.TryGetValue(id, out var instance) ? instance.GetInstanceID() : 0;
                return;
            }
            foreach (var property in item.Properties())
                ReplacePointers(property.Value, objects);
        }
        else if (value is JArray array)
            foreach (var child in array)
                ReplacePointers(child, objects);
    }

    /// <summary>Retains the current editor schema versions when importing versionless type-tree data.</summary>
    /// <param name="source">Recovered native object.</param>
    /// <param name="schema">Current native serialization schema.</param>
    private static void CopyVersions(JToken source, JToken schema)
    {
        if (source is JObject target && schema is JObject current)
        {
            if (target["minMaxState"] != null || target["m_Curve"] != null)
                target["serializedVersion"] = "2";
            if (current["serializedVersion"] != null)
                target["serializedVersion"] = current["serializedVersion"].DeepClone();

            foreach (var property in target.Properties())
                CopyVersions(property.Value, current[property.Name]);
        }
        else if (source is JArray values && schema is JArray templates && templates.Count > 0)
        {
            foreach (var value in values)
                CopyVersions(value, templates[0]);
        }
    }


    /// <summary>Reuses original camp points and camera framing on an explicitly loaded native scene.</summary>
    /// <param name="scene">Native scene owned by the caller, including an isolated rebuilt copy.</param>
    public static void BindGatheringCamera(UnityEngine.SceneManagement.Scene scene)
    {
        var home = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeScene>(true)).Single();
        var camera = new SerializedObject(home).FindProperty("cameraControls").objectReferenceValue;
        var cameraData = new SerializedObject(camera);
        cameraData.FindProperty("gatheringFocus").vector4Value = new Vector4(30.45072f, 91.77188f, 65.66465f, 145);
        cameraData.ApplyModifiedPropertiesWithoutUndo();
        var data = new SerializedObject(home);
        var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .ToArray();
        var points = data.FindProperty("gatheringPoints");
        points.arraySize = 3;
        for (int index = 0; index < 3; index++)
            points.GetArrayElementAtIndex(index).objectReferenceValue =
                nodes.Single(node => node.name == "GatherPoint" + (index + 1));
        data.FindProperty("gatheringEntrance").objectReferenceValue = nodes.Single(node => node.name == "BattlePoint");
        data.FindProperty("gatheringTransfer").objectReferenceValue = nodes.Single(node => node.name == "TransferPoint");
        data.FindProperty("gatheringMage").objectReferenceValue = nodes.Single(node => node.name == "NPC_mage");
        data.FindProperty("gatheringScreenFocus").objectReferenceValue = nodes.Single(node => node.name == "ScreenFocus");
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
