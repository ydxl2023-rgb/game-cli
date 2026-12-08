using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the recovered native explorer markers and explicit footer selection bindings.</summary>
public static class MiniwowBattleMapExplorerSetup
{
    /// <summary>Original component records and padded source pixels.</summary>
    private const string evidence = "../tools/first-battle/fidelity/exact/";

    /// <summary>Source-pixel to authored canvas-unit conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Assets imported once during the current authoring transaction.</summary>
    private static readonly Dictionary<string, Sprite> imported = new Dictionary<string, Sprite>();

    /// <summary>Plans or installs actual map presentation without altering exploration transactions.</summary>
    /// <param name="dryRun">Whether to inspect source inputs without importing or saving assets.</param>
    /// <returns>Source identities and authored serialized-binding evidence.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "map-explorer-assets/sources.json"));
        var binding = JObject.Parse(File.ReadAllText(evidence + "map-explorer-assets/binding.json"));
        var result = new JObject
        {
            ["dryRun"] = dryRun,
            ["sourceComponent"] = source["sourceComponent"],
            ["portraits"] = binding["portraits"].DeepClone(),
            ["nativeFrameCount"] = source["clips"].Sum(item => item["native"]["frames"].Count())
        };
        if (dryRun)
            return result.ToString();

        const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            Apply(root);
            result["markers"] = new JArray(root.GetComponentsInChildren<BattleMapExplorerView>(true)
                .Select(item => AnimationUtility.CalculateTransformPath(item.transform, root.transform)));
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();

        return result.ToString();
    }

    /// <summary>Updates supported identity artwork without rebuilding map nodes or dispatch slots.</summary>
    /// <param name="dryRun">Whether to validate and report without importing or saving assets.</param>
    /// <returns>Identity, GUID and untouched-field preservation evidence.</returns>
    public static string InstallIdentities(bool dryRun)
    {
        const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";
        var binding = JObject.Parse(File.ReadAllText(evidence + "map-explorer-assets/binding.json"));
        var rows = binding["portraits"];
        foreach (var row in rows)
        {
            string rawSource = evidence + "map-explorer-assets/" + (string)row["output"];
            string rawDestination = "Assets/Data/Widgets/Common/Icons/" + (string)row["output"];
            if (!File.Exists(rawSource))
                throw new FileNotFoundException("Missing original padded map portrait.", rawSource);
            if (File.Exists(rawDestination)
                && !File.ReadAllBytes(rawSource).SequenceEqual(File.ReadAllBytes(rawDestination)))
                throw new InvalidDataException("Existing padded map portrait differs from its original source: "
                    + rawDestination);
            if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)row["footerPath"])
                || !AssetDatabase.LoadAssetAtPath<Sprite>((string)row["qualityFramePath"]))
                throw new InvalidDataException("Missing source-verified footer portrait or quality backing: "
                    + row["heroId"]);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(page);
        var previous = new SerializedObject(prefab.GetComponent<BattleMapRosterView>());
        var result = new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["prefab"] = page,
            ["guid"] = AssetDatabase.AssetPathToGUID(page),
            ["mapping"] = rows.DeepClone(),
            ["slotCount"] = previous.FindProperty("occupied").arraySize,
            ["markerCount"] = previous.FindProperty("markers").arraySize
        };
        if (dryRun)
            return result.ToString();

        imported.Clear();
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var roster = root.GetComponent<BattleMapRosterView>();
            var before = (JObject)JObject.Parse(EditorJsonUtility.ToJson(roster))["MonoBehaviour"];
            var data = new SerializedObject(roster);
            var changed = new[] { "modelIds", "portraits", "rawPortraits", "portraitQualities",
                "backings", "portraitBackings" };
            foreach (string field in changed)
                data.FindProperty(field).arraySize = field == "backings"
                    ? data.FindProperty("occupied").arraySize : rows.Count();
            for (int index = 0; index < rows.Count(); index++)
            {
                var row = rows[index];
                string rawPath = "Assets/Data/Widgets/Common/Icons/" + (string)row["output"];
                var raw = AssetDatabase.LoadAssetAtPath<Sprite>(rawPath);
                if (!raw)
                    raw = Import((string)row["output"], rawPath);

                data.FindProperty("modelIds").GetArrayElementAtIndex(index).intValue = (int)row["heroId"];
                data.FindProperty("portraits").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["footerPath"]);
                data.FindProperty("rawPortraits").GetArrayElementAtIndex(index).objectReferenceValue = raw;
                data.FindProperty("portraitQualities").GetArrayElementAtIndex(index).intValue = (int)row["quality"];
                data.FindProperty("portraitBackings").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["qualityFramePath"]);
            }
            for (int index = 0; index < data.FindProperty("occupied").arraySize; index++)
            {
                var occupied = (GameObject)data.FindProperty("occupied").GetArrayElementAtIndex(index)
                    .objectReferenceValue;
                data.FindProperty("backings").GetArrayElementAtIndex(index).objectReferenceValue =
                    occupied.transform.Find("Frame").GetComponent<Image>();
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var after = (JObject)JObject.Parse(EditorJsonUtility.ToJson(roster))["MonoBehaviour"];
            foreach (string field in changed)
            {
                before.Remove(field);
                after.Remove(field);
            }
            File.WriteAllText("Library/GameCLI/InnSystem/map-identity-preservation.json", new JObject
            {
                ["before"] = before.DeepClone(),
                ["after"] = after.DeepClone()
            }.ToString());
            if (!JToken.DeepEquals(before, after))
                throw new InvalidDataException("Identity-only map author changed an unrelated roster field.");

            result["untouchedRosterFieldsPreserved"] = true;
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return result.ToString();
    }

    /// <summary>Reapplies original markers after the existing map author regenerates its footer.</summary>
    /// <param name="root">Loaded actual map prefab contents.</param>
    public static void Apply(GameObject root)
    {
        imported.Clear();
        var source = JObject.Parse(File.ReadAllText(evidence + "map-explorer-assets/sources.json"));
        var binding = JObject.Parse(File.ReadAllText(evidence + "map-explorer-assets/binding.json"));
        var profile = JArray.Parse(File.ReadAllText(evidence + "map-profile-source.json"))
            .Single(item => (string)item["name"] == "ExploreHeroCom");
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .GroupBy(item => item.name).ToDictionary(group => group.Key, group => group.First());
        nodes["PlayerMarker"].gameObject.SetActive(false);
        nodes["MapGlow"].gameObject.SetActive(false);
        var owner = nodes["MapMotion_HeroLayer"];
        var mount = Rect("MapNativeExplorers", owner, 0, 0, 720, 1600);
        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["assets"])
        {
            string name = (string)asset["output"];
            bool shared = ((string)asset["source"]).Contains("/Common/")
                || ((string)asset["source"]).Contains("/CommonIcon/")
                || (string)asset["node"]["sourceName"] == "common_bg_27";
            string destination = shared ? "Assets/Data/Widgets/Common/Icons/" + name
                : "Assets/Data/Widgets/BattleEntry/MapExplorer/" + name;
            sprites.Add((string)asset["node"]["name"], Import(name, destination));
        }
        var segment = Import((string)source["actionPower"]["nativeItem"]["output"],
            "Assets/Data/Widgets/BattleEntry/MapExplorer/action_power_segment.png");
        var roster = root.GetComponent<BattleMapRosterView>();
        var rosterData = new SerializedObject(roster);
        rosterData.FindProperty("rawPortraits").arraySize = binding["portraits"].Count();
        rosterData.FindProperty("portraitQualities").arraySize = binding["portraits"].Count();
        for (int index = 0; index < binding["portraits"].Count(); index++)
        {
            var row = binding["portraits"][index];
            if (rosterData.FindProperty("modelIds").GetArrayElementAtIndex(index).intValue != (int)row["heroId"])
                throw new InvalidDataException("Native marker and footer model order differ.");
            rosterData.FindProperty("rawPortraits").GetArrayElementAtIndex(index).objectReferenceValue =
                Import((string)row["output"], "Assets/Data/Widgets/Common/Icons/" + (string)row["output"]);
            rosterData.FindProperty("portraitQualities").GetArrayElementAtIndex(index).intValue = (int)row["quality"];
        }
        rosterData.FindProperty("markers").arraySize = 6;
        for (int index = 0; index < 6; index++)
        {
            var marker = Rect("Explorer" + index, mount, 345, 698, 90, 93);
            marker.pivot = new Vector2(.5f, 0);
            var view = marker.GetComponent<BattleMapExplorerView>();
            if (!view) view = marker.gameObject.AddComponent<BattleMapExplorerView>();
            var data = new SerializedObject(view);
            data.FindProperty("marker").objectReferenceValue = marker;
            data.FindProperty("units").floatValue = units;
            data.FindProperty("qualities").arraySize = 5;
            data.FindProperty("professions").arraySize = 5;
            data.FindProperty("selectedDecorations").arraySize = 2;
            data.FindProperty("actionPower").arraySize = 5;
            data.FindProperty("clips").arraySize = 5;
            int selectedIndex = 0;
            int clipIndex = 0;
            foreach (var child in profile["children"])
            {
                string name = (string)child["name"];
                int kind = (int)child["kind"];
                if (kind == 0)
                {
                    var asset = source["assets"].Single(item => (string)item["node"]["name"] == name);
                    var image = Picture(name, marker, sprites[name], child, asset["size"]);
                    foreach (var gear in child["gears"].Where(item => (int)item["kind"] == 0))
                    {
                        int controller = (int)gear["controller"];
                        string pageId = (string)gear["pages"][0];
                        var pages = source["controllers"][controller]["pages"].ToArray();
                        int pageIndex = Array.FindIndex(pages, item => (string)item[0] == pageId);
                        string field = controller == 0 ? "professions" : controller == 3 ? "qualities"
                            : "selectedDecorations";
                        int targetIndex = controller == 1 ? selectedIndex++ : pageIndex;
                        data.FindProperty(field).GetArrayElementAtIndex(targetIndex).objectReferenceValue =
                            image.gameObject;
                    }
                }
                else if (kind == 1)
                {
                    var clip = source["clips"].Single(item => (string)item["node"]["name"] == name);
                    var native = clip["native"];
                    var image = Picture(name, marker, null, child, child["sourceSize"]);
                    var clipData = data.FindProperty("clips").GetArrayElementAtIndex(clipIndex++);
                    string statePage = (string)child["gears"][0]["pages"][0];
                    var pages = source["controllers"][2]["pages"].ToArray();
                    clipData.FindPropertyRelative("state").enumValueIndex =
                        Array.FindIndex(pages, item => (string)item[0] == statePage);
                    clipData.FindPropertyRelative("target").objectReferenceValue = image;
                    var frames = native["frames"].ToArray();
                    clipData.FindPropertyRelative("frames").arraySize = frames.Length;
                    clipData.FindPropertyRelative("durations").arraySize = frames.Length;
                    for (int frameIndex = 0; frameIndex < frames.Length; frameIndex++)
                    {
                        string output = (string)frames[frameIndex]["output"];
                        clipData.FindPropertyRelative("frames").GetArrayElementAtIndex(frameIndex)
                            .objectReferenceValue = Import(output, "Assets/Data/Widgets/BattleEntry/MapExplorer/" + output);
                        clipData.FindPropertyRelative("durations").GetArrayElementAtIndex(frameIndex).floatValue =
                            ((float)native["intervalMs"] + (float)frames[frameIndex]["addDelayMs"]) / 1000;
                    }
                }
                else if (name == "icon")
                {
                    var image = Picture(name, marker,
                        (Sprite)rosterData.FindProperty("rawPortraits").GetArrayElementAtIndex(0).objectReferenceValue,
                        child, child["size"]);
                    data.FindProperty("portrait").objectReferenceValue = image;
                }
                else if (name == "ActionPower")
                {
                    var list = Rect(name, marker, (float)child["x"], (float)child["y"], 59, 5);
                    for (int power = 0; power < 5; power++)
                    {
                        var segmentRect = Rect("Segment" + power, list, power * 12, 0, 10, 5);
                        var part = segmentRect.GetComponent<Image>();
                        if (!part) part = segmentRect.gameObject.AddComponent<Image>();
                        part.sprite = segment;
                        part.raycastTarget = false;
                        data.FindProperty("actionPower").GetArrayElementAtIndex(power).objectReferenceValue = part.gameObject;
                    }
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var hit = marker.GetComponent<Image>();
            if (!hit) hit = marker.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = marker.GetComponent<Button>();
            if (!button) button = marker.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            for (int listener = button.onClick.GetPersistentEventCount() - 1; listener >= 0; listener--)
                UnityEventTools.RemovePersistentListener(button.onClick, listener);
            UnityEventTools.AddPersistentListener(button.onClick, view.Select);
            marker.gameObject.SetActive(false);
            rosterData.FindProperty("markers").GetArrayElementAtIndex(index).objectReferenceValue = view;
            var occupied = (GameObject)rosterData.FindProperty("occupied").GetArrayElementAtIndex(index)
                .objectReferenceValue;
            occupied.name = "MapExplorerSelect" + index;
            foreach (var graphic in occupied.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            var footerHit = occupied.GetComponent<Image>();
            if (!footerHit) footerHit = occupied.AddComponent<Image>();
            footerHit.color = Color.clear;
            footerHit.raycastTarget = true;
            var footerButton = occupied.GetComponent<Button>();
            if (!footerButton) footerButton = occupied.AddComponent<Button>();
            footerButton.transition = Selectable.Transition.None;
            footerButton.targetGraphic = footerHit;
            var selector = occupied.GetComponent<BattleMapRosterSelection>();
            if (!selector) selector = occupied.AddComponent<BattleMapRosterSelection>();
            var selectorData = new SerializedObject(selector);
            selectorData.FindProperty("roster").objectReferenceValue = roster;
            selectorData.FindProperty("slot").intValue = index;
            selectorData.ApplyModifiedPropertiesWithoutUndo();
            for (int listener = footerButton.onClick.GetPersistentEventCount() - 1; listener >= 0; listener--)
                UnityEventTools.RemovePersistentListener(footerButton.onClick, listener);
            UnityEventTools.AddPersistentListener(footerButton.onClick, selector.Select);
        }
        rosterData.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads actual source-data projection and rendered marker fields without committing state.</summary>
    /// <returns>Current real excursion, selected identity and actual authored geometry.</returns>
    public static string RuntimeAudit()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var saved = home.village.Snapshot();
        var actual = explore.CaptureMapHeroes(saved, DateTime.UtcNow.Ticks);
        var result = new JObject
        {
            ["phase"] = saved.explore.phase.ToString(),
            ["energy"] = saved.energyPercent,
            ["health"] = saved.healthPercent,
            ["actual"] = new JArray(actual.Select(hero => new JObject
            {
                ["heroId"] = hero.heroId,
                ["areaId"] = hero.areaId,
                ["state"] = hero.state.ToString(),
                ["position"] = new JArray(hero.position.x, hero.position.y),
                ["stamina"] = hero.stamina,
                ["capacity"] = hero.staminaCapacity
            }))
        };
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var page))
            return result.ToString();

        var roster = page.GetComponent<BattleMapRosterView>();
        var rosterData = new SerializedObject(roster);
        var occupied = rosterData.FindProperty("occupied");
        result["occupied"] = new JArray(Enumerable.Range(0, occupied.arraySize).Select(index =>
            ((GameObject)occupied.GetArrayElementAtIndex(index).objectReferenceValue).activeSelf));
        result["selectedId"] = (int)typeof(BattleMapRosterView).GetField("selectedId",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(roster);
        result["markers"] = new JArray(page.GetComponentsInChildren<BattleMapExplorerView>(true).Select(view =>
        {
            var data = new SerializedObject(view);
            var marker = (RectTransform)data.FindProperty("marker").objectReferenceValue;
            var portrait = (Image)data.FindProperty("portrait").objectReferenceValue;
            var segments = data.FindProperty("actionPower");
            return new JObject
            {
                ["name"] = view.name,
                ["active"] = view.gameObject.activeInHierarchy,
                ["position"] = new JArray(marker.anchoredPosition.x, marker.anchoredPosition.y),
                ["pivot"] = new JArray(marker.pivot.x, marker.pivot.y),
                ["portrait"] = AssetDatabase.GetAssetPath(portrait.sprite),
                ["powerCount"] = Enumerable.Range(0, segments.arraySize).Count(index =>
                    ((GameObject)segments.GetArrayElementAtIndex(index).objectReferenceValue).activeSelf),
                ["activeImages"] = new JArray(view.GetComponentsInChildren<Image>()
                    .Where(image => image.gameObject.activeInHierarchy && image.sprite)
                    .Select(image => new JObject { ["name"] = image.name,
                        ["sprite"] = AssetDatabase.GetAssetPath(image.sprite) }))
            };
        }));

        return result.ToString();
    }

    /// <summary>Shows detached presentation samples; it does not dispatch heroes or mutate any save.</summary>
    /// <param name="state">Native source activity-controller index.</param>
    /// <returns>The actual rendered presentation audit, explicitly marked as synthetic.</returns>
    public static string SamplePresentation(int state)
    {
        if (!Enum.IsDefined(typeof(ExploreMapHeroState), state))
            throw new InvalidDataException("Invalid native marker sample activity.");
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var page))
            throw new InvalidOperationException("Open the actual map before sampling its presentation.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ids = home.village.heroes.GetHeroIds();
        var actual = ids.Select((identity, index) => new ExploreMapHeroSnapshot
        {
            heroId = identity,
            areaId = Config.Excel.battleEntryConfig[page.DisplayedStage()].AreaID,
            position = new Vector2(245 + index * 125, 650 + index * 60),
            state = (ExploreMapHeroState)state,
            stamina = new[] { 0, 59, 100 }[index],
            staminaCapacity = 100
        }).ToArray();
        page.InvalidateRoster(home.village.heroes, actual,
            Config.Excel.battleEntryConfig[page.DisplayedStage()].AreaID);
        var audit = JObject.Parse(RuntimeAudit());
        audit["syntheticPresentationOnly"] = true;

        return audit.ToString();
    }

    /// <summary>Checks real journey eligibility, reload-stable projection and energy ownership on detached saves.</summary>
    /// <returns>Retained snapshots from actual excursion transitions without persistent writes.</returns>
    public static string VerifyProjection()
    {
        var definition = Config.Excel.exploreJourneyConfig.Values.Single();
        var rules = new ExploreEntity();
        var saved = new HomeVillageSave
        {
            heroId = definition.HeroID,
            recovery = HeroRecoveryPhase.Complete,
            energyPercent = 59,
            healthPercent = 100
        };
        saved.recruit.heroes.UnionWith(new[] { 129, 133 });
        saved.receipts.Add(definition.RequiredTaskID);
        long now = DateTime.UtcNow.Ticks;
        var cases = new JArray();
        Check(rules.CaptureMapHeroes(saved, now).Length == 0, "Ownership is not dispatch");
        Check(rules.Begin(saved, definition), "Actual eligible departure accepted");
        Check(rules.CaptureMapHeroes(saved, now).Length == 0, "World arrival is required");
        Check(rules.Arrive(saved, definition, now), "Actual world arrival accepted");
        var moving = rules.CaptureMapHeroes(saved, now + TimeSpan.TicksPerSecond);
        Check(moving.Length == 1 && moving[0].heroId == definition.HeroID, "Only the actual traveler is projected");
        Check(moving[0].state == ExploreMapHeroState.Move && moving[0].stamina == 59,
            "Travel state uses actual energy rather than full health");
        cases.Add(JObject.FromObject(new { phase = saved.explore.phase.ToString(), count = moving.Length,
            x = moving[0].position.x, y = moving[0].position.y, stamina = moving[0].stamina }));
        string before = Newtonsoft.Json.JsonConvert.SerializeObject(saved);
        var reloaded = Newtonsoft.Json.JsonConvert.DeserializeObject<HomeVillageSave>(before);
        var repeated = rules.CaptureMapHeroes(reloaded, now + TimeSpan.TicksPerSecond);
        Check(moving[0].position == repeated[0].position, "Reload preserves actual journey position");
        Check(before == Newtonsoft.Json.JsonConvert.SerializeObject(saved), "Presentation queries do not mutate save");
        Check(rules.Advance(saved, definition, saved.explore.endTicks), "Actual travel deadline enters event");
        var executing = rules.CaptureMapHeroes(saved, saved.explore.endTicks - 1);
        Check(executing.Length == 1 && executing[0].state == ExploreMapHeroState.Herb,
            "Configured original herb event selects its native controller");
        cases.Add(JObject.FromObject(new { phase = saved.explore.phase.ToString(),
            state = executing[0].state.ToString(), x = executing[0].position.x, y = executing[0].position.y }));
        Check(rules.Advance(saved, definition, saved.explore.endTicks), "Actual event deadline starts return");
        Check(rules.CaptureMapHeroes(saved, now).Length == 0, "Returned excursion is not still exploring");
        rules.Destroy();

        return new JObject { ["passed"] = true, ["persistentWrites"] = false, ["cases"] = cases }.ToString();
    }

    /// <summary>Imports original pixels through the formal Unity asset database.</summary>
    private static Sprite Import(string source, string destination)
    {
        if (imported.TryGetValue(destination, out var existing))
            return existing;

        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(evidence + "map-explorer-assets/" + source, destination, true);
        AssetDatabase.ImportAsset(destination);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100;
        importer.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(destination);
        imported.Add(destination, sprite);

        return sprite;
    }

    /// <summary>Reports a concrete development verification failure.</summary>
    private static void Check(bool passed, string requirement)
    {
        if (!passed) throw new InvalidOperationException(requirement);
    }

    /// <summary>Creates a child at original source geometry including native scale.</summary>
    private static Image Picture(string name, RectTransform owner, Sprite sprite, JToken source, JToken size)
    {
        var rect = Rect(name, owner, (float)source["x"], (float)source["y"], (float)size[0], (float)size[1]);
        var scale = source["scale"];
        if (scale != null) rect.localScale = new Vector3((float)scale[0], (float)scale[1], 1);
        var image = rect.GetComponent<Image>();
        if (!image) image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;

        return image;
    }

    /// <summary>Creates one explicitly authored native rectangle.</summary>
    private static RectTransform Rect(string name, RectTransform owner, float x, float y, float width, float height)
    {
        var existing = owner.Find(name);
        var rect = existing ? (RectTransform)existing
            : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(owner, false);
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y) * units;
        rect.sizeDelta = new Vector2(width, height) * units;

        return rect;
    }
}
