using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Projects the original SkillDetailCom name gear independently of its localized text.</summary>
[Serializable]
public sealed class HeroSkillTitle
{
    /// <summary>Existing BubbleName target also updated by SyncText.</summary>
    [SerializeField]
    private Text caption;

    /// <summary>Colors in the original quality controller's page order.</summary>
    [SerializeField]
    private Color[] colors;

    /// <summary>Applies the selected skill version's one-based source quality.</summary>
    /// <param name="quality">Original skill quality, independent of the hero and its current star.</param>
    public void SetQuality(int quality)
    {
        caption.color = colors[quality - 1];
    }
}

/// <summary>Preserves original language anchors and resolves clicks against rendered glyphs.</summary>
public sealed class HeroDescriptionText : Text, IPointerDownHandler, IPointerClickHandler
{
    /// <summary>Original anchors, including unquoted language keys.</summary>
    private static readonly Regex anchors = new Regex(
        @"<a\s+href\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))\s*>(.*?)</a\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline);

    /// <summary>Nested color tags cannot replace the geometry marker.</summary>
    private static readonly Regex colors = new Regex(@"</?color(?:=[^>]+)?>", RegexOptions.IgnoreCase);

    /// <summary>Per-anchor visible glyph rectangles after wrapping.</summary>
    private readonly List<(string href, Color32 marker, List<Rect> bounds, Color32 color)> links
        = new List<(string, Color32, List<Rect>, Color32)>();

    /// <summary>Unmodified original markup.</summary>
    private string source;

    /// <summary>Press position used to exclude scrolling gestures.</summary>
    private Vector2 pressed;

    /// <summary>Presentation callback owned by the containing widget.</summary>
    public Action<string, Vector2> clicked { private get; set; }

    /// <summary>Accepts standard SyncText assignments while retaining anchor identity.</summary>
    public override string text
    {
        get { return base.text; }
        set
        {
            string input = value ?? string.Empty;
            if (source == input)
                return;

            source = input;
            links.Clear();
            base.text = anchors.Replace(input, match =>
            {
                string href = match.Groups[1].Success ? match.Groups[1].Value
                    : match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
                int index = links.Count + 1;
                var marker = new Color32(1, (byte)(index >> 8), (byte)index, 255);
                links.Add((href, marker, new List<Rect>(), OriginalColor(input, match.Index)));

                return "<color=#" + ColorUtility.ToHtmlStringRGBA(marker) + ">"
                    + colors.Replace(match.Groups[4].Value, string.Empty) + "</color>";
            });
            supportRichText = true;
            SetVerticesDirty();
            SetLayoutDirty();
        }
    }

    /// <summary>Remembers a possible click without intercepting ScrollRect drag ownership.</summary>
    /// <param name="data">Actual pointer press.</param>
    public void OnPointerDown(PointerEventData data)
    {
        pressed = data.position;
    }

    /// <summary>Opens only the actual visible linked word after a stationary pointer click.</summary>
    /// <param name="data">Actual pointer release.</param>
    public void OnPointerClick(PointerEventData data)
    {
        float threshold = EventSystem.current ? EventSystem.current.pixelDragThreshold : 10f;
        if (data.button != PointerEventData.InputButton.Left || data.dragging || !data.eligibleForClick
            || (data.position - pressed).sqrMagnitude > threshold * threshold
            || !TryGetLink(data.position, data.pressEventCamera, out string href))
            return;

        clicked?.Invoke(href, data.position);
    }

    /// <summary>Resolves current glyph rectangles while respecting masks and clipping.</summary>
    /// <param name="point">Screen pointer position.</param>
    /// <param name="camera">Event camera or null for overlay rendering.</param>
    /// <param name="href">Unmodified original language key.</param>
    /// <returns>Whether the pointer hits one visible linked glyph.</returns>
    public bool TryGetLink(Vector2 point, Camera camera, out string href)
    {
        href = string.Empty;
        if (!IsActive() || !Raycast(point, camera)
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point, camera,
                out Vector2 local))
            return false;

        foreach (var link in links)
        {
            if (!link.bounds.Exists(rect => rect.Contains(local)))
                continue;

            href = link.href;

            return true;
        }

        return false;
    }

    /// <summary>Rebuilds hit geometry whenever text, scrolling layout or canvas size changes.</summary>
    /// <param name="mesh">Unity's actual generated glyph mesh.</param>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        base.OnPopulateMesh(mesh);
        foreach (var link in links)
            link.bounds.Clear();

        var vertex = new UIVertex();
        for (int index = 0; index + 3 < mesh.currentVertCount; index += 4)
        {
            mesh.PopulateUIVertex(ref vertex, index);
            var link = links.Find(item => item.marker.Equals(vertex.color));
            if (link.bounds == null)
                continue;

            Vector2 minimum = vertex.position;
            Vector2 maximum = vertex.position;
            for (int corner = 0; corner < 4; corner++)
            {
                mesh.PopulateUIVertex(ref vertex, index + corner);
                minimum = Vector2.Min(minimum, vertex.position);
                maximum = Vector2.Max(maximum, vertex.position);
                vertex.color = link.color;
                mesh.SetUIVertex(vertex, index + corner);
            }

            if (maximum.x > minimum.x && maximum.y > minimum.y)
                link.bounds.Add(Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y));
        }
    }

    /// <summary>Retains the actual surrounding skill color instead of inventing a separate link style.</summary>
    /// <param name="input">Unmodified source skill markup.</param>
    /// <param name="end">Start of the linked word.</param>
    /// <returns>The innermost original color, or the configured label color.</returns>
    private Color32 OriginalColor(string input, int end)
    {
        var stack = new List<Color32>();
        foreach (Match tag in Regex.Matches(input.Substring(0, end), @"</?color(?:=([^>]+))?>",
            RegexOptions.IgnoreCase))
        {
            if (tag.Value.StartsWith("</", StringComparison.Ordinal))
            {
                if (stack.Count > 0)
                    stack.RemoveAt(stack.Count - 1);
            }
            else if (ColorUtility.TryParseHtmlString(tag.Groups[1].Value, out Color value))
                stack.Add(value);
        }

        return stack.Count > 0 ? stack[stack.Count - 1] : (Color32)color;
    }

}
