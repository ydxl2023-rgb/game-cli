using UnityEngine;
using UnityEngine.UI;

/// <summary>Highlight the original control without intercepting touches or forwarding artificial clicks.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialSpotlight : MaskableGraphic
{
    private RectTransform arrow;
    private RectTransform target;
    private Vector2 center;
    private float radius;
    private float velocity;

    /// <summary>Attach the overlay to the page that owns the current step.</summary>
    internal static TutorialSpotlight Create(Transform page)
    {
        var view = new GameObject("TutorialSpotlight", typeof(RectTransform)).AddComponent<TutorialSpotlight>();
        view.raycastTarget = false;
        var rect = view.rectTransform;
        rect.SetParent(page, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        var image = new GameObject("Pointer", typeof(RectTransform)).AddComponent<Image>();
        image.sprite = Resources.Load<Sprite>("TutorialArrow");
        image.raycastTarget = false;
        view.arrow = image.rectTransform;
        view.arrow.SetParent(rect, false);
        view.arrow.sizeDelta = new Vector2(76f, 82f);

        return view;
    }

    /// <summary>Follow layout changes and keep the pointer inside the page.</summary>
    internal void Focus(RectTransform button)
    {
        if (target != button)
        {
            target = button;
            radius = 240f;
            velocity = 0f;
        }

        var rect = button.rect;
        Vector2 point = rectTransform.InverseTransformPoint(button.TransformPoint(rect.center));
        Vector2 corner = rectTransform.InverseTransformPoint(button.TransformPoint(rect.max));
        float end = (corner - point).magnitude + 10f;
        if (point != center || Mathf.Abs(radius - end) > 0.1f)
        {
            center = point;
            radius = Mathf.SmoothDamp(radius, end, ref velocity, 0.14f, Mathf.Infinity, Time.unscaledDeltaTime);
            SetVerticesDirty();
        }

        if (point.y > rectTransform.rect.yMax * 0.5f || point.y < rectTransform.rect.yMin + 180f)
        {
            float side = point.x + end + 100f < rectTransform.rect.xMax ? 1f : -1f;
            arrow.localRotation = Quaternion.Euler(0f, 0f, -90f * side);
            arrow.anchoredPosition = point + Vector2.right * (side * (end + 36f + 9f * Mathf.Sin(Time.unscaledTime * 6f)));

            return;
        }

        arrow.localRotation = Quaternion.identity;
        arrow.anchoredPosition = point + Vector2.up * (end + 38f + 10f * Mathf.Sin(Time.unscaledTime * 6f));
    }

    /// <summary>Draw the dim surround and a feathered circular opening in one mesh.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float outer = rectTransform.rect.size.magnitude * 1.1f;
        var shade = new Color32(12, 7, 3, 112);
        for (int i = 0; i <= 64; i++)
        {
            float angle = i * Mathf.PI / 32f;
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(center + axis * radius, Color.clear, Vector2.zero);
            mesh.AddVert(center + axis * (radius + 16f), shade, Vector2.zero);
            mesh.AddVert(center + axis * outer, shade, Vector2.zero);
            if (i == 0)
                continue;

            int start = (i - 1) * 3;
            for (int j = start; j < start + 2; j++)
            {
                mesh.AddTriangle(j, j + 3, j + 1);
                mesh.AddTriangle(j + 1, j + 3, j + 4);
            }
        }
    }
}
