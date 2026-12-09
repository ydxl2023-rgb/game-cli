using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors recovered scene projection and original renderer transforms through native prefab APIs.</summary>
public static class MiniwowBattlePresentationSetup
{
    /// <summary>Inspected original scene, model transforms and formation inputs.</summary>
    private const string source = "../tools/first-battle/fidelity/presentation-source/layout.json";

    /// <summary>Original decoded group component, including native header geometry.</summary>
    private const string componentSource = "../tools/first-battle/fidelity/actor-layout-source/health-components.json";

    /// <summary>Original pixels expressed in the current native 1080 canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or applies the inspected projection without rebuilding unrelated presentation assets.</summary>
    /// <param name="dryRun">Whether to report original inputs without modifying assets.</param>
    /// <returns>Original inputs and actual persisted native page and room bindings.</returns>
    public static string Install(bool dryRun)
    {
        var original = JObject.Parse(File.ReadAllText(source));
        var warning = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/presentation-source/warning-conversion.json"));
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = source,
            ["rows"] = original["camera"]["rows"].DeepClone(),
            ["models"] = original["models"].DeepClone(),
            ["sourceTeamRoots"] = original["sourceTeamRoots"].DeepClone(),
            ["sourceSort"] = original["sourceSort"].DeepClone()
        };
        report["warning"] = warning.DeepClone();
        report["health"] = JObject.Parse(MiniwowBattleHealthSetup.Prepare(dryRun));
        report["bossHealth"] = JObject.Parse(MiniwowBattleBossHealthSetup.Prepare(dryRun));
        if (dryRun) return report.ToString();

        var pages = new JArray();
        foreach (string name in new[] { "UIBattlePassage", "UIFight" })
        {
            string path = "Assets/Data/Widgets/Battle/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ApplyPage(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                pages.Add(path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        const string room = "Assets/Data/Scenes/FirstBattle/map_0.prefab";
        var roomRoot = PrefabUtility.LoadPrefabContents(room);
        try
        {
            ApplyRoom(roomRoot);
            PrefabUtility.SaveAsPrefabAsset(roomRoot, room);
        }
        finally { PrefabUtility.UnloadPrefabContents(roomRoot); }
        AssetDatabase.SaveAssets();
        report["pages"] = pages;
        report["room"] = room;

        return report.ToString();
    }

    /// <summary>Binds original layout inputs before a new or existing native room is saved.</summary>
    /// <param name="root">Loaded native room contents owned by the caller.</param>
    public static void ApplyRoom(GameObject root)
    {
        var original = JObject.Parse(File.ReadAllText(source));
        var models = original["models"].ToArray();
        var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
        foreach (string field in new[] { "nativeModelIds", "nativeMeshPositions", "nativeMeshScales",
            "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" })
            data.FindProperty(field).arraySize = models.Length;
        for (int index = 0; index < models.Length; index++)
        {
            var model = models[index];
            data.FindProperty("nativeModelIds").GetArrayElementAtIndex(index).intValue = (int)model["id"];
            data.FindProperty("legacyColumns").GetArrayElementAtIndex(index).intValue = (int)model["column"];
            data.FindProperty("legacyElites").GetArrayElementAtIndex(index).boolValue = (bool)model["isElite"];
            data.FindProperty("legacyBosses").GetArrayElementAtIndex(index).boolValue = (bool)model["isBoss"];
            data.FindProperty("nativeMeshPositions").GetArrayElementAtIndex(index).vector3Value = Vector(model["mesh"]["position"]);
            data.FindProperty("nativeMeshScales").GetArrayElementAtIndex(index).vector3Value = Vector(model["mesh"]["scale"]);
            var rotation = model["mesh"]["rotation"];
            data.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(index).quaternionValue =
                new Quaternion((float)rotation["x"], (float)rotation["y"], (float)rotation["z"], (float)rotation["w"]);
            string directory = Path.GetDirectoryName((string)model["mesh"]["transformSource"]);
            string rendererDirectory = Path.Combine("..", Path.GetDirectoryName(directory), "MeshRenderer");
            var orders = Directory.GetFiles(rendererDirectory, "*.json")
                .Select(path => (int)JObject.Parse(File.ReadAllText(path))["m_SortingOrder"]).Distinct().ToArray();
            if (orders.Length != 1) throw new InvalidOperationException("Ambiguous original renderer order " + model["id"]);
            data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(index).intValue = orders[0];
        }
        data.FindProperty("heroTeamPosition").vector3Value = ArrayVector(original["sourceTeamRoots"]["hero"]);
        data.FindProperty("enemyTeamPosition").vector3Value = ArrayVector(original["sourceTeamRoots"]["enemy"]);
        var sort = original["sourceSort"];
        data.FindProperty("formationSpacing").vector3Value = new Vector3((float)sort["individualSpacing"],
            (float)sort["columnSpacing1"], (float)sort["columnSpacing2"]);
        data.FindProperty("singleRowRange").vector2Value = new Vector2((float)sort["singleY"][0], (float)sort["singleY"][1]);
        data.FindProperty("upperRowRange").vector2Value = new Vector2((float)sort["topY"][0], (float)sort["topY"][1]);
        float height = 5.1f;
        float aspect = (float)original["camera"]["fullCameraWorldWidth"] / height;
        data.FindProperty("sourceCameraAspect").floatValue = aspect;
        var camera = (Camera)data.FindProperty("laneCamera").objectReferenceValue;
        camera.transform.localPosition = Vector(original["camera"]["transform"]["m_LocalPosition"]);
        camera.transform.localRotation = Quaternion.identity;
        camera.orthographic = true;
        camera.orthographicSize = height / 2;
        camera.aspect = aspect;
        camera.nearClipPlane = (float)original["camera"]["camera"]["near clip plane"];
        camera.farClipPlane = (float)original["camera"]["camera"]["far clip plane"];
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Applies source-projected rectangles while preserving existing component identities and bindings.</summary>
    /// <param name="root">Loaded native page contents owned by the caller.</param>
    public static void ApplyPage(GameObject root)
    {
        var original = JObject.Parse(File.ReadAllText(source));
        var component = JObject.Parse(File.ReadAllText(componentSource))["components"]
            .Single(item => (string)item["name"] == "GroupBattleCom");
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
        var screen = root.GetComponent<UIFight>();
        var data = screen ? new SerializedObject(screen) : null;
        if (screen) MiniwowBattleHealthSetup.ApplyPage(root);
        MiniwowBattleBossHealthSetup.ApplyPage(root);
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        if (passage)
        {
            var warning = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/presentation-source/warning-conversion.json"));
            var passageData = new MiniwowBattleAuthoring(passage);
            passageData.FindProperty("bossAnnouncementCanvasScale").floatValue =
                (float)warning["sourceReferenceHeight"] / (2 * (float)warning["sourceStageOrthographicSize"]) * units;
            passageData.ApplyModifiedPropertiesWithoutUndo();
        }
        for (int index = 0; index < 3; index++)
        {
            var row = original["camera"]["rows"][index];
            float height = (float)row["native1080Height"];
            float center = (float)row["native1080CenterFromTop"];
            RectTransform viewport = data == null ? null : ((RawImage)data.FindProperty("surfaces")
                .GetArrayElementAtIndex(index).objectReferenceValue).rectTransform;
            if (viewport) SetRow(viewport, center, height);
            foreach (string prefix in new[] { "LaneOverlay", "LaneVignette" })
                if (nodes.TryGetValue(prefix + index, out var rectangle)) SetRow(rectangle, center, height);
            foreach (string prefix in new[] { "LaneEnd", "Shade" })
                if (nodes.TryGetValue(prefix + index, out var rectangle))
                {
                    rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, .5f);
                    rectangle.pivot = new Vector2(.5f, .5f);
                    rectangle.anchoredPosition = Vector2.zero;
                    rectangle.sizeDelta = new Vector2(1080, height);
                }
            if (nodes.TryGetValue("BossHud" + index, out var boss))
            {
                boss.anchorMin = boss.anchorMax = new Vector2(.5f, 1);
                boss.pivot = new Vector2(.5f, .5f);
                boss.anchoredPosition = new Vector2(25.5f, -88.5f);
                boss.sizeDelta = new Vector2(639, 114);
            }
            if (nodes.TryGetValue("Warning" + index, out var graph))
            {
                graph.anchorMin = graph.anchorMax = new Vector2(.5f, .5f);
                graph.pivot = new Vector2(.5f, .5f);
                graph.anchoredPosition = Vector2.zero;
                graph.sizeDelta = Vector2.zero;
            }
            if (viewport)
            {
                SetHeader(nodes, "TeamPlate" + (index + 1), viewport, component, "n187");
                SetHeader(nodes, "Team" + (index + 1), viewport, component, "TeamName");
                SetHeader(nodes, "StagePlate" + (index + 1), viewport, component, "n164");
                SetHeader(nodes, "Stage" + (index + 1), viewport, component, "sceneName");
                SetHeader(nodes, "CombatPower" + (index + 1), viewport, component, "CombatPower");
            }
        }
    }

    /// <summary>Sets a row relative to the native canvas top using the actual source world projection.</summary>
    /// <param name="rectangle">Persisted row rectangle.</param>
    /// <param name="center">Canvas distance from top.</param>
    /// <param name="height">Source projected strip height.</param>
    private static void SetRow(RectTransform rectangle, float center, float height)
    {
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, 1);
        rectangle.pivot = new Vector2(.5f, .5f);
        rectangle.anchoredPosition = new Vector2(0, -center);
        rectangle.sizeDelta = new Vector2(1080, height);
    }

    /// <summary>Translates an original component's top-left child coordinates to a native viewport child.</summary>
    /// <param name="nodes">Existing native rectangle bindings.</param>
    /// <param name="name">Current stable header node identity.</param>
    /// <param name="viewport">Actual projected room surface.</param>
    /// <param name="component">Decoded original group component.</param>
    /// <param name="originalName">Original child identity.</param>
    private static void SetHeader(Dictionary<string, RectTransform> nodes, string name, RectTransform viewport,
        JToken component, string originalName)
    {
        var rectangle = nodes[name];
        var child = component["children"].Single(item => (string)item["name"] == originalName);
        var size = child["size"] ?? child["sourceSize"];
        rectangle.SetParent(viewport, false);
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(0, 1);
        rectangle.pivot = new Vector2(.5f, .5f);
        rectangle.anchoredPosition = new Vector2(((float)child["x"] + (float)size[0] / 2) * units,
            -((float)child["y"] + (float)size[1] / 2) * units);
        rectangle.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
    }

    /// <summary>Reads a proven serialized source vector.</summary>
    /// <param name="value">Original named vector fields.</param>
    /// <returns>Original local vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Reads a proven source team vector.</summary>
    /// <param name="value">Original ordered vector fields.</param>
    /// <returns>Original local vector.</returns>
    private static Vector3 ArrayVector(JToken value)
    {
        return new Vector3((float)value[0], (float)value[1], (float)value[2]);
    }
}
