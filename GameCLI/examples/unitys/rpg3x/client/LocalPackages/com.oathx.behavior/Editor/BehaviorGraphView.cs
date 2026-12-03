using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Oathx.Behavior.Editor
{
    /// <summary>Editor-only graph surface; document ownership remains in the window.</summary>
    internal sealed class BehaviorGraphView : GraphView
    {
        /// <summary>Stable document identifiers mapped to visual nodes.</summary>
        private readonly Dictionary<string, Node> nodeMap = new Dictionary<string, Node>();

        /// <summary>Reports graph edits after user interaction.</summary>
        internal Action<GraphViewChange> changed;

        /// <summary>Reports the selected document node.</summary>
        internal Action<string> selected;

        /// <summary>Prevents model changes while rebuilding the view.</summary>
        private bool rebuilding;

        /// <summary>Builds a zoomable and draggable graph surface.</summary>
        internal BehaviorGraphView()
        {
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());
            Insert(0, new GridBackground());
            style.flexGrow = 1;
            graphViewChanged = OnGraphChanged;
        }

        /// <summary>Allows only output-to-input connections between distinct nodes.</summary>
        /// <param name="startPort">Dragged port.</param>
        /// <param name="nodeAdapter">Graph adapter.</param>
        /// <returns>Compatible ports.</returns>
        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return ports.Where(port => port.direction != startPort.direction
                && port.node != startPort.node).ToList();
        }

        /// <summary>Clears the view without reporting deletions.</summary>
        internal void BeginRebuild()
        {
            rebuilding = true;
            DeleteElements(graphElements.ToList());
            nodeMap.Clear();
        }

        /// <summary>Finishes a document rebuild.</summary>
        internal void EndRebuild()
        {
            rebuilding = false;
        }

        /// <summary>Adds a document node.</summary>
        /// <param name="id">Stable identifier.</param>
        /// <param name="label">Node title.</param>
        /// <param name="position">Saved editor position.</param>
        internal void AddDocumentNode(string id, string label, Vector2 position)
        {
            Node node = new Node { title = label, userData = id };
            Port input = node.InstantiatePort(Orientation.Vertical, Direction.Input, Port.Capacity.Single,
                typeof(bool));
            Port output = node.InstantiatePort(Orientation.Vertical, Direction.Output, Port.Capacity.Multi,
                typeof(bool));
            input.portName = "Parent";
            output.portName = "Children (ordered)";
            node.inputContainer.Add(input);
            node.outputContainer.Add(output);
            node.SetPosition(new Rect(position, new Vector2(220, 100)));
            node.RegisterCallback<MouseDownEvent>(evt => selected?.Invoke(id));
            node.RefreshExpandedState();
            node.RefreshPorts();
            nodeMap.Add(id, node);
            AddElement(node);
        }

        /// <summary>Adds an existing ordered connection.</summary>
        /// <param name="parent">Parent identifier.</param>
        /// <param name="child">Child identifier.</param>
        internal void AddDocumentEdge(string parent, string child)
        {
            if (!nodeMap.ContainsKey(parent) || !nodeMap.ContainsKey(child))
                return;

            Port output = nodeMap[parent].outputContainer.Q<Port>();
            Port input = nodeMap[child].inputContainer.Q<Port>();
            AddElement(output.ConnectTo(input));
        }

        /// <summary>Focuses a validation diagnostic's node.</summary>
        /// <param name="id">Node identifier.</param>
        internal void FocusNode(string id)
        {
            if (!nodeMap.TryGetValue(id, out Node node))
                return;

            ClearSelection();
            AddToSelection(node);
            FrameSelection();
        }

        /// <summary>Updates the observed runtime state.</summary>
        /// <param name="id">Node identifier.</param>
        /// <param name="state">Human-readable runtime state.</param>
        internal void ShowState(string id, string state)
        {
            if (!nodeMap.TryGetValue(id, out Node node))
                return;

            node.tooltip = state;
            Color color = state == "Running" ? Color.yellow : state == "Success" ? Color.green : Color.gray;
            if (state == "Failure" || state == "Aborted")
                color = new Color(1, 0.4f, 0.4f);

            node.titleContainer.style.backgroundColor = color * 0.55f;
        }

        /// <summary>Forwards edits while allowing GraphView to apply its visual change.</summary>
        /// <param name="change">Pending edit.</param>
        /// <returns>The unchanged visual edit.</returns>
        private GraphViewChange OnGraphChanged(GraphViewChange change)
        {
            if (!rebuilding)
                changed?.Invoke(change);

            return change;
        }
    }
}
