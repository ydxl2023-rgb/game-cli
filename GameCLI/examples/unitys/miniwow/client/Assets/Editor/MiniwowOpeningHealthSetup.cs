using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Bind the source HP mount and existing native bar geometry to the initial rescued hero.</summary>
public static class MiniwowOpeningHealthSetup
{
    /// <summary>Author only the two opening health quads while preserving unrelated open scenes.</summary>
    /// <returns>Saved scene path and source material identities.</returns>
    public static string Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Requires edit mode.");

        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = (string)scenes["data"]["10002"]["Path"];
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Unsaved Home scene.");

            var owner = scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<HomeOpeningScene>(true)).Single();
            var data = new SerializedObject(owner);
            var actor = (ActorShape)data.FindProperty("garen").objectReferenceValue;
            var visual = actor.transform.Find("OriginalHeroVisual");
            var mount = visual.Find("HP");
            if (!mount)
            {
                mount = new GameObject("HP").transform;
                SceneManager.MoveGameObjectToScene(mount.gameObject, scene);
                mount.SetParent(visual, false);

            }

            mount.localPosition = new Vector3(0f, -0.08f, 0f);
            var bar = mount.Find("hpBar");
            if (!bar)
            {
                const string source = "Assets/Data/Scenes/FirstBattle/Health/GatheringHealth.prefab";
                var original = AssetDatabase.LoadAssetAtPath<GameObject>(source);
                bar = UnityEngine.Object.Instantiate(original.transform.Find("hpBar"), mount, false);
                bar.name = "hpBar";
            }

            var foreground = bar.Find("Foreground").GetComponent<MeshRenderer>();
            var background = bar.Find("Background").GetComponent<MeshRenderer>();
            background.sharedMaterial = ImportLayer("fight_bg_4_0");
            foreground.sharedMaterial = ImportLayer("fight_bg_4");
            if (foreground.sharedMaterial.mainTexture.width != 48 || background.sharedMaterial.mainTexture.width != 48
                || bar.GetComponentInChildren<Collider>(true))
                throw new InvalidDataException("Unexpected opening bar geometry.");

            bar.gameObject.SetActive(false);
            data.FindProperty("openingHealth").objectReferenceValue = bar.gameObject;
            data.FindProperty("openingHealthFill").objectReferenceValue = foreground;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException(path);

            return path + " " + AssetDatabase.GetAssetPath(background.sharedMaterial) + " "
                + AssetDatabase.GetAssetPath(foreground.sharedMaterial);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Keep scene-owned textures and materials in the existing Home group.</summary>
    /// <param name="name">Original material texture stem.</param>
    /// <returns>Home material using the existing world progress shader.</returns>
    private static Material ImportLayer(string name)
    {
        const string directory = "Assets/Data/Scenes/Home/Opening/";
        string texturePath = directory + name + ".png";
        string original = "../extracted-resources/assets/data/spines/attrbar/image/" + name + ".png";
        if (!File.Exists(texturePath))
        {
            File.Copy(original, texturePath);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        }

        if (!File.ReadAllBytes(texturePath).SequenceEqual(File.ReadAllBytes(original)))
            throw new InvalidDataException(texturePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        string path = directory + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/WorldProgress"));
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            AssetDatabase.CreateAsset(material, path);
        }

        if (AssetDatabase.GetImplicitAssetBundleName(path) != "miniwow_scene_home"
            || AssetDatabase.GetAssetPath(material.mainTexture) != texturePath)
            throw new InvalidDataException(path);

        return material;
    }
}


