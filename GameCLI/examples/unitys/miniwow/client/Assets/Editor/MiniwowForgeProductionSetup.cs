using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MiniwowHeroPageSetup;
using static MiniwowHeroEquipmentSetup;

/// <summary>Builds the native source forging, rewards and inventory-arrival stages.</summary>
[InitializeOnLoad]
public static class MiniwowForgeProductionSetup
{
    /// <summary>Actual mounted store widget.</summary>
    private const string page = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Product-owned source art.</summary>
    private const string folder = "Assets/Data/Widgets/Blacksmith/Resources/";

    /// <summary>Verified decoded component and effect evidence.</summary>
    private const string source = "../tools/equipment-system/resources/";

    /// <summary>Installs the same explicit edit-mode handoff as the other native builders.</summary>
    static MiniwowForgeProductionSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Authors the page and runs the formal metadata generator against all affected widgets.</summary>
    /// <param name="dryRun">Whether to discard the temporary hierarchy before saving.</param>
    /// <returns>Actual model count and bound target count.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stopped editor required.");

        var manifest = JObject.Parse(File.ReadAllText(source + "manifest.json"));
        LoadArtwork(manifest);
        var shops = manifest["buildings"].ToArray();
        var models = new SkeletonDataAsset[shops.Length];
        for (int index = 0; index < shops.Length; index++)
        {
            string name = Path.GetFileName((string)shops[index]["NPCUiModel"]).ToLowerInvariant();
            models[index] = Skeleton(name, dryRun);
        }

        var particle = Arrival(dryRun);
        var root = PrefabUtility.LoadPrefabContents(page);
        string prefix;
        try
        {
            var detail = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "DetailPanel");
            var owner = detail.parent;
            var previous = owner.Find("Production");
            if (previous)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);

            var layout = Layer(owner, "Production");
            layout.SetSiblingIndex(detail.GetSiblingIndex());
            var fields = new SerializedObject(root.GetComponent<UIBlacksmith>());
            Progress(layout, fields, shops, models, dryRun);
            Finish(layout, fields);
            var items = Layer(layout, "ProductionItems");
            var cells = fields.FindProperty("resultItems");
            cells.arraySize = 10;
            for (int index = 0; index < 10; index++)
                cells.GetArrayElementAtIndex(index).objectReferenceValue = Cell(items, index);

            var arrival = Box(layout, "StockArrival", 0, 0, 300, 300);
            arrival.anchorMin = arrival.anchorMax = new Vector2(.5f, 0);
            arrival.anchoredPosition = new Vector2(-1, 128) * 1.5f;
            arrival.gameObject.SetActive(false);
            arrival.gameObject.AddComponent<RawImage>().raycastTarget = false;
            var effect = arrival.gameObject.AddComponent<BuildingUpgradeEffect>();
            var binding = new SerializedObject(effect);
            binding.FindProperty("effectPrefab").objectReferenceValue = particle;
            binding.FindProperty("pixelsPerUnit").floatValue = 234;
            binding.FindProperty("stagePosition").vector3Value = new Vector3(18000, 18000, 18000);
            binding.FindProperty("oneShot").boolValue = true;
            binding.ApplyModifiedPropertiesWithoutUndo();
            fields.FindProperty("stockArrival").objectReferenceValue = effect;
            fields.ApplyModifiedPropertiesWithoutUndo();
            prefix = AnimationUtility.CalculateTransformPath(items, root.transform);
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new InvalidOperationException(page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        int fieldsBound = 0;
        if (!dryRun)
        {
            foreach (bool preview in new[] { true, false })
            {
                for (int index = 0; index <= 10; index++)
                {
                    string path = index == 10 ? "UIBlacksmith" : prefix + "/Result" + index;
                    string type = index == 10 ? "Blacksmith" : "ForgeResult";
                    var status = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(page,
                        "UI" + type, "VM" + type, preview, path));
                    if (!(bool)status["ok"])
                        throw new InvalidOperationException(path + " " + status);

                    if (!preview)
                        fieldsBound += (int)status["data"]["boundTargetCount"];
                }
            }

            AssetDatabase.SaveAssets();
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["models"] = models.Length,
            ["fields"] = fieldsBound }.ToString();
    }

    /// <summary>Consumes the explicitly requested authoring command outside play mode.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/EquipmentSystem/production-request.txt";
        const string result = "Library/GameCLI/EquipmentSystem/production-result.json";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(request))
            return;

        try
        {
            string action = File.ReadAllText(request).Trim();
            File.Delete(request);
            if (action != "apply" && action != "dry-run")
                throw new InvalidDataException(action);

            File.WriteAllText(result, Build(action == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Builds the NPC graph, progress fill and original separator artwork.</summary>
    /// <param name="layout">Page stage.</param>
    /// <param name="fields">Serialized page references.</param>
    /// <param name="shops">Actual source building rows.</param>
    /// <param name="models">Imported model for each row.</param>
    /// <param name="dryRun">Whether models remain unassembled.</param>
    private static void Progress(RectTransform layout, SerializedObject fields, JToken[] shops,
        SkeletonDataAsset[] models, bool dryRun)
    {
        var layer = Layer(layout, "Forging");
        layer.gameObject.SetActive(false);
        fields.FindProperty("forging").objectReferenceValue = layer.gameObject;
        var shade = layer.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .72f);
        var stage = Center(layer, "ForgeStage");
        var ids = fields.FindProperty("forgeBuildings");
        var actors = fields.FindProperty("forgeModels");
        ids.arraySize = actors.arraySize = shops.Length;
        for (int index = 0; index < shops.Length; index++)
        {
            ids.GetArrayElementAtIndex(index).intValue = (int)shops[index]["ID"];
            var mount = Box(stage, "NPC" + index, 310, 730, 100, 100);
            mount.localScale = Vector3.one * 1.5f;
            mount.gameObject.SetActive(false);
            if (dryRun)
                continue;

            var graphic = mount.gameObject.AddComponent<SkeletonGraphic>();
            graphic.skeletonDataAsset = models[index];
            graphic.material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Data/Widgets/Inn/Resources/e_ui_bg_hotel_1/Interior.mat");
            graphic.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/"
                + "SkeletonGraphicAdditive.mat");
            graphic.startingAnimation = ActorAnimationNames.idle;
            graphic.startingLoop = true;
            graphic.allowMultipleCanvasRenderers = true;
            graphic.raycastTarget = false;
            actors.GetArrayElementAtIndex(index).objectReferenceValue = graphic;
        }

        ImageAt(stage, "LeftDivider", 178, 862, 86, 22, "common_line_5");
        var right = ImageAt(stage, "RightDivider", 457, 862, 86, 22, "common_line_5");
        right.transform.localScale = new Vector3(-1, 1, 1);
        Label(stage, "ProgressCaption", 275, 850, 170, 42, 30, Caption(Config.Excel.TEXT_FORGE_PROGRESS));
        ImageAt(stage, "ProgressTrack", 196, 910, 328, 37, "shop_bg_11");
        var fill = ImageAt(stage, "ProgressFill", 196, 910, 328, 37, "shop_bg_10");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fields.FindProperty("forgingProgress").objectReferenceValue = fill;
    }

    /// <summary>Centers the 720-unit source stage without affecting the full-screen blocker.</summary>
    /// <param name="parent">Stretching owner.</param>
    /// <param name="name">Stage identity.</param>
    /// <returns>Uniformly scaled design frame.</returns>
    private static RectTransform Center(Transform parent, string name)
    {
        var stage = Box(parent, name, 0, 0, 720, 1560);
        stage.anchorMin = stage.anchorMax = new Vector2(.5f, .5f);
        stage.anchoredPosition = Vector2.zero;

        return stage;
    }

    /// <summary>Authors the original reward panel and the full dismissal surface.</summary>
    /// <param name="layout">Page stage.</param>
    /// <param name="fields">Serialized page references.</param>
    private static void Finish(Transform layout, SerializedObject fields)
    {
        var layer = Layer(layout, "ResultClose");
        layer.gameObject.SetActive(false);
        var shade = layer.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .72f);
        layer.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = shade;
        fields.FindProperty("forgeFinish").objectReferenceValue = layer.gameObject;
        var stage = Center(layer, "RewardStage");
        var plate = Layer(stage, "RewardPlate");
        ImageAt(plate, "Paper", 0, 387, 720, 763, "common_bg_26");
        ImageAt(plate, "Glow", 0, 389, 720, 283, "common_bg_26_0");
        var banner = ImageAt(stage, "RewardBanner", 1, 347, 718, 87, "common_title_14_11");
        var text = Label(stage, "RewardHeading", 220, 366, 280, 41, 30, Caption(Config.Excel.TEXT_FORGE_FINISH));
        fields.FindProperty("finishPanel").objectReferenceValue = plate.gameObject.AddComponent<CanvasGroup>();
        fields.FindProperty("finishBanner").objectReferenceValue = banner.gameObject.AddComponent<CanvasGroup>();
        fields.FindProperty("finishCaption").objectReferenceValue = text.gameObject.AddComponent<CanvasGroup>();
        Label(layer, "DismissHint", 175, 66, 370, 32, 22, Caption(Config.Excel.TEXT_FORGE_DISMISS), false, 0);
    }

    /// <summary>Builds the fixed ScaleEquipment visual with original tier, stars and icon.</summary>
    /// <param name="group">Ordered group.</param>
    /// <param name="index">Manufacture order.</param>
    /// <returns>Transform targeted by the original scale and flight tracks.</returns>
    private static RectTransform Cell(Transform group, int index)
    {
        var cell = Box(group, "Result" + index, 0, 0, 160, 160);
        cell.anchorMin = cell.anchorMax = new Vector2(.5f, .5f);
        cell.anchoredPosition = Vector2.zero;
        cell.gameObject.SetActive(false);
        cell.gameObject.AddComponent<UIForgeResult>();
        var button = Button(cell, "ResultClick", 0, 0, 160, 160);
        ImageAt(button, "ResultQuality", 3, 2, 154, 157);
        ImageAt(button, "ResultIcon", 3, 0, 154, 162);
        ImageAt(button, "TierBacking", -2, -1, 69, 42, "shop_title_1");
        Label(button, "ResultTier", -2, -1, 69, 37, 22);
        ImageAt(button, "FirstStar", 28, 108, 34, 36, "common_icon_10");
        ImageAt(button, "SecondStar", 63, 108, 34, 36, "common_icon_10");
        ImageAt(button, "ThirdStar", 98, 108, 34, 36, "common_icon_10");

        return cell;
    }

    /// <summary>Imports the original PMA atlas and binary with the exact source page casing.</summary>
    /// <param name="name">Recovered NPC stem.</param>
    /// <param name="dryRun">Validate the source files only.</param>
    /// <returns>Native skeleton for the UI renderer.</returns>
    private static SkeletonDataAsset Skeleton(string name, bool dryRun)
    {
        string directory = folder + "Spine/" + name + "/";
        string file = directory + name;
        string pageName = File.ReadLines(file + ".atlas.txt").First(line => !string.IsNullOrWhiteSpace(line)).Trim();
        string path = directory + pageName;
        var binary = AssetDatabase.LoadAssetAtPath<TextAsset>(file + ".skel.bytes");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".png");
        if (!texture || !binary || !File.Exists(path))
            throw new InvalidDataException(path);

        if (dryRun)
            return null;

        if (texture.name != Path.GetFileNameWithoutExtension(pageName))
        {
            string temp = directory + "PageRename.png";
            string error = AssetDatabase.MoveAsset(file + ".png", temp);
            if (error.Length > 0)
                throw new InvalidOperationException(error);

            error = AssetDatabase.MoveAsset(temp, path);
            if (error.Length > 0)
            {
                AssetDatabase.MoveAsset(temp, file + ".png");
                throw new InvalidOperationException(error);
            }
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        var material = AssetDatabase.LoadAssetAtPath<Material>(directory + "Npc.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Spine/SkeletonGraphic"));
            AssetDatabase.CreateAsset(material, directory + "Npc.mat");
        }

        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        EditorUtility.SetDirty(material);
        var atlas = AssetDatabase.LoadAssetAtPath<SpineAtlasAsset>(directory + "Atlas.asset");
        if (!atlas)
        {
            atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(file + ".atlas.txt"),
                new[] { material }, true);
            AssetDatabase.CreateAsset(atlas, directory + "Atlas.asset");
        }

        var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(directory + "Skeleton.asset");
        if (!skeleton)
        {
            skeleton = SkeletonDataAsset.CreateRuntimeInstance(binary, atlas, true);
            AssetDatabase.CreateAsset(skeleton, directory + "Skeleton.asset");
        }

        skeleton.defaultMix = .2f;
        EditorUtility.SetDirty(skeleton);
        if (skeleton.GetSkeletonData(false).FindAnimation(ActorAnimationNames.idle) == null)
            throw new InvalidDataException(name);

        return skeleton;
    }

    /// <summary>Imports the exact four recovered emitters and the matching native shader port.</summary>
    /// <param name="dryRun">Validate texture and shader inputs only.</param>
    /// <returns>Persistent prefab for the shared one-shot renderer.</returns>
    private static GameObject Arrival(bool dryRun)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Data/Widgets/Battle/SourceBattleParticle.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Particle shader unavailable.");

        var textures = JObject.Parse(File.ReadAllText(source + "item-arrival-imports.json"));
        foreach (var row in textures["assets"])
        {
            string path = (string)row["destination"];
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new InvalidDataException(path);

            if (dryRun)
                continue;

            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var original = JArray.Parse(File.ReadAllText(source + "item-arrival-source.json")).Single();
        if (dryRun)
            return null;

        var effect = MiniwowOpeningEffectsSetup.CreateEffect(original);
        try
        {
            MiniwowShopResourcesSetup.RestoreParticles(effect.transform, original, shader);
            var prefab = PrefabUtility.SaveAsPrefabAsset(effect, folder + "Effects/" + effect.name + ".prefab");
            if (!prefab || prefab.GetComponentsInChildren<ParticleSystem>(true).Length != 4)
                throw new InvalidDataException(effect.name);

            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(effect);
        }
    }
}
