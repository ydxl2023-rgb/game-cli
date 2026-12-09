using UnityEngine;
using UnityEngine.UI;

/// <summary>Ports the original zero-outline GGraph ellipse used to mask each HUD body portrait.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BattleMemberMask : MaskableGraphic
{
    /// <summary>Original pixels expressed in the current canvas reference width.</summary>
    [SerializeField]
    private float units = 1.5f;

    /// <summary>Builds the original EllipseMesh center fan without importing substitute artwork.</summary>
    /// <param name="mesh">Native stencil geometry owned by this graphic.</param>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rectangle = rectTransform.rect;
        float radiusX = rectangle.width / 2f;
        float radiusY = rectangle.height / 2f;
        int sides = Mathf.Clamp(Mathf.CeilToInt(Mathf.PI * (radiusX + radiusY) / units / 4f), 40, 800);
        mesh.AddVert(rectangle.center, color, Vector2.zero);
        for (int index = 0; index < sides; index++)
        {
            float angle = index * 2f * Mathf.PI / sides;
            Vector2 point = rectangle.center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY);
            mesh.AddVert(point, color, Vector2.zero);
            mesh.AddTriangle(0, index + 1, (index + 1) % sides + 1);
        }
    }
}
