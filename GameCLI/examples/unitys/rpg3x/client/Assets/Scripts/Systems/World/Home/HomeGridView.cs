using System;
using System.Collections.Generic;
using Oathx.Pathfinder;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws a bounded walkable grid patch using the installed navigation map.
/// </summary>
public sealed class HomeGridView : IDisposable
{
    /// <summary>
    /// Shared immutable navigation data.
    /// </summary>
    private readonly GridMap map;

    /// <summary>
    /// Terrain supplying the displayed surface height.
    /// </summary>
    private readonly Terrain terrain;

    /// <summary>
    /// Owned mesh object.
    /// </summary>
    private readonly GameObject root;

    /// <summary>
    /// Reused line geometry.
    /// </summary>
    private readonly Mesh mesh;

    /// <summary>
    /// Owned green line material.
    /// </summary>
    private readonly Material material;

    /// <summary>
    /// Reused world-space vertices.
    /// </summary>
    private readonly List<Vector3> vertices = new List<Vector3>();

    /// <summary>
    /// Reused line indices.
    /// </summary>
    private readonly List<int> indices = new List<int>();

    /// <summary>
    /// Last displayed column.
    /// </summary>
    private int column = int.MinValue;

    /// <summary>
    /// Last displayed row.
    /// </summary>
    private int row = int.MinValue;

    /// <summary>
    /// Create a single renderer for the local patch.
    /// </summary>
    /// <param name="navigation">Installed map.</param>
    /// <param name="parent">Owning scene transform.</param>
    public HomeGridView(GridMap navigation, Transform parent)
    {
        map = navigation;
        terrain = Terrain.activeTerrain;
        root = new GameObject("HomeNavigationGrid");
        root.transform.SetParent(parent, true);
        mesh = new Mesh { name = "Home Walkable Grid" };
        mesh.MarkDynamic();
        material = new Material(Shader.Find("Sprites/Default"));
        material.color = new Color(0.15f, 0.85f, 0.35f, 0.45f);
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Repairable obstructions are excluded from the static terrain bake.</summary>
    private readonly HashSet<int> debris = new HashSet<int>();

    /// <summary>Invalidate the debug patch when task progress changes.</summary>
    public void SetDebris(IEnumerable<GridCell> cells)
    {
        debris.Clear();
        foreach (var cell in cells)
            debris.Add(cell.z * map.width + cell.x);

        column = int.MinValue;
    }

    /// <summary>Refresh the grid with the currently committed building state.</summary>
    private bool IsWalkable(int x, int z)
    {
        return map.IsWalkable(x, z) && !debris.Contains(z * map.width + x);
    }

    /// <summary>
    /// Refresh only when the actor enters another cell; never draw the full map.
    /// </summary>
    /// <param name="position">Displayed actor position.</param>
    /// <param name="visible">Whether navigation debugging is enabled.</param>
    /// <returns>Whether the patch changed.</returns>
    public bool Update(Vector3 position, bool visible = true)
    {
        root.SetActive(visible);

        if (!visible)
            return false;

        int x = Mathf.FloorToInt((position.x - map.origin.X.Float) / map.cellSize.Float);
        int z = Mathf.FloorToInt((position.z - map.origin.Z.Float) / map.cellSize.Float);
        if (x == column && z == row)
            return false;

        column = x;
        row = z;
        int radius = Mathf.Clamp(Mathf.CeilToInt(18f / map.cellSize.Float), 1, 32);
        int left = Mathf.Max(0, x - radius);
        int right = Mathf.Min(map.width - 1, x + radius);
        int bottom = Mathf.Max(0, z - radius);
        int top = Mathf.Min(map.height - 1, z + radius);
        vertices.Clear();
        indices.Clear();

        for (int cellZ = bottom; cellZ <= top; cellZ++)
        {
            for (int cellX = left; cellX <= right; cellX++)
            {
                if (IsWalkable(cellX, cellZ))
                {
                    AddEdge(cellX, cellZ, cellX + 1, cellZ);
                    AddEdge(cellX, cellZ, cellX, cellZ + 1);

                    if (cellX == right || !IsWalkable(cellX + 1, cellZ))
                        AddEdge(cellX + 1, cellZ, cellX + 1, cellZ + 1);

                    if (cellZ == top || !IsWalkable(cellX, cellZ + 1))
                        AddEdge(cellX, cellZ + 1, cellX + 1, cellZ + 1);
                }
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        mesh.RecalculateBounds();

        return true;
    }

    /// <summary>
    /// Release all owned rendering resources.
    /// </summary>
    public void Dispose()
    {
        UnityEngine.Object.Destroy(root);
        UnityEngine.Object.Destroy(mesh);
        UnityEngine.Object.Destroy(material);
    }

    /// <summary>
    /// Append one shared cell edge.
    /// </summary>
    /// <param name="x">Start column.</param>
    /// <param name="z">Start row.</param>
    /// <param name="endX">End column.</param>
    /// <param name="endZ">End row.</param>
    private void AddEdge(int x, int z, int endX, int endZ)
    {
        indices.Add(vertices.Count);
        vertices.Add(Corner(x, z));
        indices.Add(vertices.Count);
        vertices.Add(Corner(endX, endZ));
    }

    /// <summary>
    /// Sample a shared corner above the terrain surface.
    /// </summary>
    /// <param name="x">Grid corner column.</param>
    /// <param name="z">Grid corner row.</param>
    /// <returns>World-space line position.</returns>
    private Vector3 Corner(int x, int z)
    {
        float worldX = map.origin.X.Float + x * map.cellSize.Float;
        float worldZ = map.origin.Z.Float + z * map.cellSize.Float;
        int left = Mathf.Clamp(x - 1, 0, map.width - 1);
        int right = Mathf.Clamp(x, 0, map.width - 1);
        int bottom = Mathf.Clamp(z - 1, 0, map.height - 1);
        int top = Mathf.Clamp(z, 0, map.height - 1);
        float height = (map.GetHeight(left, bottom).Float + map.GetHeight(right, bottom).Float
            + map.GetHeight(left, top).Float + map.GetHeight(right, top).Float) * 0.25f;

        if (terrain && worldX >= terrain.transform.position.x && worldZ >= terrain.transform.position.z
            && worldX <= terrain.transform.position.x + terrain.terrainData.size.x
            && worldZ <= terrain.transform.position.z + terrain.terrainData.size.z)
            height = terrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + terrain.transform.position.y;

        return new Vector3(worldX, height + 0.04f, worldZ);
    }
}
