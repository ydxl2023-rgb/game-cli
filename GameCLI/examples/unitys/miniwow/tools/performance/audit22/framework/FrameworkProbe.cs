using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Config;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Measures isolated managed costs without starting Unity, a game session or a save.</summary>
internal static class FrameworkProbe
{
    /// <summary>Reference equality keeps equal strings distinct unless actually shared.</summary>
    private sealed class Identity : IEqualityComparer<object>
    {
        /// <summary>Tests identity.</summary>
        public new bool Equals(object left, object right) => ReferenceEquals(left, right);

        /// <summary>Gets an identity hash independent of overridden equality.</summary>
        public int GetHashCode(object instance) => RuntimeHelpers.GetHashCode(instance);
    }

    /// <summary>Counts unaligned shallow bytes for one runtime type.</summary>
    private sealed class Totals
    {
        internal int count;
        internal long bytes;
    }

    /// <summary>Reference event to match the product request convention.</summary>
    private sealed class Pulse : IEvent { }

    /// <summary>Empty listener exercising only framework dispatch.</summary>
    private sealed class Listener : XEventModule
    {
        internal int calls;

        /// <summary>Registers one callback.</summary>
        public override bool OnActive()
        {
            Subscribe<Pulse>(OnPulse);

            return true;
        }

        /// <summary>Clears active subscriptions.</summary>
        public override void OnDetive() => UnsubscribeAll();

        /// <summary>Counts delivered events.</summary>
        private void OnPulse(Pulse pulse) => calls++;
    }

    /// <summary>Provides controlled module counts with one listener and no other application work.</summary>
    private sealed class Plugin : XPlugin
    {
        public override bool Install() => true;
        public override bool Startup() => true;
        public override void Uninstall() { }
        public override void Shutdown() { }

        /// <summary>Adds an isolated listener module.</summary>
        internal void Add(Listener listener) => modules.Add(modules.Count.ToString(), listener);
    }

    private static readonly HashSet<object> seen = new HashSet<object>(new Identity());
    private static readonly Dictionary<Type, Totals> totals = new Dictionary<Type, Totals>();
    private static readonly Dictionary<Type, FieldInfo[]> children = new Dictionary<Type, FieldInfo[]>();
    private static long bytes;
    private static object sink;
    private static bool matched;

    /// <summary>Returns the embedded Mono runtime size, excluding separate referenced objects.</summary>
    [MethodImpl(MethodImplOptions.InternalCall)]
    private static extern uint Size(object instance);

    /// <summary>Walks reference fields and arrays, excluding inspector-created value boxes.</summary>
    private static void Visit(object value)
    {
        if (value == null)
            return;

        Type type = value.GetType();
        if (type.IsPrimitive || type.IsEnum)
            return;

        if (!type.IsValueType)
        {
            if (!seen.Add(value))
                return;

            if (!totals.TryGetValue(type, out var stat))
            {
                stat = new Totals();
                totals.Add(type, stat);
            }

            uint size = Size(value);
            stat.count++;
            stat.bytes += size;
            bytes += size;
        }

        if (type == typeof(string))
            return;

        if (value is Array array)
        {
            if (!type.GetElementType().IsPrimitive)
            {
                foreach (var item in array)
                    Visit(item);
            }

            return;
        }

        if (!children.TryGetValue(type, out var fields))
        {
            var list = new List<FieldInfo>();
            for (Type current = type; current != null; current = current.BaseType)
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                foreach (var field in current.GetFields(flags | BindingFlags.DeclaredOnly))
                {
                    if (!field.FieldType.IsPrimitive && !field.FieldType.IsEnum)
                        list.Add(field);
                }
            }

            fields = list.ToArray();
            children.Add(type, fields);
        }

        foreach (var child in fields)
            Visit(child.GetValue(value));
    }

    /// <summary>Mirrors GamePlugin.ReadConfigFiles after replacing TextAsset.bytes with local bytes.</summary>
    private static void Load(string config, string output)
    {
        var fields = typeof(Excel).GetFields().Where(f => f.IsStatic && f.IsInitOnly).ToDictionary(f => f.Name);
        var loaded = new HashSet<string>();
        var files = Directory.GetFiles(config, "*.bytes", SearchOption.AllDirectories);
        Array.Sort(files, StringComparer.Ordinal);
        using (var writer = File.CreateText(Path.Combine(output, "config.csv")))
        {
            writer.WriteLine("field,file_bytes,thread_alloc_bytes,ticks,frequency");
            foreach (var file in files)
            {
                var buffer = File.ReadAllBytes(file);
                string name = Path.GetFileNameWithoutExtension(file);
                long initial = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                Type type = typeof(Excel).Assembly.GetType("Config." + name, true);
                var text = Encoding.UTF8.GetString(buffer);
                var table = (IConfigData)JsonConvert.DeserializeObject(text, type);
                var field = fields[table.GetName()];
                if (!loaded.Add(field.Name))
                    throw new InvalidDataException(file);

                field.SetValue(null, table.GetData());
                long ticks = Stopwatch.GetTimestamp() - start;
                long allocated = GC.GetAllocatedBytesForCurrentThread() - initial;
                writer.WriteLine(string.Join(",", field.Name, buffer.Length, allocated, ticks, Stopwatch.Frequency));
            }
        }

        if (fields.Count != loaded.Count)
            throw new InvalidDataException("Incomplete configuration");
    }

    /// <summary>Walks each static root once. Shared objects belong to the first field in ordinal order.</summary>
    private static void Snapshot(string output)
    {
        var fields = typeof(Excel).GetFields().Where(f => f.IsStatic && f.IsInitOnly);
        using (var writer = File.CreateText(Path.Combine(output, "roots.csv")))
        {
            writer.WriteLine("field,rows,new_reachable_objects,new_reachable_bytes");
            foreach (var field in fields.OrderBy(f => f.Name, StringComparer.Ordinal))
            {
                var data = (IDictionary)field.GetValue(null);
                int start = seen.Count;
                long previous = bytes;
                Visit(data);
                writer.WriteLine(string.Join(",", field.Name, data.Count, seen.Count - start, bytes - previous));
            }
        }

        using (var writer = File.CreateText(Path.Combine(output, "types.csv")))
        {
            writer.WriteLine("type,objects,shallow_bytes");
            foreach (var pair in totals.OrderByDescending(p => p.Value.bytes))
                writer.WriteLine("\"" + pair.Key + "\"," + pair.Value.count + "," + pair.Value.bytes);
        }

        Console.WriteLine("Objects={0}, bytes={1}", seen.Count, bytes);
    }

    /// <summary>Measures repeated batches of warmed calls.</summary>
    private static void Batch(TextWriter writer, string name, Action action)
    {
        const int count = 2000;
        for (int i = 0; i < count; i++)
            action();

        for (int batch = 0; batch < 50; batch++)
        {
            long initial = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++)
                action();

            long ticks = Stopwatch.GetTimestamp() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - initial;
            writer.WriteLine(string.Join(",", name, batch, count, ticks, Stopwatch.Frequency, allocated));
        }
    }

    /// <summary>Runs non-Unity framework methods with local test fixtures.</summary>
    private static void Measure(string output)
    {
        var entities = XEntityManager.GetSingleton();
        var item = new XEntity();
        entities.GetEntitys().Add(nameof(XEntity), item);
        for (int i = 0; i < 9; i++)
            entities.frameEntitys.Add(new XEntity());

        var plugin = new Plugin();
        var plugins = XPluginManager.GetSingleton();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var registry = (IDictionary)typeof(XPluginManager).GetField("plugins", flags).GetValue(plugins);
        registry.Add("Plugin", plugin);
        var listener = new Listener();
        plugin.Add(listener);
        var pulse = new Pulse();
        using (var counts = File.CreateText(Path.Combine(output, "listeners.csv")))
        {
            counts.WriteLine("cycle,active_types_after_detive,registration_ids_after_detive,calls");
            for (int cycle = 1; cycle <= 30; cycle++)
            {
                listener.Active();
                XPluginUtility.FireEvent(pulse);
                listener.Detive();
                XPluginUtility.FireEvent(pulse);
                var active = (IDictionary)typeof(XEventModule).GetField("listeners", flags).GetValue(listener);
                var ids = (IDictionary)typeof(XEventModule).GetField("registerListeners", flags).GetValue(listener);
                counts.WriteLine(string.Join(",", cycle, active.Count, ids.Count, listener.calls));
            }
        }

        listener.Active();
        using (var writer = File.CreateText(Path.Combine(output, "calls.csv")))
        {
            writer.WriteLine("operation,batch,calls,ticks,frequency,thread_alloc_bytes");
            Batch(writer, "control", () => sink = item);
            Batch(writer, "TypeName", () => sink = typeof(XEntity).Name);
            Batch(writer, "InstanceName", () => sink = pulse.GetType().Name);
            Enum state = DayOfWeek.Monday;
            Batch(writer, "EnumEquals", () => matched = state.Equals(DayOfWeek.Monday));
            Batch(writer, "QueryEntity", () => sink = entities.QueryEntity<XEntity>());
            Batch(writer, "TryGetEntity", () => entities.TryGetEntity(nameof(XEntity), out var result));
            Batch(writer, "Update9EmptyEntities", () => entities.Update(0.016f));
            Batch(writer, "UpdateEmptyPlugin", () => plugins.Update(0.016f));
            Batch(writer, "HasEvent", () => listener.HasEvent(pulse));
            Batch(writer, "Trigger", () => listener.Trigger(pulse));
            Batch(writer, "Fire1", () => XPluginUtility.FireEvent(pulse));
            for (int i = 1; i < 24; i++)
                plugin.Add(new Listener());

            Batch(writer, "Fire24", () => XPluginUtility.FireEvent(pulse));
            Batch(writer, "PostDispatch24", () =>
            {
                XPluginUtility.PostEvent(pulse);
                XPluginUtility.DispatchEvents();
            });

            Batch(writer, "PostDispatchNew24", () =>
            {
                XPluginUtility.PostEvent(new Pulse());
                XPluginUtility.DispatchEvents();
            });
        }

        GC.KeepAlive(sink);
        GC.KeepAlive(matched);
    }

    /// <summary>Runs the diagnostics on isolated local data.</summary>
    public static void Main(string[] args)
    {
        if (IntPtr.Size != 8 || Size(new byte[100]) - Size(new byte[0]) != 100)
            throw new InvalidOperationException("Check Mono runtime size support.");

        Measure(args[1]);
        Load(args[0], args[1]);
        Snapshot(args[1]);
    }
}
