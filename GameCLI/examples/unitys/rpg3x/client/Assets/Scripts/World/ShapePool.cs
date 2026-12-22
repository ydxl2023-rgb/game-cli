using System.Collections.Generic;
using Oathx.Core;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Scene-lifetime pool for fully assembled dynamic actors.</summary>
    public sealed class ShapePool : XSimpleSingleton<ShapePool>
    {
        /// <summary>Idle instances retained per appearance.</summary>
        private const int capacity = 8;

        /// <summary>Each template has its own equipment and controller.</summary>
        private readonly Dictionary<ActorShape, Stack<ActorShape>> idle = new Dictionary<ActorShape, Stack<ActorShape>>();

        /// <summary>Borrowed views and their original templates.</summary>
        private readonly Dictionary<ActorShape, ActorShape> active = new Dictionary<ActorShape, ActorShape>();

        /// <summary>Prepare one view during scene loading.</summary>
        public void Warm(ActorShape template, Transform parent)
        {
            if (!idle.ContainsKey(template))
                Release(Rent(template, parent));
        }

        /// <summary>Acquire an independent view for a new actor identity.</summary>
        public ActorShape Rent(ActorShape template, Transform parent)
        {
            if (!idle.TryGetValue(template, out var available))
            {
                available = new Stack<ActorShape>();
                idle.Add(template, available);
            }

            ActorShape shape;
            if (available.Count == 0)
                shape = template.Clone(parent);
            else
            {
                shape = available.Pop();
                shape.Restore(template, parent);
            }

            active.Add(shape, template);

            return shape;
        }

        /// <summary>Return only borrowed actors. Unique views remain owned by the display world.</summary>
        public bool Release(ActorShape shape)
        {
            if (!active.TryGetValue(shape, out var template))
                return false;

            active.Remove(shape);
            var available = idle[template];
            if (available.Count >= capacity)
                shape.Dispose();
            else
            {
                shape.Recycle();
                shape.transform.SetParent(template.transform.parent, false);
                available.Push(shape);
            }

            return true;
        }

        /// <summary>Release models before unloading their templates.</summary>
        public void Clear()
        {
            foreach (var shape in active.Keys)
                shape.Dispose();

            foreach (var available in idle.Values)
            {
                foreach (var shape in available)
                    shape.Dispose();
            }

            active.Clear();
            idle.Clear();
        }
    }
}
