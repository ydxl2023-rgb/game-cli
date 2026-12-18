using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Displays the accepted remaining route without performing navigation.
/// </summary>
public sealed class HomePathView : IDisposable
{
    /// <summary>
    /// Owned route renderer.
    /// </summary>
    private readonly LineRenderer line;

    /// <summary>
    /// Owned unlit material.
    /// </summary>
    private readonly Material material;

    /// <summary>Repeating dash shared by every segment of this route.</summary>
    private readonly Texture2D dash;

    /// <summary>
    /// Create a world-space route under the scene owner.
    /// </summary>
    /// <param name="parent">Owning scene transform.</param>
    public HomePathView(Transform parent)
    {
        var root = new GameObject("HomeNavigationPath");
        root.transform.SetParent(parent, false);
        line = root.AddComponent<LineRenderer>();
        material = new Material(Shader.Find("Sprites/Default"));
        dash = new Texture2D(32, 1, TextureFormat.RGBA32, false);
        dash.wrapMode = TextureWrapMode.Repeat;
        for (int x = 0; x < dash.width; x++)
            dash.SetPixel(x, 0, new Color(1f, 1f, 1f, x < 19 ? 1f : 0f));

        dash.Apply(false, true);
        material.mainTexture = dash;
        line.sharedMaterial = material;
        line.textureMode = LineTextureMode.Tile;
        line.useWorldSpace = true;
        line.widthMultiplier = 0.16f;
        line.startColor = new Color(0.2f, 1f, 0.15f);
        line.endColor = line.startColor;
        line.numCornerVertices = 3;
        line.numCapVertices = 3;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 0;
    }

    /// <summary>
    /// Draw remaining waypoints from the interpolated actor position.
    /// </summary>
    /// <param name="points">Actual navigation route including current logic position.</param>
    /// <param name="position">Interpolated display position.</param>
    public void Update(IReadOnlyList<F64Vector3D> points, Vector3 position)
    {
        line.positionCount = points.Count > 1 ? points.Count : 0;

        if (points.Count > 1)
        {
            line.SetPosition(0, position + Vector3.up * 0.08f);

            for (int index = 1; index < points.Count; index++)
            {
                var point = points[index];
                line.SetPosition(index, new Vector3(point.X.Float, point.Y.Float + 0.08f, point.Z.Float));
            }
        }
    }

    /// <summary>Hide the route without rebuilding its resources on the next trip.</summary>
    public void Hide()
    {
        line.positionCount = 0;
    }

    /// <summary>
    /// Release the route and its owned material.
    /// </summary>
    public void Dispose()
    {
        UnityEngine.Object.Destroy(line.gameObject);
        UnityEngine.Object.Destroy(material);
        UnityEngine.Object.Destroy(dash);
    }
}
