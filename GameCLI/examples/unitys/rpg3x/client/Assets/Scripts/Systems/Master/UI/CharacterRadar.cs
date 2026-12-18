using UnityEngine;
using UnityEngine.UI;

/// <summary>Draw the original five-axis grid and normalized hero polygon.</summary>
public sealed class CharacterRadar : MaskableGraphic
{
    /// <summary>Grid belongs to the separate Line node.</summary>
    public bool grid;

    /// <summary>Clockwise from the top label.</summary>
    private readonly float[] volumes = new float[5];

    /// <summary>Normalize the five attributes against the highest value.</summary>
    public void Show(HeroEntity hero)
    {
        volumes[0] = (float)hero.GetPropertyValue(UnitProperty.Strength);
        volumes[1] = (float)hero.GetPropertyValue(UnitProperty.Wit);
        volumes[2] = (float)hero.GetPropertyValue(UnitProperty.Spirit);
        volumes[3] = (float)hero.GetPropertyValue(UnitProperty.Agility);
        volumes[4] = (float)hero.GetPropertyValue(UnitProperty.Stamina);
        float maximum = Mathf.Max(volumes);
        if (maximum > 0)
        {
            for (int i = 0; i < volumes.Length; i++)
                volumes[i] /= maximum;
        }

        SetVerticesDirty();
    }

    /// <summary>Draw grid intervals of 0.2 or the filled data polygon.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float radius = rect.width * 0.5f;
        var center = rect.center;
        mesh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i < volumes.Length; i++)
        {
            float angle = i * Mathf.PI * 0.4f;
            var axis = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
            if (grid)
            {
                for (int ring = 1; ring <= 5; ring++)
                {
                    float scale = ring * 0.2f;
                    mesh.AddVert(center + axis * scale, color, Vector2.zero);
                    mesh.AddVert(center + axis * (scale - 0.03f), color, Vector2.zero);
                }
            }
            else
                mesh.AddVert(center + axis * volumes[i], color, Vector2.zero);
        }

        for (int i = 0; i < volumes.Length; i++)
        {
            int next = (i + 1) % volumes.Length;
            if (grid)
            {
                for (int ring = 0; ring < 5; ring++)
                {
                    int a = 1 + i * 10 + ring * 2;
                    int b = 1 + next * 10 + ring * 2;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
            }
            else
                mesh.AddTriangle(0, i + 1, next + 1);
        }
    }
}
