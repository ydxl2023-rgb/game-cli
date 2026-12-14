using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Authors a spatial hail shower without physics-dependent gameplay.</summary>
[InitializeOnLoad]
public static class HailstormSetup
{
    private const string Folder = "Assets/Data/Effects/Hailstorm";

    static HailstormSetup()
    {
        EditorApplication.update += Process;
    }

    private static void Process()
    {
        if (File.Exists("Library/HailstormSetup.request") && !EditorApplication.isCompiling && !EditorApplication.isPlaying)
        {
            File.Delete("Library/HailstormSetup.request");
            Build();
        }
    }

    /// <summary>Create reusable mesh, materials and the one-shot world prefab.</summary>
    public static void Build()
    {
        var iconPath = "Assets/Data/Widgets/Skill/Icons/icon_skill_hailstorm.png";
        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(iconPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Ice.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetColor("_BaseColor", new Color(0.45f, 0.8f, 1f, 1f));
            AssetDatabase.CreateAsset(material, Folder + "/Ice.mat");
        }

        var mist = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Mist.mat");
        if (!mist)
        {
            mist = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/glow001_add.mat"));
            mist.SetColor("_TintColor", new Color(0.35f, 0.6f, 0.8f, 0.3f));
            AssetDatabase.CreateAsset(mist, Folder + "/Mist.mat");
        }

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/Hail.asset");
        if (!mesh)
        {
            mesh = new Mesh { name = "Faceted Hail" };
            mesh.vertices = new[] { Vector3.up, Vector3.down, Vector3.left * 0.55f, Vector3.forward * 0.55f, Vector3.right * 0.55f, Vector3.back * 0.55f };
            mesh.triangles = new[] { 0,3,2, 0,4,3, 0,5,4, 0,2,5, 1,2,3, 1,3,4, 1,4,5, 1,5,2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Folder + "/Hail.asset");
        }

        var root = new GameObject("Hailstorm");
        var hail = Layer(root, "FallingHail", 6f, 90f, 0.72f, 0.28f, material);
        var hailRenderer = hail.GetComponent<ParticleSystemRenderer>();
        hailRenderer.renderMode = ParticleSystemRenderMode.Mesh;
        hailRenderer.mesh = mesh;
        Velocity(hail, new Vector3(0.5f, -8.3f, 0f));
        var main = hail.main;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);

        var rain = Layer(root, "RainTrails", 6f, 100f, 0.6f, 0.08f, mist);
        Velocity(rain, new Vector3(0.5f, -10f, 0f));
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 5f;
        renderer.velocityScale = 0.04f;

        var spray = Layer(root, "GroundSpray", 0.08f, 38f, 0.45f, 0.13f, material);
        renderer = spray.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        main = spray.main;
        main.startDelay = 0.6f;
        main.gravityModifier = 0.5f;
        Velocity(spray, Vector3.up * 1.2f);

        var fog = Layer(root, "ColdGroundMist", 0.15f, 12f, 0.7f, 1.5f, mist);
        main = fog.main;
        main.startDelay = 0.6f;
        main.startColor = new Color(0.6f, 0.85f, 1f, 0.25f);
        Velocity(fog, Vector3.up * 0.3f);
        var size = fog.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1f));

        var cloud = Layer(root, "StormMist", 6f, 10f, 0.8f, 2.2f, mist);
        main = cloud.main;
        main.startColor = new Color(0.5f, 0.75f, 1f, 0.18f);
        Velocity(cloud, new Vector3(0.4f, 0f, 0f));

        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Hailstorm.prefab");
        Object.DestroyImmediate(root);
        var fireRoot = new GameObject("DisasterFire");
        var fireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/fire045_4x4.mat");
        var flame = Layer(fireRoot, "Flames", 0.5f, 35f, 1.1f, 2.1f, fireMaterial);
        main = flame.main;
        main.loop = true;
        main.prewarm = true;
        main.startColor = new Color(1f, 0.65f, 0.25f, 0.9f);
        var fireShape = flame.shape;
        fireShape.radius = 2f;
        Velocity(flame, Vector3.up * 1.2f);
        var sheet = flame.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 4;
        sheet.numTilesY = 4;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        PrefabUtility.SaveAsPrefabAsset(fireRoot, Folder + "/DisasterFire.prefab");
        Object.DestroyImmediate(fireRoot);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("../runs/20261211-hailstorm");
        File.WriteAllText("../runs/20261211-hailstorm/build.txt", "Hailstorm authored: 5 spatial emitters; octahedron hail and spray; radius 4; height 6; no lights, shadows, collisions or gameplay callbacks.");
    }

    private static ParticleSystem Layer(GameObject root, string name, float height, float rate, float lifetime, float size, Material material)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = Vector3.up * height;
        var particles = child.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.duration = 2.2f;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size);
        main.maxParticles = 160;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 4f;
        shape.radiusThickness = 1f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        return particles;
    }

    private static void Velocity(ParticleSystem particles, Vector3 speed)
    {
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = speed.x;
        velocity.y = speed.y;
        velocity.z = speed.z;
    }
}
