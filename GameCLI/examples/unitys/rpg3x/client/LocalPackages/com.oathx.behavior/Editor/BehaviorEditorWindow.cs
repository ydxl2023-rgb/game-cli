using Oathx.Expression;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace Oathx.Behavior.Editor
{
    /// <summary>Undoable JSON document state.</summary>
    internal sealed class BehaviorDocument : ScriptableObject
    {
        /// <summary>Current editable JSON, including incomplete graphs.</summary>
        public string json;
    }

    /// <summary>Visual editor for the same JSON documents consumed by development agents.</summary>
    public sealed class BehaviorEditorWindow : EditorWindow
    {
        /// <summary>Maintains the editor document operation or state.</summary>
        private BehaviorDocument document;

        /// <summary>Maintains the editor definition operation or state.</summary>
        private BehaviorDefinition definition;

        /// <summary>Maintains the editor graph operation or state.</summary>
        private BehaviorGraphView graph;

        /// <summary>Maintains the editor inspector operation or state.</summary>
        private VisualElement inspector;

        /// <summary>Maintains the editor message operation or state.</summary>
        private Label message;

        /// <summary>Maintains the editor path operation or state.</summary>
        [SerializeField]
        private string path;

        /// <summary>Maintains the editor diskVersion operation or state.</summary>
        [SerializeField]
        private string diskVersion;

        /// <summary>Preserves the latest editable draft across assembly reloads and play transitions.</summary>
        [SerializeField]
        private string draftJson;

        /// <summary>Maintains the editor BehaviorService operation or state.</summary>
        private readonly BehaviorService service = new BehaviorService();

        /// <summary>Maintains the editor IBehaviorTree> operation or state.</summary>
        private readonly Dictionary<string, IBehaviorTree> observations = new Dictionary<string, IBehaviorTree>();

        /// <summary>Maintains the editor observed operation or state.</summary>
        private string observed;

        /// <summary>Optional host callback for configuring subject-specific expression capabilities.</summary>
        public static event Action<BehaviorEditorWindow> configuring;

        /// <summary>Host binding used only to construct and validate expression programs.</summary>
        private IBehaviorExpressionBinding expressionBinding;

        /// <summary>Shared editor service; register business leaf schemas before opening documents.</summary>
        public BehaviorService catalog
        {
            get { return service; }
        }

        /// <summary>Configure expression methods without executing a query or command.</summary>
        /// <param name="binding">Host factory for isolated validation engines.</param>
        public void ConfigureExpressionBinding(IBehaviorExpressionBinding binding)
        {
            expressionBinding = binding;
        }

        /// <summary>Opens the behavior editor.</summary>
        [MenuItem("Window/Oathx/Behavior Tree")]
        public static void Open()
        {
            GetWindow<BehaviorEditorWindow>("Oathx Behavior");
        }

        /// <summary>Registers an explicitly named live tree for observation; null removes it.</summary>
        /// <param name="name">Actor or group instance label.</param>
        /// <param name="tree">Tree to inspect, or null to unregister.</param>
        public void Observe(string name, IBehaviorTree tree)
        {
            if (tree == null)
                observations.Remove(name);
            else
                observations[name] = tree;
        }

        /// <summary>Maintains the editor OnEnable operation or state.</summary>
        private void OnEnable()
        {
            document = CreateInstance<BehaviorDocument>();
            document.hideFlags = HideFlags.HideAndDontSave;
            Undo.undoRedoPerformed += OnUndo;
            configuring?.Invoke(this);
            if (string.IsNullOrEmpty(draftJson))
                NewDocument();
            else
            {
                definition = Read(draftJson);
                document.json = draftJson;
            }
        }

        /// <summary>Maintains the editor OnDisable operation or state.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            if (document != null)
                DestroyImmediate(document);
        }

        /// <summary>Maintains the editor CreateGUI operation or state.</summary>
        private void CreateGUI()
        {
            rootVisualElement.Clear();
            Toolbar toolbar = new Toolbar();
            toolbar.Add(new ToolbarButton(NewDocument) { text = "New" });
            toolbar.Add(new ToolbarButton(OpenDocument) { text = "Open JSON" });
            toolbar.Add(new ToolbarButton(SaveDocument) { text = "Save" });
            toolbar.Add(new ToolbarButton(ValidateDocument) { text = "Validate" });
            toolbar.Add(new ToolbarButton(ShowDocument) { text = "Document / Blackboard" });
            toolbar.Add(new ToolbarButton(AutoLayout) { text = "Auto layout" });
            ToolbarMenu add = new ToolbarMenu { text = "Add node" };
            foreach (BehaviorNodeKind kind in Enum.GetValues(typeof(BehaviorNodeKind)))
                add.menu.AppendAction(kind.ToString(), action => AddNode(kind));
            add.RegisterCallback<MouseDownEvent>(evt =>
            {
                add.menu.MenuItems().Clear();
                foreach (BehaviorNodeKind kind in Enum.GetValues(typeof(BehaviorNodeKind)))
                    add.menu.AppendAction(kind.ToString(), action => AddNode(kind));
                foreach (BehaviorLeafDescriptor schema in service.GetLeafCatalog())
                {
                    if (schema.domain.HasValue && schema.domain.Value != definition.domain)
                        continue;

                    add.menu.AppendAction("Business/" + schema.type, action =>
                    {
                        AddNode(schema.kind);
                        BehaviorNodeDefinition node = definition.nodes[definition.nodes.Count - 1];
                        node.type = schema.type;
                        Store(false);
                        Rebuild();
                        ShowNode(node.id);
                    });
                }
            });
            toolbar.Add(add);
            ToolbarMenu observe = new ToolbarMenu { text = "Observe instance" };
            observe.RegisterCallback<MouseDownEvent>(evt =>
            {
                observe.menu.MenuItems().Clear();
                foreach (string name in observations.Keys)
                    observe.menu.AppendAction(name, action => observed = name);
            });
            toolbar.Add(observe);
            rootVisualElement.Add(toolbar);
            message = new Label("JSON is the source of truth. Child order controls priority.");
            rootVisualElement.Add(message);
            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            graph = new BehaviorGraphView();
            graph.changed = OnGraphChanged;
            graph.selected = ShowNode;
            body.Add(graph);
            inspector = new ScrollView();
            inspector.style.width = 320;
            body.Add(inspector);
            rootVisualElement.Add(body);
            Rebuild();
            rootVisualElement.schedule.Execute(RefreshObservation).Every(150);
        }

        /// <summary>Maintains the editor NewDocument operation or state.</summary>
        private void NewDocument()
        {
            definition = new BehaviorDefinition { treeId = "new-tree", rootId = "root" };
            definition.nodes.Add(new BehaviorNodeDefinition { id = "root", kind = BehaviorNodeKind.Wait });
            definition.nodes[0].parameters.Add(new BehaviorParameter
            {
                name = "duration", literal = new BehaviorValue { kind = BehaviorValueKind.Fixed, value = "1" }
            });
            path = null;
            diskVersion = null;
            Store(false);
            Rebuild();
        }

        /// <summary>Maintains the editor OpenDocument operation or state.</summary>
        private void OpenDocument()
        {
            string selected = EditorUtility.OpenFilePanel("Open behavior", Application.dataPath, "json");
            if (string.IsNullOrEmpty(selected))
                return;
            try
            {
                string json = File.ReadAllText(selected);
                definition = Read(json);
                path = selected;
                diskVersion = json;
                Store(false);
                Rebuild();
                ValidateDocument();
            }
            catch (Exception error)
            {
                message.text = error.Message;
            }
        }

        /// <summary>Maintains the editor SaveDocument operation or state.</summary>
        private void SaveDocument()
        {
            if (ValidateCurrent().Count != 0)
            {
                ValidateDocument();

                return;
            }
            if (string.IsNullOrEmpty(path))
                path = EditorUtility.SaveFilePanel("Save behavior", Application.dataPath, definition.treeId, "json");
            if (string.IsNullOrEmpty(path))
                return;
            if (File.Exists(path) && File.ReadAllText(path) != diskVersion)
            {
                message.text = "File changed externally. Reopen it before saving; no file was overwritten.";

                return;
            }
            string json = service.Export(definition);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, json, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
            diskVersion = json;
            message.text = "Saved " + path;
            AssetDatabase.Refresh();
        }

        /// <summary>Maintains the editor AddNode operation or state.</summary>
        /// <param name="kind">Node or value kind.</param>
        private void AddNode(BehaviorNodeKind kind)
        {
            BeginEdit();
            definition.nodes.Add(new BehaviorNodeDefinition
            {
                id = Guid.NewGuid().ToString("N"), kind = kind, x = 240, y = 150
            });
            Store(false);
            Rebuild();
        }

        /// <summary>Maintains the editor OnGraphChanged operation or state.</summary>
        /// <param name="change">Pending graph change.</param>
        private void OnGraphChanged(GraphViewChange change)
        {
            BeginEdit();
            if (change.edgesToCreate != null)
                foreach (Edge edge in change.edgesToCreate)
                {
                    string parent = (string)edge.output.node.userData;
                    string child = (string)edge.input.node.userData;
                    definition.nodes.Find(node => node.id == parent).children.Add(child);
                }
            if (change.elementsToRemove != null)
                foreach (GraphElement element in change.elementsToRemove)
                {
                    if (element is Edge edge)
                        definition.nodes.Find(node => node.id == (string)edge.output.node.userData)
                            ?.children.Remove((string)edge.input.node.userData);
                    if (element is Node visual)
                    {
                        string id = (string)visual.userData;
                        definition.nodes.RemoveAll(node => node.id == id);
                        foreach (BehaviorNodeDefinition node in definition.nodes)
                            node.children.Remove(id);
                    }
                }
            if (change.movedElements != null)
                foreach (Node visual in change.movedElements.OfType<Node>())
                {
                    BehaviorNodeDefinition node = definition.nodes.Find(item => item.id == (string)visual.userData);
                    node.x = visual.GetPosition().x;
                    node.y = visual.GetPosition().y;
                }
            Store(false);
        }

        /// <summary>Maintains the editor ShowNode operation or state.</summary>
        /// <param name="id">Stable node identifier.</param>
        private void ShowNode(string id)
        {
            inspector.Clear();
            BehaviorNodeDefinition node = definition.nodes.Find(item => item.id == id);
            inspector.Add(new Label(id));
            if (expressionBinding != null)
            {
                var engine = expressionBinding.CreateExpressionEngine();
                foreach (var method in engine.GetFunctions())
                    inspector.Add(new Label(method.name + " (" + method.kind + ") -> " + method.result));
            }
            if (node.kind == BehaviorNodeKind.ExpressionCondition || node.kind == BehaviorNodeKind.ExpressionAction)
            {
                TextField expression = new TextField("Expression") { multiline = true, value = node.expression ?? "" };
                expression.RegisterValueChangedCallback(evt =>
                {
                    BeginEdit();
                    node.expression = evt.newValue;
                    Store(false);
                });
                inspector.Add(expression);
                if (node.kind == BehaviorNodeKind.ExpressionAction)
                {
                    TextField result = new TextField("Result key") { value = node.resultKey ?? "" };
                    result.RegisterValueChangedCallback(evt =>
                    {
                        BeginEdit();
                        node.resultKey = evt.newValue;
                        Store(false);
                    });
                    inspector.Add(result);
                }
            }
            TextField leaf = new TextField("Leaf type") { value = node.type ?? "", isDelayed = true };
            leaf.RegisterValueChangedCallback(evt =>
            {
                BeginEdit();
                node.type = evt.newValue;
                Store(false);
                inspector.schedule.Execute(() => ShowNode(id));
            });
            if (node.kind == BehaviorNodeKind.Action || node.kind == BehaviorNodeKind.Condition)
                inspector.Add(leaf);
            if (node.kind == BehaviorNodeKind.Wait)
                AddParameterField(node, "duration", BehaviorValueKind.Fixed);
            foreach (BehaviorLeafDescriptor schema in service.GetLeafCatalog())
                if (schema.type == node.type)
                    foreach (BehaviorParameterDescriptor parameter in schema.parameters)
                        AddParameterField(node, parameter.name, parameter.kind);
            for (int index = 0; index < node.children.Count; index++)
            {
                int slot = index;
                VisualElement row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.Add(new Label((index + 1) + ". " + node.children[index]));
                Button up = new Button(() =>
                {
                    BeginEdit();
                    string child = node.children[slot];
                    node.children.RemoveAt(slot);
                    node.children.Insert(slot - 1, child);
                    Store(false);
                    ShowNode(id);
                }) { text = "Up" };
                up.SetEnabled(index > 0);
                row.Add(up);
                inspector.Add(row);
            }
            inspector.Add(new Button(() =>
            {
                BeginEdit();
                definition.rootId = id;
                Store(false);
                Rebuild();
            }) { text = "Set root" });
            TextField json = new TextField("Node JSON (parameters and ordered children)") { multiline = true };
            json.value = Write(node);

            inspector.Add(json);
            inspector.Add(new Button(() =>
            {
                try
                {
                    BehaviorNodeDefinition edited = ReadNode(json.value);
                    if (edited.id != id)
                        throw new InvalidOperationException("Node ID is immutable.");
                    if (edited.children == null || edited.parameters == null
                        || edited.children.Any(child => child == null))
                        throw new InvalidDataException("Children and parameters must be arrays.");

                    BeginEdit();
                    definition.nodes[definition.nodes.IndexOf(node)] = edited;
                    Store(false);
                    Rebuild();
                }
                catch (Exception error)
                {
                    message.text = error.Message;
                }
            }) { text = "Apply node JSON" });
        }

        /// <summary>Edits a literal or blackboard reference for a declared parameter.</summary>
        /// <param name="node">Selected node.</param>
        /// <param name="name">Schema parameter name.</param>
        /// <param name="kind">Expected value kind.</param>
        /// <param name="node">node input.</param>
        /// <param name="name">name input.</param>
        /// <param name="kind">Node or value kind.</param>
        private void AddParameterField(BehaviorNodeDefinition node, string name, BehaviorValueKind kind)
        {
            BehaviorParameter parameter = node.parameters.Find(item => item.name == name);
            if (kind == BehaviorValueKind.Vector)
            {
                inspector.Add(new Label(name + ": use node JSON for vector x/value, y, z or key."));

                return;
            }

            TextField field = new TextField(name + " (literal or $key)");
            field.value = parameter == null ? "" : !string.IsNullOrEmpty(parameter.key)
                ? "$" + parameter.key : parameter.literal?.value ?? "";
            field.RegisterValueChangedCallback(evt =>
            {
                BeginEdit();
                if (parameter == null)
                {
                    parameter = new BehaviorParameter { name = name };
                    node.parameters.Add(parameter);
                }
                if (evt.newValue.StartsWith("$", StringComparison.Ordinal))
                {
                    parameter.key = evt.newValue.Substring(1);
                    parameter.literal = null;
                }
                else
                {
                    parameter.key = null;
                    parameter.literal = new BehaviorValue { kind = kind, value = evt.newValue };
                }
                Store(false);
            });
            inspector.Add(field);
        }

        /// <summary>Maintains the editor ShowDocument operation or state.</summary>
        private void ShowDocument()
        {
            inspector.Clear();

            TextField json = new TextField("Document / blackboard JSON") { multiline = true,
                value = Write(definition) };

            inspector.Add(json);
            inspector.Add(new Button(() =>
            {
                try
                {
                    BehaviorDefinition edited = Read(json.value);
                    BeginEdit();
                    definition = edited;
                    Store(false);
                    Rebuild();
                }
                catch (Exception error)
                {
                    message.text = error.Message;
                }
            }) { text = "Apply document JSON" });
        }

        /// <summary>Validate expression programs without invoking registered methods.</summary>
        /// <returns>Structural and compiled expression diagnostics.</returns>
        private List<BehaviorDiagnostic> ValidateCurrent()
        {
            List<BehaviorDiagnostic> errors = service.Validate(definition);
            if (errors.Count == 0 && definition.nodes.Any(node =>
                node.kind == BehaviorNodeKind.ExpressionCondition || node.kind == BehaviorNodeKind.ExpressionAction))
                service.TryCreate(definition, expressionBinding, out var validationTree, out errors);

            return errors;
        }

        /// <summary>Maintains the editor ValidateDocument operation or state.</summary>
        private void ValidateDocument()
        {
            List<BehaviorDiagnostic> errors = ValidateCurrent();
            message.text = errors.Count == 0 ? "Valid tree" : string.Join("\n", errors.Select(item =>
                item.code + " " + item.nodeId + " " + item.parameterPath + ": " + item.message));
            if (errors.Count > 0)
                graph.FocusNode(errors[0].nodeId ?? "");
        }

        /// <summary>Maintains the editor AutoLayout operation or state.</summary>
        private void AutoLayout()
        {
            BeginEdit();
            Dictionary<string, BehaviorNodeDefinition> nodes = definition.nodes.ToDictionary(node => node.id);
            HashSet<string> visited = new HashSet<string>();
            int row = 0;
            LayoutBranch(definition.rootId, 0, nodes, visited, ref row);
            foreach (BehaviorNodeDefinition node in definition.nodes)
                LayoutBranch(node.id, 0, nodes, visited, ref row);

            Store(false);
            Rebuild();
        }

        /// <summary>Places nodes in preorder with depth represented horizontally.</summary>
        /// <param name="id">Branch root.</param>
        /// <param name="depth">Current branch depth.</param>
        /// <param name="nodes">Document lookup.</param>
        /// <param name="visited">Visited identifiers, including cycles.</param>
        /// <param name="row">Next available vertical slot.</param>
        private static void LayoutBranch(string id, int depth,
            Dictionary<string, BehaviorNodeDefinition> nodes, HashSet<string> visited, ref int row)
        {
            if (id == null || !nodes.TryGetValue(id, out BehaviorNodeDefinition node) || !visited.Add(id))
                return;

            node.x = depth * 260;
            node.y = row++ * 140;
            foreach (string child in node.children)
                LayoutBranch(child, depth + 1, nodes, visited, ref row);
        }

        /// <summary>Maintains the editor Rebuild operation or state.</summary>
        private void Rebuild()
        {
            if (graph == null || definition == null)
                return;
            graph.BeginRebuild();
            foreach (BehaviorNodeDefinition node in definition.nodes)
                graph.AddDocumentNode(node.id,
                    (node.id == definition.rootId ? "ROOT · " : "") + node.kind + " · " + node.id,
                    new Vector2(node.x, node.y));
            foreach (BehaviorNodeDefinition node in definition.nodes)
                foreach (string child in node.children)
                    graph.AddDocumentEdge(node.id, child);
            graph.EndRebuild();
            ShowDocument();
        }

        /// <summary>Maintains the editor RefreshObservation operation or state.</summary>
        private void RefreshObservation()
        {
            if (observed == null || !observations.TryGetValue(observed, out IBehaviorTree tree))
                return;
            BehaviorSnapshot snapshot = tree.GetSnapshot();
            if (snapshot.treeId != definition.treeId || snapshot.domain != definition.domain)
            {
                message.text = "Open the matching definition before observing: " + snapshot.treeId;

                return;
            }
            foreach (BehaviorNodeSnapshot node in snapshot.nodes)
                graph.ShowState(node.nodeId, node.status.ToString());
            message.text = observed + ": " + snapshot.status + " " + snapshot.error + "\n"
                + string.Join(", ", snapshot.blackboard.Select(item => item.key + "=" + item.initial.value));
        }

        /// <summary>Maintains the editor BeginEdit operation or state.</summary>
        private void BeginEdit()
        {
            Undo.RegisterCompleteObjectUndo(document, "Edit behavior tree");
        }

        /// <summary>Maintains the editor Store operation or state.</summary>
        /// <param name="recordUndo">Whether to record an undo point.</param>
        private void Store(bool recordUndo)
        {
            if (recordUndo)
                BeginEdit();
            document.json = Write(definition);
            draftJson = document.json;
        }

        /// <summary>Maintains the editor OnUndo operation or state.</summary>
        private void OnUndo()
        {
            definition = Read(document.json);
            draftJson = document.json;
            Rebuild();
        }

        /// <summary>Maintains the editor Write<T> operation or state.</summary>
        /// <param name="value">Value to serialize.</param>
        /// <returns>The serialized or parsed document.</returns>
        private static string Write<T>(T value)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                {
                    new DataContractJsonSerializer(typeof(T)).WriteObject(writer, value);
                    writer.Flush();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Maintains the editor Read operation or state.</summary>
        /// <param name="json">Source JSON text.</param>
        /// <returns>The serialized or parsed document.</returns>
        private static BehaviorDefinition Read(string json)
        {
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                BehaviorDefinition candidate = (BehaviorDefinition)new DataContractJsonSerializer(
                    typeof(BehaviorDefinition)).ReadObject(stream);
                if (candidate == null || candidate.nodes == null || candidate.blackboard == null)
                    throw new InvalidDataException("Document nodes and blackboard must be arrays.");

                HashSet<string> ids = new HashSet<string>();
                foreach (BehaviorNodeDefinition node in candidate.nodes)
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.id) || !ids.Add(node.id)
                        || node.children == null || node.parameters == null
                        || node.children.Any(child => child == null))
                        throw new InvalidDataException("Nodes require unique IDs, children and parameter arrays.");
                }

                return candidate;
            }
        }

        /// <summary>Maintains the editor ReadNode operation or state.</summary>
        /// <param name="json">Source JSON text.</param>
        /// <returns>The parsed node document.</returns>
        private static BehaviorNodeDefinition ReadNode(string json)
        {
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (BehaviorNodeDefinition)new DataContractJsonSerializer(typeof(BehaviorNodeDefinition))
                    .ReadObject(stream);
        }
    }
}

