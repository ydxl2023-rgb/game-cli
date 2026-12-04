using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Bounded partition preview cache with view culling and distance-dependent cell detail.</summary>
    internal sealed class GridPreviewMesh
    {

        /// <summary>Immutable source snapshot.</summary>
        private GridMap source;

        /// <summary>Current sampled terrain.</summary>
        private Terrain surface;

        /// <summary>Cached terrain size and position.</summary>
        private Vector3 surfaceSize;

        /// <summary>Cached surface world origin.</summary>
        private Vector3 surfacePosition;

        /// <summary>Cached terrain asset identity.</summary>
        private TerrainData surfaceData;

        /// <summary>Reusable view planes.</summary>
        private readonly Plane[] planes = new Plane[6];

        /// <summary>Cached partition and detail-level meshes.</summary>
        private readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

        /// <summary>Single combined distant partition outline.</summary>
        private Mesh overview;

        /// <summary>Transient vertex-color material.</summary>
        private Material material;

        /// <summary>Height callback subscription state.</summary>
        private bool subscribed;

        /// <summary>Detailed mesh count independent of coarse outlines.</summary>
        private int detailCount;

        /// <summary>View position at the last cache reset.</summary>
        private Vector3 cameraPosition;

        /// <summary>Projection size at the last cache reset.</summary>
        private float cameraSize;

        /// <summary>Draw visible partitions with a fixed per-repaint construction budget.</summary>
        /// <param name="map">Saved map.</param>
        /// <param name="terrain">Optional terrain surface.</param>
        /// <param name="camera">Scene view camera.</param>
        /// <returns>Whether the preview shader is available.</returns>
        public bool Draw(GridMap map, Terrain terrain = null, Camera camera = null)
        {
            var data = terrain ? terrain.terrainData : null;
            var position = terrain ? terrain.transform.position : Vector3.zero;
            var size = data ? data.size : Vector3.zero;
            if (source != map || surface != terrain || surfaceData != data
                || surfacePosition != position || surfaceSize != size
                || camera && ((camera.transform.position - cameraPosition).sqrMagnitude > 1024f * map.cellSize.Float
                    * map.cellSize.Float || Mathf.Abs(camera.orthographicSize - cameraSize) > 16f * map.cellSize.Float))
            {
                Dispose();
                source = map;
                surface = terrain;
                surfaceData = data;
                surfacePosition = position;
                surfaceSize = size;
                cameraPosition = camera ? camera.transform.position : Vector3.zero;
                cameraSize = camera ? camera.orthographicSize : 0f;
            }
            if (!subscribed)
            {
                TerrainCallbacks.heightmapChanged += HeightChanged;
                subscribed = true;
            }
            if (!material)
            {
                var shader = Shader.Find("Hidden/Internal-Colored");
                if (!shader)
                    return false;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_Cull", (int)CullMode.Off);
                material.SetInt("_ZWrite", 0);
                material.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            }
            if (!material.SetPass(0))
                return false;
            if (camera)
                GeometryUtility.CalculateFrustumPlanes(camera, planes);
            if (!overview)
                overview = BuildOverview(map, terrain);
            Graphics.DrawMeshNow(overview, Matrix4x4.identity);
            int built = 0;
            bool pending = false;
            int columns = (map.width + 31) / 32;
            for (int z = 0; z < map.height; z += 32)
            {
                for (int x = 0; x < map.width; x += 32)
                {
                    int width = Mathf.Min(32, map.width - x);
                    int height = Mathf.Min(32, map.height - z);
                    float cell = map.cellSize.Float;
                    var center = new Vector3(map.origin.X.Float + (x + width * .5f) * cell,
                        surface ? position.y + size.y * .5f : map.GetHeight(x, z).Float,
                        map.origin.Z.Float + (z + height * .5f) * cell);
                    var bounds = new Bounds(center, new Vector3(width * cell,
                        surface ? size.y + 2f : 2000000f, height * cell));
                    if (camera && !GeometryUtility.TestPlanesAABB(planes, bounds))
                        continue;
                    bool detailed = map.width * (long)map.height <= 65536 || !camera
                        || (camera.orthographic ? camera.orthographicSize < 90f * cell
                            : bounds.SqrDistance(camera.transform.position) < 180f * 180f * cell * cell);
                    if (!detailed)
                        continue;
                    int key = (z / 32) * columns + x / 32;
                    if (!cache.TryGetValue(key, out var mesh))
                    {
                        if (detailCount >= 128)
                            continue;
                        if (built >= 4)
                        {
                            pending = true;
                            continue;
                        }
                        mesh = BuildChunk(map, terrain, x, z, width, height, true);
                        cache.Add(key, mesh);
                        detailCount++;
                        built++;
                    }
                    Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
                }
            }
            if (pending)
                SceneView.RepaintAll();

            return true;
        }

        /// <summary>Release cached geometry and callbacks.</summary>
        public void Dispose()
        {
            foreach (var mesh in cache.Values)
                Object.DestroyImmediate(mesh);
            cache.Clear();
            detailCount = 0;
            if (overview)
                Object.DestroyImmediate(overview);
            overview = null;
            if (material)
                Object.DestroyImmediate(material);
            material = null;
            source = null;
            surface = null;
            if (subscribed)
                TerrainCallbacks.heightmapChanged -= HeightChanged;
            subscribed = false;
        }

        /// <summary>Invalidate sampled heights after a terrain brush edit.</summary>
        /// <param name="terrain">Changed surface.</param>
        /// <param name="region">Changed height rectangle.</param>
        /// <param name="synched">Whether CPU heights are synchronized.</param>
        private void HeightChanged(Terrain terrain, RectInt region, bool synched)
        {
            if (terrain == surface)
                Dispose();
        }

        /// <summary>Combine all distant partition rectangles into one inexpensive draw.</summary>
        /// <param name="map">Source map.</param>
        /// <param name="terrain">Optional height surface.</param>
        /// <returns>Combined coarse line geometry.</returns>
        private static Mesh BuildOverview(GridMap map, Terrain terrain)
        {
            int columns = (map.width + 31) / 32;
            int rows = (map.height + 31) / 32;
            int count = columns * rows;
            var vertices = new Vector3[count * 4];
            var colors = new Color32[vertices.Length];
            var indices = new int[count * 8];
            for (int z = 0; z < rows; z++)
            {
                for (int x = 0; x < columns; x++)
                {
                    int cell = z * columns + x;
                    int sx = x * 32;
                    int sz = z * 32;
                    int ex = Mathf.Min(sx + 32, map.width);
                    int ez = Mathf.Min(sz + 32, map.height);
                    vertices[cell * 4] = Corner(map, terrain, sx, sz);
                    vertices[cell * 4 + 1] = Corner(map, terrain, ex, sz);
                    vertices[cell * 4 + 2] = Corner(map, terrain, ex, ez);
                    vertices[cell * 4 + 3] = Corner(map, terrain, sx, ez);
                    for (int k = 0; k < 4; k++)
                    {
                        colors[cell * 4 + k] = new Color32(80, 180, 255, 160);
                        indices[cell * 8 + k * 2] = cell * 4 + k;
                        indices[cell * 8 + k * 2 + 1] = cell * 4 + (k + 1) % 4;
                    }
                }
            }
            var mesh = new Mesh { name = "Navigation Partition Overview", hideFlags = HideFlags.HideAndDontSave };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            return mesh;
        }

        /// <summary>Build a single bounded partition mesh.</summary>
        /// <param name="map">Source map.</param>
        /// <param name="terrain">Surface.</param>
        /// <param name="sx">Starting column.</param>
        /// <param name="sz">Starting row.</param>
        /// <param name="width">Partition columns.</param>
        /// <param name="height">Partition rows.</param>
        /// <param name="detail">Whether to show each cell.</param>
        /// <returns>Native line mesh.</returns>
        private static Mesh BuildChunk(GridMap map, Terrain terrain, int sx, int sz, int width, int height, bool detail)
        {
            int count = detail ? width * height : 1;
            var vertices = new Vector3[count * 4];
            var colors = new Color32[count * 4];
            var indices = new int[count * 8];
            for (int i = 0; i < count; i++)
            {
                int x = sx + (detail ? i % width : 0);
                int z = sz + (detail ? i / width : 0);
                int dx = detail ? 1 : width;
                int dz = detail ? 1 : height;
                vertices[i * 4] = Corner(map, terrain, x, z);
                vertices[i * 4 + 1] = Corner(map, terrain, x + dx, z);
                vertices[i * 4 + 2] = Corner(map, terrain, x + dx, z + dz);
                vertices[i * 4 + 3] = Corner(map, terrain, x, z + dz);
                var color = !detail ? new Color32(80, 180, 255, 160) : map.IsWalkable(x, z)
                    ? new Color32(40, 220, 90, 190) : new Color32(245, 65, 65, 210);
                for (int k = 0; k < 4; k++)
                {
                    colors[i * 4 + k] = color;
                    indices[i * 8 + k * 2] = i * 4 + k;
                    indices[i * 8 + k * 2 + 1] = i * 4 + (k + 1) % 4;
                }
            }
            var mesh = new Mesh { name = "Navigation Partition Preview", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            return mesh;
        }

        /// <summary>Sample an exact grid corner in world coordinates.</summary>
        /// <param name="map">Source map.</param>
        /// <param name="terrain">Optional terrain surface.</param>
        /// <param name="x">Corner column.</param>
        /// <param name="z">Corner row.</param>
        /// <returns>World corner lifted above ground.</returns>
        private static Vector3 Corner(GridMap map, Terrain terrain, int x, int z)
        {
            float wx = map.origin.X.Float + x * map.cellSize.Float;
            float wz = map.origin.Z.Float + z * map.cellSize.Float;
            float y;
            if (terrain && terrain.terrainData && wx >= terrain.transform.position.x
                && wz >= terrain.transform.position.z
                && wx <= terrain.transform.position.x + terrain.terrainData.size.x
                && wz <= terrain.transform.position.z + terrain.terrainData.size.z)
                y = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            else
            {
                int left = Mathf.Max(0, x - 1);
                int right = Mathf.Min(map.width - 1, x);
                int bottom = Mathf.Max(0, z - 1);
                int top = Mathf.Min(map.height - 1, z);
                y = (map.GetHeight(left, bottom).Float + map.GetHeight(right, bottom).Float
                    + map.GetHeight(left, top).Float + map.GetHeight(right, top).Float) * .25f;
            }

            return new Vector3(wx, y + .04f, wz);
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
