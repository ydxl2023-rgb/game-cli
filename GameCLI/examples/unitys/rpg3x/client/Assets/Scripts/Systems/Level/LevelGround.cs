using System;
using System.Collections.Generic;
using Oathx.MapGen;
using UnityEngine;

/// <summary>Build a flat island with a continuous road texture and a shallow cut rock edge.</summary>
public static class LevelGround
{
    /// <summary>Convert a grid cell into the same world position used by GridMap.</summary>
    public static Vector3 Position(MapPoint point)
    {
        return new Vector3(point.x * 0.5f + 0.25f, 0f, point.z * 0.5f + 0.25f);
    }

    /// <summary>Static contact shading for the editor only. Moving actors use their own runtime shadows.</summary>
    public static void PreviewShadows(LevelMap level, Texture2D texture, bool includeActors = true)
    {
        var pixels = texture.GetPixels32();
        int width = texture.width;
        int height = texture.height;

        void Shade(MapPoint point, float radius, float strength)
        {
            int size = Mathf.CeilToInt(radius);
            for (int z = -size; z <= size; z++)
            {
                for (int x = -size; x <= size; x++)
                {
                    int px = point.x + x;
                    int pz = point.z + z;
                    if (px < 0 || pz < 0 || px >= width || pz >= height)
                        continue;

                    float weight = Mathf.Clamp01(1f - (x * x + z * z) / (radius * radius));
                    if (weight == 0)
                        continue;

                    int index = pz * width + px;
                    Color color = pixels[index];
                    color *= 1f - strength * weight;
                    color.a = 1f;
                    pixels[index] = color;
                }
            }
        }

        foreach (var item in level.terrain.objects)
            Shade(item.point, item.radius * 1.5f, 0.55f);

        foreach (var camp in level.camps)
        {
            if (!includeActors)
                break;

            foreach (var actor in camp.monsters)
                Shade(actor.point, 1.6f * actor.scalePercent / 100f, 0.65f);
        }

        texture.SetPixels32(pixels);
        texture.Apply();
    }

    /// <summary>Merge contiguous cells into strips. The caller owns the mesh and palette.</summary>
    public static Mesh Build(LevelMap level, out Texture2D palette)
    {
        var map = level.terrain;
        var cells = Convert.FromBase64String(map.cells);
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        var pixels = new Color32[cells.Length];
        Color32 grass = level.theme == 1 ? new Color32(166, 153, 72, 255) : new Color32(83, 157, 70, 255);
        Color32 road = new Color32(202, 173, 119, 255);
        Color32 clearing = new Color32(185, 151, 96, 255);
        Color32 stone = new Color32(98, 78, 68, 255);

        bool Land(int x, int z)
        {
            return x >= 0 && x < map.width && z >= 0 && z < map.height && cells[z * map.width + x] != 0;
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool edge)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int i = start; i < start + 4; i++)
            {
                var point = vertices[i];
                uv.Add(edge ? Vector2.zero : new Vector2(point.x * 2 / map.width, point.z * 2 / map.height));
            }

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        void Cliff(Vector3 a, Vector3 b)
        {
            var depth = Vector3.down * 2f;
            Quad(b, a, a + depth, b + depth, true);
        }

        for (int z = 0; z < map.height; z++)
        {
            int start = -1;
            for (int x = 0; x < map.width; x++)
            {
                int index = z * map.width + x;
                int surface = cells[index] & 127;
                if (surface == 0)
                {
                    pixels[index] = grass;
                    continue;
                }

                pixels[index] = surface == MapData.road ? road : surface == MapData.clearing ? clearing : grass;
                if (start < 0)
                    start = x;

                var a = new Vector3(x, 0, z) * 0.5f;
                var b = a + Vector3.forward * 0.5f;
                var c = b + Vector3.right * 0.5f;
                var d = a + Vector3.right * 0.5f;
                if (!Land(x, z - 1))
                    Cliff(d, a);
                if (!Land(x, z + 1))
                    Cliff(b, c);
                if (!Land(x - 1, z))
                    Cliff(a, b);
                if (!Land(x + 1, z))
                {
                    Cliff(c, d);
                    a.x = start * 0.5f;
                    b.x = a.x;
                    Quad(a, b, c, d, false);
                    start = -1;
                }
            }
        }

        pixels[0] = stone;
        palette = new Texture2D(map.width, map.height, TextureFormat.RGBA32, false);
        palette.wrapMode = TextureWrapMode.Clamp;
        palette.SetPixels32(pixels);
        palette.Apply();
        var mesh = new Mesh { name = "LevelGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
