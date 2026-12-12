using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Repairs only reviewed original statistics resources and their shared result-page consumers.</summary>
public static class MiniwowBattleStatisticsResourceSetup
{
    /// <summary>Independent exact source delta, leaving the original89-image catalog unchanged.</summary>
    private const string requestPath = "../tools/battle-system/assets/statistics-resources-01/request.json";

    /// <summary>Original source overrides, existing sprite identities and six bounded prefab targets.</summary>
    private const string requestHash = "14b51af2b9e078fcd58fb0def77644c106c31aba28cb8f0e4bab63d1cb713fb7";

    /// <summary>Actual affected Widget types including shared inactive nested prototypes.</summary>
    private static readonly Type[] types = { typeof(UIBattleStatistics), typeof(UIBattleStatisticHero),
        typeof(UIBattleRandomHero), typeof(UIBattleRandomOutcome), typeof(UIBattleRandomTeam) };

    /// <summary>Runs the existing settlement queue's independent preview, apply or persisted verification.</summary>
    /// <param name="operation">Exact requested statistics-resources operation.</param>
    /// <returns>Actual native validation, Metadata dry-runs and owned negative controls.</returns>
    public static string Install(string operation)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Statistics repair requires the exclusive stopped idle Editor.");
        if (operation != "statistics-resources-preview" && operation != "statistics-resources-apply"
            && operation != "statistics-resources-verify")
            throw new InvalidDataException("Unknown statistics resource operation: " + operation);

        var request = ReadRequest();
        foreach (var row in ((JArray)request["bars"]).Concat(request["statuses"])
            .Concat(request["buttons"]).Concat(new[] { request["mask"] }))
            Sprite(row);
        var results = new JArray();
        foreach (var row in request["prefabs"])
        {
            string path = (string)row["path"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)row["guid"])
                throw new InvalidDataException("Statistics prefab GUID changed: " + path);

            var root = PrefabUtility.LoadPrefabContents(path);
            JArray metadataBefore;
            try
            {
                RequireTopology(root, row);
                metadataBefore = ExistingMetadata(root);
                if (operation == "statistics-resources-apply")
                {
                    foreach (var widget in Widgets(root))
                        Configure(widget);
                    Check(root, request);
                    if (!JToken.DeepEquals(metadataBefore, ExistingMetadata(root)))
                        throw new InvalidDataException("Statistics repair changed existing Metadata: " + path);
                    if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidDataException("Statistics prefab could not save: " + path);
                }
                else if (operation == "statistics-resources-preview")
                    results.Add(new JObject { ["path"] = path, ["topology"] = row["expected"].DeepClone() });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (operation == "statistics-resources-preview")
                continue;

            root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                RequireTopology(root, row);
                var existing = ExistingMetadata(root);
                if (!JToken.DeepEquals(metadataBefore, existing))
                    throw new InvalidDataException("Statistics Metadata changed after save/reload: " + path);

                var validated = Check(root, request);
                var negatives = new JArray();
                foreach (var widget in Widgets(root))
                    NegativeControls(widget, request, negatives);
                Check(root, request);
                results.Add(new JObject { ["path"] = path, ["afterSaveReload"] = validated,
                    ["negativeControls"] = negatives, ["existingMetadataBefore"] = metadataBefore,
                    ["existingMetadataAfterSaveReload"] = existing });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var metadata = new JArray();
            foreach (var widget in Widgets(asset))
            {
                // Scroll deliberately namespaces nested prototypes; their persisted references are authoritative.
                if (widget.transform != asset.transform)
                    continue;

                string name = widget.GetType().Name;
                string target = Relative(widget.transform, asset.transform);
                var result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(path, name,
                    "VM" + name.Substring(2), true, target));
                if (!(bool)result["ok"])
                    throw new InvalidDataException(result.ToString());

                metadata.Add(result);
            }
            ((JObject)results.Last)["metadataDryRuns"] = metadata;
            root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                RequireTopology(root, row);
                var existing = ExistingMetadata(root);
                if (!JToken.DeepEquals(metadataBefore, existing))
                    throw new InvalidDataException("Statistics Metadata changed after formal dry-run: " + path);

                ((JObject)results.Last)["afterMetadataDryReload"] = Check(root, request);
                ((JObject)results.Last)["existingMetadataAfterDryReload"] = existing;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return new JObject { ["ok"] = true, ["operation"] = operation, ["requestSha256"] = requestHash,
            ["prefabs"] = results, ["imports"] = 0 }.ToString();
    }

    /// <summary>Returns decoded generic GButton instance overrides without changing the sealed source catalog.</summary>
    /// <returns>Original title, selected title, icon and selected icon values.</returns>
    public static JArray ButtonOverrides()
    {
        return (JArray)ReadRequest()["buttonOverrides"];
    }

    /// <summary>Authors exact original category/status paths on their existing concrete Widget owners.</summary>
    /// <param name="widget">Actual statistics or random-result Widget.</param>
    public static void ConfigureStyles(Component widget)
    {
        var request = ReadRequest();
        string field = widget is UIBattleStatistics ? "barPaths" : "memberStatusPaths";
        string rows = widget is UIBattleStatistics ? "bars" : "statuses";
        var data = new SerializedObject(widget);
        var paths = data.FindProperty(field);
        paths.arraySize = 3;
        for (int index = 0; index < 3; index++)
            paths.GetArrayElementAtIndex(index).stringValue = (string)request[rows][index]["path"];
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Applies an original per-instance icon URL to its sole CommonButton loader image.</summary>
    /// <param name="button">Actual decoded CommonButton instance, preserving its original hit rectangle.</param>
    /// <param name="url">Original GButton instance icon URL read from binary block6.</param>
    public static void ApplyOriginalButtonIcon(Transform button, string url)
    {
        var row = ReadRequest()["buttons"].Single(value => (string)value["url"] == url);
        var icon = button.GetComponentsInChildren<Image>(true).Single(image => image.transform != button);
        icon.sprite = Sprite(row);
        icon.enabled = true;
        icon.rectTransform.anchorMin = Vector2.zero;
        icon.rectTransform.anchorMax = Vector2.one;
        icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
    }

    /// <summary>Keeps the actual original portrait rectangle coincident with its circular stencil.</summary>
    /// <param name="head">Metadata-bound actual hero image already parented under its original mask.</param>
    public static void ConfigureHead(Image head)
    {
        var mask = head.GetComponentInParent<Mask>(true);
        if (!mask || head.transform.parent != mask.transform)
            throw new InvalidDataException("Original portrait must be a direct child of its circular mask.");

        head.rectTransform.anchorMin = Vector2.zero;
        head.rectTransform.anchorMax = Vector2.one;
        head.rectTransform.offsetMin = head.rectTransform.offsetMax = Vector2.zero;
        head.rectTransform.localScale = Vector3.one;
    }

    /// <summary>Lets the native Slider own fill width without an added source sizeDelta.</summary>
    /// <param name="slider">Actual original statistic slider with its bound bar image.</param>
    public static void ConfigureBar(Slider slider)
    {
        slider.fillRect.offsetMin = slider.fillRect.offsetMax = Vector2.zero;
    }

    /// <summary>Reads only the exact reviewed independent native input.</summary>
    /// <returns>The original source-to-target resource and geometry correspondence.</returns>
    private static JObject ReadRequest()
    {
        if (Hash(requestPath) != requestHash)
            throw new InvalidDataException("Reviewed statistics source request changed.");

        return JObject.Parse(File.ReadAllText(requestPath));
    }

    /// <summary>Loads and verifies the actual persistent Sprite rather than accepting nonempty path strings.</summary>
    /// <param name="row">Exact original native pixel/GUID identity.</param>
    /// <returns>The real persistent native Sprite.</returns>
    private static Sprite Sprite(JToken row)
    {
        string path = (string)row["path"];
        if (Hash(path) != (string)row["sha256"] || Hash(path + ".meta") != (string)row["metaSha256"]
            || AssetDatabase.AssetPathToGUID(path) != (string)row["guid"])
            throw new InvalidDataException("Statistics Sprite identity changed: " + path);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite || sprite.rect.size != new Vector2((int)row["size"][0], (int)row["size"][1]))
            throw new InvalidDataException("Statistics native Sprite is missing or has different dimensions: " + path);

        return sprite;
    }

    /// <summary>Requires every affected concrete consumer, including nested inactive row prototypes.</summary>
    /// <param name="root">Owned isolated prefab contents.</param>
    /// <param name="row">Expected exact consumer counts for this actual prefab.</param>
    private static void RequireTopology(GameObject root, JToken row)
    {
        foreach (var type in types)
        {
            int count = root.GetComponentsInChildren(type, true).Length;
            int expected = (int?)row["expected"][type.Name] ?? 0;
            if (count != expected)
                throw new InvalidDataException("Statistics consumer count: " + row["path"] + "/" + type.Name
                    + " expected=" + expected + " actual=" + count);
        }
    }

    /// <summary>Enumerates only the explicit affected Widget types within one owned prefab.</summary>
    /// <param name="root">Actual root.</param>
    /// <returns>Concrete owners requiring resource validation.</returns>
    private static Component[] Widgets(GameObject root)
    {
        return types.SelectMany(type => root.GetComponentsInChildren(type, true)).ToArray();
    }

    /// <summary>Validates existing native references against each actual compiled VM, including scoped prototypes.</summary>
    /// <param name="root">One owned prefab contents root, never a global scene search.</param>
    /// <returns>Stable VM/GUID/binding/reference identities for exact roundtrip comparison.</returns>
    private static JArray ExistingMetadata(GameObject root)
    {
        var result = new JArray();
        foreach (var widget in Widgets(root))
        {
            var vm = widget.GetType().BaseType.GetGenericArguments().Single();
            var fields = vm.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(field => field.GetCustomAttribute<BindingAttribute>() != null).ToArray();
            var metadata = widget.GetComponents<Metadata>().Single();
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(metadata.classGuid));
            if (metadata.className != vm.FullName || !script || script.GetClass() != vm
                || metadata.metadatas.Count != fields.Length)
                throw Failure(widget, "MetadataIdentity");

            var bindings = new JArray();
            for (int index = 0; index < fields.Length; index++)
            {
                var field = fields[index];
                var binding = metadata.metadatas[index];
                string syncName = field.GetCustomAttribute<BindingAttribute>().name;
                if (string.IsNullOrEmpty(syncName))
                    syncName = field.FieldType == typeof(ButtonClick) ? nameof(SyncClick) : nameof(SyncVisible);
                var sync = typeof(SyncSprite).Assembly.GetType("Oathx.Widget." + syncName)
                    ?? typeof(SyncSlider).Assembly.GetType("Oathx.Widget." + syncName);
                string componentName = sync?.GetCustomAttribute<BindingAttribute>()?.name;
                var componentType = typeof(Image).Assembly.GetType("UnityEngine.UI." + componentName)
                    ?? typeof(RectTransform).Assembly.GetType("UnityEngine." + componentName);
                if (binding.name != field.Name || binding.type != syncName || sync == null
                    || !typeof(ISyncAction).IsAssignableFrom(sync) || componentType == null
                    || binding.targets == null || binding.components == null || binding.targets.Count != 1
                    || binding.components.Count != 1 || !binding.targets[0] || !binding.components[0]
                    || binding.components[0].gameObject != binding.targets[0]
                    || !componentType.IsInstanceOfType(binding.components[0])
                    || !MetadataOwnedBy(binding.targets[0].transform, widget.transform))
                    throw Failure(widget, "MetadataBinding/" + field.Name);

                bindings.Add(new JObject { ["field"] = field.Name, ["sync"] = syncName,
                    ["componentType"] = binding.components[0].GetType().FullName,
                    ["target"] = Relative(binding.targets[0].transform, root.transform),
                    ["componentIndex"] = Array.IndexOf(binding.components[0].GetComponents<Component>(),
                        binding.components[0]) });
            }
            result.Add(new JObject { ["owner"] = Relative(widget.transform, root.transform),
                ["vm"] = vm.FullName, ["classGuid"] = metadata.classGuid, ["bindings"] = bindings });
        }

        return result;
    }

    /// <summary>Requires an existing binding to remain inside its own Widget rather than a neighboring prototype.</summary>
    /// <param name="target">Actual serialized target.</param>
    /// <param name="owner">Actual Widget owner.</param>
    /// <returns>Whether no foreign Widget boundary occurs before reaching the real owner.</returns>
    private static bool MetadataOwnedBy(Transform target, Transform owner)
    {
        while (target && target != owner)
        {
            if (target.GetComponents<MonoBehaviour>().Any(component => component is IWidget))
                return false;

            target = target.parent;
        }

        return target == owner;
    }

    /// <summary>Repairs the bounded fields on one existing Widget, preserving all VM Metadata identities.</summary>
    /// <param name="widget">Actual existing consumer.</param>
    private static void Configure(Component widget)
    {
        if (widget is UIBattleStatistics || widget is UIBattleRandomOutcome)
            ConfigureStyles(widget);
        if (widget is UIBattleStatistics || widget is UIBattleRandomTeam)
        {
            bool statistics = widget is UIBattleStatistics;
            var button = Bound<Button>(widget, statistics ? "closeClick" : "statisticsClick");
            var source = ButtonOverrides().Single(row => (string)row["component"]
                == (statistics ? "BattleDataStatisticPage" : "TeamSettleCom")
                && (string)row["child"] == (statistics ? "closeBtn" : "statisticBtn"));
            ApplyOriginalButtonIcon(button.transform, (string)source["values"][2]);
        }
        if (widget is UIBattleStatisticHero || widget is UIBattleRandomHero)
            ConfigureHead(Bound<Image>(widget, "head"));
        if (widget is UIBattleStatisticHero)
            ConfigureBar(Bound<Slider>(widget, "progress"));
    }

    /// <summary>Checks each current consumer without skipping binding-only rows or inactive prototypes.</summary>
    /// <param name="root">Actual owned prefab.</param>
    /// <param name="request">Exact source input.</param>
    /// <returns>Actual persisted consumer and native Sprite checks.</returns>
    private static JArray Check(GameObject root, JObject request)
    {
        return new JArray(Widgets(root).Select(widget => CheckWidget(widget, request)));
    }

    /// <summary>Checks actual path values, loaded Sprite identities and original fill/mask/button geometry.</summary>
    /// <param name="widget">Concrete actual owner.</param>
    /// <param name="request">Exact source input.</param>
    /// <returns>One verified consumer record.</returns>
    private static JObject CheckWidget(Component widget, JObject request)
    {
        var result = new JObject { ["type"] = widget.GetType().Name, ["name"] = widget.name };
        if (widget is UIBattleStatistics || widget is UIBattleRandomOutcome)
        {
            string field = widget is UIBattleStatistics ? "barPaths" : "memberStatusPaths";
            string rows = widget is UIBattleStatistics ? "bars" : "statuses";
            var paths = new SerializedObject(widget).FindProperty(field);
            if (paths.arraySize != 3)
                throw Failure(widget, field);
            var sprites = new JArray();
            for (int index = 0; index < 3; index++)
            {
                if (paths.GetArrayElementAtIndex(index).stringValue != (string)request[rows][index]["path"])
                    throw Failure(widget, field + "[" + index + "]");
                sprites.Add(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(Sprite(request[rows][index]))));
            }
            result[field] = sprites;
        }
        if (widget is UIBattleStatistics || widget is UIBattleRandomTeam)
        {
            var button = Bound<Button>(widget, widget is UIBattleStatistics ? "closeClick" : "statisticsClick");
            var icon = button.GetComponentsInChildren<Image>(true).Single(image => image.transform != button.transform);
            var expected = request["buttons"][widget is UIBattleStatistics ? 0 : 1];
            if (!icon.enabled || icon.sprite != Sprite(expected) || icon.color.a <= 0
                || icon.rectTransform.offsetMin.sqrMagnitude > .001f
                || icon.rectTransform.offsetMax.sqrMagnitude > .001f)
                throw Failure(widget, "buttonIcon");
            result["buttonSprite"] = AssetDatabase.GetAssetPath(icon.sprite);
            result["buttonRect"] = new JArray(((RectTransform)button.transform).rect.width,
                ((RectTransform)button.transform).rect.height);
        }
        if (widget is UIBattleStatisticHero || widget is UIBattleRandomHero)
        {
            var head = Bound<Image>(widget, "head");
            var mask = head.GetComponentInParent<Mask>(true);
            if (!mask || !mask.enabled || !mask.GetComponent<Image>().enabled
                || head.transform.parent != mask.transform || mask.showMaskGraphic
                || mask.GetComponent<Image>().sprite != Sprite(request["mask"])
                || head.rectTransform.anchorMin != Vector2.zero || head.rectTransform.anchorMax != Vector2.one
                || head.rectTransform.offsetMin.sqrMagnitude > .001f
                || head.rectTransform.offsetMax.sqrMagnitude > .001f || head.transform.localScale != Vector3.one)
                throw Failure(widget, "headMaskGeometry");
            var headCorners = new Vector3[4];
            var maskCorners = new Vector3[4];
            head.rectTransform.GetWorldCorners(headCorners);
            ((RectTransform)mask.transform).GetWorldCorners(maskCorners);
            if (Enumerable.Range(0, 4).Any(index => Vector3.Distance(headCorners[index], maskCorners[index]) > .01f))
                throw Failure(widget, "headMaskGeometry");

            result["headMaskAligned"] = true;
            result["headCorners"] = new JArray(headCorners.Select(value => new JArray(value.x, value.y, value.z)));
            result["maskCorners"] = new JArray(maskCorners.Select(value => new JArray(value.x, value.y, value.z)));
        }
        if (widget is UIBattleStatisticHero)
        {
            var slider = Bound<Slider>(widget, "progress");
            var bar = Bound<Image>(widget, "bar");
            if (slider.fillRect != bar.rectTransform || slider.fillRect.parent != slider.transform
                || slider.fillRect.offsetMin.sqrMagnitude > .001f || slider.fillRect.offsetMax.sqrMagnitude > .001f)
                throw Failure(widget, "barFillGeometry");
            result["barFillAligned"] = true;
            result["barValue"] = slider.value;
            result["barFillRect"] = new JArray(slider.fillRect.rect.width, slider.fillRect.rect.height);
            result["barParentRect"] = new JArray(((RectTransform)slider.transform).rect.width,
                ((RectTransform)slider.transform).rect.height);
        }

        return result;
    }

    /// <summary>Executes an exact positive control then narrowly identified negative mutations on owned contents.</summary>
    /// <param name="widget">Already validated actual owner, never a scene-wide search result.</param>
    /// <param name="request">Exact input.</param>
    /// <param name="results">Raw negative identities.</param>
    private static void NegativeControls(Component widget, JObject request, JArray results)
    {
        if (widget is UIBattleStatistics || widget is UIBattleRandomOutcome)
        {
            string field = widget is UIBattleStatistics ? "barPaths" : "memberStatusPaths";

            Reject(widget, request, results, field + "[0]", () =>
            {
                var data = new SerializedObject(widget);
                data.FindProperty(field).GetArrayElementAtIndex(0).stringValue = string.Empty;
                data.ApplyModifiedPropertiesWithoutUndo();
            }, () => ConfigureStyles(widget));
        }
        if (widget is UIBattleStatistics || widget is UIBattleRandomTeam)
        {
            var button = Bound<Button>(widget, widget is UIBattleStatistics ? "closeClick" : "statisticsClick");
            var image = button.GetComponentsInChildren<Image>(true)
                .Single(value => value.transform != button.transform);
            var original = image.sprite;
            Reject(widget, request, results, "buttonIcon", () => image.sprite = null, () => image.sprite = original);
        }
        if (widget is UIBattleStatisticHero || widget is UIBattleRandomHero)
        {
            var head = Bound<Image>(widget, "head").rectTransform;
            var original = head.anchoredPosition;
            Reject(widget, request, results, "headMaskGeometry", () => head.anchoredPosition += Vector2.right,
                () => head.anchoredPosition = original);
        }
        if (widget is UIBattleStatisticHero)
        {
            var fill = Bound<Slider>(widget, "progress").fillRect;
            var original = fill.sizeDelta;
            Reject(widget, request, results, "barFillGeometry", () => fill.sizeDelta += Vector2.one,
                () => fill.sizeDelta = original);
        }
    }

    /// <summary>Accepts only the exact expected native rejection after a successful current positive check.</summary>
    /// <param name="widget">Owned concrete consumer.</param>
    /// <param name="request">Exact source input.</param>
    /// <param name="results">Actual identities.</param>
    /// <param name="reason">Exact field/geometry failure.</param>
    /// <param name="mutate">One owned in-memory mutation.</param>
    /// <param name="restore">Restores the original positive value without saving.</param>
    private static void Reject(Component widget, JObject request, JArray results, string reason,
        Action mutate, Action restore)
    {
        var positive = CheckWidget(widget, request);
        string expected = Failure(widget, reason).Message;
        bool rejected = false;
        try
        {
            mutate();
            try
            {
                CheckWidget(widget, request);
            }
            catch (InvalidDataException error) when (error.Message == expected)
            {
                rejected = true;
                results.Add(new JObject { ["positive"] = positive, ["expected"] = expected,
                    ["actual"] = error.Message, ["actualType"] = error.GetType().FullName });
            }
        }
        finally
        {
            restore();
        }
        if (!rejected)
            throw new InvalidDataException("Statistics negative control did not reject: " + expected);
        CheckWidget(widget, request);
    }

    /// <summary>Reads the exact persisted formal Metadata target, including prefixed nested row names.</summary>
    /// <typeparam name="T">Actual expected component type.</typeparam>
    /// <param name="widget">Actual Widget owner.</param>
    /// <param name="name">Declared original VM binding name.</param>
    /// <returns>One required native bound target.</returns>
    private static T Bound<T>(Component widget, string name) where T : Component
    {
        var metadata = widget.GetComponent<Metadata>();
        if (!metadata)
            throw Failure(widget, "Metadata");

        return metadata.metadatas.Single(field => field.name == name).components.OfType<T>().Single();
    }

    /// <summary>Produces stable rejection identities for real per-consumer negative controls.</summary>
    /// <param name="widget">Actual owner.</param>
    /// <param name="reason">Actual failing field.</param>
    /// <returns>The exact explicit source validation failure.</returns>
    private static InvalidDataException Failure(Component widget, string reason)
    {
        return new InvalidDataException(widget.GetType().Name + "/" + reason);
    }

    /// <summary>Locates an owned nested Metadata owner by its complete actual hierarchy.</summary>
    /// <param name="target">Actual owner.</param>
    /// <param name="root">Explicit prefab root.</param>
    /// <returns>Prefab-relative path or empty for the root itself.</returns>
    private static string Relative(Transform target, Transform root)
    {
        string path = string.Empty;
        while (target != root)
        {
            path = target.name + (path.Length == 0 ? string.Empty : "/" + path);
            target = target.parent;
        }

        return path;
    }

    /// <summary>Hashes existing source/native bytes without importing or rewriting them.</summary>
    /// <param name="path">Actual input path.</param>
    /// <returns>Full lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var algorithm = SHA256.Create())
            return BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
    }
}
