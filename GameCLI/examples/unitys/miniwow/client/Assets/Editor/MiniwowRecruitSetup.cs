using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Authors recovered recruitment actors and formal UGUI bindings through native asset APIs.</summary>
[InitializeOnLoad]
public static class MiniwowRecruitSetup
{
    /// <summary>Explicit edit-time request.</summary>
    private const string request = "Library/OpeningQA/recruit-setup.request";

    /// <summary>Registers the explicit authoring worker.</summary>
    static MiniwowRecruitSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Processes scene or widget authoring only while the editor is idle.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (operation == "scene")
                InstallScene();
            else if (operation == "entrances")
                RestoreEntrances();
            else if (operation == "brother")
                ImportBrotherSkeleton();
            else if (operation == "video")
                ImportVideo();
            else
                BindWidgets();

            AssetDatabase.SaveAssets();
            File.WriteAllText("Library/OpeningQA/recruit-setup-" + operation + ".json", "{\"ok\":true}");
        }
        catch (Exception exception)
        {
            File.WriteAllText("Library/OpeningQA/recruit-setup-" + operation + ".json", exception.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Creates a compatible native imported artifact while preserving the recovered source bytes.</summary>
    private static void ImportVideo()
    {
        var importer = (VideoClipImporter)AssetImporter.GetAtPath("Assets/Data/Widgets/Recruit/heroDrawVideo.mp4");

        importer.ClearTargetSettings("Standalone");
        importer.SaveAndReimport();
    }

    /// <summary>Restores the original recruitment NPC skeleton import scale.</summary>
    /// <returns>The product-owned skeleton with its source-authored scale.</returns>
    private static SkeletonDataAsset ImportBrotherSkeleton()
    {
        var source = JObject.Parse(File.ReadAllText(
            "../extracted-resources/assets/data/spines/npc_brother_2/npc_brother_2_skeletondata.asset.json"));
        var skeleton = MiniwowTownSetup.ImportSkeleton("npc_brother_2");
        skeleton.scale = (float)source["scale"];
        skeleton.Clear();
        EditorUtility.SetDirty(skeleton);

        return skeleton;
    }

    /// <summary>Restores only existing recruitment navigation bindings without rebuilding actors or other pages.</summary>
    private static void RestoreEntrances()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = (string)scenes["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var fields = new SerializedObject(home);
            BindEntrances(nodes, fields.FindProperty("npcSelections"));
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Restores the authored Spine resident independently of the horn interaction building.</summary>
    /// <param name="nodes">Recovered home hierarchy, including inactive residents.</param>
    private static void BindGryphonKeeper(Transform[] nodes)
    {
        var keeper = nodes.Single(node => node.name == "NPC_doghouse").gameObject;
        var source = JObject.Parse(File.ReadAllText(
            "../extracted-resources/assets/data/spines/npc_doghouse/npc_doghouse_skeletondata.asset.json"));
        var data = MiniwowTownSetup.ImportSkeleton("npc_doghouse");
        data.scale = (float)source["scale"];
        data.Clear();
        EditorUtility.SetDirty(data);
        if (data.GetSkeletonData(false).FindAnimation(ActorAnimationNames.idle) == null)
            throw new InvalidDataException("Missing gryphon keeper idle animation.");

        var animation = keeper.GetComponent<SkeletonAnimation>();
        if (!animation)
            animation = SkeletonAnimation.AddToGameObject(keeper, data);

        animation.skeletonDataAsset = data;
        animation.Initialize(true);
        animation.loop = true;
        animation.AnimationName = ActorAnimationNames.idle;
        EditorUtility.SetDirty(animation);

        var opening = nodes.Select(node => node.GetComponent<HomeOpeningScene>()).Single(item => item);
        var fields = new SerializedObject(opening);
        BindKeeperVisibility(fields.FindProperty("villageResidents"), keeper);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Includes the separately mounted keeper when the opening sequence reveals the village.</summary>
    /// <param name="residents">Village visibility targets.</param>
    /// <param name="keeper">Original keeper mount.</param>
    internal static void BindKeeperVisibility(SerializedProperty residents, GameObject keeper)
    {
        for (int index = 0; index < residents.arraySize; index++)
        {
            if (residents.GetArrayElementAtIndex(index).objectReferenceValue == keeper)
                return;
        }

        int target = residents.arraySize++;
        residents.GetArrayElementAtIndex(target).objectReferenceValue = keeper;
    }

    /// <summary>Binds original recruitment entrances by building identity while retaining other residents.</summary>
    /// <param name="nodes">Existing scene hierarchy.</param>
    /// <param name="selections">Shared native navigation binding array.</param>
    /// <returns>The two original entrance mounts used by recruitment presentation.</returns>
    private static Transform[] BindEntrances(Transform[] nodes, SerializedProperty selections)
    {
        BindGryphonKeeper(nodes);
        var entrances = new Transform[2];
        string[] buildings = { "Bro_60021", "Horn_60004" };
        int[] ids = { 60021, 60004 };
        for (int slot = 0; slot < buildings.Length; slot++)
        {
            var building = nodes.Single(node => node.name == buildings[slot]);
            var children = building.GetComponentsInChildren<Transform>(true);
            var entrance = children.Single(node => node.name == "Collider");
            var mount = children.Single(node => node.name == "EntranceBubble");
            var effect = children.Single(node => node.name == "TriggerEffect");
            entrances[slot] = mount;
            int rowIndex = -1;
            for (int item = 0; item < selections.arraySize; item++)
            {
                if (selections.GetArrayElementAtIndex(item).FindPropertyRelative("buildingId").intValue == ids[slot])
                    rowIndex = item;
            }

            if (rowIndex < 0)
                rowIndex = selections.arraySize++;

            var row = selections.GetArrayElementAtIndex(rowIndex);
            row.FindPropertyRelative("buildingId").intValue = ids[slot];
            row.FindPropertyRelative("entryAnchor").objectReferenceValue = mount;
            row.FindPropertyRelative("titleAnchor").objectReferenceValue = mount;
            row.FindPropertyRelative("occupant").objectReferenceValue = building.gameObject;
            row.FindPropertyRelative("entrance").objectReferenceValue = entrance;
            row.FindPropertyRelative("center").vector3Value = Vector3.zero;
            row.FindPropertyRelative("size").vector3Value = Vector3.one * 2f;
            row.FindPropertyRelative("effect").objectReferenceValue = effect.gameObject;
        }

        return entrances;
    }

    /// <summary>Installs actual actors and recovered original navigation destinations.</summary>
    private static void InstallScene()
    {
        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (Enumerable.Range(0, EditorSceneManager.sceneCount).Any(i => EditorSceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save open scene edits before rebuilding recruitment.");

        var scene = EditorSceneManager.OpenScene((string)scenes["data"]["10002"]["Path"]);
        var nodes = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
        var fields = new SerializedObject(home);
        var camera = (Camera)fields.FindProperty("sceneCamera").objectReferenceValue;
        var actors = fields.FindProperty("actors");
        var shapes = BindRecruitActors(home, fields, false, false);
        var presentation = home.GetComponent<HomeRecruitScene>();
        if (!presentation)
            presentation = home.gameObject.AddComponent<HomeRecruitScene>();

        var brother = nodes.Single(node => node.name == "NPC_brother_2");
        var brotherData = ImportBrotherSkeleton();
        var brotherAnimation = brother.GetComponent<SkeletonAnimation>();
        if (!brotherAnimation)
            brotherAnimation = SkeletonAnimation.AddToGameObject(brother.gameObject, brotherData);

        var brotherShape = brother.GetComponent<ActorShape>();
        if (!brotherShape)
            brotherShape = brother.gameObject.AddComponent<ActorShape>();

        ConfigureShape(brotherShape, brotherAnimation, camera, string.Empty);
        ConfigureActor(actors, 8, 60021, brotherShape, brother);
        var entrances = BindEntrances(nodes, fields.FindProperty("npcSelections"));

        var presentationFields = new SerializedObject(presentation);
        presentationFields.FindProperty("sceneCamera").objectReferenceValue = camera;
        SetObjects(presentationFields.FindProperty("entrances"), entrances);
        SetObjects(presentationFields.FindProperty("recruits"), shapes);
        presentationFields.ApplyModifiedPropertiesWithoutUndo();
        fields.FindProperty("recruitment").objectReferenceValue = presentation;
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the recruitment scene.");

        EditorSceneManager.OpenScene((string)scenes["data"]["10001"]["Path"]);
    }

    /// <summary>Validates the entire roster before updating scene bindings without rewriting owned prefabs.</summary>
    /// <param name="home">Authoring root.</param>
    /// <param name="fields">Pending Home scene edits.</param>
    /// <param name="dungeon">Whether to place later actors at their dungeon destinations.</param>
    /// <param name="dryRun">Whether to validate only.</param>
    /// <returns>Recruit shapes in configuration order.</returns>
    internal static ActorShape[] BindRecruitActors(HomeScene home, SerializedObject fields, bool dungeon, bool dryRun)
    {
        var config = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"));
        var rows = ((JObject)config["data"]).Properties().Select(item => item.Value)
            .Where(row => (int)row["ActorID"] != 0).ToArray();
        if (rows.Length == 0 || rows.Select(row => (int)row["ID"]).Distinct().Count() != rows.Length
            || rows.Select(row => (int)row["ActorID"]).Distinct().Count() != rows.Length)
            throw new InvalidDataException("Expected unique recruitment actors and heroes.");

        var camera = (Camera)fields.FindProperty("sceneCamera").objectReferenceValue;
        var actors = fields.FindProperty("actors");
        var shapes = new ActorShape[rows.Length];
        var positions = new Vector3[rows.Length];
        var paths = new string[rows.Length];
        for (int index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            int id = (int)row["ActorID"];
            int hero = (int)row["ID"];
            string name = "RecruitHero" + hero;
            var root = home.transform.Find(name);
            var shape = root ? root.GetComponent<ActorShape>() : null;
            string path = $"Assets/Data/Scenes/Home/Actors/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string current = shape ? new SerializedObject(shape).FindProperty("visualPrefabPath").stringValue : null;
            if (!string.IsNullOrEmpty(current) && (current != path || !prefab))
                throw new InvalidDataException($"Invalid deferred visual for {name}: {current}");

            if (prefab)
            {
                var view = prefab.GetComponent<SkeletonAnimation>();
                if (!view || !view.skeletonDataAsset || root && root.Find("Visual"))
                    throw new InvalidDataException($"Missing or conflicting visual for {name}.");

                paths[index] = path;
            }
            else if (!AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)row["SkeletonPath"]))
                throw new InvalidDataException($"Missing source skeleton for {name}.");

            string point = dungeon && id >= 9 ? "End" : "Start";
            positions[index] = dungeon && id < 9 && root ? root.position
                : new Vector3((float)row[point + "X"], (float)row[point + "Y"], (float)row[point + "Z"]);
            shapes[index] = shape;
        }

        if (dryRun)
            return shapes;

        for (int index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            int hero = (int)row["ID"];
            string name = "RecruitHero" + hero;
            var root = home.transform.Find(name);
            if (!root)
            {
                root = new GameObject(name).transform;
                root.SetParent(home.transform, false);
            }

            root.position = positions[index];
            if (!shapes[index])
                shapes[index] = root.gameObject.AddComponent<ActorShape>();

            SkeletonAnimation animation = null;
            if (paths[index] == null)
            {
                var visual = root.Find("Visual");
                if (!visual)
                {
                    visual = new GameObject("Visual").transform;
                    visual.SetParent(root, false);
                    visual.rotation = Quaternion.Euler(30f, -135f, 0f);
                    visual.localScale = Vector3.one * 1.65f;
                }

                animation = visual.GetComponent<SkeletonAnimation>();
                if (!animation)
                {
                    var data = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)row["SkeletonPath"]);
                    animation = SkeletonAnimation.AddToGameObject(visual.gameObject, data);
                }
            }

            ConfigureShape(shapes[index], animation, camera, ActorAnimationNames.walk, paths[index]);
            ConfigureActor(actors, (int)row["ActorID"], hero, shapes[index], root);
        }

        return shapes;
    }

    /// <summary>Binds either the authored visual or its independent prefab.</summary>
    /// <param name="shape">Actor view.</param>
    /// <param name="animation">Embedded skeleton, if any.</param>
    /// <param name="camera">Scene projection camera.</param>
    /// <param name="walk">Movement clip or empty for a resident.</param>
    /// <param name="path">Independent visual asset for deferred actors.</param>
    private static void ConfigureShape(ActorShape shape, SkeletonAnimation animation, Camera camera,
        string walk, string path = null)
    {
        var fields = new SerializedObject(shape);
        fields.FindProperty("visualPrefabPath").stringValue = path ?? string.Empty;
        fields.FindProperty("animationView").objectReferenceValue = animation;
        fields.FindProperty("sceneCamera").objectReferenceValue = camera;
        fields.FindProperty("walkAnimation").stringValue = walk;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Upserts a logical actor binding without replacing existing actors.</summary>
    /// <param name="actors">Existing collection.</param>
    /// <param name="id">Actor instance identity.</param>
    /// <param name="configId">Original identity.</param>
    /// <param name="shape">Actor presentation.</param>
    /// <param name="origin">Original initial position.</param>
    private static void ConfigureActor(SerializedProperty actors, int id, int configId,
        ActorShape shape, Transform origin)
    {
        int selected = -1;
        for (int index = 0; index < actors.arraySize; index++)
        {
            if (actors.GetArrayElementAtIndex(index).FindPropertyRelative("actorId").intValue == id)
                selected = index;
        }

        if (selected < 0)
            selected = actors.arraySize++;

        var actor = actors.GetArrayElementAtIndex(selected);
        actor.FindPropertyRelative("actorId").intValue = id;
        actor.FindPropertyRelative("configId").intValue = configId;
        actor.FindPropertyRelative("destinationId").intValue = 0;
        actor.FindPropertyRelative("moveSpeed").floatValue = 3.2f;
        actor.FindPropertyRelative("shape").objectReferenceValue = shape;
        SetObjects(actor.FindPropertyRelative("route"), new[] { origin });
    }

    /// <summary>Assigns explicit serialized object arrays.</summary>
    /// <param name="property">Array field.</param>
    /// <param name="values">Native asset or scene references.</param>
    private static void SetObjects(SerializedProperty property, UnityEngine.Object[] values)
    {
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
            property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
    }

    /// <summary>Binds native movie and world projections after formal UGUI and Metadata generation.</summary>
    private static void BindWidgets()
    {
        ImportVideo();
        foreach (var row in JArray.Parse(File.ReadAllText("../tools/recruit/slice-borders.json")))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["path"]);
            var border = row["border"];
            importer.spriteBorder = new Vector4((float)border[0], (float)border[1],
                (float)border[2], (float)border[3]);
            importer.SaveAndReimport();
        }

        foreach (string portrait in Directory.GetFiles("Assets/Data/Widgets/Recruit/Portraits", "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(portrait);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        string path = "Assets/Data/Widgets/Recruit/UIRecruit.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var widget = root.GetComponent<UIRecruit>();
            var movie = root.GetComponent<VideoPlayer>();
            if (!movie)
                movie = root.AddComponent<VideoPlayer>();

            movie.playOnAwake = false;
            movie.isLooping = false;
            movie.renderMode = VideoRenderMode.APIOnly;
            movie.audioOutputMode = VideoAudioOutputMode.None;
            movie.timeUpdateMode = VideoTimeUpdateMode.GameTime;
            movie.clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Data/Widgets/Recruit/heroDrawVideo.mp4");
            var screen = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "MovieScreen");
            var image = screen.GetComponent<Image>();
            if (image)
                UnityEngine.Object.DestroyImmediate(image);

            var raw = screen.GetComponent<RawImage>();
            if (!raw)
                raw = screen.gameObject.AddComponent<RawImage>();

            var fields = new SerializedObject(widget);
            fields.FindProperty("movie").objectReferenceValue = movie;
            fields.FindProperty("screen").objectReferenceValue = raw;
            var controls = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            fields.FindProperty("arrow").objectReferenceValue = controls["Arrow"].gameObject;
            fields.FindProperty("skipButton").objectReferenceValue = controls["CloseClick"].gameObject;
            fields.FindProperty("portrait").objectReferenceValue = controls["Portrait"];
            fields.FindProperty("characterInterval").floatValue = 0.05f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            ConfigureGraphics(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        path = "Assets/Data/Widgets/Home/UIHomeRecruitEntry.prefab";
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            string[] names = { "BrotherClick", "HornClick", "FirstClick", "SecondClick" };
            int[] ids = { 60106, 60112, 60113, 60114 };
            var widget = root.GetComponent<UIHomeRecruitEntry>();
            var fields = new SerializedObject(widget);
            var buttons = names.Select(name => root.GetComponentsInChildren<RectTransform>(true)
                .Single(node => node.name == name)).ToArray();
            SetObjects(fields.FindProperty("bubbles"), buttons);
            var steps = fields.FindProperty("steps");
            steps.arraySize = ids.Length;
            for (int index = 0; index < ids.Length; index++)
            {
                steps.GetArrayElementAtIndex(index).intValue = ids[index];
                buttons[index].anchorMin = Vector2.one * 0.5f;
                buttons[index].anchorMax = Vector2.one * 0.5f;
                buttons[index].pivot = new Vector2(0.5f, 0f);
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            ConfigureGraphics(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ConfigureGraphics(root);
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name.StartsWith("LockedStage"))
                    image.color = Color.white;
                if (image.name == "FirstClearBadge")
                    image.color = new Color32(195,167,131,255);
                if (image.name == "DetailDim")
                    image.color = new Color(0, 0, 0, .65f);
                if (image.name == "FirstDrop" || image.name == "SecondDrop" || image.name == "ThirdDrop")
                    image.color = Color.white;
                if (image.name == "MapBackground" || image.name == "AreaLandscape" || image.name == "DispatchBar"
                    || image.name == "MapTaskBacking" || image.name == "RestBoard")
                    image.preserveAspect = false;
            }
            var signature = root.GetComponentsInChildren<Text>(true)
                .Single(text => text.name == "DescriptionSource");
            signature.horizontalOverflow = HorizontalWrapMode.Overflow;
            var firstClear = root.GetComponentsInChildren<Text>(true)
                .Single(text => text.name == "FirstClearCaption");
            firstClear.verticalOverflow = VerticalWrapMode.Overflow;
            BindGuide(root, "StageClick", "Level/ExploreMapPage/BossLayer/101001/Button");
            BindGuide(root, "SelectClick", "Level/BossListPage/List/0");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Leaves raycasts only on actual controls and modal surfaces.</summary>
    /// <param name="root">Authored widget.</param>
    private static void ConfigureGraphics(GameObject root)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            text.font = text.name == "Dialogue"
                ? AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf") : font;
            if (text.name == "Dialogue")
                text.fontSize = 39;

            if (text.name == "Speaker")
                text.fontSize = 48;

            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            if (text.name == "Dialogue" || text.name == "Description" || text.name == "StageName")
            {
                text.color = new Color32(62, 44, 30, 255);
                text.alignment = text.name == "StageName" ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft;
            }
        }

        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = graphic.GetComponent<Button>() || graphic is RawImage
                || graphic.name == "MapBackground" || graphic.name == "Panel";
            if (graphic is Image image)
            {
                if (image.sprite && image.sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }

                image.color = image.sprite || image.GetComponent<Button>()
                    ? Color.white : new Color(1f, 1f, 1f, 0f);
                if (image.GetComponent<Button>() && !image.sprite)
                    image.color = new Color(1f, 1f, 1f, 0f);

                if (image.name == "Portrait")
                    image.color = Color.white;
            }
        }
    }

    /// <summary>Registers existing original guide paths on actual interactive controls.</summary>
    /// <param name="root">Page root.</param>
    /// <param name="name">Authored button name.</param>
    /// <param name="key">Original configured guide target.</param>
    private static void BindGuide(GameObject root, string name, string key)
    {
        var button = root.GetComponentsInChildren<Button>(true).Single(item => item.name == name);
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject :
            (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        var rect = (RectTransform)finger.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var fields = new SerializedObject(target);
        fields.FindProperty("targetKey").stringValue = key;
        fields.FindProperty("finger").objectReferenceValue = finger;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
