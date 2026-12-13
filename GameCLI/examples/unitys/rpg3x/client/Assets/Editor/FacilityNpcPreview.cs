using System;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Avatar;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Builds an edit-time NPC pose from the same body parts used by Home.</summary>
public static class FacilityNpcPreview
{
    /// <summary>Flags preventing preview objects from entering scenes or builds.</summary>
    private const HideFlags previewFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;

    /// <summary>Create an unarmed NPC without initializing runtime resource systems.</summary>
    /// <param name="characterId">Character appearance configuration.</param>
    /// <param name="parent">Scene placement anchor.</param>
    /// <returns>Owned preview hierarchy using shared asset meshes and materials.</returns>
    public static GameObject Create(int characterId, Transform parent)
    {
        var characters = Read<Config.CharacterConfig>("CharacterConfig");
        var items = Read<Config.ItemConfig>("ItemConfig");
        var character = characters.data[characterId];
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(character.Skeleton);
        var root = Object.Instantiate(prefab, parent, false);
        root.name = "NPC Preview";

        try
        {
            foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(script);

            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);

            foreach (var audio in root.GetComponentsInChildren<AudioSource>(true))
                Object.DestroyImmediate(audio);

            var bones = root.GetComponentsInChildren<Transform>(true);
            var animator = root.GetComponentInChildren<Animator>(true);
            foreach (var item in character.Equips.Select(id => items.data[id]).OrderBy(value => value.PartType))
            {
                if (item.BoneNogPoint != 0)
                    continue;

                foreach (var path in JsonConvert.DeserializeObject<string[]>(item.Elements))
                {
                    var element = AssetDatabase.LoadAssetAtPath<XAvatarElement>(path);
                    var source = ((GameObject)element.Prefab).GetComponent<SkinnedMeshRenderer>();
                    var part = new GameObject(element.Name);
                    part.transform.SetParent(root.transform, false);
                    var renderer = part.AddComponent<SkinnedMeshRenderer>();
                    renderer.sharedMesh = source.sharedMesh;
                    renderer.sharedMaterials = element.SharedMaterials.ToArray();
                    renderer.bones = element.BoneNames.Select(name => bones.First(bone => bone.name == name)).ToArray();
                    renderer.rootBone = animator.GetBoneTransform(HumanBodyBones.Hips);
                    renderer.localBounds = source.localBounds;
                    renderer.updateWhenOffscreen = true;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(character.OverrideController);
            animator.runtimeAnimatorController = controller;
            animator.fireEvents = false;
            animator.Rebind();
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            animator.enabled = false;
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * (float)(character.MissingFields.Split(',').Contains("Scale")
                ? 1 : character.Scale);

            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.hideFlags = previewFlags;
                foreach (var component in child.GetComponents<Component>())
                    component.hideFlags = previewFlags;
            }

            return root;
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }
    }

    /// <summary>Release the preview without destroying shared asset meshes or materials.</summary>
    /// <param name="preview">Preview hierarchy created by this helper.</param>
    public static void Destroy(GameObject preview)
    {
        if (preview)
            Object.DestroyImmediate(preview);
    }

    /// <summary>Read an exported configuration without touching global runtime tables.</summary>
    /// <typeparam name="T">Generated configuration container.</typeparam>
    /// <param name="name">Exported asset name.</param>
    /// <returns>Detached editor configuration.</returns>
    private static T Read<T>(string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Jsons/Excels/" + name + ".bytes");

        return JsonConvert.DeserializeObject<T>(asset.text);
    }
}
