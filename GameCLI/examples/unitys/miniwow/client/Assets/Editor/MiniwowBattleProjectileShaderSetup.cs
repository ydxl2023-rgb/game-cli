using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Authors and compiles exact original shader mechanisms without installing chapter particle content.</summary>
[InitializeOnLoad]
public static class MiniwowBattleProjectileShaderSetup
{
    /// <summary>Frozen operation-preserving program routes and source shader identity.</summary>
    private const string routesPath = "../tools/battle-system/assets/projectile-shaders/routes.json";

    /// <summary>Original representative material fields and isolated source texture copies.</summary>
    private const string materialsPath = "../tools/battle-system/assets/projectile-shaders/materials.json";

    /// <summary>Actual source custom-data curves and explicitly named renderer streams.</summary>
    private const string streamsPath = "../tools/battle-system/assets/projectile-shaders/vertex-streams.json";

    /// <summary>Explicit exclusive EditMode request using the existing project convention.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/projectile-shaders.request.json";

    /// <summary>Actual source hashes, compile diagnostics and native asset identities.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/projectile-shaders.result.json";

    /// <summary>The independent shader path; existing shaders and materials are never rewritten.</summary>
    private const string shaderPath = "Assets/Data/Widgets/Battle/SourceBattleProjectileParticle.shader";

    /// <summary>Registers only the idle request-file listener.</summary>
    static MiniwowBattleProjectileShaderSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Verifies or installs the independent shader and compiles every actual original keyword combination.</summary>
    /// <param name="dryRun">Whether to validate inputs without writing native assets.</param>
    /// <param name="samples">Whether to additionally author isolated original review materials and textures.</param>
    /// <returns>Actual program counts, compile diagnostics and optional native material GUIDs.</returns>
    public static string Install(bool dryRun, bool samples)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Shader authoring requires exclusive idle edit mode.");

        var routes = JObject.Parse(File.ReadAllText(routesPath));
        var inputs = JObject.Parse(File.ReadAllText(materialsPath));
        VerifyHash((string)routes["shader"]["source"], (string)routes["shader"]["sha256"]);
        if (samples)
        {
            foreach (var row in inputs["textureImports"])
            {
                foreach (var mip in row["mips"])
                    VerifyHash((string)mip["source"], (string)mip["sha256"]);
            }
        }

        var result = new JObject
        {
            ["dryRun"] = dryRun,
            ["programs"] = routes["programs"].Count(),
            ["existingProgramRoutes"] = inputs["existingProgramRoutes"].Count(),
            ["shaderSourceSha256"] = (string)routes["shader"]["sha256"],
            ["nativeStreamVerification"] = VerifyNativeStreams(),
            ["chapterParticlesInstalled"] = false
        };

        if (dryRun)
            return result.ToString();

        Directory.CreateDirectory(Path.GetDirectoryName(shaderPath));
        File.Copy((string)routes["shader"]["source"], shaderPath, true);
        AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceSynchronousImport);
        result["compilation"] = CompileInstalled(routes);
        result["shaderGuid"] = AssetDatabase.AssetPathToGUID(shaderPath);
        if (samples)
        {
            ImportTextures(inputs);
            var materials = new JArray();
            foreach (var row in inputs["representatives"])
            {
                string path = (string)row["destination"];
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = new Material(LoadShader());
                    AssetDatabase.CreateAsset(material, path);
                }
                ApplyOriginalFields(material, row["raw"], row["textures"]);
                Route(material, row["raw"]);
                material.name = "SourceProgram" + row["program"];
                EditorUtility.SetDirty(material);
                materials.Add(new JObject
                {
                    ["program"] = (int)row["program"],
                    ["path"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["originalMaterialSha256"] = (string)row["rawSha256"]
                });
            }
            AssetDatabase.SaveAssets();
            result["reviewMaterials"] = materials;
        }

        return result.ToString();
    }

    /// <summary>Selects an exact source program for a caller-owned material, rejecting unknown combinations.</summary>
    /// <param name="material">New native material owned by the explicit content author.</param>
    /// <param name="original">Original raw material with its complete native keyword set.</param>
    /// <returns>The exact original compiled program index selected.</returns>
    public static int Route(Material material, JToken original)
    {
        var routes = JObject.Parse(File.ReadAllText(routesPath));
        var sourceKeywords = original["m_ValidKeywords"].Values<string>().OrderBy(value => value).ToArray();
        var row = routes["programs"].SingleOrDefault(candidate => candidate["sourceKeywords"].Values<string>()
            .OrderBy(value => value).SequenceEqual(sourceKeywords));
        if (row != null)
        {
            material.shader = LoadShader();
            material.shaderKeywords = sourceKeywords.Contains("UISTENCILCUT")
                ? new[] { (string)row["keyword"], "UISTENCILCUT" } : new[] { (string)row["keyword"] };

            return (int)row["program"];
        }
        var inputs = JObject.Parse(File.ReadAllText(materialsPath));
        var existing = inputs["existingProgramRoutes"].SingleOrDefault(candidate => candidate["keywords"]
            .Values<string>().OrderBy(value => value).SequenceEqual(sourceKeywords));
        if (existing == null)
            throw new InvalidDataException("Unreviewed original UberParticleShader keywords: "
                + string.Join(",", sourceKeywords));

        var shader = Shader.Find((string)existing["shader"]);
        if (!shader)
            throw new InvalidDataException("Required existing exact source shader is absent: " + existing["shader"]);

        material.shader = shader;
        material.shaderKeywords = sourceKeywords;

        return (int)existing["program"];
    }

    /// <summary>Restores the original named stream order after the existing native particle-module author.</summary>
    /// <param name="root">Original particle hierarchy owned by its explicit future content author.</param>
    /// <param name="particle">Exact original full particle key.</param>
    public static void ApplyOriginalStreams(GameObject root, string particle)
    {
        var source = JObject.Parse(File.ReadAllText(streamsPath));
        var row = source["roots"].Single(item => (string)item["particle"] == particle);
        foreach (var record in row["renderers"])
        {
            string path = (string)record["path"];
            var node = path.Length == 0 ? root.transform : root.transform.Find(path);
            var renderer = node ? node.GetComponent<ParticleSystemRenderer>() : null;
            if (!renderer)
                throw new InvalidDataException("Original particle renderer is absent: " + particle + ":" + path);

            if ((bool)record["useCustom"])
            {
                var streams = NamedStreams(record["sourceNames"]);
                renderer.SetActiveVertexStreams(streams);
                var actual = new List<ParticleSystemVertexStream>();
                renderer.GetActiveVertexStreams(actual);
                if (!actual.SequenceEqual(streams))
                    throw new InvalidDataException("Native particle vertex streams differ: " + particle + ":" + path);
            }
            if ((bool)record["useCustomTrails"])
                renderer.SetActiveTrailVertexStreams(NamedStreams(record["sourceTrailNames"]));

            // The existing CreateEffect copies the complete native CustomDataModule, including its source curves.
            var data = record["customData"];
            var custom = renderer.GetComponent<ParticleSystem>().customData;
            if (custom.enabled != (bool)data["enabled"])
                throw new InvalidDataException("Original native custom-data module was not restored: " + particle);

            if (custom.enabled && (custom.GetMode(ParticleSystemCustomData.Custom1)
                != ParticleSystemCustomDataMode.Vector
                || custom.GetVectorComponentCount(ParticleSystemCustomData.Custom1)
                != (int)data["vectorComponentCount0"]))
                throw new InvalidDataException("Original custom-data vector mode differs: " + particle + ":" + path);
        }
    }

    /// <summary>Resolves reviewed stream names through the target enum rather than casting source integers.</summary>
    /// <param name="names">Explicit original Unity 2022.3 stream names in native packing order.</param>
    /// <returns>Actual target enum values with identical semantic names.</returns>
    private static List<ParticleSystemVertexStream> NamedStreams(JToken names)
    {
        return names.Values<string>().Select(name => (ParticleSystemVertexStream)Enum.Parse(
            typeof(ParticleSystemVertexStream), name, false)).ToList();
    }

    /// <summary>Uses native particle mesh baking to verify actual custom-data TEXCOORD packing for every source order.</summary>
    /// <returns>The native stream configurations and verified scalar channels.</returns>
    private static JArray VerifyNativeStreams()
    {
        var source = JObject.Parse(File.ReadAllText(streamsPath));
        var scene = EditorSceneManager.NewPreviewScene();
        var results = new JArray();
        try
        {
            var cameraNode = new GameObject("SourceStreamCamera");
            SceneManager.MoveGameObjectToScene(cameraNode, scene);
            var camera = cameraNode.AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = new Vector3(0, 0, -10);
            foreach (var row in source["customConfigurations"])
            {
                var node = new GameObject("OriginalParticleStream");
                SceneManager.MoveGameObjectToScene(node, scene);
                var particles = node.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var renderer = node.GetComponent<ParticleSystemRenderer>();
                var streams = NamedStreams(row["names"]);
                renderer.SetActiveVertexStreams(streams);

                var main = particles.main;
                main.playOnAwake = false;
                main.maxParticles = 1;
                main.startLifetime = 10;
                main.startSpeed = 0;
                main.startSize = 1;
                var emission = particles.emission;
                emission.enabled = false;
                var shape = particles.shape;
                shape.enabled = false;
                var dataModule = particles.customData;
                dataModule.enabled = true;
                dataModule.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
                dataModule.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 4);
                dataModule.SetVector(ParticleSystemCustomData.Custom1, 0, .11f);
                dataModule.SetVector(ParticleSystemCustomData.Custom1, 1, .22f);
                dataModule.SetVector(ParticleSystemCustomData.Custom1, 2, .33f);
                dataModule.SetVector(ParticleSystemCustomData.Custom1, 3, .44f);
                particles.Simulate(0, false, true, false);
                particles.Play(false);

                var emit = new ParticleSystem.EmitParams
                {
                    position = Vector3.zero,
                    velocity = Vector3.zero,
                    startSize = 1,
                    startLifetime = 10,
                    startColor = Color.white,
                    applyShapeToPosition = false
                };

                particles.Emit(emit, 1);
                particles.Simulate(.01f, false, false, false);
                particles.Pause(false);
                var living = new ParticleSystem.Particle[1];
                int livingCount = particles.GetParticles(living);
                if (livingCount != 1 || particles.particleCount != 1 || living[0].remainingLifetime <= 0
                    || living[0].startLifetime != 10 || living[0].remainingLifetime > living[0].startLifetime)
                    throw new InvalidDataException("Native stream fixture has no single living emitted particle: "
                        + livingCount + ":" + particles.particleCount + ":" + string.Join(",", streams));

                var expected = new Vector4(.11f, .22f, .33f, .44f);
                particles.SetCustomParticleData(new List<Vector4> { expected }, ParticleSystemCustomData.Custom1);
                var custom = new List<Vector4>();
                int customCount = particles.GetCustomParticleData(custom, ParticleSystemCustomData.Custom1);
                if (customCount != 1 || custom.Count != 1 || Vector4.Distance(custom[0], expected) > .0001f)
                    throw new InvalidDataException("Native emitted particle custom-data round-trip differs.");
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh, camera, false);
                    var first = new List<Vector4>();
                    var second = new List<Vector4>();
                    mesh.GetUVs(0, first);
                    mesh.GetUVs(1, second);
                    if (first.Count == 0)
                        throw new InvalidDataException("Native particle stream test produced no baked vertices.");

                    bool vectorFour = streams.Contains(ParticleSystemVertexStream.Custom1XYZW);
                    bool vectorTwo = streams.Contains(ParticleSystemVertexStream.Custom1XY);
                    if ((vectorFour || vectorTwo) && first.Any(uv => Mathf.Abs(uv.z - .11f) > .0001f
                        || Mathf.Abs(uv.w - .22f) > .0001f))
                        throw new InvalidDataException("Custom1.xy does not map to original TEXCOORD0.zw.");

                    if (vectorFour && (second.Count != first.Count || second.Any(uv => Mathf.Abs(uv.x - .33f) > .0001f
                        || Mathf.Abs(uv.y - .44f) > .0001f)))
                        throw new InvalidDataException("Custom1.zw does not map to original TEXCOORD1.xy.");

                    results.Add(new JObject
                    {
                        ["names"] = new JArray(streams.Select(stream => stream.ToString())),
                        ["vertices"] = mesh.vertexCount,
                        ["particleCount"] = livingCount,
                        ["startLifetime"] = living[0].startLifetime,
                        ["remainingLifetime"] = living[0].remainingLifetime,
                        ["customDataCount"] = customCount,
                        ["custom1ToTexcoord0zw"] = vectorFour || vectorTwo,
                        ["custom1ToTexcoord1xy"] = vectorFour
                    });
                }
                finally
                {
                    Object.DestroyImmediate(mesh);
                    Object.DestroyImmediate(node);
                }
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        return results;
    }

    /// <summary>Captures actual native particle mesh layouts without accepting or changing the plan assertions.</summary>
    /// <returns>Four original stream orders, particle/custom values and every baked UV channel.</returns>
    private static JObject DiagnoseNativeStreams()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(streamsPath));
        var scene = EditorSceneManager.NewPreviewScene();
        var results = new JArray();
        try
        {
            var cameraNode = new GameObject("SourceStreamDiagnosticCamera");
            SceneManager.MoveGameObjectToScene(cameraNode, scene);
            var camera = cameraNode.AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = new Vector3(0, 0, -10);
            foreach (var row in source["customConfigurations"])
            {
                var record = new JObject { ["sourceNames"] = row["names"].DeepClone() };
                results.Add(record);
                var node = new GameObject("OriginalParticleStreamDiagnostic");
                SceneManager.MoveGameObjectToScene(node, scene);
                Material material = null;
                try
                {
                    var particles = node.AddComponent<ParticleSystem>();
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var renderer = node.GetComponent<ParticleSystemRenderer>();
                    var streams = NamedStreams(row["names"]);
                    renderer.SetActiveVertexStreams(streams);
                    var main = particles.main;
                    main.playOnAwake = false;
                    main.maxParticles = 1;
                    main.startLifetime = 10;
                    main.startSpeed = 0;
                    main.startSize = 1;
                    var emission = particles.emission;
                    emission.enabled = false;
                    var shape = particles.shape;
                    shape.enabled = false;
                    particles.Simulate(0, false, true, false);
                    particles.Play(false);

                    var emit = new ParticleSystem.EmitParams
                    {
                        position = Vector3.zero,
                        velocity = Vector3.zero,
                        startSize = 1,
                        startLifetime = 10,
                        startColor = Color.white,
                        applyShapeToPosition = false
                    };

                    particles.Emit(emit, 1);
                    particles.Simulate(.01f, false, false, false);
                    particles.Pause(false);
                    var expected = new Vector4(.11f, .22f, .33f, .44f);
                    particles.SetCustomParticleData(new List<Vector4> { expected }, ParticleSystemCustomData.Custom1);
                    var active = new List<ParticleSystemVertexStream>();
                    renderer.GetActiveVertexStreams(active);
                    record["activeStreams"] = new JArray(active.Select(stream => new JObject
                    {
                        ["name"] = stream.ToString(),
                        ["value"] = (int)stream
                    }));
                    record["camera"] = JObject.Parse(EditorJsonUtility.ToJson(camera));
                    record["expectedCustom1"] = new JArray(expected.x, expected.y, expected.z, expected.w);
                    record["particleSystemState"] = JObject.Parse(EditorJsonUtility.ToJson(particles));
                    record["rendererState"] = JObject.Parse(EditorJsonUtility.ToJson(renderer));
                    record["nativeParticles"] = CaptureNativeParticles(particles);
                    var bakes = new JArray();
                    record["bakes"] = bakes;
                    bakes.Add(CaptureNativeMesh(renderer, camera, "original-null-material-bool-false", false));
                    bakes.Add(CaptureNativeMesh(renderer, camera, "original-null-material-options-default", true));
                    var shader = Shader.Find("Miniwow/SourceBattleParticle");
                    if (shader)
                    {
                        material = new Material(shader);
                        material.shaderKeywords = new[] { "MAINUVCUSTOM", "POWERCUSTOM", "_MASKCOUNT_NONE",
                            "_RIMLIGHT_NONE" };
                        renderer.sharedMaterial = material;
                        record["comparisonMaterial"] = new JObject
                        {
                            ["shader"] = shader.name,
                            ["keywords"] = new JArray(material.shaderKeywords)
                        };
                        bakes.Add(CaptureNativeMesh(renderer, camera, "existing-source-port-material", false));
                    }
                    else
                        record["comparisonMaterialMissing"] = true;

                    var custom = particles.customData;
                    custom.enabled = true;
                    custom.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
                    custom.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 4);
                    custom.SetVector(ParticleSystemCustomData.Custom1, 0, expected.x);
                    custom.SetVector(ParticleSystemCustomData.Custom1, 1, expected.y);
                    custom.SetVector(ParticleSystemCustomData.Custom1, 2, expected.z);
                    custom.SetVector(ParticleSystemCustomData.Custom1, 3, expected.w);
                    particles.Simulate(.01f, false, false, false);
                    particles.Pause(false);
                    record["nativeVectorModuleParticles"] = CaptureNativeParticles(particles);
                    record["nativeVectorModuleState"] = JObject.Parse(EditorJsonUtility.ToJson(particles));
                    bakes.Add(CaptureNativeMesh(renderer, camera, "native-vector-module-constant-four", false));
                }
                catch (Exception exception)
                {
                    record["diagnosticException"] = exception.ToString();
                }
                finally
                {
                    if (material)
                        Object.DestroyImmediate(material);

                    Object.DestroyImmediate(node);
                }
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        return new JObject
        {
            ["measurementOnly"] = true,
            ["packingAccepted"] = false,
            ["originalPlanAssertionsUnchanged"] = true,
            ["unityVersion"] = Application.unityVersion,
            ["graphicsDevice"] = SystemInfo.graphicsDeviceType.ToString(),
            ["configurations"] = results
        };
    }

    /// <summary>Reads actual live particle state and both custom-data channels without assuming a mesh layout.</summary>
    /// <param name="particles">Isolated native diagnostic particle system.</param>
    /// <returns>Native live counts, lifetimes, positions and custom vectors.</returns>
    private static JObject CaptureNativeParticles(ParticleSystem particles)
    {
        var living = new ParticleSystem.Particle[Mathf.Max(1, particles.particleCount)];
        int count = particles.GetParticles(living);
        var first = new List<Vector4>();
        int firstCount = particles.GetCustomParticleData(first, ParticleSystemCustomData.Custom1);
        var second = new List<Vector4>();
        int secondCount = particles.GetCustomParticleData(second, ParticleSystemCustomData.Custom2);

        return new JObject
        {
            ["particleCount"] = particles.particleCount,
            ["getParticlesCount"] = count,
            ["isPlaying"] = particles.isPlaying,
            ["isPaused"] = particles.isPaused,
            ["isStopped"] = particles.isStopped,
            ["particles"] = new JArray(living.Take(count).Select(particle => new JObject
            {
                ["startLifetime"] = particle.startLifetime,
                ["remainingLifetime"] = particle.remainingLifetime,
                ["position"] = new JArray(particle.position.x, particle.position.y, particle.position.z),
                ["size"] = particle.startSize
            })),
            ["custom1Count"] = firstCount,
            ["custom1"] = new JArray(first.Select(value => new JArray(value.x, value.y, value.z, value.w))),
            ["custom2Count"] = secondCount,
            ["custom2"] = new JArray(second.Select(value => new JArray(value.x, value.y, value.z, value.w)))
        };
    }

    /// <summary>Captures native BakeMesh output and all eight UV channels, preserving failures as diagnostic evidence.</summary>
    /// <param name="renderer">Isolated native particle renderer.</param>
    /// <param name="camera">Explicit preview camera used by the original plan.</param>
    /// <param name="scenario">Exact API and input variant being measured.</param>
    /// <param name="options">Whether to call the explicit native options overload instead of its bool shim.</param>
    /// <returns>Actual mesh descriptors and UV values or the original exception.</returns>
    private static JObject CaptureNativeMesh(ParticleSystemRenderer renderer, Camera camera, string scenario,
        bool options)
    {
        var result = new JObject { ["scenario"] = scenario };
        var mesh = new Mesh();
        try
        {
            if (options)
                renderer.BakeMesh(mesh, camera, ParticleSystemBakeMeshOptions.Default);
            else
                renderer.BakeMesh(mesh, camera, false);

            result["vertexCount"] = mesh.vertexCount;
            result["rendererState"] = JObject.Parse(EditorJsonUtility.ToJson(renderer));
            result["nativeParticles"] = CaptureNativeParticles(renderer.GetComponent<ParticleSystem>());
            result["attributes"] = new JArray(mesh.GetVertexAttributes().Select(attribute => new JObject
            {
                ["attribute"] = attribute.attribute.ToString(),
                ["format"] = attribute.format.ToString(),
                ["dimension"] = attribute.dimension,
                ["stream"] = attribute.stream
            }));
            var channels = new JArray();
            for (int channel = 0; channel < 8; channel++)
            {
                var values = new List<Vector4>();
                mesh.GetUVs(channel, values);
                channels.Add(new JObject
                {
                    ["channel"] = channel,
                    ["count"] = values.Count,
                    ["values"] = new JArray(values.Select(value => new JArray(value.x, value.y, value.z, value.w)))
                });
            }
            result["uvChannels"] = channels;
            result["vertices"] = new JArray(mesh.vertices.Select(value => new JArray(value.x, value.y, value.z)));
            result["normals"] = new JArray(mesh.normals.Select(value => new JArray(value.x, value.y, value.z)));
            result["colors"] = new JArray(mesh.colors32.Select(value =>
                new JArray(value.r, value.g, value.b, value.a)));
            result["indices"] = new JArray(mesh.triangles);
        }
        catch (Exception exception)
        {
            result["diagnosticException"] = exception.ToString();
        }
        finally
        {
            Object.DestroyImmediate(mesh);
        }

        return result;
    }

    /// <summary>Reads actual live ParticleSystem GPU attributes through a preview camera, without an explicit Mesh.</summary>
    /// <returns>Four real renderer results with raw RT pixels and strict original channel assertions.</returns>
    private static JArray VerifyParticleGpuStreams()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(streamsPath));
        var scene = EditorSceneManager.NewPreviewScene();
        var results = new JArray();
        var previous = RenderTexture.active;
        var target = new RenderTexture(64, 64, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        var readback = new Texture2D(64, 64, TextureFormat.RGBAFloat, false, true);
        Camera camera = null;
        target.Create();
        try
        {
            var cameraNode = new GameObject("NativeParticleStreamGpuCamera");
            SceneManager.MoveGameObjectToScene(cameraNode, scene);
            camera = cameraNode.AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.orthographic = true;
            camera.orthographicSize = 1;
            camera.aspect = 1;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 100;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.91f, .83f, .77f, .69f);
            camera.allowMSAA = false;
            camera.allowHDR = true;
            camera.cullingMask = 1 << 31;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.targetTexture = target;
            string output = "Library/GameCLI/BattleSystem/particle-stream-gpu";
            Directory.CreateDirectory(output);
            int configuration = 0;
            foreach (var row in source["customConfigurations"])
            {
                var node = new GameObject("NativeParticleStreamGpu");
                SceneManager.MoveGameObjectToScene(node, scene);
                node.layer = 31;
                Shader shader = null;
                Material material = null;
                try
                {
                    var particles = node.AddComponent<ParticleSystem>();
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var renderer = node.GetComponent<ParticleSystemRenderer>();
                    var streams = NamedStreams(row["names"]);
                    renderer.SetActiveVertexStreams(streams);
                    bool four = streams.Contains(ParticleSystemVertexStream.Custom1XYZW);
                    bool two = streams.Contains(ParticleSystemVertexStream.Custom1XY);
                    string input = four || two ? "float4 u:TEXCOORD0;" : "float2 u:TEXCOORD0;";
                    string second = four ? "float2 d:TEXCOORD1;" : string.Empty;
                    string value = four ? "float4(a.u.zw,a.d)" : two ? "float4(a.u.zw,0,0)"
                        : "float4(a.u.xy,0,1)";
                    string shaderSource = "Shader \"Miniwow/NativeParticleGpuStreams\"{SubShader{Pass{"
                        + "Cull Off ZWrite Off ZTest Always\nCGPROGRAM\n#pragma target 3.0\n"
                        + "#pragma vertex V\n#pragma fragment F\n#include \"UnityCG.cginc\"\n"
                        + "struct A{float4 p:POSITION;" + input + second + "};"
                        + "struct B{float4 p:SV_POSITION;float4 v:TEXCOORD0;};"
                        + "B V(A a){B b;b.p=UnityObjectToClipPos(a.p);b.v=" + value + ";return b;}"
                        + "float4 F(B b):SV_Target{return b.v;}\nENDCG\n}}}";

                    shader = ShaderUtil.CreateShaderAsset(shaderSource, true);
                    material = new Material(shader);
                    renderer.sharedMaterial = material;
                    ShaderUtil.CompilePass(material, 0, true);
                    if (ShaderUtil.ShaderHasError(shader))
                        throw new InvalidDataException("Actual ParticleSystem GPU witness Shader failed to compile.");

                    var main = particles.main;
                    main.playOnAwake = false;
                    main.maxParticles = 1;
                    main.startLifetime = 10;
                    main.startSpeed = 0;
                    main.startSize = 1;
                    var emission = particles.emission;
                    emission.enabled = false;
                    var shape = particles.shape;
                    shape.enabled = false;
                    var data = particles.customData;
                    data.enabled = true;
                    data.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
                    data.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 4);
                    data.SetVector(ParticleSystemCustomData.Custom1, 0, .11f);
                    data.SetVector(ParticleSystemCustomData.Custom1, 1, .22f);
                    data.SetVector(ParticleSystemCustomData.Custom1, 2, .33f);
                    data.SetVector(ParticleSystemCustomData.Custom1, 3, .44f);
                    particles.Simulate(0, false, true, false);
                    particles.Play(false);

                    var emit = new ParticleSystem.EmitParams
                    {
                        position = Vector3.zero,
                        velocity = Vector3.zero,
                        startSize = 1,
                        startLifetime = 10,
                        startColor = Color.white,
                        applyShapeToPosition = false
                    };

                    particles.Emit(emit, 1);
                    particles.Simulate(.01f, false, false, false);
                    particles.Pause(false);
                    if (particles.particleCount != 1)
                        throw new InvalidDataException("Actual ParticleSystem GPU witness has no single live "
                            + "particle.");

                    camera.Render();
                    RenderTexture.active = target;
                    readback.ReadPixels(new Rect(0, 0, 64, 64), 0, 0, false);
                    readback.Apply(false, false);
                    var pixels = readback.GetPixels();
                    var background = pixels[0];
                    var drawn = pixels.Where(pixel => Vector4.Distance(pixel, background) > .01f).ToArray();
                    if (drawn.Length < 64)
                        throw new InvalidDataException("Actual ParticleSystem GPU witness produced insufficient "
                            + "pixels.");

                    var expected = four ? new Vector4(.11f, .22f, .33f, .44f)
                        : new Vector4(.11f, .22f, 0, 0);
                    if ((four || two) && drawn.Any(pixel => Vector4.Distance(pixel, expected) > .0002f))
                        throw new InvalidDataException("Actual ParticleSystem GPU custom channels differ: "
                            + string.Join(",", streams));

                    if (!four && !two && (drawn.Any(pixel => pixel.r < 0 || pixel.r > 1 || pixel.g < 0
                        || pixel.g > 1 || Mathf.Abs(pixel.a - 1) > .0001f)
                        || drawn.Max(pixel => pixel.r) - drawn.Min(pixel => pixel.r) < .5f
                        || drawn.Max(pixel => pixel.g) - drawn.Min(pixel => pixel.g) < .5f))
                        throw new InvalidDataException("Actual ParticleSystem ordinary UV gradient is invalid.");

                    string prefix = output + "/configuration-" + configuration;
                    var values = new float[pixels.Length * 4];
                    for (int index = 0; index < pixels.Length; index++)
                    {
                        values[index * 4] = pixels[index].r;
                        values[index * 4 + 1] = pixels[index].g;
                        values[index * 4 + 2] = pixels[index].b;
                        values[index * 4 + 3] = pixels[index].a;
                    }
                    var bytes = new byte[values.Length * sizeof(float)];
                    Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
                    File.WriteAllBytes(prefix + ".rgba32f", bytes);
                    var preview = new Texture2D(64, 64, TextureFormat.RGBA32, false, true);
                    try
                    {
                        preview.SetPixels(pixels);
                        preview.Apply(false, false);
                        File.WriteAllBytes(prefix + ".png", preview.EncodeToPNG());
                    }
                    finally
                    {
                        Object.DestroyImmediate(preview);
                    }
                    results.Add(new JObject
                    {
                        ["sourceNames"] = row["names"].DeepClone(),
                        ["actualParticleRenderer"] = true,
                        ["explicitMeshUsed"] = false,
                        ["bakeMeshUsed"] = false,
                        ["nativeParticles"] = CaptureNativeParticles(particles),
                        ["rendererState"] = JObject.Parse(EditorJsonUtility.ToJson(renderer)),
                        ["particleSystemState"] = JObject.Parse(EditorJsonUtility.ToJson(particles)),
                        ["renderedPixels"] = drawn.Length,
                        ["center"] = new JArray(pixels[2080].r, pixels[2080].g, pixels[2080].b, pixels[2080].a),
                        ["customChannelsVerified"] = four || two,
                        ["ordinaryUvVerified"] = !four && !two,
                        ["rawPixels"] = Path.GetFullPath(prefix + ".rgba32f"),
                        ["rawPixelsSha256"] = HashBytes(bytes)
                    });
                    configuration++;
                }
                finally
                {
                    Object.DestroyImmediate(node);
                    if (material)
                        Object.DestroyImmediate(material);

                    if (shader)
                        Object.DestroyImmediate(shader);
                }
            }
        }
        finally
        {
            RenderTexture.active = previous;
            if (camera)
                camera.targetTexture = null;

            target.Release();
            Object.DestroyImmediate(readback);
            Object.DestroyImmediate(target);
            EditorSceneManager.ClosePreviewScene(scene);
        }

        return results;
    }

    /// <summary>Hashes the exact native GPU readback bytes.</summary>
    /// <param name="bytes">Raw RGBA32F data.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string HashBytes(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
    }

    /// <summary>Compiles all 69 actual source combinations synchronously without creating persistent materials.</summary>
    /// <param name="routes">Reviewed exact original program and keyword mappings.</param>
    /// <returns>All variant identities and actual native shader compiler diagnostics.</returns>
    private static JObject CompileInstalled(JToken routes)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        VerifyHash(shaderPath, (string)routes["shader"]["sha256"]);
        var shader = LoadShader();
        var variants = new JArray();
        var checkedShaders = new HashSet<Shader> { shader };
        bool wasAsync = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            ShaderUtil.ClearShaderMessages(shader);
            foreach (var row in routes["programs"])
            {
                var material = new Material(shader);
                try
                {
                    material.shaderKeywords = row["sourceKeywords"].Values<string>().Contains("UISTENCILCUT")
                        ? new[] { (string)row["keyword"], "UISTENCILCUT" } : new[] { (string)row["keyword"] };
                    ShaderUtil.CompilePass(material, 0, true);
                    variants.Add(new JObject
                    {
                        ["program"] = (int)row["program"],
                        ["shader"] = shader.name,
                        ["keywords"] = new JArray(material.shaderKeywords)
                    });
                }
                finally
                {
                    Object.DestroyImmediate(material);
                }
            }
            var existing = JObject.Parse(File.ReadAllText(materialsPath));
            foreach (var row in existing["existingProgramRoutes"])
            {
                var originalShader = Shader.Find((string)row["shader"]);
                if (!originalShader)
                    throw new InvalidDataException("Required existing source shader is absent: " + row["shader"]);

                if (checkedShaders.Add(originalShader))
                    ShaderUtil.ClearShaderMessages(originalShader);

                var material = new Material(originalShader);
                try
                {
                    material.shaderKeywords = row["keywords"].Values<string>().ToArray();
                    ShaderUtil.CompilePass(material, 0, true);
                    variants.Add(new JObject
                    {
                        ["program"] = (int)row["program"],
                        ["shader"] = originalShader.name,
                        ["keywords"] = new JArray(material.shaderKeywords)
                    });
                }
                finally
                {
                    Object.DestroyImmediate(material);
                }
            }
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = wasAsync;
        }
        var messages = new JArray(checkedShaders.SelectMany(current => ShaderUtil.GetShaderMessages(current)
            .Select(message => new JObject
        {
            ["shader"] = current.name,
            ["severity"] = message.severity.ToString(),
            ["message"] = message.message,
            ["file"] = message.file,
            ["line"] = message.line,
            ["platform"] = message.platform.ToString()
        })));
        if (checkedShaders.Any(ShaderUtil.ShaderHasError))
            throw new InvalidDataException("Exact original shader program compilation failed: " + messages);

        return new JObject { ["variants"] = variants, ["messages"] = messages };
    }

    /// <summary>Imports only isolated shader-review source textures, preserving existing product assets.</summary>
    /// <param name="inputs">Frozen original texture identities and PNG hashes.</param>
    private static void ImportTextures(JToken inputs)
    {
        Directory.CreateDirectory("Assets/Data/Widgets/Battle/ShaderSamples/Textures");
        AssetDatabase.Refresh();
        foreach (var row in inputs["textureImports"])
        {
            string path = (string)row["destination"];
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool create = !texture;
            if (create)
            {
                texture = new Texture2D((int)row["width"], (int)row["height"], TextureFormat.RGBA32,
                    (int)row["sourceMipCount"], (int)row["sourceColorSpace"] == 0);
                texture.name = (string)row["originalName"];
            }
            if (texture.width != (int)row["width"] || texture.height != (int)row["height"]
                || texture.mipmapCount != (int)row["sourceMipCount"] || !texture.isReadable)
                throw new InvalidDataException("Original shader review texture shape/readability differs: " + path);

            foreach (var mip in row["mips"])
            {
                VerifyHash((string)mip["source"], (string)mip["sha256"]);
                var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    if (!ImageConversion.LoadImage(decoded, File.ReadAllBytes((string)mip["source"]), false)
                        || decoded.width != (int)mip["width"] || decoded.height != (int)mip["height"])
                        throw new InvalidDataException("Original decoded mip shape differs: " + mip["source"]);

                    texture.SetPixels32(decoded.GetPixels32(), (int)mip["level"]);
                }
                finally
                {
                    Object.DestroyImmediate(decoded);
                }
            }
            var settings = row["sourceSettings"];
            texture.filterMode = (FilterMode)(int)settings["m_FilterMode"];
            texture.anisoLevel = (int)settings["m_Aniso"];
            texture.mipMapBias = (float)settings["m_MipBias"];
            texture.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
            texture.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
            texture.wrapModeW = (TextureWrapMode)(int)settings["m_WrapW"];
            texture.Apply(false, false);
            if (create)
                AssetDatabase.CreateAsset(texture, path);
            else
                EditorUtility.SetDirty(texture);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Applies exact original native material values to a separate review material.</summary>
    /// <param name="material">Caller-owned new material.</param>
    /// <param name="raw">Original material fields and blend/depth/stencil state values.</param>
    /// <param name="textures">Exact source texture properties mapped to isolated imports.</param>
    private static void ApplyOriginalFields(Material material, JToken raw, JToken textures)
    {
        foreach (var pair in raw["m_SavedProperties"]["m_Floats"])
        {
            string name = (string)pair[0];
            if (material.HasProperty(name))
                material.SetFloat(name, (float)pair[1]);
        }
        foreach (var pair in raw["m_SavedProperties"]["m_Colors"])
        {
            string name = (string)pair[0];
            if (material.HasProperty(name))
                material.SetColor(name, pair[1].ToObject<Color>());
        }
        foreach (var pair in raw["m_SavedProperties"]["m_TexEnvs"])
        {
            string name = (string)pair[0];
            if (!material.HasProperty(name))
                continue;

            var property = pair[1];
            material.SetTextureScale(name, property["m_Scale"].ToObject<Vector2>());
            material.SetTextureOffset(name, property["m_Offset"].ToObject<Vector2>());
            string path = (string)textures[name];
            if (!string.IsNullOrEmpty(path))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                if (!texture)
                    throw new InvalidDataException("Exact shader review texture is absent: " + path);

                material.SetTexture(name, texture);
            }
        }
        material.renderQueue = (int)raw["m_CustomRenderQueue"];
        material.enableInstancing = (bool)raw["m_EnableInstancingVariants"];
        material.doubleSidedGI = (bool)raw["m_DoubleSidedGI"];
    }

    /// <summary>Loads only the independent native shader.</summary>
    /// <returns>The imported exact-program shader.</returns>
    private static Shader LoadShader()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (!shader)
            throw new InvalidDataException("The exact original program shader has not been installed.");

        return shader;
    }

    /// <summary>Consumes explicit plan/apply/samples-apply/compile requests while Unity is idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
            File.Delete(requestPath);
        }
        catch (IOException)
        {
            return;
        }
        var result = new JObject();
        try
        {
            string operation = (string)JObject.Parse(request)["operation"];
            result["operation"] = operation;
            if (operation == "stream-gpu")
                result["result"] = VerifyParticleGpuStreams();
            else if (operation == "stream-diagnostics")
                result["result"] = DiagnoseNativeStreams();
            else if (operation == "compile")
                result["result"] = CompileInstalled(JObject.Parse(File.ReadAllText(routesPath)));
            else if (operation == "plan" || operation == "apply" || operation == "samples-apply")
                result["result"] = JObject.Parse(Install(operation == "plan", operation == "samples-apply"));
            else
                throw new InvalidDataException("Unknown original projectile shader operation: " + operation);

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

    /// <summary>Rejects source or installed artifact drift before authoring or compiling.</summary>
    /// <param name="path">Exact source or installed artifact path.</param>
    /// <param name="expected">Frozen SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException("Original projectile shader source hash changed: " + path);
        }
    }
}
