using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Pathfinder.Samples
{
    /// <summary>Search implementation selected for the same seeded workload.</summary>
    public enum PerformanceSearchMode
    {
        /// <summary>Optimal full-grid search with reusable workspace.</summary>
        Standard,

        /// <summary>Regional planning followed by detailed corridor search.</summary>
        Hierarchical
    }

    /// <summary>Serializable measurements of synchronous searches, excluding presentation and warmup.</summary>
    [Serializable]
    public sealed class PathfinderPerformanceReport
    {
        /// <summary>Runtime environment.</summary>
        public string environment;

        /// <summary>Selected search implementation.</summary>
        public string algorithm;

        /// <summary>One-time finder construction cost, excluded from query timings.</summary>
        public double preprocessingMilliseconds;

        /// <summary>Combined successful path cost in grid units.</summary>
        public double totalPathCost;

        /// <summary>Checksum of measured start and goal cells for paired comparisons.</summary>
        public long queryChecksum;

        /// <summary>Preferred wall distance in cells; zero disables soft clearance costs.</summary>
        public int wallClearanceCells;

        /// <summary>Penalty multiplier per clearance deficit.</summary>
        public int wallPenalty;

        /// <summary>Whether crowd movement simplifies safe straight segments.</summary>
        public bool smoothPaths;

        /// <summary>Number of measured searches.</summary>
        public int samples;

        /// <summary>Successful searches.</summary>
        public int successes;

        /// <summary>Failed searches.</summary>
        public int failures;

        /// <summary>Mean search duration.</summary>
        public double meanMilliseconds;

        /// <summary>Median search duration.</summary>
        public double p50Milliseconds;

        /// <summary>Ninety-fifth percentile search duration.</summary>
        public double p95Milliseconds;

        /// <summary>Slowest search duration.</summary>
        public double maxMilliseconds;

        /// <summary>Total managed bytes allocated inside FindPath.</summary>
        public long allocatedBytes;

        /// <summary>Whether the host's allocation counter passed a known-allocation calibration.</summary>
        public bool allocationSupported;

        /// <summary>Total expanded cells.</summary>
        public long visitedCells;

        /// <summary>Number of columns.</summary>
        public int width;

        /// <summary>Number of rows.</summary>
        public int height;

        /// <summary>Visual agent count.</summary>
        public int agents;

        /// <summary>Request budget per frame.</summary>
        public int requestsPerFrame;

        /// <summary>Repeatable target selection seed.</summary>
        public int seed;
    }

    /// <summary>Repeatable grid benchmark with autonomous fixed-point agents and a Unity presentation.</summary>
    public sealed class PathfinderPerformanceDemo : MonoBehaviour
    {
        /// <summary>Grid width.</summary>
        [SerializeField]
        private int gridWidth = 128;

        /// <summary>Grid depth.</summary>
        [SerializeField]
        private int gridHeight = 128;

        /// <summary>Moving agents.</summary>
        [SerializeField]
        private int agentCount = 32;

        /// <summary>Maximum synchronous requests per rendered frame.</summary>
        [SerializeField]
        private int searchesPerFrame = 2;

        /// <summary>Measured requests before exporting.</summary>
        [SerializeField]
        private int sampleCount = 200;

        /// <summary>Repeatable random seed.</summary>
        [SerializeField]
        private int seed = 731;

        /// <summary>Search implementation used by benchmark and patrol agents.</summary>
        [SerializeField]
        private PerformanceSearchMode searchMode = PerformanceSearchMode.Hierarchical;

        /// <summary>Preferred distance from static walls; narrow passages remain traversable.</summary>
        [SerializeField]
        private int wallClearanceCells = 2;

        /// <summary>Nonnegative extra cost for each missing clearance cell.</summary>
        [SerializeField]
        private int wallPenalty = 2;

        /// <summary>Simplify safe route sections while reserving their complete movement segments.</summary>
        [SerializeField]
        private bool smoothPaths = true;

        /// <summary>Immutable generated map.</summary>
        private GridMap map;

        /// <summary>Shared serialized search implementation with reusable workspace.</summary>
        private PathfinderService finder;

        /// <summary>Autonomous movement data.</summary>
        private PathfinderAgentState[] agents;

        /// <summary>Agent presentation transforms.</summary>
        private Transform[] shapes;

        /// <summary>Valid random destinations.</summary>
        private readonly List<GridCell> destinations = new List<GridCell>();

        /// <summary>Recorded duration samples.</summary>
        private readonly List<double> durations = new List<double>();

        /// <summary>Seeded target selector.</summary>
        private System.Random random;

        /// <summary>Measurements visible in the HUD and exported report.</summary>
        private PathfinderPerformanceReport report;

        /// <summary>Round robin scheduling cursor.</summary>
        private int cursor;

        /// <summary>Warmup requests excluded from measurement.</summary>
        private int warmup = 8;

        /// <summary>Whether the report was exported.</summary>
        private bool exported;

        /// <summary>Host background execution setting restored after the sample exits.</summary>
        private bool previousBackground;

        /// <summary>Whether this instance captured host settings.</summary>
        private bool initialized;

        /// <summary>Export result.</summary>
        private string exportMessage = "Measuring after 8 warmup requests";

        /// <summary>Shared presentation materials.</summary>
        private readonly List<Material> materials = new List<Material>();

        /// <summary>Enable dynamic obstacle and reservation tests.</summary>
        [SerializeField]
        private bool dynamicAvoidance = true;

        /// <summary>Fixed-step crowd coordinator.</summary>
        private PathfinderService crowd;

        /// <summary>Dynamic metrics.</summary>
        private PathfinderDynamicReport dynamicReport = new PathfinderDynamicReport();

        /// <summary>Coordination duration samples.</summary>
        private readonly List<double> tickTimes = new List<double>();

        /// <summary>Accumulated render time.</summary>
        private float accumulator;

        /// <summary>Dynamic obstacle visual.</summary>
        private Transform dynamicShape;

        /// <summary>Whether a dynamic obstacle is installed.</summary>
        private bool obstaclePresent;

        /// <summary>Whether dynamic metrics were exported.</summary>
        private bool dynamicExported;

        /// <summary>Build the reproducible obstacle course and moving agents.</summary>
        private void Start()
        {
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            initialized = true;
            gridWidth = Mathf.Clamp(gridWidth, 16, 500);
            gridHeight = Mathf.Clamp(gridHeight, 16, 500);
            agentCount = Mathf.Clamp(agentCount, 1, 512);
            searchesPerFrame = Mathf.Clamp(searchesPerFrame, 1, 32);
            sampleCount = Mathf.Max(1, sampleCount);
            wallClearanceCells = Mathf.Clamp(wallClearanceCells, 0, 8);
            wallPenalty = Mathf.Clamp(wallPenalty, 0, 16);
            random = new System.Random(seed);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            Color[] palette = { new Color(0.12f, 0.15f, 0.19f), new Color(0.65f, 0.68f, 0.72f), Color.cyan };
            foreach (Color color in palette)
            {
                var material = new Material(shader);
                material.color = color;
                materials.Add(material);
            }
            report = new PathfinderPerformanceReport
            {
                environment = Application.unityVersion + (Application.isEditor ? " Editor" : " Player") +
                    " / " + SystemInfo.processorType,
                width = gridWidth, height = gridHeight, agents = agentCount,
                requestsPerFrame = searchesPerFrame, seed = seed,
                wallClearanceCells = wallClearanceCells, wallPenalty = wallPenalty, smoothPaths = smoothPaths
            };
            long calibrationStart = GC.GetAllocatedBytesForCurrentThread();
            var calibration = new byte[8192];
            report.allocationSupported = GC.GetAllocatedBytesForCurrentThread() - calibrationStart >= 8192;
            GC.KeepAlive(calibration);
            if (!report.allocationSupported)
                report.allocatedBytes = -1;
            var walkable = new bool[gridWidth * gridHeight];
            var heights = new f64[walkable.Length];
            for (int z = 0; z < gridHeight; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    bool blocked = x > 0 && x % 12 == 0 && z % 24 >= 5;
                    walkable[z * gridWidth + x] = !blocked;
                    if (!blocked)
                        destinations.Add(new GridCell(x, z));

                }
            }
            for (int x = 12; x < gridWidth; x += 12)
            {
                for (int startZ = 5; startZ < gridHeight; startZ += 24)
                {
                    int length = Math.Min(19, gridHeight - startZ);
                    CreateShape(PrimitiveType.Cube, new Vector3(x + 0.5f, 0.5f, startZ + length * 0.5f),
                        new Vector3(1f, 1f, length));
                }
            }
            map = new GridMap(gridWidth, gridHeight, f64.One, F64Vector3D.Zero,
                walkable, heights, f64.One, true);
            long constructionStart = Stopwatch.GetTimestamp();

            var options = new PathfinderOptions
            {
                algorithm = searchMode == PerformanceSearchMode.Hierarchical ?
                    PathfinderAlgorithm.Hierarchical : PathfinderAlgorithm.Standard,
                wallClearanceCells = wallClearanceCells,
                wallPenalty = f64.FromInt(wallPenalty),
                smoothPaths = smoothPaths,
                avoidance = false
            };

            finder = new PathfinderService(map, options);
            report.preprocessingMilliseconds =
                (Stopwatch.GetTimestamp() - constructionStart) * 1000d / Stopwatch.Frequency;
            report.algorithm = searchMode.ToString();
            agents = new PathfinderAgentState[agentCount];
            shapes = new Transform[agentCount];
            for (int index = 0; index < agentCount; index++)
            {
                GridCell cell = destinations[index % destinations.Count];
                finder.AddAgent(index, cell.x, cell.z, f64.FromInt(12));
                finder.TryGetAgentState(index, out agents[index]);
                shapes[index] = CreateShape(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.7f);
            }
            if (dynamicAvoidance)
            {
                dynamicReport.width = gridWidth;
                dynamicReport.height = gridHeight;
                dynamicReport.agents = agentCount;
                dynamicReport.smoothPaths = smoothPaths;
                dynamicReport.wallClearanceCells = wallClearanceCells;
                options.avoidance = true;
                crowd = new PathfinderService(map, options);
                for (int index = 0; index < agents.Length; index++)
                    crowd.AddAgent(index, agents[index].cellX, agents[index].cellZ, f64.FromInt(4));
                dynamicShape = CreateShape(PrimitiveType.Cube, Vector3.zero, Vector3.one);
                var red = new Material(materials[1]);
                red.color = Color.red;
                materials.Add(red);
                dynamicShape.GetComponent<Renderer>().sharedMaterial = red;
                dynamicShape.gameObject.SetActive(false);
            }
            CreateShape(PrimitiveType.Cube, new Vector3(gridWidth * 0.5f, -0.1f, gridHeight * 0.5f),
                new Vector3(gridWidth, 0.1f, gridHeight));
            var cameraObject = new GameObject("Benchmark Camera");
            cameraObject.transform.SetParent(transform);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.07f);
            camera.orthographicSize = Mathf.Max(gridHeight, gridWidth / camera.aspect) * 0.55f;
            camera.transform.position = new Vector3(gridWidth * 0.5f, 300f, gridHeight * 0.5f);
            camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lightObject = new GameObject("Benchmark Light");
            lightObject.transform.SetParent(transform);
            lightObject.AddComponent<Light>().type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(65f, -30f, 0f);
        }

        /// <summary>Distribute requests and advance presentation independently of measurements.</summary>
        private void Update()
        {
            int requests = 0;
            while (!exported && requests < searchesPerFrame)
            {
                GridCell from = destinations[random.Next(destinations.Count)];
                GridCell to = destinations[random.Next(destinations.Count)];
                long before = GC.GetAllocatedBytesForCurrentThread();
                long ticks = Stopwatch.GetTimestamp();
                GridPath result = finder.FindPath(from.x, from.z, to.x, to.z);
                double milliseconds = (Stopwatch.GetTimestamp() - ticks) * 1000d / Stopwatch.Frequency;
                long allocation = GC.GetAllocatedBytesForCurrentThread() - before;
                requests++;
                if (warmup > 0)
                    warmup--;
                else
                {
                    unchecked
                    {
                        report.queryChecksum = report.queryChecksum * 31 + from.x;
                        report.queryChecksum = report.queryChecksum * 31 + from.z;
                        report.queryChecksum = report.queryChecksum * 31 + to.x;
                        report.queryChecksum = report.queryChecksum * 31 + to.z;
                    }
                    Record(result, milliseconds, allocation);
                }
            }
            if (dynamicAvoidance && exported)
            {
                UpdateCrowd(searchesPerFrame - requests);

                return;
            }
            for (int checkedAgents = 0;
                checkedAgents < agents.Length && requests < searchesPerFrame; checkedAgents++)
            {
                int agentId = cursor;
                var agent = agents[agentId];
                cursor = (cursor + 1) % agents.Length;
                if (!agent.needsPath)
                    continue;
                GridCell goal = destinations[random.Next(destinations.Count)];
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                long started = Stopwatch.GetTimestamp();
                GridPath path = finder.FindPath(agent.cellX, agent.cellZ, goal.x, goal.z);
                double elapsed = (Stopwatch.GetTimestamp() - started) * 1000d / Stopwatch.Frequency;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
                if (path.status == PathStatus.Success)
                    finder.SetAgentPath(agentId, path);
                requests++;
                if (warmup > 0)
                    warmup--;
                else if (!exported)
                    Record(path, elapsed, bytes);
            }
            f64 delta = f64.FromFloat(Time.deltaTime);
            finder.Update(delta, 0);
            for (int index = 0; index < agents.Length; index++)
            {
                finder.TryGetAgentState(index, out agents[index]);
                var position = agents[index].position;
                shapes[index].position = new Vector3(position.X.Float, position.Y.Float + 0.6f, position.Z.Float);
            }
        }

        /// <summary>Run bounded fixed ticks and validate geometry outside the timed coordinator.</summary>
        /// <param name="budget">Remaining searches permitted this rendered frame.</param>
        private void UpdateCrowd(int budget)
        {
            accumulator = Mathf.Min(accumulator + Time.deltaTime, 4f / 30f);
            while (accumulator >= 1f / 30f)
            {
                accumulator -= 1f / 30f;
                if (dynamicReport.ticks % 90 == 0)
                    ChangeObstacle();
                for (int index = 0; index < agents.Length; index++)
                {
                    if (!crowd.HasDestination(index))
                    {
                        GridCell goal = destinations[random.Next(destinations.Count)];
                        if (!crowd.IsBlocked(goal.x, goal.z))
                            crowd.SetDestination(index, goal.x, goal.z);
                    }
                }
                long searches = crowd.totalSearches;
                long started = Stopwatch.GetTimestamp();
                crowd.Update(f64.Ratio(1, 30), budget);
                double elapsed = (Stopwatch.GetTimestamp() - started) * 1000d / Stopwatch.Frequency;
                budget -= (int)(crowd.totalSearches - searches);
                for (int index = 0; index < agents.Length; index++)
                    crowd.TryGetAgentState(index, out agents[index]);
                if (!dynamicExported)
                {
                    dynamicReport.ticks++;
                    tickTimes.Add(elapsed);
                    dynamicReport.meanMilliseconds +=
                        (elapsed - dynamicReport.meanMilliseconds) / dynamicReport.ticks;
                    dynamicReport.maxMilliseconds = Math.Max(dynamicReport.maxMilliseconds, elapsed);
                    for (int index = 0; index < agents.Length; index++)
                    {
                        var point = agents[index].position;
                        if (map.TryWorldToCell(point, out int x, out int z) && crowd.IsBlocked(x, z))
                            dynamicReport.blockedViolations++;
                        for (int other = index + 1; other < agents.Length; other++)
                        {
                            var target = agents[other].position;
                            double dx = point.X.Double - target.X.Double;
                            double dz = point.Z.Double - target.Z.Double;
                            if (dx * dx + dz * dz < 0.49 - 0.000001)
                                dynamicReport.overlapViolations++;
                        }
                    }
                    if (dynamicReport.ticks >= 600)
                    {
                        dynamicReport.skippedWaypoints = crowd.skippedWaypoints;
                        dynamicReport.searches = crowd.totalSearches;
                        dynamicReport.replans = crowd.replanCount;
                        dynamicReport.waits = crowd.waitCount;
                        dynamicReport.completed = crowd.completedDestinations;
                        tickTimes.Sort();
                        dynamicReport.p95Milliseconds = tickTimes[(int)Math.Ceiling(tickTimes.Count * 0.95) - 1];
                        dynamicExported = true;
                        File.WriteAllText(Path.Combine(Application.persistentDataPath, "pathfinder-dynamic.json"),
                            JsonUtility.ToJson(dynamicReport, true));
                    }
                }
            }
            for (int index = 0; index < agents.Length; index++)
            {
                var point = agents[index].position;
                shapes[index].position = new Vector3(point.X.Float, point.Y.Float + 0.6f, point.Z.Float);
            }
        }

        /// <summary>Alternate a safely placed route obstruction with its removal.</summary>
        private void ChangeObstacle()
        {
            if (dynamicExported)
                return;
            if (obstaclePresent)
            {
                crowd.RemoveObstacle(9001);
                obstaclePresent = false;
                dynamicShape.gameObject.SetActive(false);
                dynamicReport.obstacleChanges++;

                return;
            }
            for (int attempt = 0; attempt < Math.Min(32, agents.Length); attempt++)
            {
                int index = (attempt + cursor) % agents.Length;
                if (!crowd.TryGetRouteCell(index, 4, out GridCell cell))
                    continue;
                if (!crowd.TrySetObstacle(9001, new[] { cell }))
                    continue;
                dynamicShape.position = new Vector3(cell.x + 0.5f, 0.5f, cell.z + 0.5f);
                dynamicShape.gameObject.SetActive(true);
                obstaclePresent = true;
                dynamicReport.obstacleChanges++;
                break;
            }
            cursor = (cursor + 1) % agents.Length;
        }

        /// <summary>Show measurement progress in a compact portrait-compatible panel.</summary>
        private void OnGUI()
        {
            if (report == null)
                return;
            GUILayout.BeginArea(new Rect(8f, 8f, Mathf.Min(360f, Screen.width - 16f), 340f), GUI.skin.box);
            GUILayout.Label($"A* {gridWidth} x {gridHeight} | Agents {agentCount}");
            GUILayout.Label($"{report.algorithm} | Build {report.preprocessingMilliseconds:F1} ms");
            GUILayout.Label($"Wall distance {wallClearanceCells} | Penalty {wallPenalty} | Smooth {smoothPaths}");
            GUILayout.Label($"Samples {report.samples}/{sampleCount} | Budget {searchesPerFrame}/frame");
            GUILayout.Label($"Mean {report.meanMilliseconds:F3} ms | P95 {report.p95Milliseconds:F3} ms");
            GUILayout.Label($"Max {report.maxMilliseconds:F3} ms");
            GUILayout.Label($"Success {report.successes} / Fail {report.failures}");
            GUILayout.Label(report.allocationSupported ? $"Allocated {report.allocatedBytes / 1048576d:F2} MiB" :
                "Allocation counter unavailable on this runtime");
            GUILayout.Label(exported ? "Phase: autonomous agent patrol" : "Phase: independent search benchmark");
            GUILayout.Label($"Expanded {report.visitedCells}");
            var wrapped = new GUIStyle(GUI.skin.label);
            wrapped.wordWrap = true;
            GUILayout.Label(exportMessage, wrapped);
            if (dynamicAvoidance)
            {
                GUILayout.Label($"Dynamic ticks {dynamicReport.ticks}/600 | Changes {dynamicReport.obstacleChanges}");
                GUILayout.Label($"Tick avg {dynamicReport.meanMilliseconds:F3} ms / " +
                    $"P95 {dynamicReport.p95Milliseconds:F3}");
                GUILayout.Label($"Replans {crowd?.replanCount} | Waits {crowd?.waitCount}");
                GUILayout.Label($"Skipped waypoints {crowd?.skippedWaypoints}");
                GUILayout.Label($"Overlap {dynamicReport.overlapViolations} / " +
                    $"Blocked {dynamicReport.blockedViolations}");
            }
            GUILayout.EndArea();
        }

        /// <summary>Release shared native presentation resources.</summary>
        private void OnDestroy()
        {
            if (initialized)
                Application.runInBackground = previousBackground;
            foreach (var material in materials)
                Destroy(material);
        }

        /// <summary>Create a presentation-only primitive without physics.</summary>
        /// <param name="kind">Primitive type.</param>
        /// <param name="position">World center.</param>
        /// <param name="scale">Dimensions.</param>
        /// <returns>Created transform.</returns>
        private Transform CreateShape(PrimitiveType kind, Vector3 position, Vector3 scale)
        {
            var shape = GameObject.CreatePrimitive(kind);
            shape.transform.SetParent(transform);
            shape.transform.position = position;
            shape.transform.localScale = scale;
            int materialIndex = kind == PrimitiveType.Sphere ? 2 : (scale.y < 0.5f ? 0 : 1);
            shape.GetComponent<Renderer>().sharedMaterial = materials[materialIndex];
            Destroy(shape.GetComponent<Collider>());

            return shape.transform;
        }

        /// <summary>Accumulate search-only measurements and export the completed sample.</summary>
        /// <param name="path">Search result.</param>
        /// <param name="elapsed">Elapsed milliseconds.</param>
        /// <param name="bytes">Managed allocation delta.</param>
        private void Record(GridPath path, double elapsed, long bytes)
        {
            durations.Add(elapsed);
            report.samples++;
            if (path.status == PathStatus.Success)
            {
                report.successes++;
                report.totalPathCost += path.cost.Double;
            }
            else
                report.failures++;
            report.meanMilliseconds += (elapsed - report.meanMilliseconds) / report.samples;
            report.maxMilliseconds = Math.Max(report.maxMilliseconds, elapsed);
            if (report.allocationSupported)
                report.allocatedBytes += bytes;
            report.visitedCells += path.visitedCount;
            if (report.samples < sampleCount)
                return;
            durations.Sort();
            report.p50Milliseconds = durations[(durations.Count - 1) / 2];
            report.p95Milliseconds = durations[(int)Math.Ceiling(durations.Count * 0.95) - 1];
            exported = true;
            string target = Path.Combine(Application.persistentDataPath, "pathfinder-performance.json");
            try
            {
                File.WriteAllText(target, JsonUtility.ToJson(report, true));
                exportMessage = "Report saved: pathfinder-performance.json";
                UnityEngine.Debug.Log("Pathfinder benchmark: " + target);
            }
            catch (Exception exception)
            {
                exportMessage = "Report export failed: " + exception.Message;
            }
        }
    }
}
