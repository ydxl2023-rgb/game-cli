using System;
using System.Collections.Generic;
using Oathx.MapGen;
using UnityEngine;

/// <summary>Render continuous chapters on a single plane and retain cliff edges for legacy maps.</summary>
public static class LevelGround
{
    /// <summary>Convert a grid cell into the same world position used by GridMap.</summary>
    public static Vector3 Position(MapPoint point)
    {
        return new Vector3(point.x * 0.5f + 0.25f, 0f, point.z * 0.5f + 0.25f);
    }

    /// <summary>One editable scene shared by all stages in a chapter.</summary>
    /// <param name="chapter">Chapter number.</param>
    /// <returns>Build Settings scene path.</returns>
    public static string ScenePath(int chapter)
    {
        return $"Assets/Scenes/Levels/Chapter{chapter:000}.unity";
    }

    public static string TexturePath(int chapter)
    {
        return $"Assets/Data/Levels/Chapter{chapter:000}/Landscape.png";
    }

    public static string OverviewPath(int chapter)
    {
        return $"Assets/Data/Levels/Chapter{chapter:000}/Overview.png";
    }

    public static string WallPath(int chapter)
    {
        return $"Assets/Data/Levels/Chapter{chapter:000}/Ramparts.asset";
    }

    /// <summary>The apron stays outside navigation and samples the nearest landscape edge.</summary>
    public static Mesh Plane(MapData map)
    {
        float width = map.width * .5f;
        float height = map.height * .5f;
        float x = width + 16;
        float z = height + 16;
        var mesh = new Mesh { name = "LevelGround" };
        mesh.vertices = new[]
        {
            new Vector3(-16, 0, -16), new Vector3(-16, 0, z),
            new Vector3(x, 0, z), new Vector3(x, 0, -16)
        };
        mesh.uv = new[]
        {
            new Vector2(-16 / width, -16 / height), new Vector2(-16 / width, z / height),
            new Vector2(x / width, z / height), new Vector2(x / width, -16 / height)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();

        return mesh;
    }

    /// <summary>Static contact shading in texture space. Moving actors use their own runtime shadows.</summary>
    public static void PreviewShadows(LevelMap level, Texture2D texture, bool includeActors = true)
    {
        var pixels = texture.GetPixels32();
        int width = texture.width;
        int height = texture.height;

        void Shade(MapPoint point, float radius, float strength)
        {
            float scale = (float)width / level.terrain.width;
            float cx = (point.x + .5f) * scale - .5f;
            float cz = (point.z + .5f) * scale - .5f;
            radius *= scale;
            int size = Mathf.CeilToInt(radius);
            for (int z = -size; z <= size; z++)
            {
                for (int x = -size; x <= size; x++)
                {
                    int px = (int)cx + x;
                    int pz = (int)cz + z;
                    if (px < 0 || pz < 0 || px >= width || pz >= height)
                        continue;

                    float dx = px - cx;
                    float dz = pz - cz;
                    float weight = Mathf.Clamp01(1f - (dx * dx + dz * dz) / (radius * radius));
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
            Shade(item.point, item.radius * 1.5f, item.kind == "Wall" ? 0.23f : 0.5f);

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

                pixels[index] = surface switch
                {
                    MapData.road => road,
                    MapData.clearing => clearing,
                    MapData.bank => new Color32(177, 184, 122, 255),
                    MapData.water => new Color32(67, 150, 177, 255),
                    MapData.deck => x % 3 == 0 ? new Color32(155, 142, 118, 255) : new Color32(197, 181, 154, 255),
                    MapData.wheat => x % 3 == 0 ? new Color32(165, 109, 48, 255) : new Color32(240, 193, 77, 255),
                    MapData.track => new Color32(96, 71, 48, 255),
                    _ => grass
                };
                if (level.version >= 3)
                    continue;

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

        if (level.version >= 3)
        {
            // A clamped visual margin keeps the ground under the camera at the map boundary.
            float right = map.width * .5f + 16;
            float top = map.height * .5f + 16;
            Quad(new Vector3(-16, 0, -16), new Vector3(-16, 0, top),
                new Vector3(right, 0, top), new Vector3(right, 0, -16), false);

            // Soften the navigation-cell steps along roads and banks once, before adding shadows.
            var source = (Color32[])pixels.Clone();
            for (int z = 1; z < map.height - 1; z++)
            {
                for (int x = 1; x < map.width - 1; x++)
                {
                    int i = z * map.width + x;
                    if ((cells[i] & 127) >= MapData.deck)
                        continue;

                    Color center = source[i];
                    Color row = (Color)source[i - 1] + source[i + 1];
                    Color column = (Color)source[i - map.width] + source[i + map.width];
                    pixels[i] = (center * 4 + row + column) * .125f;
                }
            }
        }
        else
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
