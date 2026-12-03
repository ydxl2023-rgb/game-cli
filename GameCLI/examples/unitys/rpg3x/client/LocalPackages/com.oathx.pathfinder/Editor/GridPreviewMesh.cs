using UnityEngine;
using UnityEngine.Rendering;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Cached full-resolution line geometry for a navigation snapshot.</summary>
    internal sealed class GridPreviewMesh
    {
        /// <summary>Source snapshot identity.</summary>
        private GridMap source;

        /// <summary>Terrain whose surface was used for the cached outlines.</summary>
        private Terrain surface;

        /// <summary>Transient line mesh.</summary>
        private Mesh mesh;

        /// <summary>Transient vertex-color material.</summary>
        private Material material;

        /// <summary>Draw all cell boundaries, rebuilding only when the snapshot changes.</summary>
        /// <param name="map">Immutable map to visualize.</param>
        /// <param name="terrain">Optional terrain supplying exact corner elevations.</param>
        /// <returns>Whether a supported preview shader was available.</returns>
        public bool Draw(GridMap map, Terrain terrain = null)
        {
            if (source != map || surface != terrain)
            {
                Dispose();
                Build(map, terrain);
            }
            if (material == null)
                return false;
            if (!material.SetPass(0))
                return false;
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);

            return true;
        }

        /// <summary>Release all native preview resources.</summary>
        public void Dispose()
        {
            if (mesh != null)
                Object.DestroyImmediate(mesh);
            if (material != null)
                Object.DestroyImmediate(material);
            mesh = null;
            material = null;
            source = null;
            surface = null;
        }

        /// <summary>Build colored cell outlines without creating project assets.</summary>
        /// <param name="map">Immutable source data.</param>
        /// <param name="terrain">Optional terrain supplying corner elevations.</param>
        private void Build(GridMap map, Terrain terrain)
        {
            source = map;
            surface = terrain;
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null)
                return;
            material = new Material(shader);
            material.hideFlags = HideFlags.HideAndDontSave;
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            int count = checked(map.width * map.height);
            var vertices = new Vector3[checked(count * 4)];
            var colors = new Color32[vertices.Length];
            var indices = new int[checked(count * 8)];
            Vector3[] corners = CreateCorners(map, terrain);
            for (int z = 0; z < map.height; z++)
            {
                for (int x = 0; x < map.width; x++)
                {
                    int cell = z * map.width + x;
                    int vertex = cell * 4;
                    int cornerIndex = z * (map.width + 1) + x;
                    vertices[vertex] = corners[cornerIndex];
                    vertices[vertex + 1] = corners[cornerIndex + 1];
                    vertices[vertex + 2] = corners[cornerIndex + map.width + 2];
                    vertices[vertex + 3] = corners[cornerIndex + map.width + 1];
                    Color32 color = map.IsWalkable(x, z) ? new Color32(40, 220, 90, 190) :
                        new Color32(245, 65, 65, 210);
                    for (int corner = 0; corner < 4; corner++)
                    {
                        colors[vertex + corner] = color;
                        indices[cell * 8 + corner * 2] = vertex + corner;
                        indices[cell * 8 + corner * 2 + 1] = vertex + (corner + 1) % 4;
                    }
                }
            }
            mesh = new Mesh();
            mesh.name = "Navigation Grid Preview";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
        }

        /// <summary>Sample shared grid corners so neighboring outlines meet on the same surface.</summary>
        /// <param name="map">Immutable navigation data, never modified by visualization.</param>
        /// <param name="terrain">Optional terrain supplying surface heights inside its bounds.</param>
        /// <returns>World-space corners in row-major order.</returns>
        private static Vector3[] CreateCorners(GridMap map, Terrain terrain)
        {
            var corners = new Vector3[checked((map.width + 1) * (map.height + 1))];
            TerrainData data = terrain != null ? terrain.terrainData : null;
            Vector3 position = terrain != null ? terrain.transform.position : Vector3.zero;
            Vector3 size = data != null ? data.size : Vector3.one;
            for (int z = 0; z <= map.height; z++)
            {
                for (int x = 0; x <= map.width; x++)
                {
                    float worldX = map.origin.X.Float + x * map.cellSize.Float;
                    float worldZ = map.origin.Z.Float + z * map.cellSize.Float;
                    float u = (worldX - position.x) / size.x;
                    float v = (worldZ - position.z) / size.z;
                    float elevation;
                    if (data != null && u >= 0f && u <= 1f && v >= 0f && v <= 1f)
                        elevation = position.y + data.GetInterpolatedHeight(u, v);
                    else
                    {
                        int left = Mathf.Max(0, x - 1);
                        int right = Mathf.Min(map.width - 1, x);
                        int bottom = Mathf.Max(0, z - 1);
                        int top = Mathf.Min(map.height - 1, z);
                        elevation = (map.GetHeight(left, bottom).Float + map.GetHeight(right, bottom).Float +
                            map.GetHeight(left, top).Float + map.GetHeight(right, top).Float) * 0.25f;
                    }
                    corners[z * (map.width + 1) + x] = new Vector3(worldX, elevation + 0.04f, worldZ);
                }
            }

            return corners;
        }
    }
}
