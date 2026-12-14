using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mounts the decoded nonblocking opening gestures with the original HUD controls.</summary>
[InitializeOnLoad]
public static class MiniwowOpeningGuideSetup
{
    /// <summary>Consumes a single native build request in the stopped Editor.</summary>
    static MiniwowOpeningGuideSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Rejects Play Mode, compiling and import transitions.</summary>
    private static void OnUpdate()
    {
        const string request = "Library/GameCLI/MW054/opening.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            Install(false);
            Install(true);
            File.WriteAllText(request + ".result", "installed");
        }
        catch (Exception error)
        {
            File.WriteAllText(request + ".result", error.ToString());
        }
    }

    /// <summary>Installs the authored task tap and joystick drag without changing other guide targets.</summary>
    /// <param name="save">Whether to persist the validated prefab.</param>
    private static void Install(bool save)
    {
        const string folder = "Assets/Data/Widgets/";
        const string page = folder + "Home/UIHome.prefab";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            folder + "Opening/GuideDrag.controller");
        if (!controller
            || !controller.animationClips.Any(clip => clip.isLooping && Mathf.Abs(clip.length - 1.75f) < 0.001f))
            throw new InvalidOperationException("Import the recovered looping drag before installing the opening HUD.");

        var joystick = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Actor/UIActorJoystick.prefab");
        var stick = (RectTransform)joystick.transform.Find("Stick");
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var home = new SerializedObject(root.GetComponent<UIHome>());
            var task = (GameObject)home.FindProperty("taskControl").objectReferenceValue;
            var tap = Mount(task.transform, "OpeningTap", new Vector2(207f / 398f, 1f - 44f / 86f), Vector2.zero);
            var swipe = Mount(task.transform.parent, "OpeningSwipe", stick.anchorMin, stick.anchoredPosition);
            var animator = swipe.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            BindSafeArea(root, swipe);

            home.FindProperty("openingSwipe").objectReferenceValue = swipe.gameObject;
            home.FindProperty("openingTap").objectReferenceValue = tap.gameObject;
            home.ApplyModifiedPropertiesWithoutUndo();
            if (save && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new InvalidOperationException("Could not save the opening prompts.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Instantiates the shared three-layer guide and preserves its pointer transparency.</summary>
    /// <param name="parent">Existing HUD host.</param>
    /// <param name="name">Unique authored instance name.</param>
    /// <param name="anchor">Original pivot in the host.</param>
    /// <param name="offset">Local distance from the pivot.</param>
    /// <returns>Installed centered guide.</returns>
    private static RectTransform Mount(Transform parent, string name, Vector2 anchor, Vector2 offset)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = parent.Find(name);
        var instance = existing ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(marker, parent);
        instance.name = name;
        instance.SetActive(false);
        if (instance.GetComponentsInChildren<Graphic>(true).Any(graphic => graphic.raycastTarget))
            throw new InvalidOperationException("The opening finger must not intercept player input.");

        var rect = (RectTransform)instance.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = offset;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);

        return rect;
    }

    /// <summary>Applies the joystick's existing safe-area policy to its pointer.</summary>
    /// <param name="root">Home viewport.</param>
    /// <param name="swipe">The fixed joystick gesture.</param>
    private static void BindSafeArea(GameObject root, RectTransform swipe)
    {
        var layout = root.GetComponent<SafeAreaLayout>();
        if (!layout)
            layout = root.AddComponent<SafeAreaLayout>();

        var binding = new SerializedObject(layout);
        var regions = binding.FindProperty("regions");
        int index = 0;
        while (index < regions.arraySize
            && regions.GetArrayElementAtIndex(index).FindPropertyRelative("target").objectReferenceValue != swipe)
            index++;

        if (index == regions.arraySize)
            regions.arraySize++;

        var region = regions.GetArrayElementAtIndex(index);
        region.FindPropertyRelative("target").objectReferenceValue = swipe;
        region.FindPropertyRelative("minimum").vector2Value = swipe.anchorMin;
        region.FindPropertyRelative("maximum").vector2Value = swipe.anchorMax;
        region.FindPropertyRelative("includeBottomInset").boolValue = false;
        binding.ApplyModifiedPropertiesWithoutUndo();
    }
}
