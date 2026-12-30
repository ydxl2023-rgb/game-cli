using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rebuild the side-task plate and attach fingers to the existing gameplay surfaces.</summary>
public static partial class MiniwowPageGuideTargetsSetup
{
    private const string art = folder + "Home/TaskBar/";

    private static void SideTargets(bool preview, JArray pages)
    {
        for (int i = 3; i <= 7; i++)
            ImportPlate("Main/Images/hub_title_" + i, preview);
        ImportPlate("Common/images/common_button_13", preview);

        Edit("Hero/UIHero", preview, pages, root =>
        {
            var deployed = root.transform.Find("SafeArea/RosterVisible/Deployed/Viewport/UIHeroCard");
            Attach(deployed.gameObject, "SelectClick", "Hero/HeroMainPage/deployCom/deployList/1",
                deployed.GetComponent<UIHeroCard>());
            Attach(root, "EquipmentClick", "Hero/HeroDetailPage/pageList/1");
            Attach(root, "OpenStrength", "Hero/HeroDetailPage/equipmentCom/strengthBtn");
            Attach(root, "ConfirmStrength", "Hero/EquipmentStrengthDetailPage/stengthBtn");
        });
        Edit("Relic/UIRelicDraw", preview, pages, root =>
            Attach(root, "tenExploreBtn", "Relic/RelicCataloguePage/relicDrawCom/tenExploreBtn"));
        Edit("Shop/UIShopPurchase", preview, pages, root =>
            Attach(root, "ConfirmClick", "Shop/ShopBuyPage/buyBtn"));
        Edit("Home/UIHome", preview, pages, root => BuildSidePlate(root, preview));
        if (!preview)
            SideEffects(false, pages);
        if (preview)
            return;

        foreach (bool validate in new[] { true, false })
        {
            var report = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(
                folder + "Home/UIHome.prefab", nameof(UIHomeSideTask), nameof(VMHomeSideTask), validate,
                "SafeArea/CampVisible/SideTaskCom"));
            pages.Add(report);
            if (!(bool)report["ok"])
                throw new InvalidDataException(report.ToString());
        }
    }

    private static void ImportPlate(string source, bool preview)
    {
        string input = "../extracted-resources/fairygui/" + source + ".png";
        string target = art + Path.GetFileName(input);
        if (!File.Exists(input)
            || File.Exists(target) && !File.ReadAllBytes(input).SequenceEqual(File.ReadAllBytes(target)))
            throw new InvalidDataException(input);
        if (preview)
            return;

        if (!File.Exists(target))
            File.Copy(input, target);

        AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(target);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    private static void BuildSidePlate(GameObject root, bool preview)
    {
        var camp = root.transform.Find("SafeArea/CampVisible");
        var chapter = (RectTransform)camp.Find("TaskClick");
        var old = camp.Find("SideTaskCom");
        if (old)
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        var plate = PlateRect(camp, "SideTaskCom", 0, 0, 398, 86);
        plate.anchorMin = plate.anchorMax = Vector2.zero;
        plate.anchoredPosition = chapter.anchoredPosition + Vector2.up * ((1259 - 1170) * 1.5f);
        plate.SetSiblingIndex(chapter.GetSiblingIndex() + 1);
        var widget = plate.gameObject.AddComponent<UIHomeSideTask>();
        var button = PlateRect(plate, "SideTaskClick", 58, 12, 340, 62);
        var hit = button.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var click = button.gameObject.AddComponent<Button>();
        click.targetGraphic = hit;
        click.transition = Selectable.Transition.None;
        var back = Picture(button, "hub_title_4", -6, -6, 367, 74);
        var ready = Picture(button, "hub_title_6", -6, -6, 367, 74);
        var font = chapter.Find("TaskProgress").GetComponent<Text>().font;
        var progress = Label(button, "SideTaskProgress", 50, 17, 290, new Color32(255, 245, 228, 255));
        progress.alignment = TextAnchor.MiddleLeft;
        progress.resizeTextForBestFit = true;
        progress.resizeTextMinSize = 24;
        progress.resizeTextMaxSize = 30;
        Picture(plate, "common_button_13", 16, 2, 84.8f, 84.8f);
        var frame = Picture(plate, "hub_title_5", 10, -4, 96, 96);
        var ring = Picture(plate, "hub_title_7", 10, -4, 96, 96);
        var reward = PlateRect(plate, "SideTaskReward", 20, 5, 77, 78.5f).gameObject.AddComponent<Image>();
        reward.preserveAspect = true;
        reward.raycastTarget = false;
        Label(plate, "SideTaskCount", 18, 53, 80, new Color32(79, 236, 24, 255));
        Picture(plate, "hub_title_3", 40, -1, 36, 21);

        var data = new SerializedObject(widget);
        AssignPair(data.FindProperty("activeArt"), back, frame);
        AssignPair(data.FindProperty("completeArt"), ready, ring);
        data.ApplyModifiedPropertiesWithoutUndo();
        var home = new SerializedObject(root.GetComponent<UIHome>());
        home.FindProperty("sideTask").objectReferenceValue = widget;
        home.ApplyModifiedPropertiesWithoutUndo();
        plate.gameObject.SetActive(false);

        GameObject Picture(Transform parent, string name, float x, float y, float w, float h)
        {
            var image = PlateRect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (!preview)
            {
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art + name + ".png");
                if (!image.sprite)
                    throw new InvalidDataException(name);
            }

            return image.gameObject;
        }

        Text Label(Transform parent, string name, int x, int y, int width, Color color)
        {
            var label = PlateRect(parent, name, x, y, width, 29).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.fontSize = 30;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2, -2);

            return label;
        }
    }

    private static void SideEffects(bool preview, JArray pages)
    {
        string[] names =
        {
            "saoguang_02", "glow_12", "mask_03", "ef_tex_strike_04", "quan_10",
            "noise_08", "ef_tex_mask_14", "mask_21", "mask_22", "mask_23"
        };

        string[] fields =
        {
            "_Sweep", "_Glow", "_Line", "_Spark", "_Ring",
            "_Noise", "_Beam", "_LineMask", "_SweepMask", "_NoiseMask"
        };

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(art + "SideTaskLight.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("SideTaskLight failed to compile.");

        var textures = new Texture2D[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string input = "../extracted-resources/assets/data/effects/textures/" + names[i] + ".png";
            string path = art + names[i] + ".png";
            if (!File.Exists(input)
                || File.Exists(path) && !File.ReadAllBytes(input).SequenceEqual(File.ReadAllBytes(path)))
                throw new InvalidDataException(input);
            if (preview)
                continue;

            if (!File.Exists(path))
                File.Copy(input, path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!textures[i])
                throw new InvalidDataException(path);
        }

        // The original joystick sits below both task controls. Keep the shared world canvas unchanged.
        Edit("Actor/UIActorJoystick", preview, pages, root =>
        {
            var stick = root.transform.Find("Stick");
            var canvas = stick.GetComponent<Canvas>();
            if (!canvas)
                canvas = stick.gameObject.AddComponent<Canvas>();
            var settings = new SerializedObject(canvas);
            settings.FindProperty("m_OverrideSorting").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            canvas.sortingOrder = (int)Oathx.Widget.WidgetLayer.background;
        });

        Edit("Home/UIHome", preview, pages, root =>
        {
            var plate = root.transform.Find("SafeArea/CampVisible/SideTaskCom");
            var button = plate.Find("SideTaskClick");
            var binding = new SerializedObject(plate.GetComponent<UIHomeSideTask>());
            foreach (bool ready in new[] { false, true })
            {
                string name = ready ? "finishEffect" : "doEffect";
                var node = button.Find(name);
                if (!node)
                    node = PlateRect(button, name, -50, ready ? -23 : -24, 440, 110);

                node.SetSiblingIndex(ready ? 3 : 2);
                var image = node.GetComponent<RawImage>();
                if (!image)
                    image = node.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                var array = binding.FindProperty(ready ? "completeArt" : "activeArt");
                array.arraySize = 3;
                array.GetArrayElementAtIndex(2).objectReferenceValue = node.gameObject;
                if (!preview)
                {
                    string path = art + name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!material)
                    {
                        material = new Material(shader);
                        AssetDatabase.CreateAsset(material, path);
                    }

                    material.SetFloat("_Completed", ready ? 1 : 0);
                    for (int i = 0; i < fields.Length; i++)
                        material.SetTexture(fields[i], textures[i]);

                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                    image.material = material;
                }
            }

            binding.ApplyModifiedPropertiesWithoutUndo();
        });
    }

    private static void AssignPair(SerializedProperty array, GameObject background, GameObject frame)
    {
        array.arraySize = 2;
        array.GetArrayElementAtIndex(0).objectReferenceValue = background;
        array.GetArrayElementAtIndex(1).objectReferenceValue = frame;
    }

    private static RectTransform PlateRect(Transform owner, string name, float x, float y, float width, float height)
    {
        var result = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        result.gameObject.layer = owner.gameObject.layer;
        result.SetParent(owner, false);
        result.anchorMin = result.anchorMax = result.pivot = Vector2.up;
        result.anchoredPosition = new Vector2(x, -y) * 1.5f;
        result.sizeDelta = new Vector2(width, height) * 1.5f;

        return result;
    }
}
