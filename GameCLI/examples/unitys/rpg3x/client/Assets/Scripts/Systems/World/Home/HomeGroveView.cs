using UnityEngine;
using System.Collections.Generic;

/// <summary>Tree recoil, exposed soil and recoverable seed clusters.</summary>
public sealed class HomeGroveView
{
    private sealed class Tree
    {
        public Transform trunk;
        public Vector3 position;
        public Quaternion upright;
        public Vector3 axis;
        public Vector3 root;
        public Vector3 drop;
        public Transform pit;
        public Transform seed;
        public float started;
        public bool attempted;
        public float collected = -1f;
    }

    private readonly Tree[] trees;
    private readonly CampfireRules.Logging rule;
    private bool initialized;
    private Mesh pitMesh;
    private Mesh seedMesh;
    private Material material;

    public HomeGroveView(Transform[] anchors, CampfireRules.Logging settings)
    {
        rule = settings;
        trees = new Tree[anchors.Length];
        for (int i = 0; i < anchors.Length; i++)
        {
            var anchor = anchors[i];
            var site = rule.sites[i];
            trees[i] = new Tree
            {
                trunk = anchor.parent,
                position = anchor.parent.position,
                upright = anchor.parent.rotation,
                axis = Vector3.Cross(Vector3.up, anchor.forward),
                root = new Vector3(site.trunkX, 0f, site.trunkZ),
                drop = new Vector3(site.x, 0.14f, site.z)
            };
        }
    }

    public void Swing(int index, float progress)
    {
        if (index < 0)
            return;

        var tree = trees[index];
        float t = Mathf.Clamp01((Mathf.Repeat(progress, 1f) - 0.36f) / 0.64f);
        float angle = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * rule.shakeDegrees;
        var rotation = Quaternion.AngleAxis(angle, tree.axis);
        tree.trunk.SetPositionAndRotation(tree.root + rotation * (tree.position - tree.root), rotation * tree.upright);
    }

    /// <summary>Spawn before the last tree disappears. Restoring a save skips the fall.</summary>
    public int Update(HomeGrove grove, Vector3 chief, bool ready)
    {
        int slot = -1;
        for (int i = 0; i < trees.Length; i++)
        {
            if (!grove.Empty(i))
                continue;

            var tree = trees[i];
            if (!tree.pit)
            {
                tree.started = Time.time - (initialized ? 0f : 2f);
                tree.pit = Create(tree, "SoilPit", pitMesh ??= BuildMesh(false));
                tree.pit.position = tree.root;
                tree.pit.gameObject.SetActive(false);
                if (!grove.Picked(i))
                    tree.seed = Create(tree, "PineSeed", seedMesh ??= BuildMesh(true));
            }

            float age = Time.time - tree.started;
            if (age >= 0.28f && !tree.pit.gameObject.activeSelf)
            {
                tree.trunk.gameObject.SetActive(false);
                tree.pit.gameObject.SetActive(true);
            }

            if (!tree.seed)
                continue;

            if (grove.Picked(i))
            {
                if (tree.collected < 0f)
                    tree.collected = Time.time;

                float u = Mathf.Clamp01((Time.time - tree.collected) / 0.42f);
                tree.seed.position = Vector3.Lerp(tree.drop, chief + Vector3.up, u)
                    + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.65f;
                tree.seed.localScale = Vector3.one * (1f - u);
                if (u >= 1f)
                    Object.Destroy(tree.seed.gameObject);

                continue;
            }

            float t = Mathf.Clamp01(age / 0.75f);
            tree.seed.position = Vector3.Lerp(tree.root + Vector3.up * 1.7f, tree.drop, t)
                + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.65f + 0.04f * Mathf.Sin(age * 4f));
            var delta = chief - tree.drop;
            if (delta.x * delta.x + delta.z * delta.z > rule.seedReach * rule.seedReach)
                tree.attempted = false;
            else if (age >= 1.15f && ready && !tree.attempted && slot < 0)
            {
                tree.attempted = true;
                slot = i;
            }
        }

        initialized = true;
        return slot;
    }

    private Transform Create(Tree tree, string name, Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(tree.trunk.parent, true);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        material ??= new Material(Shader.Find("Sprites/Default"));
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    /// <summary>One shared vertex-coloured mesh per prop. No colliders or per-drop materials.</summary>
    private static Mesh BuildMesh(bool seeds)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        const int count = 10;

        void Ring(Vector3 center, float radius, float y, Color32 color, bool connect)
        {
            int start = vertices.Count;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                float r = radius * (1f + 0.07f * Mathf.Sin(i * 4f));
                vertices.Add(center + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                colors.Add(color);
                if (!connect)
                    continue;

                int k = start + i;
                int n = start + (i + 1) % count;
                triangles.AddRange(new[] { k - count, n - count, k, k, n - count, n });
            }
        }

        if (seeds)
        {
            foreach (float offset in new[] { -0.15f, 0.15f })
            {
                var at = new Vector3(offset, 0f, offset * 0.4f);
                Ring(at, 0f, -0.09f, new Color32(111, 53, 25, 255), false);
                Ring(at, 0.16f, 0.13f, new Color32(233, 157, 58, 255), true);
                Ring(at, 0.13f, 0.21f, new Color32(255, 219, 109, 255), true);
                Ring(at, 0.12f, 0.25f, new Color32(78, 148, 33, 255), true);
                Ring(at + Vector3.right * offset, 0f, 0.48f, new Color32(199, 255, 70, 255), true);
            }
        }
        else
        {
            Ring(Vector3.zero, 0.94f, 0.025f, new Color32(163, 112, 65, 255), false);
            Ring(Vector3.zero, 0.71f, 0.13f, new Color32(128, 78, 42, 255), true);
            Ring(Vector3.zero, 0.52f, 0.045f, new Color32(72, 42, 26, 255), true);
            Ring(Vector3.zero, 0f, 0.035f, new Color32(53, 31, 22, 255), true);
        }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    public void Dispose()
    {
        Object.Destroy(pitMesh);
        Object.Destroy(seedMesh);
        Object.Destroy(material);
    }
}
