using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Oathx.Widget;

/// <summary>Observes login readiness and drives only the isolated failure or allocation variants.</summary>
internal static class ConfigProbe
{
    private static int interactive;
    private static long clickTick;
    private static readonly int[] foreground = new int[2400];
    private static int samples;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr window, out int process);

#if AUDIT_ALLOC
    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern long Bytes();

    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern long WorkerBytes();

    private static long before;
    private static long after;
    private static long worker;

    internal static void Start()
    {
        before = Bytes();
    }

    internal static void TrackWorker()
    {
        WorkerBytes();
    }

    internal static void StopWorker()
    {
        worker = WorkerBytes();
    }

    internal static void Ready()
    {
        after = Bytes();
    }
#endif

    /// <summary>Observe the first frame with a clickable Login control and unobstructed center.</summary>
    internal static void Tick()
    {
        if (interactive == 0 && Time.frameCount < foreground.Length)
        {
            samples = Time.frameCount;
            GetWindowThreadProcessId(GetForegroundWindow(), out foreground[samples]);
        }

#if FAULT_TEST
        Advance();
#endif
        if (interactive != 0 || !UISystem.GetSingleton().TryGetWidget<UILogin>(out var page))
            return;

        foreach (var button in page.GetComponentsInChildren<Button>())
        {
            if (button.name != "EnterClick" || !button.isActiveAndEnabled || !button.IsInteractable())
                continue;

            var canvas = button.GetComponentInParent<Canvas>();
            var rect = (RectTransform)button.transform;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var data = new PointerEventData(EventSystem.current) { position = point };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button)
            {
                interactive = Time.frameCount;
                clickTick = StartupTrace.Now;
            }
        }
    }

    internal static void Save(string root)
    {
        using (var os = new StreamWriter(Path.Combine(root, "foreground.tsv")))
        {
            for (int i = 1; i <= samples; i++)
                os.WriteLine($"{i}\t{foreground[i]}");
        }

        using var log = new StreamWriter(Path.Combine(root, "configuration.tsv"));
        log.WriteLine($"clickable\t{interactive}\t{clickTick}");
#if AUDIT_ALLOC
        log.WriteLine($"allocation\t{after-before}\t{worker}");
#endif
#if FAULT_TEST
        log.WriteLine($"faults\t{scenario}\t{blocked}\t{failureCount}\t{stale}\t{success}");
        log.Write(events);
#endif
    }

#if FAULT_TEST
    private static volatile bool suspend;
    private static int scenario;
    private static int blocked;
    private static int failureCount;
    private static int success;
    private static int stale;
    private static string events;
    private static GamePlugin current;
    private static bool failed;
    private static readonly FieldInfo[] fields = typeof(Config.Excel).GetFields()
        .Where(field => field.IsStatic && field.IsInitOnly).ToArray();
    private static object[] snapshot;

    /// <summary>Checks both dispatch paths before any business request may inspect a table.</summary>
    internal static void Begin(GamePlugin plugin)
    {
        current = plugin;
        snapshot = fields.Select(field => field.GetValue(null)).ToArray();
        if (!plugin.Startup() || plugin.GetMaster() != null)
            throw new Exception("Duplicate startup was not idempotent.");

        try
        {
            plugin.Load<LoginSystem>();
            throw new Exception("Early generic Load was accepted.");
        }
        catch (InvalidOperationException error) when (error.Message.StartsWith("Cannot load systems"))
        {
            blocked++;
        }

        try
        {
            plugin.Load(typeof(LoginSystem));
            throw new Exception("Early type Load was accepted.");
        }
        catch (InvalidOperationException error) when (error.Message.StartsWith("Cannot load systems"))
        {
            blocked++;
        }

        events += $"begin\t{scenario}\t{Time.frameCount}\n";
    }

    internal static void Mutate(System.Collections.Generic.List<(Type type, byte[] bytes)> input)
    {
        if (scenario == 1)
            input[71] = (input[71].type, new byte[] { 123 });
        if (scenario == 2)
            input.RemoveAt(0);
        if (scenario == 3)
            input[1] = input[0];
        if (scenario == 4)
            input[0] = (input[0].type, System.Text.Encoding.UTF8.GetBytes("{\"name\":\"wrong\",\"data\":{}}"));
        if (scenario == 5)
            input[0] = (typeof(Config.LanguageConfig), System.Text.Encoding.UTF8.GetBytes(
                "{\"name\":\"languageConfig\",\"data\":{\"1\":\"x\",\"01\":\"y\"}}"));
        if (scenario == 9)
            input[0] = (typeof(Config.FunctionSystemConfig), System.Text.Encoding.UTF8.GetBytes(
                "{\"name\":\"functionSystemConfig\",\"data\":{\"1\":null}}"));
        if (scenario == 10)
            input[0] = (typeof(Config.LanguageConfig), System.Text.Encoding.UTF8.GetBytes(
                "{\"name\":\"languageConfig\",\"NAME\":\"languageConfig\",\"data\":{}}"));
        if (scenario == 15)
            Thread.Sleep(4000);
    }

    /// <summary>Holds the first completed batch until a newer generation has installed.</summary>
    internal static void Hold()
    {
        if (scenario != 0)
            return;

        suspend = true;
        Thread.Sleep(28000);
    }

    internal static void BeforePublish(System.Collections.Generic.Dictionary<string, object> parsed)
    {
        if (scenario >= 11 && scenario <= 13)
        {
            var systems = (System.Collections.Generic.Dictionary<int, Config.FunctionSystem>)parsed["functionSystemConfig"];
            if (scenario == 11)
                systems.Clear();
            if (scenario == 12)
                systems.Remove(Config.Excel.SYS_LOGIN);
            if (scenario == 13)
                systems.Add(999, Newtonsoft.Json.JsonConvert.DeserializeObject<Config.FunctionSystem>(
                    "{\"ID\":999,\"ClassType\":\"MissingStartupSystem\",\"InstallOnStartup\":1}"));
        }

        if (scenario == 6)
            parsed[parsed.Keys.First()] = new object();
        if (scenario == 7)
            throw new IOException("Isolated failure before publication");
    }

    internal static void AfterWrite(int count)
    {
        if (scenario == 8 && count == 72)
            throw new IOException("Isolated failure after writing 72 fields");
    }

    internal static void AfterEntities()
    {
        if (scenario == 14)
            throw new InvalidOperationException("Isolated failure after entity assembly");
    }

    internal static void Stopped()
    {
        StartupTrace.Ready = false;
        events += $"shutdown\t{scenario}\t{Time.frameCount}\n";
        failed = true;
    }

    internal static void Failed()
    {
        failed = true;
        failureCount++;
    }

    internal static void Published()
    {
        events += $"published\t{scenario}\t{Time.frameCount}\n";
        success++;
    }

    internal static void Stale()
    {
        events += $"discard\t{scenario}\t{Time.frameCount}\t{success}\n";
        stale++;
    }

    private static void Advance()
    {
        if (!failed && !suspend)
            return;

        if ((scenario != 14 && fields.Where((field, i) => !ReferenceEquals(field.GetValue(null), snapshot[i])).Any())
            || current.GetMaster() != null || UISystem.GetSingleton().TryGetWidget<UILogin>(out _))
            throw new Exception("Partial or early publication.");

        if (scenario == 14)
            events += $"stopped\t{scenario}\t{Time.frameCount}\n";
        else
            events += $"unchanged\t{scenario}\t{Time.frameCount}\t{fields.Length}\n";
        if (suspend)
        {
            current.Shutdown();
            suspend = false;
        }

        failed = false;
        scenario++;
        if (!current.Startup())
            throw new Exception("Retry rejected.");
    }
#endif
}
