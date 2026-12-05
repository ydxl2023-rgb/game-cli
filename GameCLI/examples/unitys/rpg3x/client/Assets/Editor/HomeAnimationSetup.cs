using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Bind the migrated source controller without rebuilding the approved hero visual.</summary>
[InitializeOnLoad]
public static class HomeAnimationSetup
{
    /// <summary>Original unarmed controller with its dependency closure.</summary>
    public const string controllerPath = "Assets/Models/Hero/LegacyAnimation/Resources/Heros/Boy01/"
        + "AnimatorOverrideController/NoWeapon.OverrideController";

    /// <summary>Register explicit editor-only binding requests.</summary>
    static HomeAnimationSetup()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Bind original animation states and disable legacy callback events on imported clips.</summary>
    public static void Bind()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models/Hero/LegacyAnimation" }))
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            bool changed = false;
            foreach (var clip in clips)
            {
                if (clip.events.Length == 0)
                    continue;
                clip.events = Array.Empty<AnimationEvent>();
                changed = true;
            }
            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        if (!controller)
            throw new InvalidOperationException("The source animation controller has not imported.");
        const string prefabPath = "Assets/Data/Actors/HomeHero.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var animator = root.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Models/Hero/LegacyAnimation/Art/Heros/Boy01/Boy01.fbx").OfType<Avatar>().Single();
            if (!animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("The source humanoid avatar is invalid.");
            animator.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Consume a binding request while the editor is idle.</summary>
    private static void Check()
    {
        const string marker = "Library/HomeAnimationBind.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(marker))
            return;
        File.Delete(marker);
        try
        {
            Bind();
            File.WriteAllText("../runs/20261203-home-animation/bind-result.txt", "PASS");
        }
        catch (Exception error)
        {
            File.WriteAllText("../runs/20261203-home-animation/bind-result.txt", error.ToString());
            Debug.LogException(error);
        }
    }
}
