using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Author six raised beds beside the Home well, sharing one flat color palette.</summary>
public static partial class FenceBuilder
{
    private const string farmFolder = "Assets/Models/VillageFarm/";
    private static readonly List<Vector3> vertices = new List<Vector3>();
    private static readonly List<Vector2> uv = new List<Vector2>();
    private static readonly List<int> indices = new List<int>();

    private static void Box(Vector3 center, Vector3 size, int tint, float taper = 1f, float tilt = 0f)
    {
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        int offset = vertices.Count;
        var rotation = Quaternion.Euler(0,0,tilt);
        foreach (var p in cube.vertices)
        {
            var v = Vector3.Scale(p, size);
            if (p.y > 0f)
            {
                v.x *= taper;
                v.z *= taper;
            }

            vertices.Add(center + rotation * v);
            uv.Add(new Vector2((tint + 0.5f) / 16f, 0.5f));
        }

        foreach (var i in cube.triangles)
            indices.Add(offset + i);
    }

    private static Mesh SaveMesh(string name)
    {
        var file = farmFolder + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, file);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        vertices.Clear();
        indices.Clear();
        uv.Clear();

        return mesh;
    }

    private static Material FarmMaterial()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models/VillageFarm"))
            AssetDatabase.CreateFolder("Assets/Models", "VillageFarm");

        var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(farmFolder + "Palette.asset");
        if (!palette)
        {
            palette = new Texture2D(16, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            AssetDatabase.CreateAsset(palette, farmFolder + "Palette.asset");
        }

        var colors = new[] { "67402A", "98613D", "AD7144", "24B9EF", "A96632", "E0AD61", "613822", "86BC39",
            "48853B", "ADD942", "B6F7FF", "FFC33B", "FFE57A", "A07C32", "E69B24", "EECE77" };
        for (int i = 0; i < colors.Length; i++)
        {
            ColorUtility.TryParseHtmlString("#" + colors[i], out var color);
            palette.SetPixel(i, 0, color);
        }

        palette.Apply();
        EditorUtility.SetDirty(palette);
        var material = AssetDatabase.LoadAssetAtPath<Material>(farmFolder + "Field.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, farmFolder + "Field.mat");
        }

        material.SetTexture("_BaseMap", palette);
        material.SetFloat("_Smoothness", 0);
        material.SetFloat("_SpecularHighlights", 0);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(material);

        return material;
    }

    private static Mesh Bed()
    {
        Box(new Vector3(0,0.055f,0), new Vector3(4.35f,0.12f,3.95f), 0, 0.97f);
        for (int i = 0; i < 5; i++)
            Box(new Vector3((i-2)*0.8f,0.18f,0), new Vector3(0.74f,0.17f,3.65f), 1+i%2,0.72f);

        foreach (int sign in new[] { -1, 1 })
        {
            Box(new Vector3(sign*2.12f,0.12f,0), new Vector3(0.13f,0.22f,3.94f), 4);
            Box(new Vector3(0,0.12f,sign*1.93f), new Vector3(4.3f,0.22f,0.13f), 4);
            foreach (int edge in new[] { -1, 1 })
            {
                var at = new Vector3(sign*2.11f,0.18f,edge*1.92f);
                Box(at, new Vector3(0.22f,0.36f,0.22f), 6);
                Box(at + Vector3.up*0.19f, new Vector3(0.22f,0.055f,0.22f), 5,0.86f);
            }
        }

        return SaveMesh("Bed");
    }

    private static Mesh Grain(bool ripe)
    {
        for (int i = -2; i <= 2; i++)
        {
            for (int j = -2; j <= 2; j++)
            {
                float height = 0.82f + 0.06f * ((i*5+j+16)%4);
                var p = new Vector3(i*0.8f,0.25f,j*0.66f);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(p+new Vector3(s*0.13f,0.2f,0),new Vector3(0.13f,0.51f,0.19f),
                        ripe ? 13 : 8+s,0.12f,-s*34);
                }

                Box(p+Vector3.up*height*0.39f,new Vector3(0.085f,height*0.8f,0.09f),ripe ? 15 : 7);
                if (ripe)
                {
                    Box(p+Vector3.up*height*0.9f,new Vector3(0.23f,0.42f,0.2f),11+(i+j+4)%2,0.55f,9*i);
                    Box(p+new Vector3(0.16f,0.57f,0),new Vector3(0.18f,0.34f,0.17f),14,0.5f,-24);
                }
            }
        }

        return SaveMesh(ripe ? "Wheat" : "Sprouts");
    }

    private static Transform FieldPart(Transform parent, string name, Mesh mesh, Material material)
    {
        var node = parent.Find(name);
        if (!node)
        {
            node = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            node.SetParent(parent, false);
        }

        node.gameObject.layer = LayerMask.NameToLayer("Grass");
        node.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = node.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return node;
    }

    private static void Fields(Transform geometry, Terrain terrain)
    {
        var buildings = geometry.Find("Buildings");
        var farm = buildings.Find("Farm");
        if (!farm)
        {
            farm = new GameObject("Farm").transform;
            farm.SetParent(buildings, false);
            farm.position = new Vector3(-2.5f,0f,-27.5f);
        }

        var material = FarmMaterial();
        var bed = Bed();
        var wheat = Grain(true);
        var sprouts = Grain(false);
        var constants = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(
            "Assets/Data/Jsons/Excels/ConstConfig.bytes"));
        var json = (string)constants["data"][Config.Excel.CONST_HOME_FARM.ToString()]["Value"];
        var rules = Newtonsoft.Json.JsonConvert.DeserializeObject<FarmRules>(json);
        for (int i = 0; i < rules.plots.Length; i++)
        {
            var plot = FieldPart(farm, "Plot" + (i+1), bed, material);
            plot.position = new Vector3(rules.plots[i].x, 0f, rules.plots[i].z);
            FieldPart(plot, "Sprouts", sprouts, material).gameObject.SetActive(false);
            FieldPart(plot, "Wheat", wheat, material).gameObject.SetActive(false);
        }

        WaterTools(farm, material);
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        float scale = (data.alphamapResolution - 1) / data.size.x;
        int left = Mathf.FloorToInt((-14f - origin.x) * scale);
        int bottom = Mathf.FloorToInt((-36f - origin.z) * scale);
        int width = Mathf.CeilToInt(23f * scale);
        int height = Mathf.CeilToInt(21f * scale);
        var paint = data.GetAlphamaps(left, bottom, width, height);
        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                float x = origin.x + (left + col) / scale;
                float z = origin.z + (bottom + row) / scale;
                float path = Mathf.Max(Mathf.Abs(z+27.5f)-0.64f,Mathf.Abs(x+2.5f)-8.72f);
                float well = Mathf.Max(Mathf.Abs(x+0.5f)-0.65f, Mathf.Abs(z+23.5f)-4.3f);
                float cross = Mathf.Max(Mathf.Abs(Mathf.Abs(x+2.5f)-3f)-0.47f,Mathf.Abs(z+27.5f)-5.5f);
                float edge = Mathf.Min(path,well,cross) + 0.19f*Mathf.Sin(x*1.3f+z*0.7f);
                float weight = 0.88f*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-0.27f,0.65f,edge)));
                if (weight <= paint[row,col,1])
                    continue;

                float keep = (1-weight)/(1-paint[row,col,1]);
                paint[row,col,0] *= keep;
                paint[row,col,2] *= keep;
                paint[row,col,1] = weight;
            }
        }

        data.SetAlphamaps(left,bottom,paint);
        EditorUtility.SetDirty(data);
    }
}
