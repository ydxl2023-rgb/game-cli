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
    private static readonly string[] keys =
    {
        "home.homeentity.village", "task.taskcollectionentity.chapterid", "home.homeentity.opening"
    };
    private static readonly bool isolated = File.Exists(Root + "isolated");
    /// <summary>Selects the isolated prefix only for the city replay.</summary>
    /// <param name="key">Original storage key.</param>
    /// <returns>Active storage key.</returns>
    public static string Key(string key) => isolated ? "perf." + key : key;

    /// <summary>Seeds a private copy before normal Login.</summary>
    public static void Enter()
    {
        if (!isolated)
            throw new InvalidOperationException();

        foreach (var key in keys)
        {
            if (key == keys[2])
                PlayerPrefs.SetInt(Key(key), PlayerPrefs.GetInt(key));
            else
                PlayerPrefs.SetString(Key(key), PlayerPrefs.GetString(key));
        }

        PlayerPrefs.Save();
        XPluginUtility.FireEvent(new ReqLoginEnterGame());
    }

    /// <summary>Starts both authorized production queues through the real entities.</summary>
    /// <param name="label">Unique local evidence name.</param>
    public static void Production(string label)
    {
        if (!isolated)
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
        if (!isolated || Path.GetFileName(label) != label)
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
        File.WriteAllText(Root + "disk_" + label + ".json", PlayerPrefs.GetString(Key(keys[0])));
    }

    /// <summary>Reopens the same isolated keys without reseeding.</summary>
    public static void Resume()
    {
        if (!isolated || !PlayerPrefs.HasKey(Key(keys[0])))
            throw new InvalidOperationException();

        XPluginUtility.FireEvent(new ReqLoginEnterGame());
    }

    /// <summary>Deletes only the three isolated values while still at Login.</summary>
    public static void Clean()
    {
        if (!isolated)
            throw new InvalidOperationException();

        foreach (var key in keys)
            PlayerPrefs.DeleteKey("perf." + key);

        PlayerPrefs.Save();
    }

    /// <summary>Raw marker samples, counters and elapsed clock ticks.</summary>
    public struct Frame
    {
        public int frame, copies, saves, writes, gc, dispatch, activities;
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
        if (name != null || Path.GetFileName(label) != label)
            throw new InvalidOperationException();

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        actor = home.FindActor(4);
        runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        frames.Clear();
        traces.Clear();
        for (int i = 0; i < markers.Length; i++)
            recorders[i] = ProfilerRecorder.StartNew(
                i == 4 ? ProfilerCategory.Memory : ProfilerCategory.Internal, markers[i]);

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
