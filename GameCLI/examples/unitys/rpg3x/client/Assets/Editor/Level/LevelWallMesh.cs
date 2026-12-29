using System.Collections.Generic;
using UnityEngine;

/// <summary>Extrude one capped stone profile along the authored ramparts in chapter coordinates.</summary>
internal sealed class LevelWallMesh
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uv = new List<Vector2>();
    private readonly List<int> indices = new List<int>();

    private static Vector3 Point(int x, int y)
    {
        return new Vector3(x * .1f, 0, (1280 - y) * .1f);
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int stone)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);

        // Only use the two stone texels. Adjacent foliage colors change with the season.
        var color = new Vector2((stone + .5f) / 32, .5f);
        for (int i = 0; i < 4; i++)
            uv.Add(color);

        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
        indices.Add(start);
        indices.Add(start + 2);
        indices.Add(start + 3);
    }

    private void Span(Vector3 a, Vector3 b)
    {
        var side = Vector3.Cross((b - a).normalized, Vector3.up);
        Vector3 At(Vector3 origin, float width, float height)
        {
            return origin + width * side + height * Vector3.up;
        }

        void Course(float bottom, float top, float lower, float upper, int stone)
        {
            var p = At(a, lower, bottom);
            var q = At(b, lower, bottom);
            var r = At(b, upper, top);
            var s = At(a, upper, top);
            var u = At(a, -lower, bottom);
            var v = At(b, -lower, bottom);
            var w = At(b, -upper, top);
            var t = At(a, -upper, top);
            Face(p, q, r, s, stone);
            Face(v, u, t, w, stone);
            Face(u, p, s, t, stone);
            Face(q, v, w, r, stone);
        }

        Course(0, .24f, .47f, .43f, 14);
        Course(.24f, .31f, .43f, .35f, 13);
        Course(.31f, 1.05f, .35f, .35f, 14);
        Course(1.05f, 1.13f, .35f, .45f, 14);
        Course(1.13f, 1.32f, .45f, .45f, 13);
        Course(1.32f, 1.38f, .45f, .39f, 14);
        Face(At(a, .39f, 1.38f), At(b, .39f, 1.38f), At(b, -.39f, 1.38f), At(a, -.39f, 1.38f), 13);
    }

    public Mesh Build(LevelRegionPlan plan)
    {
        foreach (var edge in plan.walls)
        {
            var a = Point(edge[0], edge[1]);
            var b = Point(edge[2], edge[3]);
            // Finish inside the tower footprint so no light leaks through the joint.
            foreach (var prop in plan.props)
            {
                if (prop.kind != "Tower")
                    continue;

                var center = LevelGround.Position(new Oathx.MapGen.MapPoint(prop.x / 5, 255 - prop.y / 5));
                if (Vector3.Distance(center, a) <= prop.radius * .5f + .4f)
                    a = center;
                if (Vector3.Distance(center, b) <= prop.radius * .5f + .4f)
                    b = center;
            }

            Span(a, b);
        }

        var mesh = new Mesh { name = $"Chapter{plan.chapter:000}_Walls" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }
}
