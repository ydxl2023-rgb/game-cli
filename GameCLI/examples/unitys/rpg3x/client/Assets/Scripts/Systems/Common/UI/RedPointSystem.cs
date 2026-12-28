using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Expression;
using Oathx.Widget;
using UnityEngine;

/// <summary>Evaluate configured notification rules and aggregate counts through their parent IDs.</summary>
public sealed class RedPointSystem : XSimpleSingleton<RedPointSystem>, IUIEventSender
{
    private readonly ExpressionEngine engine = new ExpressionEngine();
    private readonly Dictionary<string, ExpressionValue> facts = new Dictionary<string, ExpressionValue>();
    private readonly Dictionary<int, int> counts = new Dictionary<int, int>();
    private readonly List<RedPoint> views = new List<RedPoint>();
    private ExpressionContext context;
    private bool dirty;

    /// <summary>Check the exported tree before any page can display it.</summary>
    public void Startup()
    {
        context = engine.CreateContext();
        var rules = Config.Excel.redPointConfig;
        var bindings = new HashSet<(string, string)>();
        foreach (var rule in rules.Values)
        {
            if (rule.ID <= 0 || rule.Style is not ("Dot" or "Count" or "Alert"))
                throw new InvalidOperationException($"Invalid red point ID or style on {rule.ID}.");

            if (string.IsNullOrEmpty(rule.Widget) != string.IsNullOrEmpty(rule.Binding)
                || !string.IsNullOrEmpty(rule.Widget) && !bindings.Add((rule.Widget, rule.Binding)))
                throw new InvalidOperationException($"Invalid red point binding on {rule.ID}.");

            var node = rule;
            for (int depth = 0; node.ParentId != 0; depth++)
            {
                if (depth >= rules.Count || !rules.TryGetValue(node.ParentId, out node))
                    throw new InvalidOperationException($"Missing or cyclic parent on red point {rule.ID}.");
            }

            if (!string.IsNullOrEmpty(rule.Condition))
                engine.Compile(rule.Condition);
            if (!string.IsNullOrEmpty(rule.Amount))
                engine.Compile(rule.Amount);
        }

        UISystem.GetSingleton().RegisterEventSender(this);
    }

    /// <summary>Detach from the UI lifecycle before disposing the widget service.</summary>
    public void Shutdown()
    {
        UISystem.GetSingleton().UnregisterEventSender(this);
        views.Clear();
        Clear();
    }

    /// <summary>Discard the previous profile's facts and visible notifications.</summary>
    public void Clear()
    {
        dirty = false;
        facts.Clear();
        context.Clear();
        counts.Clear();
        RefreshViews();
    }

    /// <summary>Publish a confirmed numeric input.</summary>
    public bool Set(string name, int value)
    {
        return Set(name, new ExpressionValue(f64.FromInt(value)));
    }

    /// <summary>Publish a UI or gameplay predicate.</summary>
    public bool Set(string name, bool value)
    {
        return Set(name, new ExpressionValue(value));
    }

    private bool Set(string name, ExpressionValue value)
    {
        if (facts.TryGetValue(name, out var previous) && previous.EqualTo(value))
            return false;

        facts[name] = value;
        context.Set(name, value);
        dirty = true;

        return true;
    }

    /// <summary>Evaluate once after all systems have published changed inputs.</summary>
    public bool Refresh()
    {
        if (!dirty)
            return false;

        dirty = false;
        counts.Clear();
        var rules = Config.Excel.redPointConfig;
        foreach (var rule in rules.Values)
        {
            if (string.IsNullOrEmpty(rule.Condition) || !engine.Evaluate(rule.Condition, context).AsBoolean())
                continue;

            int amount = string.IsNullOrEmpty(rule.Amount) ? 1
                : (int)(engine.Evaluate(rule.Amount, context).AsNumber().Raw / f64.One.Raw);
            if (amount <= 0)
                continue;

            for (int id = rule.ID; id != 0; id = rules[id].ParentId)
                counts[id] = Count(id) + amount;
        }

        RefreshViews();

        return true;
    }

    /// <summary>Read a node's own count plus all active descendants.</summary>
    public int Count(int id)
    {
        return counts.TryGetValue(id, out int value) ? value : 0;
    }

    private void RefreshViews()
    {
        foreach (var view in views)
            view.Show(Count(view.nodeId));
    }

    /// <summary>Attach configured markers to the existing metadata targets.</summary>
    public void OnWidgetOpened(IWidget widget)
    {
        string name = widget.GetType().Name;
        foreach (var rule in Config.Excel.redPointConfig.Values)
        {
            if (rule.Widget != name)
                continue;

            var field = widget.GetComponent<Metadata>().metadatas.Find(value => value.name == rule.Binding);
            if (field == null || field.targets.Count == 0)
                throw new InvalidOperationException($"Red point {rule.ID} cannot find {name}.{rule.Binding}.");

            foreach (var target in field.targets)
            {
                var point = RedPoint.Attach(widget, target.transform, rule);
                if (!views.Contains(point))
                    views.Add(point);

                point.Show(Count(rule.ID));
            }
        }
    }

    /// <summary>Cached pages rebind to the latest totals on their next activation.</summary>
    public void OnWidgetClosing(IWidget widget)
    {
        views.RemoveAll(view => !view || view.owner == widget);
    }
}
