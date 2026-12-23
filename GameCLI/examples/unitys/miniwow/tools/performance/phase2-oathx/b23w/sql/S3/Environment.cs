using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Oathx.Bundle.Assets;
using Oathx.Widget;
using UnityEngine;

/// <summary>Capture a bounded sequence of frame conditions on the Player thread.</summary>
public static partial class MiniwowStore
{
    /// <summary>Native Windows client area.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds
    {
        /// <summary>Left client coordinate.</summary>
        internal int left;

        /// <summary>Top client coordinate.</summary>
        internal int top;

        /// <summary>Right client coordinate.</summary>
        internal int right;

        /// <summary>Bottom client coordinate.</summary>
        internal int bottom;
    }

    /// <summary>Obtain the Player PID without opening a process handle.</summary>
    /// <returns>Current process identifier.</returns>
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentProcessId();

    /// <summary>Return a top-level window for the exact Unity class.</summary>
    /// <param name="parent">Window parent or zero.</param>
    /// <param name="previous">Previous candidate.</param>
    /// <param name="name">Unity window class.</param>
    /// <param name="title">Optional caption.</param>
    /// <returns>Next candidate or zero.</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr previous, string name, string title);

    /// <summary>Check visibility without activating the window.</summary>
    /// <param name="handle">Unity window.</param>
    /// <returns>True while shown.</returns>
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr handle);

    /// <summary>Identify a minimized window.</summary>
    /// <param name="handle">Unity window.</param>
    /// <returns>True when minimized.</returns>
    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr handle);

    /// <summary>Measure the current client rectangle.</summary>
    /// <param name="handle">Unity window.</param>
    /// <param name="size">Client bounds.</param>
    /// <returns>True for a valid rectangle.</returns>
    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr handle, out Bounds size);

    /// <summary>Per-round diagnostic, no reflection or file writes during sampling.</summary>
    private sealed class FrameContext
    {
        /// <summary>Window of this Player.</summary>
        private readonly IntPtr window;

        /// <summary>Live ordered page stack.</summary>
        private readonly List<IWidget> currents;

        /// <summary>In-flight page requests.</summary>
        private readonly IDictionary opening;

        /// <summary>In-flight UI assets.</summary>
        private readonly IDictionary loading;

        /// <summary>Cached widget instances.</summary>
        private readonly Dictionary<string, IWidget> cached;

        /// <summary>Owned cache entries and reference counts.</summary>
        private readonly Dictionary<string, UIAsset> assets;

        /// <summary>Active and idle bundle records.</summary>
        private readonly List<XBundle> bundles;

        /// <summary>Buffered samples, including both window boundaries.</summary>
        private readonly List<(int frame, uint pid, bool focus, bool visible, int width, int height,
            int pending, int assets, int refs, ulong pages, ulong cache, ulong bundle)> samples =
            new List<(int, uint, bool, bool, int, int, int, int, int, ulong, ulong, ulong)>(1024);

        /// <summary>Bind to the same dictionaries the UI uses for lookups and in-flight requests.</summary>
        /// <param name="state">Active page stack and cache evidence, taken before the interval.</param>
        /// <param name="round">Unique round in this Player.</param>
        internal FrameContext(TextWriter state, int round)
        {
            uint process = GetCurrentProcessId();
            IntPtr candidate = IntPtr.Zero;
            while ((candidate = FindWindowEx(IntPtr.Zero, candidate, "UnityWndClass", null)) != IntPtr.Zero)
            {
                GetWindowThreadProcessId(candidate, out uint pid);
                if (pid != process)
                    continue;

                window = candidate;
                break;
            }

            var ui = UISystem.GetSingleton();
            var manager = UIResourceManager.GetSingleton();
            currents = (List<IWidget>)Field(ui, "currents");
            opening = (IDictionary)Field(ui, "loadingMap");
            loading = (IDictionary)Field(manager, "loading");
            cached = (Dictionary<string, IWidget>)Field(ui, "widgets");
            assets = (Dictionary<string, UIAsset>)Field(Field(manager, "cacher"), "assets");
            bundles = XRes.GetAllAssetBundles();

            foreach (var page in currents)
            {
                if (page)
                    state.WriteLine($"{round}\tpage\t{page.GetType().Name}\t{page.GetInstanceID()}\t{page.gameObject.activeInHierarchy}");
            }

            foreach (var pair in cached)
                state.WriteLine($"{round}\tcached\t{pair.Key}\t{Identity(pair.Value)}\t{Active(pair.Value)}");

            foreach (var pair in assets)
                state.WriteLine($"{round}\tasset\t{pair.Key}\t{Identity(pair.Value.obj)}\t{pair.Value.refcount}");
        }

        /// <summary>Record one sample for every boundary, including the final successful receipt.</summary>
        internal void Sample()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint pid);
            bool visible = IsWindowVisible(window) && !IsIconic(window);
            GetClientRect(window, out var rect);
            int refs = 0;
            int pending = opening.Count + loading.Count;
            ulong pages = 7;
            ulong cache = 11;
            ulong bundle = 13;
            foreach (var page in currents)
                pages = Mix(Mix(pages, Identity(page)), Active(page));

            foreach (var pair in cached)
                pages = Mix(Mix(Mix(pages, pair.Key.GetHashCode()), Identity(pair.Value)), Active(pair.Value));

            foreach (var pair in assets)
            {
                refs += pair.Value.refcount;
                cache = Mix(Mix(Mix(cache, pair.Key.GetHashCode()), Identity(pair.Value.obj)), pair.Value.refcount);
            }

            foreach (var item in bundles)
            {
                if (item.isLoading)
                    pending++;
                if (!ReferenceEquals(item.bundle, null) || item.refCount != 0)
                    bundle = Mix(Mix(bundle, Identity(item.bundle)), item.refCount);
            }

            samples.Add((Time.frameCount, pid, Application.isFocused, visible, rect.right - rect.left,
                rect.bottom - rect.top, pending, assets.Count, refs, pages, cache, bundle));
        }

        /// <summary>Write buffered rows after the last timed frame.</summary>
        /// <param name="output">Run-specific CSV.</param>
        /// <param name="round">Round index.</param>
        internal void Flush(TextWriter output, int round)
        {
            foreach (var s in samples)
                output.WriteLine(string.Join(",", round, s.frame, s.pid, s.focus, s.visible, s.width, s.height,
                    s.pending, s.assets, s.refs, s.pages, s.cache, s.bundle));
        }

        /// <summary>Read a private or protected field once, before the interval.</summary>
        /// <param name="owner">Inspected instance.</param>
        /// <param name="name">Field name.</param>
        /// <returns>Live collection or cache.</returns>
        private static object Field(object owner, string name)
        {
            var field = owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null)
                throw new MissingFieldException(owner.GetType().Name, name);

            return field.GetValue(owner);
        }

        /// <summary>Stable live instance ID, zero after destruction.</summary>
        /// <param name="value">Unity object.</param>
        /// <returns>Instance ID or zero.</returns>
        private static int Identity(UnityEngine.Object value)
        {
            return value ? value.GetInstanceID() : 0;
        }

        /// <summary>Whether the widget contributes to the active hierarchy.</summary>
        /// <param name="page">Opened or cached page.</param>
        /// <returns>One if active, otherwise zero.</returns>
        private static int Active(IWidget page)
        {
            return page && page.gameObject.activeInHierarchy ? 1 : 0;
        }

        /// <summary>Order-sensitive in-process comparison only. The underlying keys are also logged.</summary>
        /// <param name="value">Prior signature.</param>
        /// <param name="item">Next value.</param>
        /// <returns>Updated process-local signature.</returns>
        private static ulong Mix(ulong value, int item)
        {
            return unchecked((value ^ (uint)item) * 1099511628211UL);
        }
    }
}
