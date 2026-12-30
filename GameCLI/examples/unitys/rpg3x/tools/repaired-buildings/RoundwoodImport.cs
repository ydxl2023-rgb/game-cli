using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Install the Blender roundwood at the two existing mesh addresses.</summary>
public static class RoundwoodImport
{
    private const string root = "Assets/Models/Miniwow/";
    private const string source = "../art/repaired-buildings/Roundwood/";

    /// <summary>Retain both legacy meshes, the pickup particles, worker animation and chapter references.</summary>
    [MenuItem("Rpg3x/Art/Import Roundwood")]
    public static void Build()
    {
        var ground = Install("Props/Firewood", "Roundwood_Game");
        var load = Install("Repaired/LumberjackCarry", "RoundwoodCarry_Game", true);
        var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Props/Firewood.prefab");
        var material = pickup.GetComponent<MeshRenderer>().sharedMaterial;
        var path = root + "Repaired/LumberMill.prefab";
        using (var edit = new PrefabUtility.EditPrefabContentsScope(path))
        {
            var bundle = edit.prefabContentsRoot.transform.Find("Intact/Lumberjack/LogBundle");
            bundle.localPosition = new Vector3(0f, 1.08f, -0.81f);
            bundle.GetComponent<MeshFilter>().sharedMesh = load;
            bundle.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        if (pickup.GetComponent<MeshFilter>().sharedMesh != ground || !pickup.transform.Find("PickupSpark"))
            throw new InvalidDataException("Firewood prefab binding lost.");

        Debug.Log("Roundwood ground " + ground.bounds + ", load " + load.bounds);
    }

    /// <summary>Preserve mesh identities and keep the chapter's three-log prop independent.</summary>
    private static Mesh Install(string name, string file, bool center = false)
    {
        var model = JObject.Parse(File.ReadAllText(source + file + ".json"));
        var positions = model["positions"].ToObject<float[][]>();
        var faces = model["faces"].ToObject<int[][]>();
        var colors = model["palette"].ToObject<int[]>();
        var path = root + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = Path.GetFileName(name) };
            AssetDatabase.CreateAsset(mesh, path);
        }

        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        var normals = new List<Vector3>();
        var index = new Dictionary<(int, int, Vector3), int>();
        var points = System.Array.ConvertAll(positions, value => new Vector3(value[0], value[2], value[1]));

        if (center)
        {
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points)
                bounds.Encapsulate(point);

            for (int i = 0; i < points.Length; i++)
                points[i] -= bounds.center;
        }

        for (int i = 0; i < faces.Length; i++)
        {
            var face = faces[i];
            var normal = Vector3.Cross(points[face[2]] - points[face[0]], points[face[1]] - points[face[0]]).normalized;
            if (normal == Vector3.zero)
                throw new InvalidDataException("Invalid face " + i);

            for (int j = 2; j >= 0; j--)
            {
                var key = (face[j], colors[i], normal);
                if (!index.TryGetValue(key, out int target))
                {
                    target = vertices.Count;
                    index.Add(key, target);
                    vertices.Add(points[face[j]]);
                    normals.Add(normal);
                    uv.Add(new Vector2((colors[i] + 0.5f) / 32f, 0.5f));
                }

                triangles.Add(target);
            }
        }

        mesh.Clear(false);
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);

        return mesh;
    }
}
