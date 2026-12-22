using System;
using System.Collections.Generic;
using System.IO;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using Unity.Profiling;
using Newtonsoft.Json;
using Clock = System.Diagnostics.Stopwatch;

/// <summary>Temporary Editor-only recorder staged by instrument.py.</summary>
public static class VillagePerf
{
    private const string Root = "Library/MWPerf/";
    private static Oathx.Sql.SqlDatabase connection;
    private static long previousQueries;
    private static long previousWrites;
    private static long previousCommit;
    private const string villageKey = "home.homeentity.village";

    /// <summary>Times an active-data copy, including candidates and diagnostic views.</summary>
    /// <param name="state">Current village state.</param>
    /// <returns>The detached copy.</returns>
    public static HomeVillageSave Copy(HomeVillageSave state)
    {
        f.activities++;
        long start = Now;
        var copy = VillageCopy.Copy(state);
        f.activity += Now - start;

        return copy;
    }

    /// <summary>Starts normal Login only from the pre-seeded SQLite test directory.</summary>
    public static void Enter()
    {
        if (!MiniwowStore.isolated || MiniwowStore.Export(villageKey) == null)
            throw new InvalidOperationException("Expected a separate migrated copy.");

        XPluginUtility.FireEvent(new ReqLoginEnterGame());
    }

    /// <summary>Starts both authorized production queues through the real entities.</summary>
    /// <param name="label">Unique local evidence name.</param>
    public static void Production(string label)
    {
        if (!MiniwowStore.isolated)
            throw new InvalidOperationException();

        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var hospital = entities.QueryEntity<HospitalEntity>();
        var inn = entities.QueryEntity<InnEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        var village = home.village;
        SaveLedger(label + "-start");
        village.SetHospitalAutomatic(hospital, true, tasks);
        village.SetInnAutomatic(inn, true, tasks);
        SaveLedger(label + "-enabled");
    }

    /// <summary>Checks deep isolation and dumps the ledger outside timing windows.</summary>
    /// <param name="label">Unique local evidence name.</param>
    public static void SaveLedger(string label)
    {
        if (!MiniwowStore.isolated || Path.GetFileName(label) != label)
            throw new InvalidOperationException();

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var detached = village.Snapshot();
        var original = JsonConvert.SerializeObject(detached);
        detached.items.Clear();
        detached.explore.randomEvents.Clear();
        detached.blacksmith.shelf.Clear();
        if (original != JsonConvert.SerializeObject(village.Snapshot()))
            throw new InvalidOperationException("Snapshot leaked state");

        File.WriteAllText(Root + "ledger_" + label + ".json", original);
        File.WriteAllText(Root + "disk_" + label + ".json", MiniwowStore.Export(villageKey));
    }

    /// <summary>Resumes the same test database without reseeding it.</summary>
    public static void Resume()
    {
        Enter();
    }

    /// <summary>Raw marker samples, counters and elapsed clock ticks.</summary>
    public struct Frame
    {
        public int frame, copies, saves, writes, gc, dispatch, activities;
        public long queries, statements, commit, sections;
        public long serial, read, write, copy, capture, alloc, memory, main, canvas, render, loop, bytes;
        public long activity, activityRead, camera, ui, behaviour;
        public double ms;
        public float x, z;
    }

    /// <summary>Counters incremented by the temporary instrumentation.</summary>
    public static Frame f;
    private static readonly List<Frame> frames = new List<Frame>(20000);
    private static readonly List<string> traces = new List<string>();
    private static readonly string[] markers =
    {
        "Main Thread", "Canvas.BuildBatch", "Render Thread", "PlayerLoop", "GC Allocated In Frame",
        "Camera.Render", "Canvas.SendWillRenderCanvases", "BehaviourUpdate"
    };
    private static readonly ProfilerRecorder[] recorders = new ProfilerRecorder[markers.Length];
    private static long last;
    private static string name;
    private static ActorEntity actor;
    private static HomeRuntime runtime;
    private static int previous;

    /// <summary>Monotonic counter in Stopwatch ticks.</summary>
    public static long Now => Clock.GetTimestamp();

    /// <summary>Collects diagnostic stacks separately from timing runs.</summary>
    public static void Trace()
    {
        if (name != null && name.EndsWith("trace") && traces.Count < 100)
            traces.Add(Environment.StackTrace);
    }

    /// <summary>Starts the per-frame recorder after Home has loaded.</summary>
    /// <param name="label">Unique local evidence name.</param>
    public static void Start(string label)
    {
        if (!MiniwowStore.isolated || name != null || Path.GetFileName(label) != label)
            throw new InvalidOperationException();

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        actor = home.FindActor(4);
        runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        frames.Clear();
        traces.Clear();
        for (int i = 0; i < markers.Length; i++)
            recorders[i] = ProfilerRecorder.StartNew(
                i == 4 ? ProfilerCategory.Memory : ProfilerCategory.Internal, markers[i]);

        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        connection = (Oathx.Sql.SqlDatabase)typeof(MiniwowStore).GetField("database", flags).GetValue(null);
        previousQueries = connection.queryCount;
        previousWrites = connection.writeCount;
        previousCommit = connection.commitTicks;
        name = label;
        previous = Time.frameCount;
        f = default;
        last = Now;
        Canvas.preWillRenderCanvases += Record;
    }

    /// <summary>Samples once per rendered frame before driving the next movement.</summary>
    private static void Record()
    {
        if (previous == Time.frameCount)
            return;

        previous = Time.frameCount;
        long time = Now;
        f.ms = (time - last) * 1000.0 / Clock.Frequency;
        f.frame = previous;
        f.alloc = recorders[4].LastValue;
        f.gc = GC.CollectionCount(0);
        f.memory = GC.GetTotalMemory(false);
        f.main = recorders[0].LastValue;
        f.canvas = recorders[1].LastValue;
        f.render = recorders[2].LastValue;
        f.loop = recorders[3].LastValue;
        f.camera = recorders[5].LastValue;
        f.ui = recorders[6].LastValue;
        f.behaviour = recorders[7].LastValue;
        if (actor)
        {
            f.x = actor.position.x;
            f.z = actor.position.z;
        }

        f.queries = connection.queryCount - previousQueries;
        f.statements = connection.writeCount - previousWrites;
        f.commit = connection.commitTicks - previousCommit;
        previousQueries = connection.queryCount;
        previousWrites = connection.writeCount;
        previousCommit = connection.commitTicks;
        frames.Add(f);
        f = default;
        last = time;
        if (name.EndsWith("walk"))
            runtime.SetPlayerInput(Time.realtimeSinceStartup % 2 < 1 ? Vector3.left : Vector3.right);
    }

    /// <summary>Detaches all markers and serializes results after timing.</summary>
    /// <returns>Number of recorded frames.</returns>
    public static int Stop()
    {
        Canvas.preWillRenderCanvases -= Record;
        if (name.EndsWith("walk"))
            runtime.SetPlayerInput(Vector3.zero);

        foreach (var recorder in recorders)
            recorder.Dispose();

        var result = new { frames, traces, Clock.Frequency, Screen.width, Screen.height, Application.targetFrameRate };
        File.WriteAllText(Root + name + ".json", JsonConvert.SerializeObject(result));
        name = null;

        return frames.Count;
    }
}
