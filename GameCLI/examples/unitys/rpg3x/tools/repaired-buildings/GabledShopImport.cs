using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports the selected gabled shop and derives single-material production prefabs.
/// </summary>
[InitializeOnLoad]
public static class GabledShopImport
{
    /// <summary>
    /// Output folder for the new variants only.
    /// </summary>
    private const string folder = "Assets/Models/Miniwow/Repaired";

    /// <summary>
    /// Watches the explicit one-shot authoring request in Edit Mode.
    /// </summary>
    static GabledShopImport()
    {
        EditorApplication.update += ProcessRequest;
    }

    /// <summary>
    /// Runs asset generation after the editor finishes compiling.
    /// </summary>
    private static void ProcessRequest()
    {
        if (File.Exists("Library/GabledShopImport.request") && !EditorApplication.isCompiling)
        {
            File.Delete("Library/GabledShopImport.request");
            Build();
        }
    }

    /// <summary>
    /// Generates palette UVs through the same mechanism used by Home scene meshes.
    /// </summary>
    /// <returns>True after the shop prefab pass import checks.</returns>
    public static bool Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var models = JArray.Parse(File.ReadAllText("../runs/20261211-gabled-shop/models.json"));
        var audit = JArray.Parse(File.ReadAllText("../runs/20261210-repaired-buildings/source-audit.json"));
        var colors = new Dictionary<string, Color>();
        foreach (JObject entry in audit[0]["materials"])
        {
            string name = ((string)entry["name"]).Split('.')[0];
            var color = (JArray)entry["color"];
            colors.Add(name, new Color((float)color[0], (float)color[1], (float)color[2]).gamma);
        }

        colors.Add("Repaired_BannerRed", new Color(.37f, .055f, .035f).gamma);
        var names = colors.Keys.ToArray();
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/RepairedShared.mat");

        var results = new JArray();
        foreach (JObject record in models)
        {
            string name = (string)record["name"];
            string path = folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.generateSecondaryUV = true;
            importer.SaveAndReimport();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var filter = instance.GetComponentInChildren<MeshFilter>();
            var renderer = filter.GetComponent<MeshRenderer>();
            var source = filter.sharedMesh;
            var bounds = renderer.bounds;
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var triangles = new List<int>();
            var sourcePositions = source.vertices;
            var sourceNormals = source.normals;
            var sourceUv2 = source.uv2;

            for (int slot = 0; slot < source.subMeshCount; slot++)
            {
                string materialName = renderer.sharedMaterials[slot].name;
                int paletteIndex = Array.IndexOf(names, materialName);
                if (paletteIndex < 0)
                    throw new InvalidOperationException("Unknown source material: " + materialName);

                var indices = new Dictionary<int, int>();
                foreach (int index in source.GetTriangles(slot))
                {
                    if (!indices.TryGetValue(index, out int target))
                    {
                        target = positions.Count;
                        indices.Add(index, target);
                        positions.Add(sourcePositions[index]);
                        normals.Add(sourceNormals[index]);
                        uv.Add(new Vector2((paletteIndex + .5f) / 32f, .5f));
                        uv2.Add(sourceUv2[index]);
                    }

                    triangles.Add(target);
                }
            }

            var mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, folder + "/" + name + ".asset");
            filter.sharedMesh = mesh;
            renderer.sharedMaterials = new[] { material };

            float boundsError = (bounds.center - renderer.bounds.center).magnitude
                + (bounds.size - renderer.bounds.size).magnitude;
            if (boundsError > .0001f || source.triangles.Length != triangles.Count)
                throw new InvalidOperationException("Import geometry changed: " + name);

            PrefabUtility.SaveAsPrefabAsset(instance, folder + "/" + name + ".prefab");
            results.Add(new JObject
            {
                ["name"] = name,
                ["triangles"] = triangles.Count / 3,
                ["materialSlots"] = renderer.sharedMaterials.Length,
                ["boundsError"] = boundsError,
                ["size"] = new JArray(bounds.size.x, bounds.size.y, bounds.size.z),
                ["rootPosition"] = instance.transform.localPosition.ToString("F6"),
                ["rootRotation"] = instance.transform.localEulerAngles.ToString("F6"),
                ["rootScale"] = instance.transform.localScale.ToString("F6"),
                ["lightmapUvCount"] = mesh.uv2.Length
            });
            UnityEngine.Object.DestroyImmediate(instance);
        }

        AssetDatabase.SaveAssets();
        File.WriteAllText("../runs/20261211-gabled-shop/unity-import.json", results.ToString());

        return true;
    }
}
