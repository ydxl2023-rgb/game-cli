using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Pulsing objective marker, independent of movement input.</summary>
internal sealed class HomeTaskGuide : IDisposable
{
    /// <summary>Owns all guide renderers.</summary>
    private readonly GameObject root;

    /// <summary>Ground marker and travelling wave.</summary>
    private readonly LineRenderer ring;

    /// <summary>Expanding outer edge of the marker.</summary>
    private readonly LineRenderer wave;

    /// <summary>Common marker material.</summary>
    private readonly Material solid;

    /// <summary>Build the marker once per Home visit.</summary>
    /// <param name="parent">World presentation owner.</param>
    internal HomeTaskGuide(Transform parent)
    {
        root = new GameObject("HomeTaskGuide");
        root.SetActive(false);
        root.transform.SetParent(parent, false);
        solid = new Material(Shader.Find("Sprites/Default"));
        ring = CreateLine("Destination", solid, 0.13f);
        wave = CreateLine("Pulse", solid, 0.08f);
        ring.startColor = ring.endColor = new Color(0.72f, 1f, 0.4f);
        ring.loop = wave.loop = true;
        ring.positionCount = wave.positionCount = 48;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            var point = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            ring.SetPosition(i, point * 0.72f);
            wave.SetPosition(i, point);
        }
    }

    /// <summary>Release only the rendering assets owned by this guide.</summary>
    public void Dispose()
    {
        UnityEngine.Object.Destroy(root);
        UnityEngine.Object.Destroy(solid);
    }

    /// <summary>Draw the requested destination even when the path has no remaining segments.</summary>
    /// <param name="target">Ground point or null while no travel is required.</param>
    internal void Draw(Vector3? target)
    {
        if (root.activeSelf != target.HasValue)
            root.SetActive(target.HasValue);

        if (!target.HasValue)
            return;

        root.transform.position = target.Value + Vector3.up * 0.09f;
        float t = Mathf.Repeat(Time.time, 1.15f) / 1.15f;
        wave.transform.localScale = Vector3.one * (0.74f + t * 0.65f);
        wave.startColor = wave.endColor = new Color(0.42f, 1f, 0.38f, 1f - t);
    }

    /// <summary>Build a noninteractive unlit stroke.</summary>
    /// <param name="name">Child name.</param>
    /// <param name="material">Shared material.</param>
    /// <param name="width">World-space stroke width.</param>
    /// <returns>Configured line.</returns>
    private LineRenderer CreateLine(string name, Material material, float width)
    {
        var node = new GameObject(name);
        node.transform.SetParent(root.transform, false);
        var line = node.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;

        return line;
    }
}
