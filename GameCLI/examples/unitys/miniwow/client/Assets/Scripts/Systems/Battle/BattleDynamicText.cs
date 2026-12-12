using UnityEngine;
using UnityEngine.UI;

/// <summary>Ports the original single-line DynamicFont glyph, baseline, gutter and cardinal-outline contract.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BattleDynamicText : MaskableGraphic
{
    /// <summary>Original byte-identical HanYiJingKai font.</summary>
    [SerializeField] private Font font;

    /// <summary>Original component format size before device raster scaling.</summary>
    [SerializeField] private int formatSize;

    /// <summary>Source pixels converted to authored canvas units.</summary>
    [SerializeField] private float units;

    /// <summary>Original outline width in source pixels.</summary>
    [SerializeField] private float outlineWidth;

    /// <summary>Original outline color.</summary>
    [SerializeField] private Color outlineColor;

    /// <summary>Cardinal source4direction contract;8also includes the diagonal directions.</summary>
    [SerializeField] private Vector2[] outlineDirections;

    /// <summary>Current localized single-line title.</summary>
    private string value = string.Empty;

    /// <summary>Raster font size used by the current actual canvas.</summary>
    private int requestedSize;

    /// <summary>Actual physical pixels per canvas unit.</summary>
    private float rasterScale;

    /// <summary>Whether the current glyph request owns font texture rebuilding.</summary>
    private bool preparing;

    /// <summary>Source format size selected for the current pooled title.</summary>
    private int activeFormatSize;

    /// <summary>Source color selected for the current pooled title.</summary>
    private Color activeColor;

    /// <summary>Supplies the native Graphic material texture contract.</summary>
    public override Texture mainTexture
    {
        get {
            return font && font.material ? font.material.mainTexture : base.mainTexture;
        }
    }

    /// <summary>Subscribes to the shared native font atlas lifecycle.</summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        Font.textureRebuilt += OnFontTextureRebuilt;
    }

    /// <summary>Releases the shared font rebuild subscription with the component.</summary>
    protected override void OnDisable()
    {
        Font.textureRebuilt -= OnFontTextureRebuilt;
        base.OnDisable();
    }

    /// <summary>Measures using original DynamicFont metrics and source auto-size Both.</summary>
    /// <param name="text">Localized raw title, already formatted by the owning page.</param>
    public void SetText(string text)
    {
        value = text;
        activeFormatSize = formatSize;
        activeColor = color;
        RebuildText();
    }

    /// <summary>Applies original BuffShow overrides without changing the serialized pooled defaults.</summary>
    /// <param name="text">Frozen original state name.</param>
    /// <param name="size">Original override size, or zero for the authored source format.</param>
    /// <param name="tint">Actual source type color or configured override.</param>
    public void SetStyledText(string text, int size, Color tint)
    {
        value = text;
        activeFormatSize = size > 0 ? size : formatSize;
        activeColor = tint;
        RebuildText();
    }

    /// <summary>Builds source-sized glyphs and the original cardinal outline before the text body.</summary>
    /// <param name="mesh">Mesh provided by the native UI contract.</param>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (value.Length == 0)
            return;
        Prepare();
        foreach (Vector2 direction in outlineDirections)
            Draw(mesh, direction * (outlineWidth * units), outlineColor);
        Draw(mesh, Vector2.zero, activeColor);
    }

    /// <summary>Rebuilds the current source title while preserving its selected original format.</summary>
    private void RebuildText()
    {
        rasterScale = canvas.scaleFactor;
        requestedSize = Mathf.Max(1, Mathf.FloorToInt(activeFormatSize * units * rasterScale));
        Prepare();
        float width = 0;
        foreach (char character in value)
        {
            if (!font.GetCharacterInfo(character, out var glyph, requestedSize, FontStyle.Normal))
                throw new System.InvalidOperationException("Missing original dynamic glyph " + (int)character);
            width += glyph.advance / (units * rasterScale);
        }
        float height = Mathf.RoundToInt(requestedSize * 1.25f) / (units * rasterScale);
        rectTransform.sizeDelta = new Vector2(Mathf.RoundToInt(width + 4), Mathf.RoundToInt(height + 4)) * units;
        SetVerticesDirty();
        SetMaterialDirty();
    }

    /// <summary>Maintains crisp glyph requests if the actual canvas raster scale changes.</summary>
    private void LateUpdate()
    {
        if (value.Length > 0 && canvas.scaleFactor != rasterScale)
            RebuildText();
    }

    /// <summary>Requests actual font glyphs without recursively responding to that request.</summary>
    private void Prepare()
    {
        preparing = true;
        try {
            font.RequestCharactersInTexture(value, requestedSize, FontStyle.Normal);
        }
        finally {
            preparing = false;
        }
    }

    /// <summary>Invalidates texture and UVs when another text component rebuilds the shared font.</summary>
    /// <param name="rebuilt">Font whose actual atlas changed.</param>
    private void OnFontTextureRebuilt(Font rebuilt)
    {
        if (!this || rebuilt != font || preparing || !IsActive())
            return;
        if (CanvasUpdateRegistry.IsRebuildingGraphics() || CanvasUpdateRegistry.IsRebuildingLayout())
            UpdateGeometry();
        else
            SetAllDirty();
    }

    /// <summary>Emits one source glyph pass at the actual native font baseline.</summary>
    /// <param name="mesh">Native target mesh.</param>
    /// <param name="offset">Source outline offset converted to canvas units.</param>
    /// <param name="tint">Original pass color.</param>
    private void Draw(VertexHelper mesh, Vector2 offset, Color32 tint)
    {
        float x = rectTransform.rect.xMin + 2 * units + offset.x;
        float y = rectTransform.rect.yMax - 2 * units - requestedSize / rasterScale + offset.y;
        foreach (char character in value)
        {
            if (!font.GetCharacterInfo(character, out var glyph, requestedSize, FontStyle.Normal))
                continue;
            float left = x + glyph.minX / rasterScale;
            float right = x + glyph.maxX / rasterScale;
            float top = y + glyph.maxY / rasterScale;
            float bottom = y + glyph.minY / rasterScale;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), tint, glyph.uvBottomLeft);
            mesh.AddVert(new Vector3(left, top), tint, glyph.uvTopLeft);
            mesh.AddVert(new Vector3(right, top), tint, glyph.uvTopRight);
            mesh.AddVert(new Vector3(right, bottom), tint, glyph.uvBottomRight);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
            x += glyph.advance / rasterScale;
        }
    }
}
