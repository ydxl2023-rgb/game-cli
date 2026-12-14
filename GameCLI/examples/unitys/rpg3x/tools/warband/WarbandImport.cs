#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Oathx.Avatar;
using UnityEditor;
using UnityEngine;

/// <summary>Prepare standalone Warband prefabs for the existing Home combat renderer.</summary>
[InitializeOnLoad]
internal static class WarbandImport
{
    /// <summary>Imported package root.</summary>
    private const string root = "Assets/Data/Monster";

    /// <summary>Explicit one-shot trigger outside the asset database.</summary>
    private const string request = "Library/WarbandImport.request";

    /// <summary>Machine-readable measurements for the character and timeline tables.</summary>
    private const string report = "Library/WarbandImport.txt";

    /// <summary>Character IDs follow the configured table order.</summary>
    private static readonly string[] names =
    {
        "Bandwagon", "Berserker", "Drake", "Grunt", "HeadHunter", "HogRider", "Minion", "Warlock"
    };

    /// <summary>Observe requests after compilation and asset import finish.</summary>
    static WarbandImport()
    {
        EditorApplication.update += Update;
    }

    /// <summary>Process one request in Edit Mode without touching the active scene.</summary>
    private static void Update()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request))
            return;

        File.Delete(request);
        var rows = new StringBuilder("id\tname\theight\tattackDuration\tattackClip\n");
        try
        {
            if (!AssetDatabase.IsValidFolder(root + "/Battle"))
                AssetDatabase.CreateFolder(root, "Battle");

            var original = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Data/Art/Controller/ACHero.controller");
            for (int i = 0; i < names.Length; i++)
                Import(names[i], 28013 + i, original, rows);

            AssetDatabase.SaveAssets();
            rows.AppendLine("OK");
        }
        catch (Exception error)
        {
            rows.AppendLine("ERROR\t" + error);
        }

        File.WriteAllText(report, rows.ToString());
    }

    /// <summary>Create a combat copy and retain the source object's original mesh and rig.</summary>
    /// <param name="name">Package character name.</param>
    /// <param name="id">Character configuration key.</param>
    /// <param name="original">Shared Boy01 state machine.</param>
    /// <param name="rows">Import measurements.</param>
    private static void Import(string name, int id, RuntimeAnimatorController original, StringBuilder rows)
    {
        string path = root + "/Battle/" + name;
        var model = PrefabUtility.LoadPrefabContents(root + "/Prefabs/" + name + " Standard.prefab");
        try
        {
            model.name = name;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one;

            var animator = model.GetComponentInChildren<Animator>(true);
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = CreateController(name, original, out var attack);
            float height = Measure(model);
            var container = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(container, model.scene);
            model.name = "Model";
            model.transform.SetParent(container.transform, false);
            model.transform.localScale = Vector3.one * (1.7f / height);

            var avatar = container.AddComponent<XAvatarActor>();
            avatar.cid = id;
            BindPoints(avatar);
            PrefabUtility.SaveAsPrefabAsset(container, path + ".prefab", out bool saved);
            if (!saved)
                throw new InvalidOperationException("Could not save " + path);

            rows.AppendFormat(CultureInfo.InvariantCulture, "{0}\t{1}\t{2:R}\t{3:R}\t{4}\n",
                id, name, height, attack.length, AssetDatabase.GetAssetPath(attack));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(model);
        }
    }

    /// <summary>Replace every base motion so generic characters never sample a humanoid fallback.</summary>
    /// <param name="name">Character name.</param>
    /// <param name="original">Shared state machine.</param>
    /// <param name="attack">Attack1 source for timeline export.</param>
    /// <returns>Saved per-character overrides.</returns>
    private static AnimatorOverrideController CreateController(string name, RuntimeAnimatorController original,
        out AnimationClip attack)
    {
        string folder = name switch
        {
            "Bandwagon" => "Band Wagon",
            "HeadHunter" => "Head Hunter",
            "HogRider" => "Hog Rider",
            _ => name
        };
        string motion = name == "Drake" ? "Fly" : name == "Bandwagon" ? "Move" : "Run";
        string action = name == "HeadHunter" ? "Attack01_routine" : name == "Minion" ? "Work_Routine" : "Attack01";
        var idle = Clip(folder, "Idle");
        var run = Clip(folder, motion);
        var walk = motion == "Run" ? Clip(folder, "Walk") : run;
        var death = Clip(folder, "Die");
        var hit = Clip(folder, "GetHit");
        var victory = Clip(folder, "Victory");
        attack = Clip(folder, action);

        string path = root + "/Battle/" + name + ".OverrideController";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (!controller)
        {
            controller = new AnimatorOverrideController(original);
            AssetDatabase.CreateAsset(controller, path);
        }

        var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(clips);
        bool mapped = false;
        for (int index = 0; index < clips.Count; index++)
        {
            var source = clips[index].Key;
            string state = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(source)).Split('@').Last();
            var replacement = state switch
            {
                "Attack1" => attack,
                "Run" or "Charge" or "Dash" => run,
                "Walk" or "WalkBack" => walk,
                "Dead" => death,
                "Hit" or "HeavyHit" or "BlockHit" => hit,
                "Victory" => victory,
                _ => idle
            };

            clips[index] = new KeyValuePair<AnimationClip, AnimationClip>(source, replacement);
            mapped |= state == "Attack1";
        }

        if (!mapped)
            throw new InvalidOperationException("Missing Attack1 in " + original.name);

        controller.ApplyOverrides(clips);
        EditorUtility.SetDirty(controller);

        return controller;
    }

    /// <summary>Resolve the actual FBX clip while excluding importer previews.</summary>
    /// <param name="folder">Source animation directory.</param>
    /// <param name="motion">FBX file stem.</param>
    /// <returns>Animation asset.</returns>
    private static AnimationClip Clip(string folder, string motion)
    {
        string path = root + "/Animations/" + folder + "/" + motion + ".fbx";
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(value => !value.name.StartsWith("__preview__", StringComparison.Ordinal));
        if (!clip)
            throw new FileNotFoundException("Missing animation " + path);

        return clip;
    }

    /// <summary>Map the numeric effect anchors used by existing combat presentations.</summary>
    /// <param name="avatar">Root avatar component receiving the bindings.</param>
    private static void BindPoints(XAvatarActor avatar)
    {
        var bones = avatar.GetComponentsInChildren<Transform>(true);
        Transform Find(Transform fallback, params string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                var found = bones.FirstOrDefault(value =>
                    string.Equals(value.name, candidate, StringComparison.OrdinalIgnoreCase));
                if (found)
                    return found;
            }

            return fallback;
        }

        var origin = avatar.transform;
        var chest = Find(origin, "man_spine", "Spine", "Spine02", "MainBody");
        var right = Find(chest, "man_hand_R", "Hand_R");
        var left = Find(chest, "man_hand_L", "Hand_L");
        avatar.AddBoneNogPoint("0", origin);
        avatar.AddBoneNogPoint("1", right);
        avatar.AddBoneNogPoint("2", left);
        avatar.AddBoneNogPoint("3", chest);
        avatar.AddBoneNogPoint("4", Find(origin, "Foot_R"));
        avatar.AddBoneNogPoint("5", Find(origin, "Foot_L"));
        avatar.AddBoneNogPoint("6", origin);
        avatar.AddBoneNogPoint("7", Find(chest, "man_Head", "Head"));
        avatar.AddBoneNogPoint("8", Find(chest, "Hips"));
        avatar.AddBoneNogPoint("9", Find(right, "Lower_Arm_R"));
        avatar.AddBoneNogPoint("10", Find(left, "Lower_Arm_L"));
        avatar.AddBoneNogPoint("11", Find(origin, "Lower_Leg_R"));
        avatar.AddBoneNogPoint("12", Find(origin, "Lower_Leg_L"));
        avatar.AddBoneNogPoint("26", chest);
        avatar.AddBoneNogPoint("40", left);
        avatar.AddBoneNogPoint("41", right);

        var muzzle = Find(null, "UpperJaw03");
        if (muzzle)
            avatar.AddBoneNogPoint("43", muzzle);
    }

    /// <summary>Measure actual skinned vertices in the unscaled prefab's rest pose.</summary>
    /// <param name="model">Normalized character root.</param>
    /// <returns>Height in Unity units.</returns>
    private static float Measure(GameObject model)
    {
        var mesh = new Mesh();
        try
        {
            float low = float.PositiveInfinity;
            float high = float.NegativeInfinity;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.BakeMesh(mesh);
                foreach (var vertex in mesh.vertices)
                {
                    float y = skin.transform.TransformDirection(vertex).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }

            if (high <= low)
                throw new InvalidOperationException("Empty model " + model.name);

            return high - low;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
#endif
