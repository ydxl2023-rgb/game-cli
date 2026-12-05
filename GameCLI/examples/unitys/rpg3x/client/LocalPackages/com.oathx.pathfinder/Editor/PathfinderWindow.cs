using System;
using System.IO;
using Oathx.Battle.Maths;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Build and inspect navigation grids from the active scene's colliders.</summary>
    public sealed class PathfinderWindow : EditorWindow
    {
        /// <summary>Optional terrain used to initialize the bake volume.</summary>
        [SerializeField]
        private Terrain terrain;

        /// <summary>Keep bake bounds aligned with the assigned terrain.</summary>
        [SerializeField]
        private bool followTerrain = true;

        /// <summary>World-space sampling volume.</summary>
        [SerializeField]
        private Bounds bounds = new Bounds(Vector3.zero, new Vector3(32f, 20f, 32f));

        /// <summary>World units per grid cell.</summary>
        [SerializeField]
        private float cellSize = 1f;

        /// <summary>Maximum walkable slope angle.</summary>
        [SerializeField]
        private float maxSlope = 45f;

        /// <summary>Maximum step elevation.</summary>
        [SerializeField]
        private float maxStep = 0.5f;

        /// <summary>Agent footprint radius.</summary>
        [SerializeField]
        private float agentRadius = 0.3f;

        /// <summary>Required overhead clearance.</summary>
        [SerializeField]
        private float agentHeight = 1.8f;

        /// <summary>Ground support layers.</summary>
        [SerializeField]
        private LayerMask groundMask = 1;

        /// <summary>Obstacle layers, distinct from support layers.</summary>
        [SerializeField]
        private LayerMask obstacleMask;

        /// <summary>Minimum blocking height measured above local ground.</summary>
        [SerializeField]
        private float minimumObstacleHeight = 0.05f;

        /// <summary>Ignored obstacle layers, taking priority over other obstacle settings.</summary>
        [SerializeField]
        private LayerMask ignoredObstacleMask;

        /// <summary>Layers with exact collider sampling instead of solid bounds.</summary>
        [SerializeField]
        private LayerMask preciseObstacleMask;

        /// <summary>Whether diagonal grid edges are enabled.</summary>
        [SerializeField]
        private bool diagonal = true;

        /// <summary>Extra whole-cell erosion passes.</summary>
        [SerializeField]
        private int erosionIterations;

        /// <summary>Reusable scan settings without scene references.</summary>
        [SerializeField]
        private GridBakeProfile profile;

        /// <summary>Enable interactive endpoint handles.</summary>
        [SerializeField]
        private bool editPath;

        /// <summary>Saved map currently inspected.</summary>
        [SerializeField]
        private GridMapAsset asset;

        /// <summary>Whether grid lines are drawn in Scene view.</summary>
        [SerializeField]
        private bool showGrid = true;

        /// <summary>World-space preview start.</summary>
        [SerializeField]
        private Vector3 start;

        /// <summary>World-space preview destination.</summary>
        [SerializeField]
        private Vector3 destination;

        /// <summary>Last scan settings used to distinguish endpoint-only undo.</summary>
        private string previewSettings;

        /// <summary>Native cached line geometry for all grid cells.</summary>
        private readonly GridPreviewMesh gridPreview = new GridPreviewMesh();

        /// <summary>Runtime preview snapshot.</summary>
        private GridMap map;

        /// <summary>Most recent path preview.</summary>
        private GridPath path;

        /// <summary>Search service reused while dragging endpoints on the same preview snapshot.</summary>
        private PathfinderService previewNavigation;

        /// <summary>Last operation result shown to the author.</summary>
        private string message = "Choose separate ground and obstacle layers before baking.";

        /// <summary>Scroll offset for smaller editor windows.</summary>
        private Vector2 scroll;

        /// <summary>Open the navigation authoring tool.</summary>
        [MenuItem("Tools/Oathx/Pathfinder/Grid Baker")]
        public static void Open()
        {
            GetWindow<PathfinderWindow>("A* Grid Baker");
        }

        /// <summary>Open an asset directly from its Inspector.</summary>
        /// <param name="gridAsset">Saved navigation map to preview.</param>
        public static void Open(GridMapAsset gridAsset)
        {
            var window = GetWindow<PathfinderWindow>("A* Grid Baker");
            window.asset = gridAsset;
            window.LoadPreview();
        }

        /// <summary>Inspect a saved map using its explicit scan profile and terrain surface.</summary>
        /// <param name="gridAsset">Saved navigation map.</param>
        /// <param name="scanProfile">Settings used to bake this map.</param>
        /// <param name="surface">Terrain supplying preview corner elevations.</param>
        public static void Open(GridMapAsset gridAsset, GridBakeProfile scanProfile, Terrain surface)
        {
            var window = GetWindow<PathfinderWindow>("A* Grid Baker");
            var settings = scanProfile.CreateSettings();
            window.profile = scanProfile;
            window.terrain = surface;
            window.bounds = settings.bounds;
            window.cellSize = settings.cellSize;
            window.maxSlope = settings.maxSlope;
            window.maxStep = settings.maxStep;
            window.agentRadius = settings.agentRadius;
            window.agentHeight = settings.agentHeight;
            window.groundMask = settings.groundMask;
            window.obstacleMask = settings.obstacleMask;
            window.minimumObstacleHeight = settings.minimumObstacleHeight;
            window.ignoredObstacleMask = settings.ignoredObstacleMask;
            window.preciseObstacleMask = settings.preciseObstacleMask;
            window.diagonal = settings.diagonal;
            window.erosionIterations = settings.erosionIterations;
            window.asset = gridAsset;
            window.showGrid = true;
            window.LoadPreview();
        }

        /// <summary>Subscribe to Scene view drawing.</summary>
        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawScene;
            Undo.undoRedoPerformed += OnUndoRedo;
            if (asset != null)
                LoadPreview();
        }

        /// <summary>Release the Scene view callback.</summary>
        private void OnDisable()
        {
            gridPreview.Dispose();
            previewNavigation = null;
            SceneView.duringSceneGui -= DrawScene;
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        /// <summary>Discard transient geometry after restoring serialized settings.</summary>
        private void OnUndoRedo()
        {
            if (map != null && previewSettings == SettingsKey())
                FindPath();
            else
                InvalidatePreview();
            Repaint();
        }

        /// <summary>Draw bake settings, asset controls and the path test.</summary>
        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Single upper surface per cell. Ground requires colliders, " +
                "including TerrainCollider. Large maps show partition outlines at distance " +
                "and detailed cells nearby. " +
                "Obstacle layers must include walls and ceilings. NavMesh is not used.", MessageType.Info);
            SynchronizeTerrainBounds();
            DrawProfile();
            EditorGUILayout.LabelField("Grid", EditorStyles.boldLabel);
            SynchronizeTerrainBounds();
            EditorGUI.BeginChangeCheck();
            terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);
            followTerrain = EditorGUILayout.Toggle("Follow Terrain Bounds", followTerrain);
            if (GUILayout.Button("Use Terrain Bounds"))
                UseTerrainBounds();
            using (new EditorGUI.DisabledScope(followTerrain && terrain != null))
            {
                bounds = EditorGUILayout.BoundsField("Bake Bounds", bounds);
            }
            cellSize = EditorGUILayout.FloatField("Cell Size", cellSize);
            EditorGUILayout.LabelField("Scan", EditorStyles.boldLabel);
            maxSlope = EditorGUILayout.FloatField("Maximum Slope", maxSlope);
            maxStep = EditorGUILayout.FloatField("Maximum Step", maxStep);
            agentRadius = EditorGUILayout.FloatField("Agent Radius", agentRadius);
            agentHeight = EditorGUILayout.FloatField("Agent Height", agentHeight);
            groundMask = DrawLayerMask("Ground Layers", groundMask);
            obstacleMask = DrawLayerMask("Obstacle Layers", obstacleMask);
            minimumObstacleHeight = EditorGUILayout.FloatField(
                new GUIContent("Minimum Obstacle Height",
                    "Block bounds extending above this height relative to ground."),
                minimumObstacleHeight);
            ignoredObstacleMask = DrawLayerMask("Ignore Obstacle Layers", ignoredObstacleMask);
            preciseObstacleMask = DrawLayerMask("Precise Obstacle Layers", preciseObstacleMask);
            EditorGUILayout.HelpBox("Ordinary obstacles use renderer/collider world bounds. " +
                "Ignored layers take priority. Precise layers require colliders and preserve openings. " +
                "Maximum Step only controls ground height changes.",
                MessageType.Info);
            diagonal = EditorGUILayout.Toggle("Allow Diagonals", diagonal);
            erosionIterations = EditorGUILayout.IntSlider("Erosion Iterations", erosionIterations, 0, 16);
            if (EditorGUI.EndChangeCheck())
            {
                InvalidatePreview();
                SynchronizeTerrainBounds();
            }
            double columns = Math.Floor(bounds.size.x / (double)cellSize);
            double rows = Math.Floor(bounds.size.z / (double)cellSize);
            EditorGUILayout.LabelField("Nodes", $"{columns} x {rows}");
            if (cellSize > 0f && columns * rows > 1048576)
                EditorGUILayout.HelpBox($"Requested {columns} x {rows} cells exceeds 1048576. " +
                    "Increase Cell Size before baking.", MessageType.Warning);
            if (obstacleMask == 0)
                EditorGUILayout.HelpBox("No obstacle layers selected: props and ceilings will not block cells.",
                    MessageType.Warning);
            if (GUILayout.Button("Bake"))
                BakePreview();
            using (new EditorGUI.DisabledScope(map == null))
            {
                if (GUILayout.Button("Save Grid As..."))
                    SaveAsset();
            }

            EditorGUI.BeginChangeCheck();
            asset = (GridMapAsset)EditorGUILayout.ObjectField("Grid Asset", asset, typeof(GridMapAsset), false);
            if (EditorGUI.EndChangeCheck())
                LoadPreview();
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
            editPath = EditorGUILayout.Toggle("Edit Path in Scene", editPath);
            showGrid = EditorGUILayout.Toggle("Show Grid", showGrid);
            EditorGUI.BeginChangeCheck();
            start = EditorGUILayout.Vector3Field("Path Start", start);
            destination = EditorGUILayout.Vector3Field("Path Destination", destination);
            if (EditorGUI.EndChangeCheck() && map != null)
                FindPath();
            if (map != null)
            {
                EditorGUILayout.LabelField("Loaded Map Nodes", $"{map.width} x {map.height}");
                EditorGUILayout.LabelField("Loaded Map XZ Minimum", $"{map.origin.X.Float}, {map.origin.Z.Float}");
                EditorGUILayout.LabelField("Loaded Map XZ Size",
                    $"{map.width * map.cellSize.Float}, {map.height * map.cellSize.Float}");
            }
            using (new EditorGUI.DisabledScope(map == null))
            {
                if (GUILayout.Button("Find Path"))
                    FindPath();
            }
            EditorGUILayout.HelpBox(message, MessageType.Info);
            EditorGUILayout.EndScrollView();
            if (GUI.changed)
                SceneView.RepaintAll();
        }

        /// <summary>Identify every parameter affecting scan validity.</summary>
        /// <returns>Exact in-session sampling signature.</returns>
        private string SettingsKey()
        {
            return string.Join("|", bounds.center.x.ToString("R"), bounds.center.y.ToString("R"),
                bounds.center.z.ToString("R"), bounds.size.x.ToString("R"), bounds.size.y.ToString("R"),
                bounds.size.z.ToString("R"), cellSize.ToString("R"), maxSlope.ToString("R"),
                maxStep.ToString("R"), agentRadius.ToString("R"), agentHeight.ToString("R"),
                groundMask.value, obstacleMask.value, minimumObstacleHeight.ToString("R"),
                ignoredObstacleMask.value, preciseObstacleMask.value, diagonal, erosionIterations,
                terrain, followTerrain);
        }

        /// <summary>Create a settings snapshot from the window.</summary>
        /// <returns>Independent scan settings.</returns>
        private GridBakeSettings CreateSettings()
        {
            return new GridBakeSettings
            {
                bounds = bounds,
                cellSize = cellSize,
                maxSlope = maxSlope,
                maxStep = maxStep,
                agentRadius = agentRadius,
                agentHeight = agentHeight,
                groundMask = groundMask,
                obstacleMask = obstacleMask,
                minimumObstacleHeight = minimumObstacleHeight,
                ignoredObstacleMask = ignoredObstacleMask,
                preciseObstacleMask = preciseObstacleMask,
                diagonal = diagonal,
                erosionIterations = erosionIterations
            };
        }

        /// <summary>Save and explicitly load reusable sampling profiles.</summary>
        private void DrawProfile()
        {
            profile = (GridBakeProfile)EditorGUILayout.ObjectField("Scan Profile", profile,
                typeof(GridBakeProfile), false);
            if (GUILayout.Button("Save Profile As"))
            {
                string target = EditorUtility.SaveFilePanelInProject("Save Scan Profile", "GridScan", "asset",
                    "Save reusable scan parameters.");
                if (!string.IsNullOrEmpty(target))
                {
                    try
                    {
                        var settings = CreateSettings();
                        settings.Validate();
                        var existing = AssetDatabase.LoadAssetAtPath<GridBakeProfile>(target);
                        if (existing == null && File.Exists(target))
                            throw new InvalidOperationException("Destination contains another asset type.");
                        if (existing == null)
                            existing = CreateInstance<GridBakeProfile>();
                        else
                            Undo.RecordObject(existing, "Save Grid Profile");
                        existing.Capture(settings);
                        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(existing)))
                            AssetDatabase.CreateAsset(existing, target);
                        EditorUtility.SetDirty(existing);
                        AssetDatabase.SaveAssetIfDirty(existing);
                        profile = existing;
                    }
                    catch (Exception exception)
                    {
                        message = exception.Message;
                    }
                }
            }
            using (new EditorGUI.DisabledScope(profile == null))
            {
                if (GUILayout.Button("Load Profile"))
                {
                    try
                    {
                        var settings = profile.CreateSettings();
                        settings.Validate();
                        Undo.RecordObject(this, "Load Grid Profile");
                        bounds = settings.bounds;
                        cellSize = settings.cellSize;
                        maxSlope = settings.maxSlope;
                        maxStep = settings.maxStep;
                        agentRadius = settings.agentRadius;
                        agentHeight = settings.agentHeight;
                        groundMask = settings.groundMask;
                        obstacleMask = settings.obstacleMask;
                        minimumObstacleHeight = settings.minimumObstacleHeight;
                        ignoredObstacleMask = settings.ignoredObstacleMask;
                        preciseObstacleMask = settings.preciseObstacleMask;
                        diagonal = settings.diagonal;
                        erosionIterations = settings.erosionIterations;
                        followTerrain = false;
                        InvalidatePreview();
                    }
                    catch (Exception exception)
                    {
                        message = exception.Message;
                    }
                }
            }
        }

        /// <summary>Set bounds from the selected terrain without changing its layers.</summary>
        private void UseTerrainBounds()
        {
            if (terrain == null || terrain.terrainData == null)
            {
                message = "Select a terrain with TerrainData first.";

                return;
            }
            Vector3 size = terrain.terrainData.size;
            bounds = new Bounds(terrain.transform.position + size * 0.5f,
                size + new Vector3(0f, 2f, 0f));
            InvalidatePreview();
        }

        /// <summary>Discard a preview whenever its sampling settings change.</summary>
        private void InvalidatePreview()
        {
            gridPreview.Dispose();
            previewNavigation = null;
            map = null;
            path = null;
            message = "Settings changed. Bake to regenerate the aligned grid.";
            SceneView.RepaintAll();
        }

        /// <summary>Follow terrain movement and dimensions without retaining an obsolete preview.</summary>
        private void SynchronizeTerrainBounds()
        {
            if (!followTerrain || terrain == null || terrain.terrainData == null)
                return;
            Vector3 size = terrain.terrainData.size;
            var expected = new Bounds(terrain.transform.position + size * 0.5f,
                size + new Vector3(0f, 2f, 0f));
            if (bounds != expected)
            {
                bounds = expected;
                InvalidatePreview();
            }
        }

        /// <summary>Bake and immediately persist the grid and scan profile after successful sampling.</summary>
        private void BakePreview()
        {
            string target = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(target))
                target = EditorUtility.SaveFilePanelInProject("Save Navigation Grid", "NavigationGrid", "asset",
                    "Choose the destination for this and subsequent automatic bakes.");
            if (string.IsNullOrEmpty(target))
                return;
            if (File.Exists(target) && AssetDatabase.LoadAssetAtPath<GridMapAsset>(target) == null)
            {
                message = "The destination contains a different asset type.";

                return;
            }
            SynchronizeTerrainBounds();
            gridPreview.Dispose();
            previewNavigation = null;
            map = null;
            path = null;
            try
            {
                var settings = new GridBakeSettings
                {
                    bounds = bounds,
                    cellSize = cellSize,
                    maxSlope = maxSlope,
                    maxStep = maxStep,
                    agentRadius = agentRadius,
                    agentHeight = agentHeight,
                    groundMask = groundMask,
                    obstacleMask = obstacleMask,
                    minimumObstacleHeight = minimumObstacleHeight,
                    ignoredObstacleMask = ignoredObstacleMask,
                    preciseObstacleMask = preciseObstacleMask,
                    erosionIterations = erosionIterations,
                    diagonal = diagonal
                };

                var sourceScene = terrain != null ? terrain.gameObject.scene : SceneManager.GetActiveScene();
                map = GridBaker.Bake(settings, sourceScene.GetPhysicsScene(), Progress);
                previewSettings = SettingsKey();
                path = null;
                int count = 0;
                for (int z = 0; z < map.height; z++)
                {
                    for (int x = 0; x < map.width; x++)
                    {
                        if (map.IsWalkable(x, z))
                            count++;
                    }
                }
                PersistBake(target, settings);
                message = $"Baked and saved {map.width} x {map.height}; {count} walkable cells. {target}";
                SceneView.RepaintAll();
            }
            catch (Exception exception)
            {
                message = exception.Message;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Persist a successful bake and its settings without prompting for an existing destination.</summary>
        /// <param name="target">Grid asset destination.</param>
        /// <param name="settings">Settings used for this successful bake.</param>
        private void PersistBake(string target, GridBakeSettings settings)
        {
            var saved = AssetDatabase.LoadAssetAtPath<GridMapAsset>(target);
            if (saved == null)
            {
                saved = CreateInstance<GridMapAsset>();
                saved.Initialize(map);
                AssetDatabase.CreateAsset(saved, target);
            }
            else
            {
                Undo.RecordObject(saved, "Bake Navigation Grid");
                saved.Initialize(map);
            }
            if (profile == null)
            {
                profile = CreateInstance<GridBakeProfile>();
                profile.Capture(settings);
                string profileTarget = AssetDatabase.GenerateUniqueAssetPath(
                    Path.ChangeExtension(target, null) + "Profile.asset");
                AssetDatabase.CreateAsset(profile, profileTarget);
            }
            else
            {
                Undo.RecordObject(profile, "Bake Scan Profile");
                profile.Capture(settings);
            }
            EditorUtility.SetDirty(saved);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(saved);
            AssetDatabase.SaveAssetIfDirty(profile);
            asset = saved;
        }

        /// <summary>Load a saved map into the preview.</summary>
        private void LoadPreview()
        {
            path = null;
            gridPreview.Dispose();
            previewNavigation = null;
            map = null;
            if (asset == null)
                return;
            try
            {
                map = asset.CreateMap();
                // Saved map coordinates are authoritative, even when terrain covers a larger region.
                followTerrain = false;
                cellSize = map.cellSize.Float;
                diagonal = map.diagonal;
                maxStep = map.maxStep.Float;
                var size = new Vector3(map.width * cellSize, bounds.size.y, map.height * cellSize);
                bounds = new Bounds(new Vector3(map.origin.X.Float + size.x * 0.5f, bounds.center.y,
                    map.origin.Z.Float + size.z * 0.5f), size);
                if (terrain == null || !terrain.isActiveAndEnabled || !ContainsMap(terrain, map))
                    terrain = Array.Find(Terrain.activeTerrains, candidate => ContainsMap(candidate, map));
                previewSettings = SettingsKey();
                message = $"Loaded {map.width} x {map.height} grid. Bake bounds match this saved map; " +
                    "the terrain may extend beyond the navigable region.";
            }
            catch (Exception exception)
            {
                message = exception.Message;
            }
            SceneView.RepaintAll();
        }

        /// <summary>Check horizontal coverage before using a terrain to draw saved navigation data.</summary>
        /// <param name="candidate">Potential ground surface.</param>
        /// <param name="grid">Saved world-space navigation map.</param>
        /// <returns>Whether the terrain contains the complete grid footprint.</returns>
        private static bool ContainsMap(Terrain candidate, GridMap grid)
        {
            if (candidate == null || candidate.terrainData == null)
                return false;
            var origin = candidate.transform.position;
            var size = candidate.terrainData.size;

            return grid.origin.X.Float >= origin.x && grid.origin.Z.Float >= origin.z
                && grid.origin.X.Float + grid.width * grid.cellSize.Float <= origin.x + size.x
                && grid.origin.Z.Float + grid.height * grid.cellSize.Float <= origin.z + size.z;
        }

        /// <summary>Save the preview through Unity's asset database.</summary>
        private void SaveAsset()
        {
            string target = EditorUtility.SaveFilePanelInProject("Save Navigation Grid As", "NavigationGrid", "asset",
                "Save a copy of the navigation grid.");
            if (string.IsNullOrEmpty(target))
                return;
            var existing = AssetDatabase.LoadAssetAtPath<GridMapAsset>(target);
            if (existing == null && File.Exists(target))
            {
                message = "The destination contains a different asset type.";

                return;
            }
            if (existing != null)
                Undo.RecordObject(existing, "Replace Navigation Grid");
            else
                existing = CreateInstance<GridMapAsset>();
            existing.Initialize(map);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(existing)))
                AssetDatabase.CreateAsset(existing, target);
            EditorUtility.SetDirty(existing);
            if (target != AssetDatabase.GetAssetPath(asset))
            {
                var copy = profile != null ? Instantiate(profile) : CreateInstance<GridBakeProfile>();
                if (profile == null)
                    copy.Capture(CreateSettings());
                string profileTarget = AssetDatabase.GenerateUniqueAssetPath(
                    Path.ChangeExtension(target, null) + "Profile.asset");
                AssetDatabase.CreateAsset(copy, profileTarget);
                EditorUtility.SetDirty(copy);
                AssetDatabase.SaveAssetIfDirty(copy);
                profile = copy;
            }
            AssetDatabase.SaveAssetIfDirty(existing);
            asset = existing;
            message = "Saved " + target;
        }

        /// <summary>Preview standard A* between the supplied world positions.</summary>
        private void FindPath()
        {
            path = null;
            if (!map.TryWorldToCell(F64Vector3D.FromFloat(start.x, start.y, start.z), out int sx, out int sz) ||
                !map.TryWorldToCell(F64Vector3D.FromFloat(destination.x, destination.y, destination.z),
                    out int gx, out int gz))
            {
                message = "Start or destination lies outside the grid.";

                return;
            }
            if (previewNavigation == null)
            {
                var options = new PathfinderOptions
                {
                    algorithm = map.width * (long)map.height > 65536 ?
                        PathfinderAlgorithm.Partitioned : PathfinderAlgorithm.Standard,
                    clusterSize = 32,
                    wallClearanceCells = 0,
                    wallPenalty = f64.Zero,
                    avoidance = false
                };

                previewNavigation = new PathfinderService(map, options);
            }
            path = previewNavigation.FindPath(sx, sz, gx, gz);
            message = $"{path.status}; {path.points.Count} points; {path.visitedCount} expanded cells.";
            SceneView.RepaintAll();
        }

        /// <summary>Draw a bounded-cost grid preview and the complete current path.</summary>
        /// <param name="view">Scene view requesting drawing.</param>
        private void DrawScene(SceneView view)
        {
            if (!followTerrain || terrain == null)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 center = Handles.PositionHandle(bounds.center, Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(this, "Move Grid Bounds");
                    bounds.center = center;
                    InvalidatePreview();
                    Repaint();
                }
            }
            if (editPath && map != null)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 newStart = Handles.PositionHandle(start, Quaternion.identity);
                Vector3 newDestination = Handles.PositionHandle(destination, Quaternion.identity);
                Handles.Label(start, "Start");
                Handles.Label(destination, "Destination");
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(this, "Move Path Endpoint");
                    start = newStart;
                    destination = newDestination;
                    FindPath();
                    Repaint();
                }
            }
            if (Event.current.type != EventType.Repaint)
                return;
            Color previous = Handles.color;
            Handles.color = Color.white;
            Handles.DrawWireCube(bounds.center, bounds.size);
            if (map != null && showGrid)
            {
                if (!gridPreview.Draw(map, terrain, view.camera))
                    Handles.Label(bounds.center, "Grid shader unavailable: Hidden/Internal-Colored");
            }
            if (path != null)
            {
                Handles.color = Color.cyan;
                for (int index = 1; index < path.points.Count; index++)
                {
                    var from = path.points[index - 1];
                    var to = path.points[index];
                    Handles.DrawLine(new Vector3(from.X.Float, from.Y.Float + 0.1f, from.Z.Float),
                        new Vector3(to.X.Float, to.Y.Float + 0.1f, to.Z.Float));
                }
            }
            Handles.color = previous;
        }

        /// <summary>Show progress and permit cancellation.</summary>
        /// <param name="row">Completed work units.</param>
        /// <param name="total">Total work units.</param>
        /// <returns>Whether the user cancelled.</returns>
        private static bool Progress(int row, int total)
        {
            return EditorUtility.DisplayCancelableProgressBar("Bake A* Grid", "Sampling scene colliders",
                row / (float)total);
        }

        /// <summary>Edit a full layer mask including unnamed layers without changing bit positions.</summary>
        /// <param name="label">Field label.</param>
        /// <param name="mask">Current mask.</param>
        /// <returns>Updated mask.</returns>
        private static int DrawLayerMask(string label, int mask)
        {
            var names = new string[32];
            for (int index = 0; index < names.Length; index++)
            {
                string name = LayerMask.LayerToName(index);
                names[index] = string.IsNullOrEmpty(name) ? "Layer " + index : name;
            }

            return EditorGUILayout.MaskField(label, mask, names);
        }
    }
}
