using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders the recovered resizable BattleFont using its native glyph metrics.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BattleBitmapText : MaskableGraphic
{
    /// <summary>One non-TTF glyph after the source package loader resolves its image.</summary>
    [Serializable]
    private sealed class Glyph
    {
        /// <summary>Unicode code point from the original font table.</summary>
        [SerializeField] private int character;

        /// <summary>Unscaled crop offset and size in source pixels.</summary>
        [SerializeField] private Rect bounds;

        /// <summary>Bottom-left UV rectangle in the lossless repacked atlas.</summary>
        [SerializeField] private Rect uv;

        /// <summary>Resolved source advance before per-glyph rounding.</summary>
        [SerializeField] private int advance;

        /// <summary>Resolved source baseline height.</summary>
        [SerializeField] private int lineHeight;

        /// <summary>Checks the original code point.</summary>
        /// <param name="value">Requested character.</param>
        /// <returns>Whether the source code point matches.</returns>
        public bool Matches(char value) {
            return character == value;
        }

        /// <summary>Measures before source letter spacing and canvas conversion.</summary>
        /// <param name="scale">Requested font size divided by native size.</param>
        /// <returns>Rounded source advance and baseline.</returns>
        public Vector2 Measure(float scale)
        {
            return new Vector2(Mathf.RoundToInt(advance * scale), Mathf.RoundToInt(lineHeight * scale));
        }

        /// <summary>Emits the original cropped glyph without rounding its drawing rectangle.</summary>
        /// <param name="mesh">Current native UI mesh.</param>
        /// <param name="topLeft">Line cursor before glyph offsets.</param>
        /// <param name="baseline">Rounded source line baseline.</param>
        /// <param name="scale">Requested font size divided by native size.</param>
        /// <param name="units">Canvas units per source pixel.</param>
        /// <param name="tint">Original component color.</param>
        public void Draw(VertexHelper mesh, Vector2 topLeft, float baseline, float scale, float units, Color32 tint)
        {
            float left = topLeft.x + bounds.x * scale * units;
            float top = topLeft.y + ((lineHeight - bounds.y) * scale - baseline) * units;
            float right = left + bounds.width * scale * units;
            float bottom = top - bounds.height * scale * units;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), tint, new Vector2(uv.xMin, uv.yMin));
            mesh.AddVert(new Vector3(left, top), tint, new Vector2(uv.xMin, uv.yMax));
            mesh.AddVert(new Vector3(right, top), tint, new Vector2(uv.xMax, uv.yMax));
            mesh.AddVert(new Vector3(right, bottom), tint, new Vector2(uv.xMax, uv.yMin));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }

    /// <summary>Lossless atlas assembled from original independent glyph crops.</summary>
    [SerializeField] private Texture2D atlas;

    /// <summary>Native font table size.</summary>
    [SerializeField] private int sourceSize;

    /// <summary>Component text format size.</summary>
    [SerializeField] private int formatSize;

    /// <summary>Source letter spacing, applied after each rounded advance.</summary>
    [SerializeField] private int letterSpacing;

    /// <summary>Source pixels to authored canvas units.</summary>
    [SerializeField] private float units;

    /// <summary>Resolved original glyphs with their crop offsets.</summary>
    [SerializeField] private Glyph[] glyphs;

    /// <summary>Current formatted report value.</summary>
    private string value = string.Empty;

    /// <summary>Rounded native baseline for the current line.</summary>
    private float baseline;

    /// <summary>Supplies the native Graphic texture contract.</summary>
    public override Texture mainTexture
    {
        get {
            return atlas ? atlas : Texture2D.whiteTexture;
        }
    }

    /// <summary>Applies source auto-size Both after per-glyph advance rounding.</summary>
    /// <param name="text">Formatted numeric value using original glyphs.</param>
    public void SetText(string text)
    {
        value = text;
        float width = 0;
        baseline = 0;
        foreach (char character in value)
        {
            Vector2 measure = Find(character).Measure((float)formatSize / sourceSize);
            width += measure.x + letterSpacing;
            baseline = Mathf.Max(baseline, measure.y);
        }
        if (value.Length > 0)
            width -= letterSpacing;
        rectTransform.sizeDelta = new Vector2(Mathf.Round(width + 4), Mathf.Round(baseline + 4)) * units;
        SetVerticesDirty();
    }

    /// <summary>Builds the bitmap mesh with native two-pixel gutters.</summary>
    /// <param name="mesh">Mesh supplied by the native Graphic contract.</param>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (string.IsNullOrEmpty(value))
            return;
        float scale = (float)formatSize / sourceSize;
        float x = rectTransform.rect.xMin + 2 * units;
        float y = rectTransform.rect.yMax - 2 * units;
        foreach (char character in value)
        {
            var glyph = Find(character);
            glyph.Draw(mesh, new Vector2(x, y), baseline, scale, units, color);
            x += (glyph.Measure(scale).x + letterSpacing) * units;
        }
    }

    /// <summary>Requires a real recovered glyph instead of silently substituting another font.</summary>
    /// <param name="character">Requested original code point.</param>
    /// <returns>Resolved native glyph.</returns>
    private Glyph Find(char character)
    {
        foreach (var glyph in glyphs)
            if (glyph.Matches(character))
                return glyph;

        throw new InvalidOperationException("BattleFont has no glyph for code point " + (int)character);
    }
}
