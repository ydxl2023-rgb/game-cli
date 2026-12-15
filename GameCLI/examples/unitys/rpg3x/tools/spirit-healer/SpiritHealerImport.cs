using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Assemble the single-material NPC and its looping Blender animation.</summary>
public static class SpiritHealerImport
{
    private const string root = "Assets/Data/Heros/SpiritHealer/";
    private const string model = root + "SpiritHealer.fbx";

    [MenuItem("Rpg3x/Home/Import Spirit Healer")]
    public static void Build()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        var clips = importer.defaultClipAnimations;
        clips[0].loopTime = true;
        clips[0].name = "Idle";
        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        var clip = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Single(c => c.name == "Idle");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(root + "SpiritHealer.controller");
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(root + "SpiritHealer.controller");
            controller.AddParameter("fight", AnimatorControllerParameterType.Bool);
            controller.AddMotion(clip);
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(root + "Frost.mat");
        if (!mat)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(root + "Frost.shader"));
            AssetDatabase.CreateAsset(mat, root + "Frost.mat");
        }

        var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        instance.name = "SpiritHealer";
        if (!instance.TryGetComponent<Animator>(out var animator))
            animator = instance.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterial = mat;
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        skin.receiveShadows = false;
        PrefabUtility.SaveAsPrefabAsset(instance, root + "SpiritHealer.prefab");
        Debug.Log("SpiritHealer " + skin.bounds + " bones=" + skin.bones.Length + " duration=" + clip.length);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
    }
}
