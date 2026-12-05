using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.Serialization.Json;
using System.Text;
using Oathx.Battle.Maths;

namespace Oathx.Behavior
{
    /// <summary>Single authoring, validation and instance construction entry point.</summary>
    public sealed class BehaviorService
    {
        /// <summary>Explicit business leaf capabilities, copied at registration.</summary>
        private readonly SortedDictionary<string, BehaviorLeafDescriptor> leaves =
            new SortedDictionary<string, BehaviorLeafDescriptor>(StringComparer.Ordinal);

        /// <summary>Get built-in node kinds in stable order.</summary>
        /// <returns>A detached built-in catalog.</returns>
        public BehaviorNodeKind[] GetNodeCatalog()
        {
            return (BehaviorNodeKind[])Enum.GetValues(typeof(BehaviorNodeKind));
        }

        /// <summary>Register a business capability; duplicate identifiers are rejected.</summary>
        /// <param name="descriptor">Schema copied on registration.</param>
        public void RegisterLeaf(BehaviorLeafDescriptor descriptor)
        {
            if (string.IsNullOrWhiteSpace(descriptor.type)
                || (descriptor.kind != BehaviorNodeKind.Action && descriptor.kind != BehaviorNodeKind.Condition)
                || (descriptor.domain.HasValue && !Enum.IsDefined(typeof(BehaviorDomain), descriptor.domain.Value)))
                throw new ArgumentException("Invalid leaf identifier, kind or domain.");

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parameter in descriptor.parameters)
            {
                if (string.IsNullOrWhiteSpace(parameter.name) || !names.Add(parameter.name)
                    || !Enum.IsDefined(typeof(BehaviorValueKind), parameter.kind))
                    throw new ArgumentException("Invalid or duplicate leaf parameter.");
            }

            leaves.Add(descriptor.type, CopyDescriptor(descriptor));
        }

        /// <summary>Get registered schemas without exposing registry state.</summary>
        /// <returns>Detached business leaf schemas.</returns>
        public IReadOnlyList<BehaviorLeafDescriptor> GetLeafCatalog()
        {
            var result = new List<BehaviorLeafDescriptor>();
            foreach (var descriptor in leaves.Values)
                result.Add(CopyDescriptor(descriptor));

            return result.AsReadOnly();
        }

        /// <summary>Serialize a definition, including editor layout, for interchange.</summary>
        /// <param name="definition">Definition or draft to serialize.</param>
        /// <returns>UTF-8 JSON text. Validate before publishing or executing.</returns>
        public string Export(BehaviorDefinition definition)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                {
                    new DataContractJsonSerializer(typeof(BehaviorDefinition)).WriteObject(writer, definition);
                    writer.Flush();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Import and validate a bounded tree document.</summary>
        /// <param name="json">UTF-8 JSON text.</param>
        /// <param name="definition">Parsed definition, possibly invalid for diagnostic editing.</param>
        /// <param name="diagnostics">All validation errors, or one parse error.</param>
        /// <returns>Whether the definition is executable with this catalog.</returns>
        public bool TryImport(string json, out BehaviorDefinition definition, out List<BehaviorDiagnostic> diagnostics)
        {
            definition = null;
            try
            {
                if (json == null || json.Length > 4194304)
                    throw new FormatException("Document is missing or exceeds four million characters.");
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    definition = (BehaviorDefinition)new DataContractJsonSerializer(typeof(BehaviorDefinition))
                        .ReadObject(stream);
                diagnostics = Validate(definition);
            }
            catch (Exception error)
            {
                diagnostics = new List<BehaviorDiagnostic> { Error("json", "", "", error.Message) };
            }

            return diagnostics.Count == 0;
        }

        /// <summary>Validate topology, values, capability domains and parameter contracts.</summary>
        /// <param name="definition">Untrusted authoring data.</param>
        /// <returns>Deterministically ordered, node-addressable diagnostics.</returns>
        public List<BehaviorDiagnostic> Validate(BehaviorDefinition definition)
        {
            var errors = new List<BehaviorDiagnostic>();
            if (definition == null || definition.nodes == null || definition.blackboard == null)
            {
                errors.Add(Error("document", "", "", "Definition, nodes and blackboard are required."));

                return errors;
            }
            if (definition.schemaVersion != 1 || !Enum.IsDefined(typeof(BehaviorDomain), definition.domain))
                errors.Add(Error("version", "", "schemaVersion", "Unsupported version or domain."));
            if (string.IsNullOrWhiteSpace(definition.treeId))
                errors.Add(Error("identity", "", "treeId", "A stable tree identifier is required."));
            if (definition.nodes.Count == 0 || definition.nodes.Count > 1024)
            {
                errors.Add(Error("size", "", "nodes", "Expected 1..1024 nodes."));

                return errors;
            }

            var keys = new Dictionary<string, BehaviorValueKind>(StringComparer.Ordinal);
            foreach (var variable in definition.blackboard)
            {
                try
                {
                    if (variable == null || string.IsNullOrWhiteSpace(variable.key))
                        throw new FormatException("Blackboard keys must be nonempty.");
                    CheckValue(variable.initial);
                    keys.Add(variable.key, variable.initial.kind);
                }
                catch (Exception error)
                {
                    errors.Add(Error("blackboard", "", "blackboard." + variable?.key, error.Message));
                }
            }

            var map = new Dictionary<string, BehaviorNodeDefinition>(StringComparer.Ordinal);
            foreach (var node in definition.nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id))
                {
                    errors.Add(Error("identity", "", "nodes", "A node identifier is missing."));
                    continue;
                }
                if (map.ContainsKey(node.id))
                {
                    errors.Add(Error("duplicate", node.id, "id", "Duplicate node identifier."));
                    continue;
                }
                map.Add(node.id, node);
                ValidateNode(node, definition.domain, keys, errors);
            }

            var parents = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in map.Values)
            {
                if (node.children == null)
                    continue;
                foreach (var child in node.children)
                {
                    if (child == null || !map.ContainsKey(child))
                        errors.Add(Error("reference", node.id, "children", "Missing child: " + child));
                    else if (!parents.Add(child))
                        errors.Add(Error("parent", child, "children", "Nodes must have exactly one parent."));
                }
                ValidateReactive(node, map, errors);
            }
            if (definition.rootId == null || !map.ContainsKey(definition.rootId))
                errors.Add(Error("root", "", "rootId", "Root node does not exist."));
            else
            {
                if (parents.Contains(definition.rootId))
                    errors.Add(Error("root", definition.rootId, "rootId", "Root cannot have a parent."));
                var seen = new HashSet<string>(StringComparer.Ordinal);
                Visit(definition.rootId, map, seen, new HashSet<string>(), 0, errors);
                foreach (var node in map.Values)
                {
                    if (!seen.Contains(node.id))
                        errors.Add(Error("unreachable", node.id, "id", "Node is unreachable from the root."));
                }
            }

            return errors;
        }

        /// <summary>Compile a validated copy into an independent execution instance.</summary>
        /// <param name="definition">Source definition copied before binding.</param>
        /// <param name="binding">Per-subject factory; null is allowed for trees without business leaves.</param>
        /// <param name="tree">New instance on success.</param>
        /// <param name="diagnostics">Validation or binding errors.</param>
        /// <returns>Whether an instance was constructed.</returns>
        public bool TryCreate(BehaviorDefinition definition, IBehaviorBinding binding,
            out IBehaviorTree tree, out List<BehaviorDiagnostic> diagnostics)
        {
            tree = null;
            diagnostics = Validate(definition);
            if (diagnostics.Count != 0)
                return false;
            try
            {
                if (!TryImport(Export(definition), out var copy, out diagnostics))
                    return false;
                tree = new BehaviorTree(copy, binding);
            }
            catch (Exception error)
            {
                diagnostics.Add(Error("binding", "", "", error.Message));
            }

            return diagnostics.Count == 0;
        }

        /// <summary>Parse decimal fixed-point text without floating point, truncating toward zero.</summary>
        /// <param name="text">Signed decimal text, at most 128 characters; exponents are not accepted.</param>
        /// <returns>Q32.32 value, or an exception for malformed or out-of-range input.</returns>
        public static f64 ParseFixed(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 128)
                throw new FormatException("Expected bounded fixed-point decimal text.");
            int offset = text[0] == '-' || text[0] == '+' ? 1 : 0;
            bool negative = text[0] == '-';
            bool point = false;
            int decimals = 0;
            int digits = 0;
            BigInteger value = BigInteger.Zero;
            for (int index = offset; index < text.Length; index++)
            {
                char symbol = text[index];
                if (symbol == '.' && !point)
                {
                    point = true;
                    continue;
                }
                if (symbol < '0' || symbol > '9')
                    throw new FormatException("Expected decimal digits with at most one point.");
                value = value * 10 + symbol - '0';
                digits++;
                if (point)
                    decimals++;
            }
            if (digits == 0)
                throw new FormatException("Expected decimal digits.");
            BigInteger raw = value * (BigInteger.One << 32) / BigInteger.Pow(10, decimals);
            if (negative)
                raw = -raw;

            return f64.FromRaw(checked((long)raw));
        }

        /// <summary>Format all 64 raw bits exactly as a terminating decimal string.</summary>
        /// <param name="value">Fixed-point value.</param>
        /// <returns>Culture-independent text whose parsed raw value is identical.</returns>
        public static string FormatFixed(f64 value)
        {
            BigInteger magnitude = BigInteger.Abs(new BigInteger(value.Raw));
            BigInteger whole = magnitude >> 32;
            BigInteger fraction = magnitude & ((BigInteger.One << 32) - 1);
            string text = whole.ToString(CultureInfo.InvariantCulture);
            if (fraction != 0)
            {
                string tail = (fraction * BigInteger.Pow(5, 32)).ToString(CultureInfo.InvariantCulture);
                text += "." + tail.PadLeft(32, '0').TrimEnd('0');
            }

            return value.Raw < 0 ? "-" + text : text;
        }

        /// <summary>Copy one typed value.</summary>
        /// <param name="value">Source value.</param>
        /// <returns>Detached value.</returns>
        internal static BehaviorValue Copy(BehaviorValue value)
        {
            return new BehaviorValue { kind = value.kind, value = value.value, y = value.y, z = value.z };
        }

        /// <summary>Validate primitive text and range.</summary>
        /// <param name="value">Typed value.</param>
        internal static void CheckValue(BehaviorValue value)
        {
            if (value == null)
                throw new FormatException("Value is required.");
            switch (value.kind)
            {
                case BehaviorValueKind.Boolean:
                    bool.Parse(value.value);
                    break;
                case BehaviorValueKind.Integer:
                    int.Parse(value.value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                    break;
                case BehaviorValueKind.Fixed:
                    ParseFixed(value.value);
                    break;
                case BehaviorValueKind.Vector:
                    ParseFixed(value.value);
                    ParseFixed(value.y);
                    ParseFixed(value.z);
                    break;
                default:
                    throw new FormatException("Invalid value kind.");
            }
        }

        /// <summary>Check local structural and parameter constraints.</summary>
        /// <param name="node">Node under validation.</param>
        /// <param name="domain">Tree domain.</param>
        /// <param name="keys">Declared blackboard types.</param>
        /// <param name="errors">Collected errors.</param>
        private void ValidateNode(BehaviorNodeDefinition node, BehaviorDomain domain,
            Dictionary<string, BehaviorValueKind> keys, List<BehaviorDiagnostic> errors)
        {
            if (!Enum.IsDefined(typeof(BehaviorNodeKind), node.kind)
                || node.children == null || node.parameters == null)
            {
                errors.Add(Error("node", node.id, "kind", "Unknown kind or missing children/parameters."));

                return;
            }
            if (node.kind == BehaviorNodeKind.ExpressionCondition || node.kind == BehaviorNodeKind.ExpressionAction)
            {
                if (string.IsNullOrWhiteSpace(node.expression))
                    errors.Add(Error("expression", node.id, "expression", "Expression source is required."));
                if (!string.IsNullOrEmpty(node.resultKey) && (!keys.ContainsKey(node.resultKey)
                    || node.kind == BehaviorNodeKind.ExpressionCondition))
                    errors.Add(Error("result", node.id, "resultKey", "Result requires an action and declared key."));
            }
            int count = node.children.Count;
            bool composite = node.kind <= BehaviorNodeKind.ReactiveSelector;
            if ((composite && count == 0) || (node.kind == BehaviorNodeKind.Inverter && count != 1)
                || (!composite && node.kind != BehaviorNodeKind.Inverter && count != 0))
                errors.Add(Error("arity", node.id, "children", "Invalid number of children."));

            var expected = new Dictionary<string, BehaviorParameterDescriptor>(StringComparer.Ordinal);
            if (node.kind == BehaviorNodeKind.Wait)
                expected.Add("duration", new BehaviorParameterDescriptor
                    { name = "duration", kind = BehaviorValueKind.Fixed });
            if (node.kind == BehaviorNodeKind.Action || node.kind == BehaviorNodeKind.Condition)
            {
                if (string.IsNullOrEmpty(node.type) || !leaves.TryGetValue(node.type, out var descriptor))
                    errors.Add(Error("capability", node.id, "type", "Unregistered business node: " + node.type));
                else
                {
                    if (descriptor.kind != node.kind || (descriptor.domain.HasValue && descriptor.domain != domain))
                        errors.Add(Error("domain", node.id, "type", "Leaf kind or domain does not match."));
                    foreach (var parameter in descriptor.parameters)
                        expected.Add(parameter.name, parameter);
                }
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parameter in node.parameters)
            {
                string path = "parameters." + parameter?.name;
                try
                {
                    if (parameter == null || string.IsNullOrEmpty(parameter.name) || !names.Add(parameter.name))
                        throw new FormatException("Missing or duplicate parameter name.");
                    if (!expected.TryGetValue(parameter.name, out var descriptor))
                        throw new FormatException("Undeclared parameter.");
                    bool reference = !string.IsNullOrEmpty(parameter.key);
                    if (reference == (parameter.literal != null))
                        throw new FormatException("Supply exactly one key reference or literal.");
                    BehaviorValueKind actual;
                    if (reference)
                    {
                        if (!keys.TryGetValue(parameter.key, out actual))
                            throw new FormatException("Blackboard key does not exist.");
                    }
                    else
                    {
                        CheckValue(parameter.literal);
                        actual = parameter.literal.kind;
                    }
                    if (actual != descriptor.kind)
                        throw new FormatException("Parameter type does not match its schema.");
                    if (node.kind == BehaviorNodeKind.Wait && !reference
                        && ParseFixed(parameter.literal.value) < f64.Zero)
                        throw new FormatException("Duration must be nonnegative.");
                }
                catch (Exception error)
                {
                    errors.Add(Error("parameter", node.id, path, error.Message));
                }
            }
            foreach (var descriptor in expected.Values)
            {
                if (descriptor.required && !names.Contains(descriptor.name))
                    errors.Add(Error("required", node.id, "parameters." + descriptor.name, "Parameter is required."));
            }
        }

        /// <summary>Enforce guarded reactive branches and one optional final fallback.</summary>
        /// <param name="node">Potential reactive selector.</param>
        /// <param name="map">Node lookup.</param>
        /// <param name="errors">Collected diagnostics.</param>
        private static void ValidateReactive(BehaviorNodeDefinition node,
            Dictionary<string, BehaviorNodeDefinition> map, List<BehaviorDiagnostic> errors)
        {
            if (node.kind == BehaviorNodeKind.ReactiveSelector && node.children != null)
            {
                for (int index = 0; index < node.children.Count - 1; index++)
                {
                    string child = node.children[index];
                    if (child == null || !map.TryGetValue(child, out var branch))
                        continue;
                    if (branch.kind != BehaviorNodeKind.Sequence || branch.children == null
                        || branch.children.Count < 2 || branch.children[0] == null
                        || !map.TryGetValue(branch.children[0], out var guard)
                        || (guard.kind != BehaviorNodeKind.Condition
                        && guard.kind != BehaviorNodeKind.ExpressionCondition))
                        errors.Add(Error("guard", child, "children", "Reactive branches need a Condition guard."));
                }
            }
        }

        /// <summary>Traverse bounded topology without risking infinite recursion.</summary>
        /// <param name="id">Current node.</param>
        /// <param name="map">Known nodes.</param>
        /// <param name="seen">All visited nodes.</param>
        /// <param name="active">Current recursion stack.</param>
        /// <param name="depth">Current depth.</param>
        /// <param name="errors">Collected diagnostics.</param>
        private static void Visit(string id, Dictionary<string, BehaviorNodeDefinition> map,
            HashSet<string> seen, HashSet<string> active, int depth, List<BehaviorDiagnostic> errors)
        {
            if (depth > 64 || active.Contains(id))
            {
                errors.Add(Error("cycle", id, "children", "Cycle or depth exceeds 64."));

                return;
            }
            if (seen.Add(id))
            {
                active.Add(id);
                var node = map[id];
                if (node.children != null)
                {
                    foreach (string child in node.children)
                    {
                        if (child != null && map.ContainsKey(child))
                            Visit(child, map, seen, active, depth + 1, errors);
                    }
                }
                active.Remove(id);
            }
        }

        /// <summary>Copy registered capability schemas.</summary>
        /// <param name="source">Original schema.</param>
        /// <returns>Detached schema.</returns>
        private static BehaviorLeafDescriptor CopyDescriptor(BehaviorLeafDescriptor source)
        {
            var copy = new BehaviorLeafDescriptor
            {
                type = source.type, kind = source.kind, domain = source.domain, description = source.description
            };

            foreach (var parameter in source.parameters)
            {
                copy.parameters.Add(new BehaviorParameterDescriptor
                    { name = parameter.name, kind = parameter.kind, required = parameter.required });
            }

            return copy;
        }

        /// <summary>Create a machine-addressable diagnostic.</summary>
        /// <param name="code">Stable error code.</param>
        /// <param name="node">Affected node or empty for document errors.</param>
        /// <param name="path">Affected property path.</param>
        /// <param name="message">Explanation.</param>
        /// <returns>Detached diagnostic.</returns>
        private static BehaviorDiagnostic Error(string code, string node, string path, string message)
        {
            return new BehaviorDiagnostic { code = code, nodeId = node, parameterPath = path, message = message };
        }
    }
}
