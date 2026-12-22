using UnityEngine;

/// <summary>Low-poly tools and damaged beds share the field material.</summary>
public static partial class FenceBuilder
{
    private static void Board(Vector3 center, Vector3 size, int color, float yaw, float roll = 0f)
    {
        int start = vertices.Count;
        Box(Vector3.zero, size, color, 1f, roll);
        var rotation = Quaternion.Euler(0, yaw, 0);

        for (int i = start; i < vertices.Count; i++)
            vertices[i] = center + rotation * vertices[i];
    }

    private static Mesh Wreck()
    {
        Box(new Vector3(0, 0.035f, 0), new Vector3(4.3f, 0.09f, 3.9f), 0, 0.9f);
        Board(new Vector3(-0.98f, 0.1f, -0.5f), new Vector3(1.7f, 0.15f, 2.1f), 1, 12);
        Board(new Vector3(0.9f, 0.09f, 0.48f), new Vector3(1.8f, 0.13f, 2.4f), 1, -16);
        Board(new Vector3(-0.52f, 0.18f, -1.87f), new Vector3(3.16f, 0.34f, 0.18f), 4, 1);
        Board(new Vector3(-2.02f, 0.15f, -0.87f), new Vector3(2.1f, 0.28f, 0.18f), 4, 87);
        Board(new Vector3(1.63f, 0.21f, 1.51f), new Vector3(1.5f, 0.27f, 0.19f), 5, 42, -7);
        Board(new Vector3(1.87f, 0.14f, -0.91f), new Vector3(1.8f, 0.25f, 0.19f), 4, 106);
        Board(new Vector3(-0.44f, 0.27f, 0.19f), new Vector3(2.95f, 0.18f, 0.38f), 5, -30, -4);
        Board(new Vector3(0.18f, 0.44f, -0.02f), new Vector3(2.38f, 0.17f, 0.32f), 6, 63, 7);
        Board(new Vector3(0.95f, 0.23f, -0.76f), new Vector3(0.92f, 0.14f, 0.27f), 4, 9);
        Board(new Vector3(-1.99f, 0.28f, -1.85f), new Vector3(0.24f, 0.6f, 0.24f), 6, 0, -5);
        Board(new Vector3(-1.16f, 0.17f, 1.44f), new Vector3(1.47f, 0.19f, 0.21f), 4, 16);
        for (int i = 0; i < 7; i++)
        {
            var p = new Vector3(1.55f * Mathf.Cos(i*2.4f), 0.17f, 1.31f * Mathf.Sin(i*2.4f));
            Box(p, new Vector3(0.22f, 0.45f, 0.14f), 7, 0.1f, 25);
            Box(p, new Vector3(0.17f, 0.53f, 0.14f), 8, 0.15f, -24);
        }

        return SaveMesh("Wreck");
    }

    private static Mesh Pail()
    {
        for (int i = 0; i < 10; i++)
        {
            float yaw = i * 36f;
            var side = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Board(side * 0.39f, new Vector3(0.254f, 0.88f, 0.075f), 4 + i%2, yaw);
            foreach (float y in new[] { -0.31f, 0.31f })
                Board(side * 0.43f + Vector3.up * y, new Vector3(0.29f, 0.095f, 0.05f), 6, yaw);
        }

        Box(Vector3.down * 0.41f, new Vector3(0.66f, 0.055f, 0.66f), 6);
        foreach (int sign in new[] { -1, 1 })
            Box(new Vector3(sign * 0.42f, 0.41f, 0), new Vector3(0.056f, 0.43f, 0.07f), 6);

        Box(Vector3.up * 0.62f, new Vector3(0.88f, 0.072f, 0.09f), 4);
        return SaveMesh("Pail");
    }

    private static void WaterTools(Transform farm, Material material)
    {
        var wreck = Wreck();
        for (int j = 0; j < 5; j++)
            Box(new Vector3((j-2)*0.8f, 0.186f, 0), new Vector3(0.75f, 0.18f, 3.68f), 0, 0.73f);

        var damp = SaveMesh("Damp");
        foreach (Transform plot in farm)
        {
            if (!plot.name.StartsWith("Plot"))
                continue;

            plot.GetComponent<MeshRenderer>().enabled = false;
            var debris = FieldPart(plot, "Damaged", wreck, material);
            debris.localRotation = Quaternion.Euler(0, plot.GetSiblingIndex()%2*180f, 0);
            FieldPart(plot, "Damp", damp, material).gameObject.SetActive(false);
        }

        var bucket = FieldPart(farm, "WaterBucket", Pail(), material);
        bucket.gameObject.SetActive(false);
        for (int i = 0; i < 5; i++)
            Board(Vector3.up * 0.36f, new Vector3(0.72f, 0.055f, 0.245f), 3, 36*i);

        Box(new Vector3(0.1f, 0.395f, 0.05f), new Vector3(0.23f, 0.02f, 0.059f), 10);
        FieldPart(bucket, "Water", SaveMesh("Water"), material);
        Box(Vector3.zero, new Vector3(0.11f,0.18f,0.11f), 3);
        var drop = SaveMesh("Drop");
        for (int i = 0; i < 12; i++)
            FieldPart(farm,"Drop"+i,drop,material).gameObject.SetActive(false);
    }
}
