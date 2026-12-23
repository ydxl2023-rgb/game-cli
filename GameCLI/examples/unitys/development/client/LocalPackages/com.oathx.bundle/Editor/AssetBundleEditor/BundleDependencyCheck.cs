using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Oathx.Bundle.Editor
{
    /// <summary>Audits direct manifest edges before publishing any bundle outputs.</summary>
    public static class BundleDependencyCheck
    {
        /// <summary>Write one row per bundle. Return the first cycle path, or null on success.</summary>
        public static string WriteReport(string[] names, Func<string, string[]> dependencies,
            Func<string, long> fileBytes, string report)
        {
            var graph = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var sizes = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                graph.Add(name, new SortedSet<string>(dependencies(name), StringComparer.Ordinal));
                sizes.Add(name, fileBytes(name));
            }

            string first = null;
            using (var writer = new StreamWriter(report, false, new UTF8Encoding(false)))
            {
                writer.WriteLine("bundle,fileBytes,closureBytes,direct,indirect,cycle");
                foreach (var pair in graph)
                {
                    var root = pair.Key;
                    var parents = new Dictionary<string, string>(StringComparer.Ordinal) { [root] = null };
                    var queue = new Queue<string>();
                    queue.Enqueue(root);
                    long total = sizes[root];
                    string cycle = null;

                    while (queue.Count != 0)
                    {
                        var node = queue.Dequeue();
                        foreach (var next in graph[node])
                        {
                            if (!graph.ContainsKey(next))
                                throw new InvalidDataException("Unknown bundle dependency " + node + " -> " + next);
                            if (next == root && cycle == null)
                            {
                                var path = new List<string> { root };
                                for (var step = node; step != null; step = parents[step])
                                    path.Add(step);
                                path.Reverse();
                                cycle = string.Join(" -> ", path);
                                first = first ?? cycle;
                            }
                            if (parents.ContainsKey(next))
                                continue;

                            parents.Add(next, node);
                            total = checked(total + sizes[next]);
                            queue.Enqueue(next);
                        }
                    }

                    var indirect = new SortedSet<string>(parents.Keys, StringComparer.Ordinal);
                    indirect.Remove(root);
                    indirect.ExceptWith(pair.Value);
                    writer.WriteLine(string.Join(",", Quote(root), sizes[root].ToString(), total.ToString(),
                        Quote(string.Join(" | ", pair.Value)), Quote(string.Join(" | ", indirect)), Quote(cycle)));
                }
            }
            return first;
        }

        /// <summary>Escape names and paths for a CSV field.</summary>
        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
