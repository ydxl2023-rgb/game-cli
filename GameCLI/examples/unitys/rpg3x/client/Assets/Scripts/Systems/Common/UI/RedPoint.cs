using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Non-interactive notification with a thin light border.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RedPoint : MaskableGraphic
{
    internal IWidget owner { get; private set; }
    internal int nodeId { get; private set; }
    private Text label;
    private string style;

    /// <summary>Reuse the same marker when the framework reopens a cached page.</summary>
    internal static RedPoint Attach(IWidget widget, Transform target, Config.RedPoint rule)
    {
        var existing = target.Find("RedPoint");
        if (existing)
            return existing.GetComponent<RedPoint>();

        var point = new GameObject("RedPoint", typeof(RectTransform)).AddComponent<RedPoint>();
        point.owner = widget;
        point.nodeId = rule.ID;
        point.style = rule.Style;
        point.raycastTarget = false;
        var rect = point.rectTransform;
        rect.SetParent(target, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.82f, 0.85f);
        rect.sizeDelta = Vector2.one * (rule.Style == "Dot" ? 25f : 42f);
        if (rule.Style != "Dot")
        {
            var text = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(rect, false);
            text.rectTransform.sizeDelta = rect.sizeDelta;
            text.raycastTarget = false;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontStyle = FontStyle.Bold;
            text.fontSize = 21;
            text.alignment = TextAnchor.MiddleCenter;
            point.label = text;
        }

        return point;
    }

    /// <summary>Hide zero totals without changing the button's hit area.</summary>
    internal void Show(int count)
    {
        gameObject.SetActive(count > 0);
        if (label && count > 0)
            label.text = style == "Alert" ? "!" : count > 99 ? "99+" : count.ToString();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f;
        Disc(mesh, radius, new Color32(255, 235, 179, 255));
        Disc(mesh, radius - 2f, new Color32(238, 48, 34, 255));
    }

    /// <summary>Append a solid circle without a texture dependency.</summary>
    private static void Disc(VertexHelper mesh, float radius, Color32 tint)
    {
        int center = mesh.currentVertCount;
        mesh.AddVert(Vector3.zero, tint, Vector2.zero);
        for (int i = 0; i < 20; i++)
        {
            float angle = i * Mathf.PI / 10f;
            mesh.AddVert(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
            mesh.AddTriangle(center, center + 1 + (i + 1) % 20, center + 1 + i);
        }
    }
}
