using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Extracts explicitly selected recruitment visuals through native Unity asset operations.</summary>
public static class DeferredActorVisualSetup
{
    /// <summary>Existing authored Home scene.</summary>
    private const string scenePath = "Assets/Scenes/Home.unity";

    /// <summary>Snapshots or extracts the existing pilot while preserving logical authoring.</summary>
    /// <param name="dryRun">Whether to inspect without writing any asset.</param>
    /// <returns>Asset and dependency evidence.</returns>
    public static string Apply(bool dryRun)
    {
        return ApplyBatch(new[] { 139 }, dryRun);
    }

    /// <summary>Extracts all configured recruitment visuals, retaining completed extractions.</summary>
    /// <param name="dryRun">Whether to inspect without writing any asset.</param>
    /// <returns>Native extraction and scene dependency evidence.</returns>
    public static string ApplyAll(bool dryRun)
    {
        var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"));
        int[] ids = ((JObject)rows["data"]).Properties().Select(row => row.Value)
            .Where(row => (int)row["ActorID"] != 0).Select(row => (int)row["ID"]).ToArray();

        return ApplyBatch(ids, dryRun);
    }

    /// <summary>Extracts a reviewed batch while preserving actor roots and logical bindings.</summary>
    /// <param name="heroIds">Explicit product hero identities selected for this migration.</param>
    /// <param name="dryRun">Whether to inspect without changing any asset.</param>
    /// <returns>Per-hero provenance and actual scene dependency changes.</returns>
    public static string ApplyBatch(int[] heroIds, bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Extract the visual only in Edit Mode.");

        string project = Path.GetDirectoryName(Application.dataPath);
        string identity = File.ReadAllText(Path.Combine(project, "ProjectSettings/GameCLIProject.json"));
        if (!identity.Contains("p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3")
            || !identity.Contains("83c29c9f-21c1-4597-9691-6707ca146fa7"))
            throw new InvalidOperationException("The explicit Miniwow project identity does not match.");

        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Preserve unsaved Home scene edits before extraction.");

            string[] before = AssetDatabase.GetDependencies(scenePath, true);
            var shapes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ActorShape>(true))
                .ToDictionary(shape => shape.name);
            var pending = new List<(int id, ActorShape shape, SkeletonAnimation animation,
                string path, string skeleton)>();
            var records = new List<object>();
            if (heroIds.Length == 0 || heroIds.Distinct().Count() != heroIds.Length)
                throw new InvalidOperationException("Select a nonempty set of unique hero identities.");

            foreach (int heroId in heroIds)
            {
                var shape = shapes["RecruitHero" + heroId];
                var fields = new SerializedObject(shape);
                string prefabPath = $"Assets/Data/Scenes/Home/Actors/RecruitHero{heroId}.prefab";
                var animation = fields.FindProperty("animationView").objectReferenceValue as SkeletonAnimation;
                if (!animation)
                {
                    if (fields.FindProperty("visualPrefabPath").stringValue != prefabPath
                        || !AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
                        throw new InvalidOperationException($"Hero {heroId} has an incomplete deferred visual.");

                    records.Add(new { heroId, alreadyApplied = true, prefabPath });

                    continue;
                }

                string skeleton = AssetDatabase.GetAssetPath(animation.skeletonDataAsset);
                var position = animation.transform.localPosition;
                var rotation = animation.transform.localEulerAngles;
                var scale = animation.transform.localScale;
                records.Add(new { heroId, prefabPath, skeleton,
                    position = new[] { position.x, position.y, position.z },
                    rotation = new[] { rotation.x, rotation.y, rotation.z },
                    scale = new[] { scale.x, scale.y, scale.z } });
                pending.Add((heroId, shape, animation, prefabPath, skeleton));
            }

            var home = new SerializedObject(shapes["RecruitHero" + heroIds[0]].GetComponentInParent<HomeScene>());
            var input = new SerializedObject(home.FindProperty("sceneInput").objectReferenceValue);
            var voices = input.FindProperty("heroVoices");
            var voiceActors = new List<(int index, ActorShape shape)>();
            if (Enumerable.Range(0, voices.arraySize).Any(index =>
                !voices.GetArrayElementAtIndex(index).FindPropertyRelative("actor").objectReferenceValue))
            {
                var plan = JObject.Parse(File.ReadAllText("Library/GameCLI/HeroRollout/voices.json"));
                var rows = (JArray)plan["actors"];
                if (rows.Count != voices.arraySize)
                    throw new InvalidOperationException("The original voice profile inventory does not match.");

                var actors = home.FindProperty("actors");
                for (int index = 0; index < rows.Count; index++)
                {
                    var binding = Enumerable.Range(0, actors.arraySize)
                        .Select(slot => actors.GetArrayElementAtIndex(slot))
                        .Single(row => row.FindPropertyRelative("actorId").intValue == (int)rows[index]["actor"]);
                    var clips = voices.GetArrayElementAtIndex(index).FindPropertyRelative("clips");
                    var names = rows[index]["clips"].Values<string>().ToArray();
                    if (clips.arraySize != names.Length || Enumerable.Range(0, names.Length).Any(slot =>
                        clips.GetArrayElementAtIndex(slot).objectReferenceValue.name != names[slot]))
                        throw new InvalidOperationException("The original ordered voice choices do not match.");

                    voiceActors.Add((index, (ActorShape)binding.FindPropertyRelative("shape").objectReferenceValue));
                }
            }

            int bindings = home.FindProperty("actors").arraySize;
            if (dryRun)
                return JsonConvert.SerializeObject(new { dryRun, bindings, actors = records,
                    dependencyCount = before.Length }, Formatting.Indented);

            if (!AssetDatabase.IsValidFolder("Assets/Data/Scenes/Home/Actors"))
                AssetDatabase.CreateFolder("Assets/Data/Scenes/Home", "Actors");

            foreach (int heroId in heroIds)
            {
                var shape = shapes["RecruitHero" + heroId];
                var ghost = shape.GetComponent<HomeGraveyardGhost>();
                if (!ghost)
                    continue;

                var ghostFields = new SerializedObject(ghost);
                ghostFields.FindProperty("actorShape").objectReferenceValue = shape;
                ghostFields.FindProperty("skeleton").objectReferenceValue = null;
                if (ghostFields.ApplyModifiedPropertiesWithoutUndo())
                    EditorSceneManager.MarkSceneDirty(scene);
            }

            foreach (var voice in voiceActors)
            {
                var voiceFields = voices.GetArrayElementAtIndex(voice.index);
                voiceFields.FindPropertyRelative("actor").objectReferenceValue = voice.shape;
            }
            if (input.ApplyModifiedPropertiesWithoutUndo())
                EditorSceneManager.MarkSceneDirty(scene);

            foreach (var item in pending)
            {
                PrefabUtility.SaveAsPrefabAsset(item.animation.gameObject, item.path, out bool succeeded);
                if (!succeeded)
                    throw new InvalidOperationException($"Unity could not save hero {item.id}'s prefab.");

                var importer = AssetImporter.GetAtPath(item.path);
                importer.assetBundleName = "miniwow_home_actor_" + item.id;
                importer.SaveAndReimport();
                if (AssetDatabase.GetDependencies(item.path, true).Contains(scenePath))
                    throw new InvalidOperationException("A visual prefab depends on its owning scene.");

                var fields = new SerializedObject(item.shape);
                fields.FindProperty("visualPrefabPath").stringValue = item.path;
                fields.FindProperty("animationView").objectReferenceValue = null;
                fields.ApplyModifiedPropertiesWithoutUndo();
                UnityEngine.Object.DestroyImmediate(item.animation.gameObject);
            }

            if (pending.Count > 0)
                EditorSceneManager.MarkSceneDirty(scene);
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the migrated Home scene.");

            string[] after = AssetDatabase.GetDependencies(scenePath, true);
            if (pending.Any(item => after.Contains(item.skeleton) || after.Contains(item.path)))
                throw new InvalidOperationException("Home still directly depends on the deferred visual.");

            return JsonConvert.SerializeObject(new { dryRun, actors = records, bindings,
                beforeCount = before.Length, afterCount = after.Length,
                removed = before.Except(after).ToArray(), added = after.Except(before).ToArray()
            }, Formatting.Indented);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Restores selected embedded visuals through native objects for a controlled eager-loading comparison.</summary>
    /// <param name="heroIds">Deferred actor identities whose original behavior is required.</param>
    /// <returns>The restored scene dependency inventory.</returns>
    public static string RestoreBatch(int[] heroIds)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Restore actor authoring only in Edit Mode.");

        string project = Path.GetDirectoryName(Application.dataPath);
        string identity = File.ReadAllText(Path.Combine(project, "ProjectSettings/GameCLIProject.json"));
        if (!identity.Contains("p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3")
            || !identity.Contains("83c29c9f-21c1-4597-9691-6707ca146fa7"))
            throw new InvalidOperationException("The explicit Miniwow project identity does not match.");

        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Preserve unsaved Home scene edits before restoring authoring.");

            var shapes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ActorShape>(true))
                .ToDictionary(shape => shape.name);
            foreach (int id in heroIds)
            {
                var shape = shapes["RecruitHero" + id];
                var fields = new SerializedObject(shape);
                string path = fields.FindProperty("visualPrefabPath").stringValue;
                if (string.IsNullOrEmpty(path))
                    continue;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = UnityEngine.Object.Instantiate(prefab, shape.transform, false);
                if (PrefabUtility.IsPartOfPrefabInstance(instance))
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely,
                        InteractionMode.AutomatedAction);

                instance.name = "Visual";
                fields.FindProperty("animationView").objectReferenceValue = instance.GetComponent<SkeletonAnimation>();
                fields.FindProperty("visualPrefabPath").stringValue = string.Empty;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the eager-loading control.");

            return JsonConvert.SerializeObject(new { heroIds,
                dependencies = AssetDatabase.GetDependencies(scenePath, true) }, Formatting.Indented);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Builds only the pilot's existing transitive bundle closure without changing player settings.</summary>
    /// <returns>The actual build dependency report path.</returns>
    public static string BuildPilotBundles()
    {
        return BuildActorBundles(new[] { 139 }, Path.Combine(Path.GetDirectoryName(Application.dataPath),
            "Library/DeferredActorPilot/bundles"));
    }

    /// <summary>Builds the selected actors' real bundle closure for a project-owned acceptance run.</summary>
    /// <param name="heroIds">Actor prefab owners to include.</param>
    /// <param name="output">Explicit disposable output directory under this project's Library.</param>
    /// <returns>The actual build dependency report path.</returns>
    public static string BuildActorBundles(int[] heroIds, string output)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Build the pilot only in Edit Mode.");

        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        output = Path.GetFullPath(output);
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Build acceptance output must remain under this project's Library.");

        Directory.CreateDirectory(output);
        string[] owners = heroIds.Select(id => "miniwow_home_actor_" + id).ToArray();
        string[] names = owners.Concat(owners.SelectMany(name => AssetDatabase.GetAssetBundleDependencies(name, true)))
            .Distinct().ToArray();
        var inputs = names.Select(name => new AssetBundleBuild {
            assetBundleName = name,
            assetNames = AssetDatabase.GetAssetPathsFromAssetBundle(name)
        }).ToArray();

        var target = EditorUserBuildSettings.activeBuildTarget;
        var manifest = BuildPipeline.BuildAssetBundles(output, inputs,
            BuildAssetBundleOptions.ChunkBasedCompression, target);
        if (!manifest)
            throw new InvalidOperationException("Unity did not produce the pilot bundle manifest.");

        string[] built = manifest.GetAllAssetBundles();
        var report = built.Select(name => new {
            name,
            direct = manifest.GetDirectDependencies(name),
            indirect = manifest.GetAllDependencies(name).Except(manifest.GetDirectDependencies(name)).ToArray(),
            fileBytes = new FileInfo(Path.Combine(output, name)).Length,
            closureBytes = manifest.GetAllDependencies(name).Concat(new[] { name }).Distinct()
                .Sum(dependency => new FileInfo(Path.Combine(output, dependency)).Length),
            cycle = HasBundleCycle(manifest, name, new HashSet<string>())
        }).ToArray();

        if (report.Any(entry => entry.cycle))
            throw new InvalidOperationException("The pilot's built bundle closure contains a cycle.");

        string path = Path.Combine(output, "bundle-dependencies.csv");
        File.WriteAllLines(path, new[] { "bundle,direct,indirect,fileBytes,closureBytes,cycle" }
            .Concat(report.Select(entry => string.Join(",", entry.name, string.Join("|", entry.direct),
                string.Join("|", entry.indirect), entry.fileBytes, entry.closureBytes, entry.cycle))));
        File.WriteAllText(Path.Combine(output, "build.json"), JsonConvert.SerializeObject(new {
            target = target.ToString(), output, inputs, report
        }, Formatting.Indented));

        return path;
    }

    /// <summary>Runs the same extraction for newly authored recruitment actors from the Editor menu.</summary>
    [MenuItem("Tools/Miniwow/Extract Recruit Visuals")]
    private static void ExtractRecruitVisuals()
    {
        Debug.Log(ApplyAll(true));
        Debug.Log(ApplyAll(false));
    }

    /// <summary>Rejects cycles using actual direct dependencies from the produced manifest.</summary>
    /// <param name="manifest">Manifest returned by Unity's build.</param>
    /// <param name="name">Current dependency node.</param>
    /// <param name="chain">Current traversal path.</param>
    /// <returns>Whether a dependency reaches an ancestor.</returns>
    private static bool HasBundleCycle(AssetBundleManifest manifest, string name, HashSet<string> chain)
    {
        if (!chain.Add(name))
            return true;

        foreach (string dependency in manifest.GetDirectDependencies(name))
        {
            if (HasBundleCycle(manifest, dependency, chain))
                return true;
        }

        chain.Remove(name);

        return false;
    }
}
