using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Installs source-identified deployment presentation using native assets and existing list infrastructure.</summary>
public static class MiniwowBattleDeploymentSetup
{
    /// <summary>Frozen offline source geometry and import inputs.</summary>
    private const string input = "../tools/multi-party-battle/a/formation-design/ui-input-v6/";

    /// <summary>Product-owned deployment prefab folder.</summary>
    private const string folder = "Assets/Data/Widgets/Battle/";

    /// <summary>Plans or binds the three formally imported source deployment prefabs.</summary>
    /// <param name="dryRun">Whether only inputs and required formal prefabs are returned.</param>
    /// <returns>Native binding results and source-to-GUID evidence.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Deployment installation requires exclusive edit mode.");

        var bindings = JObject.Parse(File.ReadAllText(input + "bindings.json"));
        var imports = JArray.Parse(File.ReadAllText(input + "imports.json"));
        var result = new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["source"] = bindings.DeepClone() };
        if (dryRun)
            return result.ToString();

        foreach (var row in imports)
        {
            string target = (string)row["destination"];
            string source = "../" + (string)row["output"];
            var border = row["border"];
            var expectedBorder = new Vector4((float)border[0], (float)border[1],
                (float)border[2], (float)border[3]);
            if ((bool?)row["reuseExisting"] == true)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(target);
                string guid = AssetDatabase.AssetPathToGUID(target);
                if (!sprite || guid != (string)row["existingGuid"] || sprite.border != expectedBorder
                    || Hash(target) != (string)row["sha256"])
                    throw new InvalidOperationException("Existing source-identified sprite changed: " + target);

                row["unityGuid"] = guid;

                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!File.Exists(target) || !File.ReadAllBytes(target).SequenceEqual(File.ReadAllBytes(source)))
                File.Copy(source, target, true);

            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = expectedBorder;
            importer.SaveAndReimport();
            row["unityGuid"] = AssetDatabase.AssetPathToGUID(target);
        }

        BindCell("UIBattleDeploymentSlot", false);
        BindCell("UIBattleDeploymentHero", true);
        BindPage(bindings);
        AssetDatabase.SaveAssets();
        result["resourceMap"] = imports;

        return result.ToString();
    }

    /// <summary>Reads only the exact deployment script identity, imported root and one owned preview clone.</summary>
    /// <returns>Raw native and CLR identities without binding a VM or changing an asset.</returns>
    public static string InspectNative()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPaused
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Deployment readback requires stopped, idle edit mode.");

        string path = folder + "UIBattleDeployment.prefab";
        string before = Hash(path);
        string metaBefore = Hash(path + ".meta");
        var scripts = new JArray();
        foreach (string name in new[] { "UIBattleDeployment", "UIBattleDeploymentSlot",
            "UIBattleDeploymentHero", "UIBattleEntry" })
        {
            string scriptPath = "Assets/Scripts/Systems/Battle/UI/" + name + ".cs";
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            var scriptClass = script ? script.GetClass() : null;
            var clr = typeof(UIBattleDeployment).Assembly.GetType(name, false);
            string diskGuid = File.ReadAllLines(scriptPath + ".meta")
                .Single(line => line.StartsWith("guid: ", StringComparison.Ordinal)).Substring(6);
            scripts.Add(new JObject
            {
                ["path"] = scriptPath,
                ["sourceSha256"] = Hash(scriptPath),
                ["metaSha256"] = Hash(scriptPath + ".meta"),
                ["diskGuid"] = diskGuid,
                ["nativeGuid"] = AssetDatabase.AssetPathToGUID(scriptPath),
                ["diskGuidNativePath"] = AssetDatabase.GUIDToAssetPath(diskGuid),
                ["nativeScript"] = NativeObject(script),
                ["scriptClass"] = scriptClass?.AssemblyQualifiedName,
                ["scriptBaseType"] = scriptClass?.BaseType?.AssemblyQualifiedName,
                ["clrClass"] = clr?.AssemblyQualifiedName,
                ["sameScriptAndClrClass"] = scriptClass == clr
            });
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab)
            throw new InvalidOperationException("Exact deployment prefab is unavailable for readback.");

        var result = new JObject
        {
            ["measurementOnly"] = true,
            ["path"] = path,
            ["prefabSha256Before"] = before,
            ["metaSha256Before"] = metaBefore,
            ["scripts"] = scripts,
            ["actualClrAssembly"] = typeof(UIBattleDeployment).Assembly.FullName,
            ["actualClrAssemblyLocation"] = typeof(UIBattleDeployment).Assembly.Location,
            ["actualClrAssemblySha256"] = Hash(typeof(UIBattleDeployment).Assembly.Location),
            ["loadedDeploymentTypes"] = new JArray(AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UIBattleDeployment", false))
                .Where(type => type != null).Select(type => type.AssemblyQualifiedName)),
            ["asset"] = NativeDeploymentRoot(prefab)
        };

        var preview = EditorSceneManager.NewPreviewScene();
        GameObject clone = null;
        try
        {
            clone = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            if (!clone)
                throw new InvalidOperationException("Owned deployment preview clone was not created.");

            result["clone"] = NativeDeploymentRoot(clone);
        }
        finally
        {
            if (clone)
                Object.DestroyImmediate(clone);

            EditorSceneManager.ClosePreviewScene(preview);
        }

        result["prefabSha256After"] = Hash(path);
        result["metaSha256After"] = Hash(path + ".meta");
        if ((string)result["prefabSha256After"] != before || (string)result["metaSha256After"] != metaBefore)
            throw new InvalidOperationException("Readback changed the protected deployment prefab or metadata.");

        return result.ToString();
    }

    /// <summary>Reads the existing root components and every actual serialized deployment field.</summary>
    /// <param name="root">Exact imported asset or the owned preview clone.</param>
    /// <returns>Native component identities and reflected versus serialized values.</returns>
    private static JObject NativeDeploymentRoot(GameObject root)
    {
        var components = new JArray();
        foreach (var component in root.GetComponents<Component>())
        {
            var item = NativeObject(component);
            if (component is MonoBehaviour behaviour)
            {
                var script = MonoScript.FromMonoBehaviour(behaviour);
                item["script"] = NativeObject(script);
                item["scriptClass"] = script ? script.GetClass()?.AssemblyQualifiedName : null;
            }

            components.Add(item);
        }

        var widget = root.GetComponent<UIBattleDeployment>();
        var fields = new JArray();
        if (widget)
        {
            var serialized = new SerializedObject(widget);
            foreach (var field in typeof(UIBattleDeployment).GetFields(
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(field => field.GetCustomAttribute<SerializeField>() != null))
            {
                object value = field.GetValue(widget);
                var property = serialized.FindProperty(field.Name);
                var values = new JArray();
                if (value is Array array)
                {
                    foreach (object element in array)
                        values.Add(NativeDeploymentValue(element));
                }
                else
                    values.Add(NativeDeploymentValue(value));

                fields.Add(new JObject
                {
                    ["name"] = field.Name,
                    ["type"] = field.FieldType.AssemblyQualifiedName,
                    ["reflectionNull"] = value == null,
                    ["reflectionLength"] = value is Array items ? items.Length : -1,
                    ["serializedExists"] = property != null,
                    ["serializedType"] = property?.type,
                    ["serializedArraySize"] = property != null && property.isArray ? property.arraySize : -1,
                    ["values"] = values
                });
            }
        }

        return new JObject
        {
            ["root"] = NativeObject(root),
            ["components"] = components,
            ["deploymentComponentCount"] = root.GetComponents<UIBattleDeployment>().Length,
            ["selectedDeploymentComponent"] = NativeObject(widget),
            ["fields"] = fields
        };
    }

    /// <summary>Describes only a native object's identity and existing prefab correspondence.</summary>
    /// <param name="value">An observed asset, component or owned clone reference.</param>
    /// <returns>Identity data without serializing mutable Unity object internals.</returns>
    private static JObject NativeObject(Object value)
    {
        if (!value)
            return new JObject { ["missing"] = true };

        bool persistentId = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long fileId);
        Object source = null;
        if (value is GameObject || value is Component)
            source = PrefabUtility.GetCorrespondingObjectFromSource(value);

        var result = new JObject
        {
            ["instanceId"] = value.GetInstanceID(),
            ["name"] = value.name,
            ["type"] = value.GetType().AssemblyQualifiedName,
            ["assetPath"] = AssetDatabase.GetAssetPath(value),
            ["persistent"] = EditorUtility.IsPersistent(value),
            ["hasPersistentId"] = persistentId,
            ["guid"] = guid,
            ["fileId"] = fileId,
            ["sourceAssetPath"] = source ? AssetDatabase.GetAssetPath(source) : null
        };

        if (source && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
            source, out string sourceGuid, out long sourceFileId))
        {
            result["sourceGuid"] = sourceGuid;
            result["sourceFileId"] = sourceFileId;
        }

        return result;
    }

    /// <summary>Reads the scalar, source-vector or exact native reference stored in one deployment field.</summary>
    /// <param name="value">Current reflected field or array element.</param>
    /// <returns>Only its declared data without Unity object traversal.</returns>
    private static JToken NativeDeploymentValue(object value)
    {
        if (value is Object native)
            return NativeObject(native);
        if (value is Vector2 vector)
            return new JArray(vector.x, vector.y);

        return value == null ? JValue.CreateNull() : JToken.FromObject(value);
    }

    /// <summary>Applies native source colors, opacity, fonts and pivots to an imported reusable component.</summary>
    /// <param name="name">Formally generated source component prefab.</param>
    /// <param name="hero">Whether this is the virtual owned card.</param>
    private static void BindCell(string name, bool hero)
    {
        string path = folder + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ApplySource(root, name);
            var rect = (RectTransform)root.transform;
            var authored = JObject.Parse(File.ReadAllText(input + name + ".json"))["nodes"][0]["rect"];
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = rect.anchorMin;
            rect.sizeDelta = new Vector2((float)authored["width"], (float)authored["height"]);
            rect.anchoredPosition = Vector2.zero;
            rect.pivot = hero ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
            rect.localScale = Vector3.one;
            if (hero)
            {
                if (!root.GetComponent<UIBattleDeploymentHero>())
                    root.AddComponent<UIBattleDeploymentHero>();
                if (!root.GetComponent<FancyGridScrollViewCell>())
                    root.AddComponent<FancyGridScrollViewCell>();

                ButtonSurface(root);
            }
            else
            {
                if (!root.GetComponent<UIBattleDeploymentSlot>())
                    root.AddComponent<UIBattleDeploymentSlot>();

                var body = root.GetComponentsInChildren<RectTransform>(true).Single(item => item.name == "Body");
                Stretch(body);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        RequireMetadata(path, name, "VM" + name.Substring(2));
    }

    /// <summary>Creates fifteen fixed original slots and binds the existing four-column virtual list.</summary>
    /// <param name="bindings">Source-identified six-hero appearance inputs.</param>
    private static void BindPage(JObject bindings)
    {
        string path = folder + "UIBattleDeployment.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ApplySource(root, "UIBattleDeployment");
            var ui = root.GetComponent<UIBattleDeployment>();
            if (!ui)
                ui = root.AddComponent<UIBattleDeployment>();
            var nodes = root.GetComponentsInChildren<Transform>(true).GroupBy(item => item.name)
                .ToDictionary(group => group.Key, group => group.First());
            Stretch((RectTransform)nodes["InputBlock"]);
            nodes["InputBlock"].GetComponent<Image>().raycastTarget = true;
            nodes["InputBlock"].GetComponent<Image>().color = Color.clear;
            Anchor((RectTransform)nodes["OwnedPanel"], 880.5f, 211.5f);
            Anchor((RectTransform)nodes["OwnedFrame"], 925.5f, 362.5f);
            Anchor((RectTransform)nodes["HeroViewport"], 937.5f, 370.5f);
            foreach (string name in new[] { "Heroes", "HeroesContent" })
                Stretch((RectTransform)nodes[name]);

            foreach (string name in new[] { "AllClick", "TankClick", "CaptainClick", "RangerClick",
                "MageClick", "HealerClick", "FastClick", "Feedback", "Footer" })
            {
                var rect = (RectTransform)nodes[name];
                float sourceY = -rect.anchoredPosition.y;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 1920f - sourceY);
            }

            var slots = nodes["Slots"];
            foreach (Transform child in slots.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            var template = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "UIBattleDeploymentSlot.prefab");
            for (int index = 0; index < 15; index++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(template, slots);
                instance.name = "DeploymentSlot" + index;
                var rect = (RectTransform)instance.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(41.25f + index % 5 * 199.5f, -index / 5 * 175.5f);
            }

            var viewport = nodes["Heroes"].gameObject;
            var surface = viewport.GetComponent<Image>();
            if (!surface)
                surface = viewport.AddComponent<Image>();
            surface.color = Color.clear;
            surface.raycastTarget = true;
            if (!viewport.GetComponent<RectMask2D>())
                viewport.AddComponent<RectMask2D>();

            ((RectTransform)nodes["HeroesContent"]).pivot = new Vector2(0.5f, 0.5f);
            var scroller = viewport.GetComponent<FancyScrollView.Scroller>();
            if (!scroller)
                scroller = viewport.AddComponent<FancyScrollView.Scroller>();

            var scrollData = new SerializedObject(scroller);
            scrollData.FindProperty("viewport").objectReferenceValue = nodes["Heroes"];
            scrollData.ApplyModifiedPropertiesWithoutUndo();
            scroller.SnapEnabled = false;

            var grid = MiniwowBattleDeploymentGridSetup.Bind(root, viewport);

            var gridData = new SerializedObject(grid);
            gridData.FindProperty("cellContainer").objectReferenceValue = nodes["HeroesContent"];
            gridData.FindProperty("cellPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                folder + "UIBattleDeploymentHero.prefab").GetComponent<FancyGridScrollViewCell>();
            gridData.FindProperty("startAxisCellCount").intValue = 4;
            gridData.FindProperty("cellSize").vector2Value = new Vector2(231f, 397.5f);
            gridData.FindProperty("startAxisSpacing").floatValue = 13.5f;
            gridData.FindProperty("spacing").floatValue = 25.5f;
            gridData.ApplyModifiedPropertiesWithoutUndo();
            var data = new SerializedObject(ui);
            var appearances = (JArray)bindings["appearances"];
            SetArray(data, "appearanceIds", appearances, (element, row) => element.intValue = (int)row["id"]);
            SetArray(data, "bodyPaths", appearances, (element, row) => element.stringValue = (string)row["BodyIcon"]);
            SetArray(data, "bodyNativeSizes", appearances, (element, row) => element.vector2Value =
                new Vector2((float)row["bodyNativeSize"][0], (float)row["bodyNativeSize"][1]));
            SetArray(data, "halfPaths", appearances, (element, row) => element.stringValue = (string)row["HalfIcon"]);
            SetArray(data, "cardFramePaths", appearances,
                (element, row) => element.stringValue = (string)row["cardFrame"]);
            SetArray(data, "nameBackingPaths", appearances,
                (element, row) => element.stringValue = (string)row["nameBacking"]);
            var countLabels = data.FindProperty("tradeCountLabels");
            string[] countNames = { "TankCount", "CaptainCount", "RangerCount", "MageCount", "HealerCount" };
            countLabels.arraySize = countNames.Length;
            for (int index = 0; index < countNames.Length; index++)
                countLabels.GetArrayElementAtIndex(index).objectReferenceValue =
                    nodes[countNames[index]].GetComponent<Text>();
            data.FindProperty("tradeTipLabel").objectReferenceValue = nodes["TradeTip"].GetComponent<Text>();
            var selections = data.FindProperty("filterSelections");
            string[] names = { "All", "Tank", "Captain", "Ranger", "Mage", "Healer" };
            selections.arraySize = names.Length;
            for (int index = 0; index < names.Length; index++)
                selections.GetArrayElementAtIndex(index).objectReferenceValue =
                    nodes[names[index] + "FilterSelection"].gameObject;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        RequireMetadata(path, "UIBattleDeployment", "VMBattleDeployment");
    }

    /// <summary>Restores source-only fields intentionally preserved beside the formal UGUI rectangles.</summary>
    /// <param name="root">Loaded formally imported prefab.</param>
    /// <param name="name">Frozen source input name.</param>
    private static void ApplySource(GameObject root, string name)
    {
        var source = JObject.Parse(File.ReadAllText(input + name + ".json"));
        var nodes = root.GetComponentsInChildren<Transform>(true).GroupBy(item => item.name)
                .ToDictionary(group => group.Key, group => group.First());
        var regular = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        var decorative = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = false;
            if (graphic is Image image && !image.sprite)
                image.color = Color.clear;
        }
        foreach (var button in root.GetComponentsInChildren<Button>(true))
            ButtonSurface(button.gameObject);

        void Apply(JToken row, float parentX, float parentY)
        {
            var sourceRect = row["rect"];
            float sourceX = (float)sourceRect["x"];
            float sourceY = (float)sourceRect["y"];
            if (nodes.TryGetValue((string)row["name"], out var target))
            {
                if (target != root.transform)
                {
                    var rect = (RectTransform)target;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = rect.anchorMin;
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(sourceX - parentX, -(sourceY - parentY));
                    rect.sizeDelta = new Vector2((float)sourceRect["width"], (float)sourceRect["height"]);
                    rect.localScale = Vector3.one;
                }
                var image = target.GetComponent<Image>();
                if (image)
                {
                    Color color = Color.white;
                    if (row["sourceColor"] is JArray rgba)
                        color = new Color32((byte)rgba[0], (byte)rgba[1], (byte)rgba[2], (byte)rgba[3]);
                    color.a *= (float?)row["sourceAlpha"] ?? 1f;
                    image.color = (string)row["element"] == "Button" && !image.sprite ? Color.clear : color;
                    int flip = (int?)row["sourceFlip"] ?? 0;
                    if (image.sprite && image.sprite.border != Vector4.zero)
                        image.type = Image.Type.Sliced;
                    if (flip != 0)
                    {
                        target.localScale = new Vector3((flip & 1) == 0 ? 1f : -1f,
                            (flip & 2) == 0 ? 1f : -1f, 1f);
                        var rect = (RectTransform)target;
                        rect.anchoredPosition += new Vector2((flip & 1) == 0 ? 0f : rect.sizeDelta.x,
                            (flip & 2) == 0 ? 0f : -rect.sizeDelta.y);
                    }
                }
                var text = target.GetComponent<Text>();
                if (text)
                {
                    text.font = (string)row["sourceTextFormat"]?["font"] == "HanYiJingKai"
                        ? decorative : regular;
                    text.supportRichText = true;
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                    if (row["sourceTextFormat"]?["outline"] is JArray stroke)
                    {
                        var outline = target.GetComponent<Outline>();
                        if (!outline)
                            outline = target.gameObject.AddComponent<Outline>();
                        var rgba = stroke[0];
                        outline.effectColor = new Color32((byte)rgba[0], (byte)rgba[1],
                            (byte)rgba[2], (byte)rgba[3]);
                        float scale = (float)row["text"]["fontSize"] / (float)row["sourceTextFormat"]["size"];
                        float width = (float)stroke[1] * scale;
                        outline.effectDistance = new Vector2(width, -width);
                        outline.useGraphicAlpha = true;
                    }
                }
            }
            foreach (var child in row["children"] ?? new JArray())
                Apply(child, sourceX, sourceY);
        }
        Apply(source["nodes"][0], 0f, 0f);
    }

    /// <summary>Creates a real transparent raycast surface without obscuring original child art.</summary>
    /// <param name="root">Native button root.</param>
    private static void ButtonSurface(GameObject root)
    {
        var button = root.GetComponent<Button>();
        if (!button)
            button = root.AddComponent<Button>();
        var surface = root.GetComponent<Image>();
        if (!surface)
            surface = root.AddComponent<Image>();
        if (!surface.sprite)
            surface.color = Color.clear;
        surface.raycastTarget = true;
        button.targetGraphic = surface;
        button.transition = Selectable.Transition.None;
    }

    /// <summary>Stretches a native rectangle to its parent.</summary>
    /// <param name="rect">Native child rectangle.</param>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Retains source horizontal gutters while stretching only its middle vertical section.</summary>
    /// <param name="rect">Original middle section.</param>
    /// <param name="top">Original top inset.</param>
    /// <param name="bottom">Original bottom inset.</param>
    private static void Anchor(RectTransform rect, float top, float bottom)
    {
        float left = rect.anchoredPosition.x;
        float right = 1080f - left - rect.sizeDelta.x;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    /// <summary>Assigns one source-identified serialized appearance array.</summary>
    /// <param name="data">Native widget serialization.</param>
    /// <param name="field">Private serialized array name.</param>
    /// <param name="rows">Exact original identity rows.</param>
    /// <param name="assign">Typed serialized-value assignment.</param>
    private static void SetArray(SerializedObject data, string field, JArray rows,
        Action<SerializedProperty, JToken> assign)
    {
        var array = data.FindProperty(field);
        array.arraySize = rows.Count;
        for (int index = 0; index < rows.Count; index++)
            assign(array.GetArrayElementAtIndex(index), rows[index]);
    }

    /// <summary>Checks source-derived bytes before reusing an installed sprite without importer changes.</summary>
    /// <param name="path">Actual installed native image.</param>
    /// <returns>Lowercase SHA256 of the existing file.</returns>
    private static string Hash(string path)
    {
        using (var algorithm = System.Security.Cryptography.SHA256.Create())
            return string.Concat(algorithm.ComputeHash(File.ReadAllBytes(path)).Select(value => value.ToString("x2")));
    }

    /// <summary>Uses the target framework's formal Metadata generator and fails on every missing binding.</summary>
    /// <param name="path">Saved native prefab.</param>
    /// <param name="ui">Widget type.</param>
    /// <param name="vm">Generated view-model type.</param>
    private static void RequireMetadata(string path, string ui, string vm)
    {
        var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, ui, vm, true));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());

        result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, ui, vm, false));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());
    }
}
