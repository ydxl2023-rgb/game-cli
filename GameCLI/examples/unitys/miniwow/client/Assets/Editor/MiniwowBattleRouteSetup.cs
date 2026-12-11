using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors recovered route alpha tracks, encounter indicators and room parallax natively.</summary>
public static class MiniwowBattleRouteSetup
{
    /// <summary>Decoded original component and source provenance.</summary>
    private const string source = "../tools/first-battle/fidelity/room-flow-source/source.json";

    /// <summary>Native source-style route clips owned by the Battle module.</summary>
    private const string folder = "Assets/Data/Widgets/Battle/Route/";

    /// <summary>Original pixel to current canvas conversion retained by the other native components.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or installs actual source alpha tracks, row geometry and parallax references.</summary>
    /// <param name="dryRun">Whether to inspect without writing Unity assets.</param>
    /// <returns>Actual decoded inputs and completed asset operations.</returns>
    public static string Install(bool dryRun)
    {
        var original = JObject.Parse(File.ReadAllText(source));
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["over"] = original["overTransition"].DeepClone(),
            ["boss"] = original["bossTransition"].DeepClone(),
            ["shade"] = original["routeShade"].DeepClone(),
            ["parallax"] = original["parallax"].DeepClone(),
            ["progress"] = original["progressItem"].DeepClone()
        };

        if (dryRun) return report.ToString();

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var clips = new AnimationClip[3];
        float shadeAlpha = (float)original["routeShade"]["fillColor"][3] / 255f;
        for (int index = 0; index < clips.Length; index++)
        {
            var clip = new AnimationClip { name = "RouteOutcome" + index, legacy = true,
                frameRate = 120, wrapMode = WrapMode.ClampForever };

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Shade" + index,
                typeof(Image), "m_Color.a"), Ramp(0, .5f, shadeAlpha, .75f));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("ResultSeal" + index,
                typeof(Image), "m_Color.a"), Ramp(.5f, .25f, 1, .75f));
            clips[index] = SaveClip(clip);
        }
        var bossClip = new AnimationClip { name = "BossReveal", legacy = true,
            frameRate = 120, wrapMode = WrapMode.ClampForever };

        AnimationUtility.SetEditorCurve(bossClip, EditorCurveBinding.FloatCurve(string.Empty,
            typeof(CanvasGroup), "m_Alpha"), Ramp(0, .25f, 1, .25f));
        bossClip = SaveClip(bossClip);
        var pages = new JArray();
        foreach (string name in new[] { "UIBattlePassage", "UIFight" })
        {
            string path = "Assets/Data/Widgets/Battle/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool runtimeBindings = ApplyPage(root, clips, bossClip, original);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                pages.Add(new JObject
                {
                    ["path"] = path,
                    ["runtimeBindings"] = runtimeBindings,
                    ["clips"] = clips.Length
                });
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var roomRoot = PrefabUtility.LoadPrefabContents("Assets/Data/Scenes/FirstBattle/map_0.prefab");
        try
        {
            ApplyRoom(roomRoot);
            PrefabUtility.SaveAsPrefabAsset(roomRoot, "Assets/Data/Scenes/FirstBattle/map_0.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(roomRoot); }
        AssetDatabase.SaveAssets();
        report["pages"] = pages;

        return report.ToString();
    }

    /// <summary>Authors source parallax before a new room is first saved, retaining stable native references.</summary>
    /// <param name="root">Current native room contents, including its already baked meshes.</param>
    public static void ApplyRoom(GameObject root)
    {
        var original = JObject.Parse(File.ReadAllText(source));
        var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
        var rooms = (Transform)data.FindProperty("rooms").objectReferenceValue;
        var groups = data.FindProperty("parallax");
        var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
        groups.arraySize = 3;
        foreach (var definition in original["parallax"]["groups"])
        {
            int index = (int)definition["index"];
            string name = "Parallax" + index;
            if (!nodes.TryGetValue(name, out var group))
            {
                group = new GameObject(name).transform;
                group.SetParent(rooms, false);
            }
            foreach (var mesh in definition["meshNames"])
                nodes[(string)mesh].SetParent(group, true);
            groups.GetArrayElementAtIndex(index).objectReferenceValue = group;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        MiniwowBattlePresentationSetup.ApplyRoom(root);
    }

    /// <summary>Exports actual persisted native channels for separate source-contract comparison.</summary>
    /// <returns>Native curve samples, bindings and persisted clip lengths.</returns>
    public static string Audit()
    {
        var clips = new JArray();
        foreach (string path in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            var channels = new JArray();
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                var samples = new JArray();
                for (int index = 0; index <= 1000; index++)
                {
                    float time = index * clip.length / 1000;
                    samples.Add(new JArray(time, curve.Evaluate(time)));
                }
                channels.Add(new JObject
                {
                    ["path"] = binding.path,
                    ["type"] = binding.type.FullName,
                    ["property"] = binding.propertyName,
                    ["samples"] = samples
                });
            }
            clips.Add(new JObject
            {
                ["path"] = path,
                ["length"] = clip.length,
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["channels"] = channels
            });
        }

        return clips.ToString();
    }

    /// <summary>Sets source seal dimensions and center-to-center relation without integer rounding.</summary>
    /// <param name="data">Actual page component.</param>
    /// <param name="original">Decoded original component.</param>
    /// <param name="name">Original child identity.</param>
    /// <param name="prefix">Private serialized style prefix.</param>
    private static void SetSeal(SerializedObject data, JObject original, string name, string prefix)
    {
        var child = original["routeGraphics"].Single(item => (string)item["name"] == name);
        var size = new Vector2((float)child["sourceSize"][0], (float)child["sourceSize"][1]);
        var center = new Vector2((float)child["x"] + size.x / 2, (float)child["y"] + size.y / 2);
        var parent = new Vector2((float)original["groupComponentSize"][0],
            (float)original["groupComponentSize"][1]);
        data.FindProperty(prefix + "SealSize").vector2Value = size * units;
        data.FindProperty(prefix + "SealOffset").vector2Value =
            Vector2.Scale(center - parent / 2, new Vector2(units, -units));
    }

    /// <summary>Restores the native centered three-item list inside each actual viewport.</summary>
    /// <param name="root">Actual fight prefab.</param>
    /// <param name="nodes">Editor-only exact node bindings.</param>
    /// <param name="original">Actual native list and item geometry.</param>
    private static void RestoreProgress(GameObject root, Dictionary<string, Transform> nodes, JObject original)
    {
        var data = new SerializedObject(root.GetComponent<UIFight>());
        var list = original["progressList"];
        var item = original["progressItem"];
        var loader = item["children"][0];
        float containerWidth = (float)list["size"][0];
        float itemWidth = (float)item["width"];
        float gap = (float)list["listLayout"]["columnGap"];
        var size = new Vector2((float)loader["size"][0], (float)loader["size"][1]);
        float left = (containerWidth - 3 * itemWidth - 2 * gap) / 2;
        float bottom = (float)original["groupComponentSize"][1] - (float)list["y"]
            - (float)loader["y"] - size.y / 2;
        for (int index = 0; index < 3; index++)
        {
            var viewport = ((RawImage)data.FindProperty("surfaces").GetArrayElementAtIndex(index)
                .objectReferenceValue).rectTransform;
            for (int part = 0; part < 3; part++)
                foreach (string prefix in new[] { "Track", "Progress" })
                {
                    string name = prefix + (index + 1) + (part == 0 ? string.Empty : "Part" + (part + 1));
                    var image = nodes[name].GetComponent<Image>();
                    var rectangle = image.rectTransform;
                    rectangle.SetParent(viewport, false);
                    rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, 0);
                    rectangle.pivot = new Vector2(.5f, .5f);
                    rectangle.anchoredPosition = new Vector2(
                        (left + part * (itemWidth + gap) + (float)loader["x"] + size.x / 2
                            - containerWidth / 2) * units, bottom * units);
                    rectangle.sizeDelta = size * units;
                    image.raycastTarget = false;
                    image.color = Color.white;
                    if (prefix == "Progress") image.fillAmount = part == 0 ? 1 : 0;
                }
        }
    }

    /// <summary>Builds exact native QuadOut segments and constant holds from the original alpha tracks.</summary>
    /// <param name="start">First changing source time.</param>
    /// <param name="duration">Source changing interval.</param>
    /// <param name="target">Source alpha endpoint.</param>
    /// <param name="total">Whole source transition duration.</param>
    /// <returns>Native curve with independently broken exact derivative tangents.</returns>
    private static AnimationCurve Ramp(float start, float duration, float target, float total)
    {
        var keys = new List<Keyframe>();
        if (start > 0) keys.Add(new Keyframe(0, 0, 0, 0));
        keys.Add(new Keyframe(start, 0, 0, 2 * target / duration));
        keys.Add(new Keyframe(start + duration, target, 0, 0));
        if (total > start + duration) keys.Add(new Keyframe(total, target, 0, 0));
        var curve = new AnimationCurve(keys.ToArray());
        for (int index = 0; index < curve.length; index++)
        {
            AnimationUtility.SetKeyBroken(curve, index, true);
            AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Free);
            AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Free);
            var key = curve[index];
            key.inTangent = keys[index].inTangent;
            key.outTangent = keys[index].outTangent;
            curve.MoveKey(index, key);
        }

        return curve;
    }

    /// <summary>Preserves an existing clip GUID while replacing native authored contents.</summary>
    /// <param name="clip">New native source channels.</param>
    /// <returns>Persistent clip at the stable module path.</returns>
    private static AnimationClip SaveClip(AnimationClip clip)
    {
        string path = folder + clip.name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(clip, path);

            return clip;
        }
        EditorUtility.CopySerialized(clip, existing);
        Object.DestroyImmediate(clip);
        EditorUtility.SetDirty(existing);

        return existing;
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void SetSeal(MiniwowBattleAuthoring data, JObject original, string name, string prefix)
    {
        var child = original["routeGraphics"].Single(item => (string)item["name"] == name);
        var size = new Vector2((float)child["sourceSize"][0], (float)child["sourceSize"][1]);
        var center = new Vector2((float)child["x"] + size.x / 2, (float)child["y"] + size.y / 2);
        var parent = new Vector2((float)original["groupComponentSize"][0],
            (float)original["groupComponentSize"][1]);
        data.FindProperty(prefix + "SealSize").vector2Value = size * units;
        data.FindProperty(prefix + "SealOffset").vector2Value =
            Vector2.Scale(center - parent / 2, new Vector2(units, -units));
    }

    /// <summary>Binds original route clips and seal geometry to an explicit native page.</summary>
    /// <param name="root">Native page hierarchy owned by the caller.</param>
    /// <param name="clips">Verified original route alpha clips in display order.</param>
    /// <param name="bossClip">Verified original Boss reveal clip.</param>
    /// <param name="original">Original source geometry and animation evidence.</param>
    /// <returns>Whether this page contains the runtime passage composition.</returns>
    public static bool ApplyPage(GameObject root, AnimationClip[] clips, AnimationClip bossClip, JObject original)
    {
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        var data = passage ? new MiniwowBattleAuthoring(passage) : null;
        var nodes = root.GetComponentsInChildren<Transform>(true)
            .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
        var references = data?.FindProperty("laneOutcomeClips");
        if (references != null) references.arraySize = clips.Length;
        for (int index = 0; index < clips.Length; index++)
        {
            if (references != null)
                references.GetArrayElementAtIndex(index).objectReferenceValue = clips[index];
            var shade = nodes["Shade" + index].GetComponent<Image>();
            shade.color = new Color(0, 0, 0, 0);
            shade.raycastTarget = false;
            var seal = nodes["ResultSeal" + index].GetComponent<Image>();
            seal.rectTransform.anchorMin = seal.rectTransform.anchorMax = new Vector2(.5f, .5f);
            seal.rectTransform.pivot = new Vector2(.5f, .5f);
            seal.color = new Color(1, 1, 1, 0);
            seal.raycastTarget = false;
            var hud = nodes["BossHud" + index].gameObject;
            var opacity = hud.GetComponent<CanvasGroup>();
            if (!opacity) opacity = hud.AddComponent<CanvasGroup>();
            opacity.alpha = 0;
        }
        if (data != null)
        {
            data.FindProperty("bossRevealClip").objectReferenceValue = bossClip;
            SetSeal(data, original, "n184", "win");
            SetSeal(data, original, "n185", "loss");
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        if (root.GetComponent<UIFight>()) RestoreProgress(root, nodes, original);
        MiniwowBattlePresentationSetup.ApplyPage(root);

        return data != null;
    }

}
