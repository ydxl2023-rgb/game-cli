using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Binds behavior to the joystick hierarchy generated exclusively by UnityCLI ugui.</summary>
[InitializeOnLoad]
public static class HomeJoystickSetup
{
    /// <summary>Generated control prefab asset.</summary>
    private const string prefabPath = "Assets/Data/Widgets/Common/Micros/Joystick.prefab";

    /// <summary>Register explicit editor requests.</summary>
    static HomeJoystickSetup()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Bind control components and the Home scene reference.</summary>
    public static void Bind()
    {
        var scenePath = AssetDatabase.GUIDToAssetPath("bd8972bd7cfcc5c4889665dacf3913a0");
        var scene = SceneManager.GetSceneByPath(scenePath);
        bool opened = scene.IsValid() && scene.isLoaded;
        if (opened && scene.isDirty)
            throw new InvalidOperationException("Save Home edits before binding its joystick.");

        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var canvas = root.GetComponent<Canvas>();
            if (!canvas)
                canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            if (!scaler)
                scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (!root.GetComponent<GraphicRaycaster>())
                root.AddComponent<GraphicRaycaster>();
            var pad = root.transform.Find("Joystick");
            var handle = pad.Find("Handle");
            var control = pad.GetComponent<UIJoystick>();
            if (!control)
                control = pad.gameObject.AddComponent<UIJoystick>();
            var serialized = new SerializedObject(control);
            serialized.FindProperty("pad").objectReferenceValue = pad;
            serialized.FindProperty("handle").objectReferenceValue = handle;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.name == "Background";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        if (!opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var world = scene.GetRootGameObjects().SelectMany(value =>
                value.GetComponentsInChildren<HomeSceneBindings>(true)).Single();
            var serialized = new SerializedObject(world);
            serialized.FindProperty("joystickPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Process a deliberate binding request while the editor is idle.</summary>
    private static void Check()
    {
        const string marker = "Library/HomeJoystickBind.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(marker))
            return;

        File.Delete(marker);
        try
        {
            Bind();
            File.WriteAllText("../runs/20261203-home-joystick/bind-result.txt", "PASS");
        }
        catch (Exception error)
        {
            File.WriteAllText("../runs/20261203-home-joystick/bind-result.txt", error.ToString());
            Debug.LogException(error);
        }
    }
}
