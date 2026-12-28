using System.Collections.Generic;
using UnityEngine;

/// <summary>Village fruit bushes with shared low-poly leaves and removable berry clusters.</summary>
internal sealed class HomeBerryPatch : System.IDisposable
{
    /// <summary>Scene parent for both the crowns and fruit.</summary>
    private readonly Transform group;

    /// <summary>Fruit renderer transforms in site order.</summary>
    private readonly Transform[] fruit;

    /// <summary>Shared evergreen geometry.</summary>
    private readonly Mesh foliage;

    /// <summary>Shared ripe fruit geometry.</summary>
    private readonly Mesh berries;

    /// <summary>Single opaque vertex color material.</summary>
    private readonly Material material;

    /// <summary>Plant all sites on the flat village ground without adding navigation obstacles.</summary>
    /// <param name="parent">Scene root.</param>
    /// <param name="crop">Configured fruit sites.</param>
    internal HomeBerryPatch(Transform parent, TownProduct crop)
    {
        foliage = Build(false);
        berries = Build(true);
        material = new Material(Resources.Load<Shader>("HomeWeather/BerryBush"));
        group = new GameObject("BerryBushes").transform;
        group.SetParent(parent, false);
        fruit = new Transform[crop.sites.Length];
        for (int i = 0; i < fruit.Length; i++)
        {
            var site = crop.sites[i];
            var bush = Create("Bush_" + i, group, foliage);
            bush.position = new Vector3(site.x, 0f, site.z);
            bush.rotation = Quaternion.Euler(0f, 137f * i, 0f);
            fruit[i] = Create("Fruit", bush, berries);
        }
    }

    /// <summary>Release shared meshes on leaving Home.</summary>
    public void Dispose()
    {
        Object.Destroy(group.gameObject);
        Object.Destroy(material);
        Object.Destroy(foliage);
        Object.Destroy(berries);
    }

    /// <summary>Only the fruit is removed during regrowth.</summary>
    /// <param name="index">Location in the crop table.</param>
    /// <param name="ripe">Whether the fruit should be visible.</param>
    internal void SetRipe(int index, bool ripe)
    {
        if (fruit[index].gameObject.activeSelf != ripe)
            fruit[index].gameObject.SetActive(ripe);
    }

    /// <summary>Pick ripe fruit without adding colliders to the village.</summary>
    /// <param name="ray">Screen selection ray.</param>
    /// <param name="point">Ground position for navigation.</param>
    /// <returns>Whether the selection reached a ripe bush.</returns>
    internal bool Pick(Ray ray, out Vector3 point)
    {
        foreach (var cluster in fruit)
        {
            if (cluster.gameObject.activeSelf
                && new Bounds(cluster.position + Vector3.up * 0.55f, new Vector3(1.9f, 1.35f, 1.9f))
                    .IntersectRay(ray))
            {
                point = cluster.position;

                return true;
            }
        }

        point = Vector3.zero;

        return false;
    }

    /// <summary>Attach one shared mesh without individual materials.</summary>
    /// <param name="name">Object name.</param>
    /// <param name="parent">Local origin.</param>
    /// <param name="mesh">Reusable geometry.</param>
    /// <returns>Created child.</returns>
    private Transform Create(string name, Transform parent, Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return go.transform;
    }

    /// <summary>Build faceted crowns with a shared local origin.</summary>
    /// <param name="fruit">Select fruit clusters or foliage.</param>
    /// <returns>Geometry reusable across all sites.</returns>
    private static Mesh Build(bool fruit)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var indices = new List<int>();

        void Crown(Vector3 center, Vector3 size, Color32 tint)
        {
            const int sides = 7;
            for (int ring = 0; ring < 4; ring++)
            {
                int start = vertices.Count;
                float radius = ring == 0 || ring == 3 ? 0f : ring == 1 ? 1f : 0.78f;
                float height = ring == 0 ? -1f : ring == 1 ? -0.28f : ring == 2 ? 0.54f : 1f;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * (Mathf.PI * 2f / sides) + ring * 0.28f;
                    var p = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                    vertices.Add(center + Vector3.Scale(p, size));
                    colors.Add(tint);
                    if (ring == 0)
                        continue;

                    int a = start + i;
                    int b = start + (i + 1) % sides;
                    if (ring > 1)
                        indices.AddRange(new[] { a - sides, a, b - sides });

                    if (ring < 3)
                        indices.AddRange(new[] { b - sides, a, b });
                }
            }
        }

        if (!fruit)
        {
            Crown(new Vector3(0, 0.035f, 0), new Vector3(0.93f, 0.04f, 0.77f), new Color32(68, 61, 32, 255));
            Crown(new Vector3(0, 0.7f, 0), new Vector3(0.68f, 0.63f, 0.64f), new Color32(136, 185, 56, 255));
        }

        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var side = new Vector3(-outward.z, 0, outward.x);
            var center = outward * 0.55f + Vector3.up * (0.43f + (i % 3) * 0.08f);
            if (!fruit)
            {
                var color = i % 2 == 0 ? new Color32(76, 143, 45, 255) : new Color32(105, 164, 48, 255);
                Crown(center, new Vector3(0.53f, 0.5f, 0.53f), color);
                continue;
            }

            var stem = center + outward * 0.32f + Vector3.up * 0.36f;
            Crown(stem, Vector3.one * 0.145f, new Color32(251, 43, 54, 255));
            Crown(stem + side * 0.19f - Vector3.up * 0.08f, Vector3.one * 0.115f, new Color32(192, 13, 40, 255));
            Crown(stem - side * 0.16f + Vector3.up * 0.06f, Vector3.one * 0.1f, new Color32(255, 100, 44, 255));
        }

        var mesh = new Mesh { name = fruit ? "Ripe berries" : "Berry bush" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);

        return mesh;
    }
}
