using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Authors only adaptive text placement on the existing generic building page.</summary>
public static partial class MiniwowBuildingPageSetup
{
    /// <summary>Source-backed independent layout declarations, never product economics.</summary>
    private const string textLayoutInput = "../tools/building-system/ui/text-layout-r01/source-layout.json";

    /// <summary>Previews exact authoring inputs and current compact text geometry.</summary>
    /// <returns>Immutable plan, existing GUID and explicit negative-before label state.</returns>
    public static string PreviewTextLayout()
    {
        RequireSafeAreaAuthoring();
        var inputs = new JObject();
        foreach (string path in new[] { pagePath, pagePath + ".meta", sourcePage, sourcePage + ".meta", textLayoutInput,
            "Assets/Editor/MiniwowBuildingPageSetup.cs", "Assets/Editor/MiniwowBuildingPageSetup.TextLayout.cs",
            "Assets/Scripts/Systems/Building/BuildingPanelTextLayout.cs",
            "Assets/Scripts/Systems/Building/BuildingPanelTextBoundary.cs" })
            inputs[path] = Hash(path);

        string plan;
        using (var digest = SHA256.Create())
            plan = BitConverter.ToString(digest.ComputeHash(Encoding.UTF8.GetBytes(inputs.ToString())))
                .Replace("-", string.Empty).ToLowerInvariant();

        var pages = new JArray();
        foreach (string path in new[] { pagePath, sourcePage })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                pages.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["state"] = BuildingTextState(root) });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return new JObject
        {
            ["planSha256"] = plan, ["inputs"] = inputs, ["pages"] = pages,
            ["scope"] = "Only original upgrade labels on UIBuilding/UIBlacksmith; unchanged VM/Metadata/manufacture"
        }.ToString();
    }

    /// <summary>Binds native existing text references and reserves only empty header-to-catalog space.</summary>
    /// <param name="expectedPlanSha256">Exact immediately preceding preview.</param>
    /// <returns>Saved/reloaded references, retained identity and actual isolated native geometry checks.</returns>
    public static string ApplyTextLayout(string expectedPlanSha256)
    {
        RequireSafeAreaAuthoring();
        var preview = JObject.Parse(PreviewTextLayout());
        if ((string)preview["planSha256"] != expectedPlanSha256)
            throw new InvalidDataException("Building text inputs changed after preview.");

        foreach (var page in preview["pages"])
            BindTextLayoutPage((string)page["path"]);

        AssetDatabase.SaveAssets();
        foreach (var page in preview["pages"])
        {
            if (AssetDatabase.AssetPathToGUID((string)page["path"]) != (string)page["guid"])
                throw new InvalidDataException("Building text layout changed an existing prefab GUID.");
        }

        var result = JObject.Parse(VerifyTextLayout());
        result["before"] = preview["pages"].DeepClone();

        return result.ToString();
    }

    /// <summary>Exercises only declared text layout on isolated native prefab instances at five viewport sizes.</summary>
    /// <returns>Long-short-long, visibility and reloaded-instance native mesh evidence; no economy acceptance.</returns>
    public static string VerifyTextLayout()
    {
        RequireSafeAreaAuthoring();
        var source = JObject.Parse(File.ReadAllText(textLayoutInput));
        var cases = new JArray();
        int[] heights = { 1920, 2400, 2160, 2340, 1920 };
        foreach (string path in new[] { pagePath, sourcePage })
        for (int index = 0; index < heights.Length; index++)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            try
            {
                target = new RenderTexture(1080, heights[index], 16);
                target.Create();
                var cameraObject = new GameObject("BuildingTextPreviewCamera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 100f;
                camera.orthographic = true;
                camera.orthographicSize = heights[index] / 2f;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.targetTexture = target;
                camera.scene = scene;
                var canvasObject = new GameObject("BuildingTextPreviewCanvas", typeof(RectTransform), typeof(Canvas));
                SceneManager.MoveGameObjectToScene(canvasObject, scene);
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                root.transform.SetParent(canvas.transform, false);
                var viewport = (RectTransform)root.transform;
                viewport.anchorMin = Vector2.up;
                viewport.anchorMax = Vector2.up;
                viewport.anchoredPosition = Vector2.zero;
                viewport.pivot = new Vector2(0, 1);
                viewport.sizeDelta = new Vector2(1080, heights[index]);
                viewport.localScale = Vector3.one;
                viewport.ForceUpdateRectTransforms();
                root.GetComponent<SafeAreaLayout>().Apply(index == 4
                    ? new Rect(0, 80f / 1920, 1, 1740f / 1920) : new Rect(0, 0, 1, 1));
                var state = BuildingTextState(root);
                if (!(bool)state["referencesValid"])
                    throw new InvalidDataException("Saved building text references are invalid.");

                var layout = root.GetComponent<BuildingPanelTextLayout>();
                var fields = new SerializedObject(layout);
                var cost = (Text)fields.FindProperty("cost").FindPropertyRelative("text").objectReferenceValue;
                var requirement = (Text)fields.FindProperty("requirement").FindPropertyRelative("text")
                    .objectReferenceValue;
                var rows = new JArray();
                foreach (string mode in new[] { "requirement", "cost" })
                foreach (bool longText in new[] { true, false, true })
                {
                    cost.transform.parent.parent.gameObject.SetActive(mode == "cost");
                    requirement.transform.parent.gameObject.SetActive(mode == "requirement");
                    cost.text = (string)source[longText ? "cost" : "shortCost"];
                    requirement.text = (string)source[longText ? "requirement" : "shortRequirement"];
                    if (!layout.Refresh())
                        throw new InvalidDataException(
                            "The isolated native layout refresh was coalesced unexpectedly.");
                    Canvas.ForceUpdateCanvases();
                    rows.Add(new JObject
                    {
                        ["longText"] = longText, ["mode"] = mode,
                        ["nativeText"] = VerifyNativeTextMesh(mode == "cost" ? cost : requirement)
                    });
                    var area = (RectTransform)fields.FindProperty("expandedArea").objectReferenceValue;
                    var catalog = (RectTransform)root.transform.Find("CatalogVisible");
                    var activeBounds = TextLayoutBounds(mode == "cost" ? cost.rectTransform
                        : requirement.rectTransform, viewport);
                    var title = (RectTransform)root.transform.Find("Header/BuildingTitle");
                    if (activeBounds.Overlaps(TextLayoutBounds(title, viewport)))
                        throw new InvalidDataException("Expanded building text invades the original title.");

                    if (activeBounds.yMin < TextLayoutBounds(catalog, viewport).yMax)
                        throw new InvalidDataException("Expanded building text invades the existing catalog.");

                    if (area.TransformPoint(new Vector2(area.rect.xMin, area.rect.yMin)).y
                        < catalog.TransformPoint(new Vector2(catalog.rect.xMin, catalog.rect.yMax)).y)
                        throw new InvalidDataException("Expanded building text invades the existing catalog.");

                    foreach (var button in root.transform.Find("Header").GetComponentsInChildren<Button>())
                    {
                        var control = (RectTransform)button.transform;
                        var activeText = mode == "cost" ? cost.rectTransform : requirement.rectTransform;
                        if (TextLayoutBounds(activeText, viewport).Overlaps(TextLayoutBounds(control, viewport)))
                            throw new InvalidDataException(
                                "Expanded building text invades the original header control.");
                    }

                    var recommendation = root.transform.Find("Recommendation") as RectTransform;
                    if (recommendation && TextLayoutBounds(mode == "cost" ? cost.rectTransform
                        : requirement.rectTransform, viewport).Overlaps(TextLayoutBounds(recommendation, viewport)))
                        throw new InvalidDataException("Expanded weapon text invades manufacturing Recommendation.");

                    if (!longText)
                    {
                        var compact = mode == "cost" ? cost : requirement;
                        var slot = fields.FindProperty(mode);
                        if (compact.rectTransform.anchoredPosition != slot.FindPropertyRelative("position").vector2Value
                            || compact.rectTransform.sizeDelta != slot.FindPropertyRelative("size").vector2Value
                            || compact.alignment != (TextAnchor)slot.FindPropertyRelative("alignment").enumValueIndex
                            || compact.resizeTextForBestFit != slot.FindPropertyRelative("bestFit").boolValue)
                            throw new InvalidDataException(
                                "The short text did not restore its original slot and typography.");

                        if (mode == "cost"
                            && (!cost.transform.parent.Find("UpgradeGoldBackground").GetComponent<Image>().enabled
                                || !cost.transform.parent.Find("UpgradeGoldIcon").GetComponent<Image>().enabled))
                            throw new InvalidDataException("The short cost did not restore its original gold skin.");
                    }

                    root.SetActive(false);
                    root.SetActive(true);
                    if (!layout.Refresh())
                        throw new InvalidDataException(
                            "The isolated native layout refresh was coalesced unexpectedly.");
                    Canvas.ForceUpdateCanvases();
                    rows[rows.Count - 1]["afterHideShow"] = VerifyNativeTextMesh(mode == "cost" ? cost : requirement);
                }

                cases.Add(new JObject { ["path"] = path, ["height"] = heights[index], ["safeArea"] = index == 4,
                    ["savedReferences"] = state, ["longShortLong"] = rows });
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (target)
                {
                    target.Release();
                    UnityEngine.Object.DestroyImmediate(target);
                }
            }
        }

        return new JObject { ["buildingGUID"] = AssetDatabase.AssetPathToGUID(pagePath),
            ["weaponGUID"] = AssetDatabase.AssetPathToGUID(sourcePage),
            ["buildingSha256"] = Hash(pagePath), ["weaponSha256"] = Hash(sourcePage),
            ["cases"] = cases, ["businessIntentSent"] = false, ["naturalMultiCostPaymentClaimed"] = false,
            ["runtimeCallbackAndMediaAcceptancePending"] = true }.ToString();
    }

    /// <summary>Binds only the two existing upgrade texts on one specifically owned prefab.</summary>
    /// <param name="path">Exact generic or weapon source-page asset path.</param>
    private static void BindTextLayoutPage(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool active = root.activeSelf;
            root.SetActive(false);
            var header = (RectTransform)root.transform.Find("Header");
            var available = header.Find("UpgradeVisible/UpgradeAvailable");
            var gold = available.Find("UpgradeGold");
            var cost = gold.Find("UpgradeCost").GetComponent<Text>();
            var requirement = header.Find("UpgradeVisible/UpgradeRequirementVisible/UpgradeRequirement")
                .GetComponent<Text>();
            var background = gold.Find("UpgradeGoldBackground").GetComponent<Image>();
            var icon = gold.Find("UpgradeGoldIcon").GetComponent<Image>();
            var area = header.Find("UpgradeExpandedArea") as RectTransform;
            if (!area)
            {
                area = new GameObject("UpgradeExpandedArea", typeof(RectTransform)).GetComponent<RectTransform>();
                area.SetParent(header, false);
            }

            area.anchorMin = new Vector2(0, 1);
            area.anchorMax = area.anchorMin;
            area.pivot = area.anchorMin;
            var source = JObject.Parse(File.ReadAllText(textLayoutInput));
            var geometry = source[path == sourcePage ? "weaponCostArea" : "expandedArea"];
            area.anchoredPosition = new Vector2((float)geometry["x"], -(float)geometry["y"]);
            area.sizeDelta = new Vector2((float)geometry["width"], (float)geometry["height"]);
            var requirementArea = area;
            if (path == sourcePage)
            {
                requirementArea = header.Find("UpgradeRequirementExpandedArea") as RectTransform;
                if (!requirementArea)
                {
                    requirementArea = new GameObject("UpgradeRequirementExpandedArea", typeof(RectTransform))
                        .GetComponent<RectTransform>();
                    requirementArea.SetParent(header, false);
                }

                var requirementGeometry = source["weaponRequirementArea"];
                requirementArea.anchorMin = new Vector2(0, 1);
                requirementArea.anchorMax = requirementArea.anchorMin;
                requirementArea.pivot = requirementArea.anchorMin;
                requirementArea.anchoredPosition = new Vector2((float)requirementGeometry["x"],
                    -(float)requirementGeometry["y"]);
                requirementArea.sizeDelta = new Vector2((float)requirementGeometry["width"],
                    (float)requirementGeometry["height"]);
            }

            var layout = root.GetComponent<BuildingPanelTextLayout>();
            bool created = !layout;
            if (created)
                layout = root.AddComponent<BuildingPanelTextLayout>();

            var fields = new SerializedObject(layout);
            if (created)
            {
                BindTextSlot(fields.FindProperty("cost"), cost);
                BindTextSlot(fields.FindProperty("requirement"), requirement);
            }

            fields.FindProperty("cost").FindPropertyRelative("expandedArea").objectReferenceValue = area;
            fields.FindProperty("requirement").FindPropertyRelative("expandedArea").objectReferenceValue
                = requirementArea;
            fields.FindProperty("expandedArea").objectReferenceValue = area;
            var catalog = (RectTransform)root.transform.Find("CatalogVisible");
            fields.FindProperty("catalog").objectReferenceValue = catalog;
            fields.FindProperty("maximumHeight").floatValue = (float)geometry["height"];
            var decorations = fields.FindProperty("costDecorations");
            decorations.arraySize = 2;
            decorations.GetArrayElementAtIndex(0).objectReferenceValue = background;
            decorations.GetArrayElementAtIndex(1).objectReferenceValue = icon;
            fields.ApplyModifiedPropertiesWithoutUndo();
            var boundary = catalog.GetComponent<BuildingPanelTextBoundary>();
            if (!boundary)
                boundary = catalog.gameObject.AddComponent<BuildingPanelTextBoundary>();

            var boundaryFields = new SerializedObject(boundary);
            boundaryFields.FindProperty("owner").objectReferenceValue = layout;
            boundaryFields.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(active);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

    }

    /// <summary>Captures the existing original placement without changing text binding or typography.</summary>
    /// <param name="slot">Authored layout slot.</param>
    /// <param name="text">Existing native formally bound text.</param>
    private static void BindTextSlot(SerializedProperty slot, Text text)
    {
        slot.FindPropertyRelative("text").objectReferenceValue = text;
        slot.FindPropertyRelative("position").vector2Value = text.rectTransform.anchoredPosition;
        slot.FindPropertyRelative("size").vector2Value = text.rectTransform.sizeDelta;
        slot.FindPropertyRelative("alignment").enumValueIndex = (int)text.alignment;
        slot.FindPropertyRelative("bestFit").boolValue = text.resizeTextForBestFit;
        slot.FindPropertyRelative("minimumFont").intValue = text.resizeTextMinSize;
        slot.FindPropertyRelative("maximumFont").intValue = text.resizeTextMaxSize;
    }

    /// <summary>Reads actual saved references and original label geometry after a fresh prefab load.</summary>
    /// <param name="root">Only the generic building prefab contents.</param>
    /// <returns>Actual native bindings, independent of a runtime business fixture.</returns>
    private static JObject BuildingTextState(GameObject root)
    {
        var layout = root.GetComponent<BuildingPanelTextLayout>();
        var fields = layout ? new SerializedObject(layout) : null;
        var cost = root.transform.Find("Header/UpgradeVisible/UpgradeAvailable/UpgradeGold/UpgradeCost")
            .GetComponent<Text>();
        var requirement = root.transform.Find("Header/UpgradeVisible/UpgradeRequirementVisible/UpgradeRequirement")
            .GetComponent<Text>();
        var background = cost.transform.parent.Find("UpgradeGoldBackground").GetComponent<Image>();
        var icon = cost.transform.parent.Find("UpgradeGoldIcon").GetComponent<Image>();
        var area = root.transform.Find("Header/UpgradeExpandedArea");
        var requirementArea = root.transform.Find("Header/UpgradeRequirementExpandedArea") ?? area;

        return new JObject
        {
            ["layoutPresent"] = (bool)layout,
            ["cost"] = NativeLabelGeometry(cost), ["requirement"] = NativeLabelGeometry(requirement),
            ["referencesValid"] = layout
                && fields.FindProperty("cost").FindPropertyRelative("text").objectReferenceValue == cost
                && fields.FindProperty("requirement").FindPropertyRelative("text").objectReferenceValue == requirement
                && fields.FindProperty("cost").FindPropertyRelative("expandedArea").objectReferenceValue == area
                && fields.FindProperty("requirement").FindPropertyRelative("expandedArea").objectReferenceValue
                    == requirementArea
                && fields.FindProperty("expandedArea").objectReferenceValue
                    == root.transform.Find("Header/UpgradeExpandedArea")
                && fields.FindProperty("catalog").objectReferenceValue == root.transform.Find("CatalogVisible")
                && root.transform.Find("CatalogVisible").GetComponent<BuildingPanelTextBoundary>()
                && new SerializedObject(root.transform.Find("CatalogVisible")
                    .GetComponent<BuildingPanelTextBoundary>()).FindProperty("owner").objectReferenceValue == layout
                && fields.FindProperty("costDecorations").arraySize == 2
                && fields.FindProperty("costDecorations").GetArrayElementAtIndex(0).objectReferenceValue == background
                && fields.FindProperty("costDecorations").GetArrayElementAtIndex(1).objectReferenceValue == icon,
            ["metadataFields"] = root.GetComponent<Oathx.Widget.Metadata>().metadatas.Count
        };
    }

    /// <summary>Records source geometry without mistaking a source string for visible glyphs.</summary>
    /// <param name="text">Actual native text.</param>
    /// <returns>Current geometry and fitting policy.</returns>
    private static JObject NativeLabelGeometry(Text text)
    {
        return new JObject
        {
            ["position"] = new JArray(text.rectTransform.anchoredPosition.x, text.rectTransform.anchoredPosition.y),
            ["size"] = new JArray(text.rectTransform.sizeDelta.x, text.rectTransform.sizeDelta.y),
            ["fontSize"] = text.fontSize, ["bestFit"] = text.resizeTextForBestFit,
            ["minimumFont"] = text.resizeTextMinSize, ["maximumFont"] = text.resizeTextMaxSize,
            ["alignment"] = text.alignment.ToString(), ["richText"] = text.supportRichText
        };
    }

    /// <summary>Measures actual text/control boundaries in one owning viewport coordinate space.</summary>
    /// <param name="rect">Actual native source rectangle.</param>
    /// <param name="viewport">Shared owner coordinate space.</param>
    /// <returns>Actual two-dimensional bounds for overlap rejection.</returns>
    private static Rect TextLayoutBounds(RectTransform rect, RectTransform viewport)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var lower = (Vector2)viewport.InverseTransformPoint(corners[0]);
        var upper = lower;
        foreach (var corner in corners)
        {
            var point = (Vector2)viewport.InverseTransformPoint(corner);
            lower = Vector2.Min(lower, point);
            upper = Vector2.Max(upper, point);
        }

        return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
    }

    /// <summary>Compares an actual native Text mesh with an unclipped generation of the same rich text.</summary>
    /// <param name="text">Actual isolated rendered native label.</param>
    /// <returns>Actual generated geometry/count evidence rather than assigned-string length approval.</returns>
    private static JObject VerifyNativeTextMesh(Text text)
    {
        text.Rebuild(CanvasUpdate.PreRender);
        var mesh = text.canvasRenderer.GetMesh();
        if (!mesh)
            throw new InvalidDataException("The actual native label has no rendered mesh: " + text.name);

        var actual = text.cachedTextGenerator;
        var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
        settings.resizeTextForBestFit = false;
        settings.fontSize = actual.fontSizeUsedForBestFit > 0 ? actual.fontSizeUsedForBestFit : text.fontSize;
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        using (var full = new TextGenerator())
        {
            full.PopulateWithErrors(text.text, settings, text.gameObject);
            if (actual.characterCountVisible != full.characterCountVisible
                || actual.vertexCount != full.vertexCount
                || mesh.vertexCount != actual.vertexCount || mesh.vertexCount == 0)
                throw new InvalidDataException(
                    "The actual native building label still clips declared text: " + text.name);

            var rect = text.rectTransform.rect;
            if (mesh.vertices.Any(point => point.x < rect.xMin - 1 || point.x > rect.xMax + 1
                || point.y < rect.yMin - 1 || point.y > rect.yMax + 1))
                throw new InvalidDataException("Generated building glyph geometry exceeds its actual rectangle.");

            return new JObject { ["name"] = text.name, ["text"] = text.text,
                ["geometry"] = NativeLabelGeometry(text),
                ["generatedVisibleCharacters"] = actual.characterCountVisible,
                ["unclippedVisibleCharacters"] = full.characterCountVisible, ["meshVertices"] = mesh.vertexCount,
                ["generatedLines"] = actual.lineCount, ["allNativeGeneratedGeometryFits"] = true,
                ["screenPixelOrMediaAccepted"] = false };
        }
    }
}
