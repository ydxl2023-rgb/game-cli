using System.Runtime.InteropServices;

namespace SnapSurvey;

/// <summary>Traverses only typed heap references from captured GC handles and static fields.</summary>
internal sealed class Heap
{
    private readonly record struct RefField(int Offset, string Name);
    private readonly record struct Edge(int From, string Field, int To, bool Static);

    private sealed class ObjectInfo(int type, int size, int section, int offset, int count)
    {
        internal readonly int Type = type;
        internal readonly int Size = size;
        internal readonly int Section = section;
        internal readonly int Offset = offset;
        internal readonly int Count = count;
        internal int Start;
        internal int End;
    }

    private readonly int pointer;
    private readonly int header;
    private readonly int arrayHeader;
    private readonly int boundsOffset;
    private readonly int lengthOffset;
    private readonly ulong[] starts;
    private readonly byte[][] sections;
    private readonly int[] flags;
    private readonly int[] bases;
    private readonly int[] sizes;
    private readonly byte[][] fields;
    private readonly int[] offsets;
    private readonly int[] typeIds;
    private readonly string[] fieldNames;
    private readonly byte[] isStatic;
    private readonly string[] names;
    private readonly string[] assemblies;
    private readonly Dictionary<ulong,int> types = [];
    private readonly Dictionary<ulong,int> resolvedVTables = [];
    private readonly Dictionary<ulong,int> byAddress = [];
    private readonly Dictionary<int, RefField[]> instanceLayout = [];
    private readonly List<ObjectInfo> objects = [];
    private readonly List<int> references = [];
    private readonly Dictionary<Edge, long> edges = [];
    private readonly List<(int owner, string field, int target)> roots = [];
    private readonly List<int> handles = [];
    private readonly Dictionary<string,long> counts = [];

    public Heap(Snapshot file)
    {
        var vm = file.Fixed<int>(4);
        if (vm.Length != 6 || vm[0] is not (4 or 8) || vm[1] < vm[0] || vm[2] < vm[1])
            throw new InvalidDataException("Expected valid managed VM metadata.");

        pointer = vm[0];
        header = vm[1];
        arrayHeader = vm[2];
        boundsOffset = vm[3];
        lengthOffset = vm[4];
        starts = file.Fixed<ulong>(18);
        sections = file.Rows(19);
        if (starts.Length != sections.Length || sections.Length == 0)
            throw new InvalidDataException("Managed heap data missing.");

        counts["pointer_bytes"] = pointer;
        counts["object_header"] = header;
        counts["array_header"] = arrayHeader;
        counts["sections"] = sections.Length;
        const ulong bit = 1UL << 63;
        for (int i = 0; i < starts.Length; i++)
        {
            Add((starts[i] & bit) == 0 ? "gc_section_bytes" : "vm_section_bytes", sections[i].Length);
            starts[i] &= ~bit;
        }

        Array.Sort(starts, sections);
        flags = file.Fixed<int>(22);
        names = file.Names(23);
        assemblies = file.Names(24);
        fields = file.Rows(25);
        bases = file.Fixed<int>(27);
        sizes = file.Fixed<int>(28);
        var addresses = file.Fixed<ulong>(29);
        var indexes = file.Fixed<int>(30);
        offsets = file.Fixed<int>(31);
        typeIds = file.Fixed<int>(32);
        fieldNames = file.Names(33);
        isStatic = file.Data(34);
        var staticData = file.Rows(26);
        if (new[] {flags.Length, assemblies.Length, fields.Length, bases.Length, sizes.Length, addresses.Length,
            indexes.Length, staticData.Length}.Any(n => n != names.Length) ||
            new[] {offsets.Length, typeIds.Length, isStatic.Length}.Any(n => n != fieldNames.Length))
            throw new InvalidDataException("Inconsistent metadata counts.");

        counts["type_descriptions"] = names.Length;
        counts["field_descriptions"] = fieldNames.Length;
        for (int t = 0; t < names.Length; t++)
        {
            if (indexes[t] != t)
                throw new InvalidDataException("Unexpected type index.");

            if (addresses[t] != 0 && !types.TryAdd(addresses[t], t))
                Add("duplicate_type_addresses");

            if (sizes[t] < 0 && bases[t] < 0)
                sizes[t] += header;
        }

        for (int t = 0; t < names.Length; t++)
        {
            if (staticData[t].Length == 0)
                continue;

            foreach (var field in Layout(t, true))
            {
                if (field.Offset < 0 || field.Offset > staticData[t].Length - pointer)
                {
                    Add("invalid_static_offset");
                    continue;
                }

                int id = Resolve(Read(staticData[t], field.Offset));
                if (id < 0)
                    continue;

                roots.Add((t, field.Name, id));
                Record(t, field.Name, id, true);
            }
        }

        var targets = file.Fixed<ulong>(15);
        counts["gc_handles_total"] = targets.Length;
        foreach (ulong target in targets)
        {
            int id = Resolve(target);
            if (id >= 0)
            {
                handles.Add(id);
                Record(-1, "target", id, true);
            }
        }

        for (int i = 0; i < objects.Count; i++)
            Crawl(objects[i]);

        counts["gc_handles_resolved"] = handles.Count;
        counts["static_references"] = roots.Count;
        counts["managed_objects"] = objects.Count;
        counts["managed_shallow_bytes"] = objects.Sum(o => (long)o.Size);
        counts["instance_reference_edges"] = references.Count;
        counts["adjacent_overlaps"] = 0;
        ulong lastEnd = 0;
        foreach ((ulong address, int id) in byAddress.OrderBy(pair => pair.Key))
        {
            if (address < lastEnd)
                Add("adjacent_overlaps");

            lastEnd = address + (ulong)objects[id].Size;
        }
    }

    private void Add(string key, long n = 1) => counts[key] = counts.GetValueOrDefault(key) + n;
    private bool IsValue(int t) => (flags[t] & 1) != 0;
    private bool IsArray(int t) => (flags[t] & 2) != 0;
    private ulong Read(byte[] data, int offset) => pointer == 8
        ? BitConverter.ToUInt64(data, offset) : BitConverter.ToUInt32(data, offset);

    private RefField[] Layout(int t, bool statics = false, int depth = 0)
    {
        if (depth > 96)
            throw new InvalidDataException("Cyclic field layout.");

        if (!statics && instanceLayout.TryGetValue(t, out var cached))
            return cached;

        var result = new List<RefField>();
        if (!statics && !IsValue(t) && !IsArray(t) && bases[t] >= 0 && bases[t] != t)
            result.AddRange(Layout(bases[t], false, depth + 1));

        foreach (int f in MemoryMarshal.Cast<byte, int>(fields[t]))
        {
            if ((isStatic[f] != 0) != statics || offsets[f] < 0)
                continue;

            int nested = typeIds[f];
            int offset = offsets[f] - (statics ? 0 : header);
            if (nested < 0 || nested >= names.Length || offset < 0)
            {
                Add("skipped_layout_fields");
                continue;
            }

            if (!IsValue(nested))
                result.Add(new RefField(offset, fieldNames[f]));
            else if (nested != t || statics)
            {
                foreach (var inner in Layout(nested, false, depth + 1))
                    result.Add(new RefField(offset + inner.Offset, fieldNames[f] + "." + inner.Name));
            }
        }

        var data = result.DistinctBy(f => f.Offset).ToArray();
        if (!statics)
            instanceLayout.Add(t, data);

        return data;
    }

    private bool Find(ulong address, int length, out int section, out int offset)
    {
        section = Array.BinarySearch(starts, address);
        if (section < 0)
            section = ~section - 1;

        offset = -1;
        if (section < 0 || address - starts[section] > int.MaxValue)
            return false;

        offset = (int)(address - starts[section]);

        return offset <= sections[section].Length - length;
    }

    private int Resolve(ulong address)
    {
        if (address == 0)
            return -1;

        if (byAddress.TryGetValue(address, out var id))
            return id;

        if (!Find(address, header, out int section, out int offset))
        {
            Add("outside_sections");
            return -1;
        }

        var data = sections[section];
        ulong vtable = Read(data, offset);
        if (!types.TryGetValue(vtable, out int t) && !resolvedVTables.TryGetValue(vtable, out t))
        {
            if (!Find(vtable, pointer, out int vm, out int slot) ||
                !types.TryGetValue(Read(sections[vm], slot), out t))
            {
                Add("unknown_type_headers");
                return -1;
            }

            resolvedVTables.Add(vtable, t);
        }

        long size = sizes[t] + (IsValue(t) ? header : 0);
        int count = 0;
        if (IsArray(t))
        {
            if (offset > data.Length - arrayHeader || bases[t] < 0)
            {
                Add("invalid_array_header");
                return -1;
            }

            count = BitConverter.ToInt32(data, offset + lengthOffset);
            ulong bounds = Read(data, offset + boundsOffset);
            if (bounds != 0)
            {
                int rank = (int)((uint)flags[t] >> 16);
                if (rank == 0 || !Find(bounds, rank * 8, out int region, out int origin))
                {
                    Add("invalid_array_bounds");
                    return -1;
                }

                long product = 1;
                for (int r = 0; r < rank; r++)
                {
                    int extent = BitConverter.ToInt32(sections[region], origin + 8 * r);
                    if (extent < 0 || product * extent > int.MaxValue)
                    {
                        Add("invalid_array_dimension");
                        return -1;
                    }

                    product *= extent;
                }

                count = (int)product;
            }

            int stride = IsValue(bases[t]) ? sizes[bases[t]] : pointer;
            if (count < 0 || stride <= 0)
            {
                Add("invalid_array_element");
                return -1;
            }

            size = arrayHeader + (long)count * stride;
        }
        else if (names[t] == "System.String")
        {
            if (offset > data.Length - header - 4)
                return -1;

            int length = BitConverter.ToInt32(data, offset + header);
            size = length < 0 ? -1 : header + 6L + length * 2L;
        }

        if (size < header || size > data.Length - offset)
        {
            Add("invalid_object_size");
            return -1;
        }

        id = objects.Count;
        objects.Add(new ObjectInfo(t, (int)size, section, offset, count));
        byAddress.Add(address, id);

        return id;
    }

    private void Record(int from, string field, int target, bool root = false)
    {
        var key = new Edge(from, field, objects[target].Type, root);
        edges[key] = edges.GetValueOrDefault(key) + 1;
        if (!root)
            references.Add(target);
    }

    private void Crawl(ObjectInfo item)
    {
        int type = item.Type;
        var data = sections[item.Section];
        item.Start = references.Count;
        if (IsArray(type))
        {
            int element = bases[type];
            int at = item.Offset + arrayHeader;
            if (!IsValue(element))
            {
                for (int i = 0; i < item.Count; i++)
                {
                    int id = Resolve(Read(data, at + i * pointer));
                    if (id >= 0)
                        Record(type, "[]", id);
                }
            }
            else
            {
                var layout = Layout(element);
                foreach (var field in layout)
                {
                    if (field.Offset > sizes[element] - pointer)
                    {
                        Add("invalid_element_offset");
                        continue;
                    }

                    for (int i = 0; i < item.Count; i++)
                    {
                        int id = Resolve(Read(data, at + i * sizes[element] + field.Offset));
                        if (id >= 0)
                            Record(type, field.Name, id);
                    }
                }
            }
        }
        else if (names[type] != "System.String")
        {
            foreach (var field in Layout(type))
            {
                if (field.Offset > item.Size - header - pointer)
                {
                    Add("invalid_instance_offset");
                    continue;
                }

                int id = Resolve(Read(data, item.Offset + header + field.Offset));
                if (id >= 0)
                    Record(type, field.Name, id);
            }
        }

        item.End = references.Count;
    }

    private string Kind(int t)
    {
        string name = names[t];
        string assembly = assemblies[t];
        if (name.StartsWith("Config."))
            return "Config";

        if (assembly.Contains("Editor") || name.StartsWith("UnityEditor."))
            return "Editor";

        if (name.StartsWith("Oathx.") || assembly.StartsWith("Oathx"))
            return "Oathx";

        if (name.StartsWith("Spine.") || assembly.Contains("spine", StringComparison.OrdinalIgnoreCase))
            return "Spine";

        if (name.StartsWith("UnityEngine.") || assembly.StartsWith("Unity."))
            return "UnityRuntime";

        if (assembly.StartsWith("Assembly-CSharp"))
        {
            if (name.StartsWith("Audit") || name.StartsWith("PerfProbe") || name.StartsWith("FrameRun"))
                return "Probe";

            if (name.StartsWith("UI") || name.StartsWith("VM"))
                return "GameUI";

            if (name.Contains("Battle") || name.Contains("Fight"))
                return "GameBattle";

            if (name.Contains("MiniwowStore") || name.Contains("Save"))
                return "GameStorage";

            return "GameOther";
        }

        return "Unclassified";
    }

    private (int count, long size) Reach(IEnumerable<int> seeds,
        int[]? masks = null, int bit = 0, TextWriter? top = null, string label = "")
    {
        var seen = new bool[objects.Count];
        var closure = top == null ? null : new Dictionary<int,(long bytes, int n)>();
        var queue = new Queue<int>();
        long size = 0;
        int count = 0;
        foreach (int id in seeds)
        {
            if (seen[id])
                continue;

            seen[id] = true;
            queue.Enqueue(id);
        }

        while (queue.TryDequeue(out int id))
        {
            var item = objects[id];
            count++;
            size += item.Size;
            if (masks != null)
                masks[id] |= bit;

            if (closure != null)
            {
                var previous = closure.GetValueOrDefault(item.Type);
                closure[item.Type] = (previous.bytes + item.Size, previous.n + 1);
            }
            for (int r = item.Start; r < item.End; r++)
            {
                int target = references[r];
                if (seen[target])
                    continue;

                seen[target] = true;
                queue.Enqueue(target);
            }
        }

        if (closure != null && top != null)
        {
            foreach (var entry in closure.OrderByDescending(x => x.Value.bytes).Take(30))
                top.WriteLine(Program.Csv(label, assemblies[entry.Key], names[entry.Key], entry.Value.n,
                    entry.Value.bytes));
        }

        return (count, size);
    }

    public Dictionary<string, long> Export(string destination)
    {
        using (var output = File.CreateText(Path.Combine(destination, "managed_types.csv")))
        {
            output.WriteLine("assembly,type,category,objects,shallow_bytes");
            var stats = objects.GroupBy(o => o.Type).Select(g =>
                (t: g.Key, n: g.Count(), b: g.Sum(o => (long)o.Size)));
            foreach (var row in stats.OrderByDescending(x => x.b))
                output.WriteLine(Program.Csv(assemblies[row.t], names[row.t], Kind(row.t), row.n, row.b));
        }

        using (var output = File.CreateText(Path.Combine(destination, "categories.csv")))
        {
            output.WriteLine("declared_type_category,objects,shallow_bytes");
            var kinds = Enumerable.Range(0, names.Length).Select(Kind).ToArray();
            foreach (var group in objects.GroupBy(o => kinds[o.Type]))
                output.WriteLine(Program.Csv(group.Key, group.Count(), group.Sum(o => (long)o.Size)));
        }

        using (var output = File.CreateText(Path.Combine(destination, "reference_edges.csv")))
        {
            output.WriteLine("source_assembly,source_type,field,target_assembly,target_type,root,non_null_references");
            foreach ((var key, long n) in edges.OrderByDescending(p => p.Value))
            {
                string source = key.From < 0 ? "GCHandle" : names[key.From];
                string assembly = key.From < 0 ? "" : assemblies[key.From];
                output.WriteLine(Program.Csv(assembly, source, key.Field, assemblies[key.To], names[key.To],
                    key.Static, n));
            }
        }

        using (var output = File.CreateText(Path.Combine(destination, "reachability.csv")))
        {
            output.WriteLine("source,starting_references,reachable_objects,reachable_shallow_bytes");
            using var top = File.CreateText(Path.Combine(destination, "reachable_top.csv"));
            top.WriteLine("source,assembly,type,objects,shallow_bytes");
            var masks = new int[objects.Count];
            var groups = new List<string>();
            void Write(string label, IEnumerable<int> seeds, bool group = true)
            {
                var ids = seeds.ToArray();
                var result = group ? Reach(ids, masks, 1 << groups.Count, top, label) : Reach(ids);
                if (group)
                    groups.Add(label);

                output.WriteLine(Program.Csv(label, ids.Length, result.count, result.size));
            }

            Write("GCHandles", handles, false);
            Write("Static fields", roots.Select(r => r.target), false);
            Write("MiniwowStore (static)", roots.Where(r => names[r.owner] == "MiniwowStore").Select(r => r.target));
            Write("XRes (static)", roots.Where(r => names[r.owner] == "Oathx.Bundle.Assets.XRes").Select(r => r.target));
            Write("Editor (static)", roots.Where(r => Kind(r.owner) == "Editor").Select(r => r.target));
            Write("Newtonsoft (static)", roots.Where(r => assemblies[r.owner].Contains("Newtonsoft")).Select(r => r.target));
            var config = roots.Where(r => names[r.owner] == "Config.Excel").ToList();
            Write("Config.Excel", config.Select(r => r.target));
            foreach (var group in config.GroupBy(r => r.field))
                Write("Config.Excel." + group.Key, group.Select(r => r.target), false);

            foreach (string name in new[] { "Oathx.Entity.XEntityManager", "Oathx.Core.XPluginManager", "GamePlugin",
                "HomeEntity", "HomeVillageEntity", "HomeVillageSave", "TaskCollectionEntity", "Oathx.Sql.SqlDatabase",
                "Oathx.Widget.UIDefaultCacher", "Spine.SkeletonData", "AuditProbe",
                "FightReport", "Oathx.Widget.UISystem", "HomeRuntime", "FightRuntime", "RuntimeManager" })
            {
                var seeds = Enumerable.Range(0, objects.Count).Where(id => names[objects[id].Type] == name);
                Write(name, seeds);
            }

            using var shared = File.CreateText(Path.Combine(destination, "root_sets.csv"));
            shared.WriteLine("reachable_from_selected_sources,objects,shallow_bytes");
            var sets = Enumerable.Range(0, objects.Count).GroupBy(id => masks[id])
                .Select(g => (mask: g.Key, count: g.Count(), bytes: g.Sum(id => (long)objects[id].Size)));
            foreach (var set in sets.OrderByDescending(x => x.bytes))
            {
                string label = set.mask == 0 ? "Other sources" :
                    string.Join(" + ", groups.Where((name, i) => (set.mask & (1 << i)) != 0));
                shared.WriteLine(Program.Csv(label, set.count, set.bytes));
            }
        }

        return counts;
    }
}
