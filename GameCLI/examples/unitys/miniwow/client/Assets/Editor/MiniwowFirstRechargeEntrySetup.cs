using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors the recovered first recharge activity on the existing Home entry.</summary>
[InitializeOnLoad]
public static class MiniwowFirstRechargeEntrySetup
{
    /// <summary>Existing Home widget carrying the ordered SyncGroup.</summary>
    private const string homePath = "Assets/Data/Widgets/Home/UIHome.prefab";

    /// <summary>Original guide token, mapped to its destination even when Mall is visible.</summary>
    private const string guideKey = "Main/MainPage/ActivityButtonListCom/Activities/0";

    /// <summary>Recovered entry skeleton from the main activity effect.</summary>
    private const string skeletonPath = "Assets/Data/Widgets/FirstRecharge/Spine/e_ui_shouchong_icon_1/"
        + "e_ui_shouchong_icon_1_SkeletonData.asset";

    /// <summary>Graphic materials for the original normal and additive slots.</summary>
    private const string materials = "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/";

    /// <summary>Loop exported by the source skeleton.</summary>
    private const string iconAnimation = "animation";

    /// <summary>Listens for an explicit authoring request outside Play Mode.</summary>
    static MiniwowFirstRechargeEntrySetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Reconciles sibling order with the exported workbook and binds the actual click target.</summary>
    /// <param name="dryRun">Validate the isolated prefab without saving changes.</param>
    /// <returns>The entry identity, source animation and resulting binding order.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author the activity outside play mode.");

        var snapshot = JsonConvert.DeserializeObject<HomeSnapshot>(File.ReadAllText("Assets/Data/Config/Home.json"));
        var links = snapshot.entries;
        var entry = links.Single(item => item.route == HomeEntryRoute.FirstPurchase);
        var order = string.Join(",", links.Select(item => item.id));
        var root = PrefabUtility.LoadPrefabContents(homePath);
        try
        {
            var entries = root.transform.Find("SafeArea/CampVisible/Entries");
            if (entries.childCount != links.Length || links.Select(item => item.id).Distinct().Count() != links.Length)
                throw new InvalidDataException("Home entry count or identity mismatch.");

            for (int index = 0; index < links.Length; index++)
            {
                var node = entries.Find("Entry" + links[index].id);
                if (!node || !node.GetComponent<UIHomeEntry>())
                    throw new InvalidDataException("Missing Home entry " + links[index].id);

                if (node.GetSiblingIndex() != index)
                    node.SetSiblingIndex(index);
            }

            var home = new SerializedObject(root.GetComponent<UIHome>());
            home.FindProperty("entryOrder").stringValue = order;
            home.ApplyModifiedPropertiesWithoutUndo();

            var owner = entries.Find("Entry" + entry.id);
            var fields = owner.GetComponent<Metadata>().metadatas;
            var button = (Button)fields.Single(field => field.name == "openClick").components.Single();
            var visible = fields.Single(field => field.name == "visible").components.Single();
            if (!button.transform.IsChildOf(visible.transform) || !button.interactable
                || !button.targetGraphic.raycastTarget)
                throw new InvalidDataException("The activity lacks an independently visible click surface.");

            var icon = button.transform.Find(owner.name + "Icon");
            var animation = BindEffect(icon);
            BindGuide(button);
            int featureCount = BindUnlocks(dryRun);

            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, homePath))
                throw new IOException("Could not save Home.");

            return JsonConvert.SerializeObject(new {
                dryRun,
                order,
                entry.id,
                featureCount,
                guideKey,
                skeletonPath,
                iconAnimation,
                duration = animation.Duration,
                index = owner.GetSiblingIndex()
            });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Handles one isolated validation or native save.</summary>
    private static void OnUpdate()
    {
        const string request = "Library/FirstRechargeEntry.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request))
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        const string result = "Library/FirstRechargeEntry.json";
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode == "title-preview" || mode == "title-apply" || mode == "title-verify")
            {
                File.WriteAllText(result, RepairTitle(mode));

                return;
            }

            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            File.WriteAllText(result, Install(mode == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Restores the original activity title stroke without rebuilding the live entry or its Spine.</summary>
    /// <param name="mode">Isolated preview, explicit save or read-only verification.</param>
    /// <returns>Native label identity and observed outline width.</returns>
    private static string RepairTitle(string mode)
    {
        var root = PrefabUtility.LoadPrefabContents(homePath);
        try
        {
            var owner = root.transform.Find("SafeArea/CampVisible/Entries/Entry104");
            var title = owner.GetComponentsInChildren<Text>(true).Single(text => text.name == "Entry104Label");
            var graphic = owner.GetComponentsInChildren<SkeletonGraphic>(true).Single();
            if (AssetDatabase.GetAssetPath(graphic.skeletonDataAsset) != skeletonPath
                || !graphic.startingLoop || graphic.startingAnimation != iconAnimation
                || title.transform.parent != graphic.transform.parent.parent
                || title.transform.GetSiblingIndex() <= graphic.transform.parent.GetSiblingIndex())
                throw new InvalidDataException("Unexpected first recharge effect or title order.");

            // Main/ActivityButton.title uses a two-unit black stroke at 720 design width.
            var distance = new Vector2(3f, -3f);
            var outline = title.GetComponent<Outline>();
            if (mode != "title-verify")
            {
                if (!outline)
                    outline = title.gameObject.AddComponent<Outline>();

                outline.enabled = true;
                outline.effectColor = Color.black;
                outline.effectDistance = distance;
                outline.useGraphicAlpha = true;
            }

            if (!outline || !outline.enabled || outline.effectColor != Color.black
                || outline.effectDistance != distance || !outline.useGraphicAlpha || title.raycastTarget)
                throw new InvalidDataException("Invalid first recharge label stroke.");

            if (mode == "title-apply" && !PrefabUtility.SaveAsPrefabAsset(root, homePath))
                throw new IOException("Could not save Home title.");

            return JsonConvert.SerializeObject(new
            {
                mode,
                count = title.GetComponents<Outline>().Length,
                outlineWidth = outline.effectDistance.x,
                label = title.name
            });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Updates only the two parallel catalogs on the existing feature notice.</summary>
    /// <param name="dryRun">Whether to discard the isolated prefab after validation.</param>
    /// <returns>Number of feature identities with a resolved icon.</returns>
    internal static int BindUnlocks(bool dryRun)
    {
        const string path = "Assets/Data/Widgets/Home/UIFeatureUnlock.prefab";
        var config = File.ReadAllText("Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes");
        var features = (JObject)JObject.Parse(config)["data"];
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UIFeatureUnlock>());
            var groups = features.Properties().GroupBy(row => (int)row.Value["RequiredTaskID"]);
            if (groups.Any(group => group.Count() > fields.FindProperty("entries").arraySize))
                throw new InvalidDataException("A feature batch exceeds the authored slot count.");

            MiniwowFeatureUnlockSetup.BindFeatureCatalog(fields, features, false);
            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException("Could not save the feature icon catalog.");

            return features.Count;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Places the source graph at the center of the original 84 by 84 button.</summary>
    /// <param name="icon">Empty icon mount already owned by the entry.</param>
    /// <returns>Verified looping Spine animation.</returns>
    private static Spine.Animation BindEffect(Transform icon)
    {
        var data = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonPath);
        var normal = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicDefault.mat");
        var additive = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicAdditive.mat");
        if (!data || !normal || !additive || !normal.shader.isSupported || !additive.shader.isSupported)
            throw new InvalidDataException("Missing Home icon or Spine UI material.");

        var animation = data.GetSkeletonData(false).FindAnimation(iconAnimation);
        if (animation == null || animation.Duration <= 0f || !Mathf.Approximately(data.scale, 0.0065f))
            throw new InvalidDataException("Unexpected Home icon animation or import scale.");

        var mount = icon.Find(data.name);
        if (!mount)
        {
            mount = new GameObject(data.name, typeof(RectTransform)).transform;
            mount.SetParent(icon, false);
            mount.gameObject.layer = icon.gameObject.layer;
        }

        var rect = (RectTransform)mount;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = rect.anchorMin;
        rect.anchoredPosition = Vector2.down * 63f;
        rect.localScale = Vector3.one * 2.34f;
        var graphic = mount.GetComponent<SkeletonGraphic>();
        if (!graphic)
            graphic = mount.gameObject.AddComponent<SkeletonGraphic>();

        graphic.skeletonDataAsset = data;
        graphic.material = normal;
        graphic.additiveMaterial = additive;
        graphic.startingAnimation = iconAnimation;
        graphic.startingLoop = true;
        graphic.allowMultipleCanvasRenderers = true;
        graphic.raycastTarget = false;
        graphic.canvasRenderer.cullTransparentMesh = false;

        return animation;
    }

    /// <summary>Attaches the shared guide finger to the real button, independent of its current grid cell.</summary>
    /// <param name="button">Existing SyncClick destination.</param>
    private static void BindGuide(Button button)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject :
            (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        var rect = (RectTransform)finger.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        var hand = (RectTransform)rect.Find("Finger");
        hand.anchorMin = Vector2.one * 0.5f;
        hand.anchorMax = hand.anchorMin;
        hand.pivot = Vector2.up;
        hand.anchoredPosition = Vector2.zero;
        hand.localRotation = Quaternion.Euler(0f, 0f, 90f);
        hand.sizeDelta = Vector2.one * 100f;
        foreach (var image in finger.GetComponentsInChildren<Graphic>(true))
            image.raycastTarget = false;

        finger.SetActive(false);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var properties = new SerializedObject(target);
        properties.FindProperty("targetKey").stringValue = guideKey;
        properties.FindProperty("finger").objectReferenceValue = finger;
        properties.ApplyModifiedPropertiesWithoutUndo();
    }
}
