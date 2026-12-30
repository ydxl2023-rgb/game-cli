using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the noninteractive Main/TaskButton effect between the completed plate and its label.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HomeTaskHighlight : MaskableGraphic
{
    /// <summary>Alpha samples across ef_ui_renwu_1, read at eight-texel intervals.</summary>
    private static readonly byte[] falloff =
    {
        192, 192, 192, 192, 192, 192, 192, 192, 192, 194, 187, 177, 171, 161, 151, 138,
        123, 117, 104, 91, 78, 71, 58, 48, 42, 35, 29, 22, 19, 13, 6, 0, 0
    };

    /// <summary>Vertical alpha samples from ef_tex_mask_13 in image order.</summary>
    private static readonly byte[] mask =
    {
        1, 1, 2, 3, 10, 10, 22, 35, 46, 63, 82, 107, 142, 202, 244, 254,
        254, 251, 226, 170, 124, 95, 73, 53, 35, 25, 17, 10, 6, 3, 1, 1, 1
    };

    /// <summary>Cross-sections of the two stationary 20-second sprite particles.</summary>
    private static readonly byte[] border =
        { 4, 23, 105, 201, 189, 91, 37, 12, 0, 0, 7, 45, 90, 189, 198, 108, 40, 18, 0 };

    /// <summary>Texel rows at the bright edges of ef_ui_shaoguang_renwu_01_1.</summary>
    private static readonly byte[] rows = { 0, 2, 4, 5, 6, 7, 8, 10, 11, 41, 42, 44, 45, 46, 47, 48, 49, 50, 52 };

    /// <summary>Elapsed time starts on each new visible completion.</summary>
    private float started;

    /// <summary>Restart particle lifetime when the existing completion node becomes active.</summary>
    protected override void OnEnable()
    {
        started = Time.time;
        base.OnEnable();
    }

    /// <summary>Rebuild the original one-particle sweep in the 340 by 62 authored rectangle.</summary>
    /// <param name="mesh">Geometry owned by this nonblocking graphic.</param>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        DrawPlate(mesh, bounds);
        float age = Mathf.Repeat(Time.time - started, 1.5f) / 1.5f;
        float peak = 30840f / 65535f;
        float pulse = Mathf.Lerp(160f / 255f, 1f, age < peak ? age / peak : (1f - age) / (1f - peak));
        float phase = Time.time * 0.55f;
        for (int row = 0; row <= 8; row++)
        {
            float v = row / 8f;
            for (int column = 0; column <= 32; column++)
            {
                float u = column / 32f;
                // Mask UV rotates by 100 degrees, with a half-turn on the particle.
                float uv = 0.5f - 0.98480775f * (u - 0.5f) - 0.17364818f * (v - 0.5f) + phase;
                float sample = Mathf.Repeat(1f - uv, 1f) * 32f;
                int index = Mathf.Min(31, (int)sample);
                float alpha = Mathf.Lerp(mask[index], mask[index + 1], sample - index) / 255f;
                float intensity = pulse * alpha * alpha * falloff[column] / 255f;
                var tint = new Color(1f, 0.61f, 0.12f, intensity);
                var point = new Vector2(bounds.xMin + bounds.width * (0.073f + u * 2f) * 156f / 340f,
                    bounds.yMax - bounds.height * v);
                mesh.AddVert(point, tint, Vector2.zero);
                if (column == 0 || row == 0)
                    continue;

                int current = mesh.currentVertCount - 1;
                mesh.AddTriangle(current - 34, current - 33, current);
                mesh.AddTriangle(current - 34, current, current - 1);
            }
        }
    }

    /// <summary>Rebuild only the visible highlight without touching the HUD model or layout.</summary>
    private void Update()
    {
        SetVerticesDirty();
    }

    /// <summary>Port the two static particle layers to the same canvas mesh as the sweep.</summary>
    /// <param name="mesh">Target canvas geometry.</param>
    /// <param name="bounds">Local dimensions of the completed plate.</param>
    private static void DrawPlate(VertexHelper mesh, Rect bounds)
    {
        for (int row = 0; row < rows.Length; row++)
        {
            float v = rows[row] / 52f;
            for (int column = 0; column <= 16; column++)
            {
                float u = column / 16f;
                float side = Mathf.Clamp01(1f - u / 0.45f) * 171f / 255f;
                float rim = border[row] / 255f;
                float glow = Mathf.Max(side, rim) * 114f / 255f;
                float baseAlpha = 179f * 137f / (255f * 255f);
                var tint = Color.Lerp(new Color(0.57f, 0.25f, 0.12f),
                    new Color(1f, 0.65f, 0.19f), glow / baseAlpha);
                tint.a = column == 0 || column == 16 ? 0f :
                    Mathf.Max(glow, baseAlpha * Mathf.Clamp01(Mathf.Min(v, 1f - v) * 9f));
                var point = new Vector2(bounds.xMin + bounds.width * u, bounds.yMax - bounds.height * v);
                mesh.AddVert(point, tint, Vector2.zero);
                if (column == 0 || row == 0)
                    continue;

                int current = mesh.currentVertCount - 1;
                mesh.AddTriangle(current - 18, current - 17, current);
                mesh.AddTriangle(current - 18, current, current - 1);
            }
        }
    }
}
