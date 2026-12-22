using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>One reusable mesh for the chief's water jet and roof spray.</summary>
internal sealed class FireWaterJet
{
    private const int segments = 24;
    private const int sides = 8;
    private readonly Mesh mesh = new Mesh { name = "Bucket spray" };
    private readonly Material material = new Material(Shader.Find("Sprites/Default"));
    private readonly List<Vector3> vertices = new List<Vector3>(448);
    private readonly List<Color32> colors = new List<Color32>(448);
    private readonly List<int> indices = new List<int>(1500);
    private readonly GameObject view = new GameObject("FireWaterJet");
    private readonly Color32 foam = new Color32(230, 255, 255, 255);
    private readonly Color32 water = new Color32(63, 204, 255, 245);
    private readonly Color32 shade = new Color32(29, 161, 233, 225);

    public FireWaterJet(Transform parent)
    {
        view.transform.SetParent(parent, true);
        mesh.MarkDynamic();
        view.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = view.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Advance the front and tail separately so the last spray lands after the bucket tips back.</summary>
    public void Sample(Vector3 mouth, Vector3 roof, Vector3 side, float phase)
    {
        if (phase <= 0.27f || phase >= 0.98f)
        {
            Hide();
            return;
        }

        vertices.Clear();
        colors.Clear();
        indices.Clear();
        float head = Mathf.Clamp01((phase - 0.27f) / 0.16f);
        float tail = Mathf.Clamp01((phase - 0.72f) / 0.16f);
        float pressure = Mathf.Clamp01((phase - 0.27f) * 18f);
        var impact = roof + side * (0.54f * Mathf.Sin(phase * 14f));
        var delta = impact - mouth;
        float lift = Mathf.Clamp(delta.magnitude * 0.3f, 1.1f, 2.2f);
        if (tail < head)
        {
            for (int i = 0; i <= segments; i++)
            {
                float t = Mathf.Lerp(tail, head, (float)i / segments);
                float flow = t * 19f - phase * 51f;
                var center = mouth + delta * t + Vector3.up * (4f * lift * t * (1f - t));
                var tangent = delta + Vector3.up * (4f * lift * (1f - 2f * t));
                var up = Vector3.Cross(tangent, side).normalized;
                float width = pressure * (0.106f + 0.085f * t + 0.025f * Mathf.Sin(flow));
                int ring = vertices.Count;
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * (2f * Mathf.PI / sides) + 0.22f * Mathf.Sin(flow);
                    var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    vertices.Add(center + normal * width);
                    bool crest = j == 2 || j == 0 || j == 4 || Mathf.Sin(flow + j * 0.6f) > 0.7f;
                    colors.Add(crest ? foam : j > 4 ? shade : water);
                    if (i > 0)
                    {
                        int a = ring + j;
                        int b = ring + (j + 1) % sides;
                        Quad(a - sides, b - sides, b, a);
                    }
                }
            }
        }

        // Stagger the splash trajectories and narrow each droplet as it falls.
        for (int i = 0; i < 26; i++)
        {
            float age = phase - 0.43f - i * 0.003f;
            if (age < 0f)
                continue;

            const float cycle = 0.19f;
            float t = Mathf.Repeat(age, cycle) / cycle;
            float birth = phase - t * cycle;
            if (birth > 0.86f)
                continue;

            float angle = i * 2.4f + birth * 5f;
            var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var start = roof + side * (0.54f * Mathf.Sin(birth * 14f));
            var travel = outward * (0.9f + i % 5 * 0.26f);
            float height = 2.8f + (i % 4) * 0.85f;
            var point = start + travel * t + Vector3.up * (t * (height * (1f - t) - 0.46f));
            var axis = (travel + Vector3.up * (height * (1f - 2f * t) - 0.46f)).normalized;
            float size = (0.10f + i % 3 * 0.033f) * (1f - t * t);
            var across = Vector3.Cross(axis, Vector3.up).normalized * size;
            var along = axis * (size * 2.1f);
            var lateral = Vector3.Cross(axis, across);
            AddDrop(point, along, across, i % 2 == 0 ? foam : water);
            AddDrop(point, along, lateral, foam);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);
        view.SetActive(true);
    }

    private void AddDrop(Vector3 point, Vector3 along, Vector3 across, Color32 tint)
    {
        int start = vertices.Count;
        vertices.Add(point - along);
        vertices.Add(point - across);
        vertices.Add(point + along);
        vertices.Add(point + across);
        colors.Add(water);
        colors.Add(tint);
        colors.Add(foam);
        colors.Add(tint);
        Quad(start, start + 1, start + 2, start + 3);
    }

    private void Quad(int a, int b, int c, int d)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
        indices.Add(c);
        indices.Add(d);
        indices.Add(a);
    }

    public void Hide()
    {
        view.SetActive(false);
    }

    public void Dispose()
    {
        Object.Destroy(view);
        Object.Destroy(mesh);
        Object.Destroy(material);
    }
}
