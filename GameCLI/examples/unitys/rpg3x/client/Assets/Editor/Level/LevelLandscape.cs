using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Bake the visual surface from design coordinates independently of the A* raster.</summary>
internal sealed class LevelLandscape
{
    private const int size = 1024;
    private const float step = 1280f / size;
    private readonly Color32[] pixels = new Color32[size * size];
    private readonly float[] distance = new float[size * size];

    private static int Index(int x, int y)
    {
        return (size - 1 - y) * size + x;
    }

    private static int Pixel(float value)
    {
        return Mathf.Clamp(Mathf.FloorToInt(value / step), 0, size - 1);
    }

    private static float Blend(float d, float edge)
    {
        float t = Mathf.Clamp01(.5f - .5f * d / edge);

        return t * t * (3 - 2 * t);
    }

    private void Clear()
    {
        System.Array.Fill(distance, float.MaxValue);
    }

    /// <summary>Accumulate a union before painting so neighboring segments never leave seams.</summary>
    private void Stroke(int[] line, float radius, float feather, bool closed = false)
    {
        int end = closed ? line.Length + 2 : line.Length;
        float pad = radius + feather;
        for (int i = 2; i < end; i += 2)
        {
            var a = new Vector2(line[i - 2], line[i - 1]);
            var b = new Vector2(line[i % line.Length], line[i % line.Length + 1]);
            var delta = b - a;
            float length = Mathf.Max(.001f, delta.sqrMagnitude);
            int right = Pixel(Mathf.Max(a.x, b.x) + pad);
            int bottom = Pixel(Mathf.Max(a.y, b.y) + pad);
            for (int y = Pixel(Mathf.Min(a.y, b.y) - pad); y <= bottom; y++)
            {
                for (int x = Pixel(Mathf.Min(a.x, b.x) - pad); x <= right; x++)
                {
                    var relative = new Vector2((x + .5f) * step, (y + .5f) * step) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(relative, delta) / length);
                    float d = (relative - delta * t).magnitude - radius;
                    int index = Index(x, y);
                    distance[index] = Mathf.Min(d, distance[index]);
                }
            }
        }
    }

    private void Paint(Color32 color, float edge)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            if (distance[i] < edge)
                pixels[i] = Color32.Lerp(pixels[i], color, Blend(distance[i], edge));
        }
    }

    private void Yard(int[] polygon)
    {
        Clear();
        Stroke(polygon, 0, 7, true);
        int left = size, right = 0, top = size, bottom = 0;
        for (int i = 0; i < polygon.Length; i += 2)
        {
            left = Mathf.Min(left, Pixel(polygon[i] - 7));
            right = Mathf.Max(right, Pixel(polygon[i] + 7));
            top = Mathf.Min(top, Pixel(polygon[i + 1] - 7));
            bottom = Mathf.Max(bottom, Pixel(polygon[i + 1] + 7));
        }

        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                if (LevelRegionPlan.Inside((x + .5f) * step, (y + .5f) * step, polygon))
                    distance[Index(x, y)] *= -1;
            }
        }

        Paint(new Color32(190, 158, 106, 255), 7);
    }

    private void Planks(int[] box, bool field)
    {
        for (int y = Pixel(box[1]); y <= Pixel(box[3]); y++)
        {
            for (int x = Pixel(box[0]); x <= Pixel(box[2]); x++)
            {
                float u = (x + .5f) * step;
                float v = (y + .5f) * step;
                float border = Mathf.Min(Mathf.Min(u - box[0], box[2] - u), Mathf.Min(v - box[1], box[3] - v));
                float stripe = Mathf.Abs(Mathf.Repeat(u - box[0], 15) - 7.5f);
                Color32 light = field ? new Color32(240, 193, 77, 255) : new Color32(197, 181, 154, 255);
                Color32 dark = field ? new Color32(165, 109, 48, 255) : new Color32(155, 142, 118, 255);
                var color = Color32.Lerp(light, dark, Blend(5.5f - stripe, field ? 2 : 1));
                int i = Index(x, y);
                pixels[i] = Color32.Lerp(pixels[i], color, Blend(-border, field ? 3 : 1));
            }
        }
    }

    public Texture2D Bake(LevelRegionPlan plan, LevelMap map)
    {
        // Bake broad meadow and woodland colour patches, with no runtime texture layers.
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float broad = Mathf.PerlinNoise(x * .013f + 3, y * .013f);
                float patch = Mathf.PerlinNoise(x * .042f, y * .042f);
                float meadow = Mathf.SmoothStep(0, 1, (broad + patch * .34f - .46f) * 2.3f);
                pixels[Index(x, y)] = Color32.Lerp(new Color32(68, 137, 70, 255),
                    new Color32(116, 172, 70, 255), meadow);
            }
        }

        foreach (var yard in plan.yards)
            Yard(yard);

        Clear();
        for (int i = 0; i < plan.roads.Length; i++)
            Stroke(plan.roads[i], i == 0 ? 22 : 13, 6);

        Paint(new Color32(202, 173, 119, 255), 6);
        foreach (var field in plan.fields)
            Planks(field, true);

        Clear();
        foreach (var rail in plan.rail)
            Stroke(rail, 10, 2);

        for (int i = 0; i < pixels.Length; i++)
            distance[i] = Mathf.Abs(distance[i] + 2.5f) - 2;

        Paint(new Color32(96, 71, 48, 255), 1.5f);
        Clear();
        Stroke(plan.river, 41, 5);
        Paint(new Color32(177, 184, 122, 255), 5);
        Clear();
        Stroke(plan.river, 31, 2);
        Paint(new Color32(67, 150, 177, 255), 2);
        Planks(plan.bridge, false);

        Clear();
        foreach (var wall in plan.walls)
            Stroke(wall, 0, 16);

        for (int i = 0; i < pixels.Length; i++)
        {
            if (distance[i] < 16)
                pixels[i] = Color32.Lerp(pixels[i], new Color32(24, 18, 26, 255), .4f * Blend(distance[i] - 6, 10));
        }

        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        LevelGround.PreviewShadows(map, texture, false);

        return texture;
    }

    public void Export(LevelRegionPlan plan, LevelMap map)
    {
        var texture = Bake(plan, map);
        string path = LevelGround.TexturePath(plan.chapter);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.mipmapEnabled = true;
        importer.isReadable = false;
        importer.SaveAndReimport();

        var mesh = new LevelWallMesh().Build(plan);
        path = LevelGround.WallPath(plan.chapter);
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved)
        {
            // Update live vertex buffers as well as the serialized asset on repeated exports.
            saved.Clear();
            saved.vertices = mesh.vertices;
            saved.normals = mesh.normals;
            saved.uv = mesh.uv;
            saved.triangles = mesh.triangles;
            saved.UploadMeshData(false);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            Object.DestroyImmediate(mesh);
        }
        else
            AssetDatabase.CreateAsset(mesh, path);
    }
}
