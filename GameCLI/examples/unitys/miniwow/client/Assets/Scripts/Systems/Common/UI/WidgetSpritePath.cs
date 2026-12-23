using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;

/// <summary>Resolves the original relative settlement artwork address at the existing Sprite display boundary.</summary>
public static class WidgetSpritePath
{
    /// <summary>Original relative namespace used by archived settlement and conversation input rows.</summary>
    private const string settlement = "Battle/Settlement/";

    /// <summary>Existing product Widget artwork root used by the formal native import catalog.</summary>
    private const string widgets = "Assets/Data/Widgets/";

    /// <summary>Preserves complete addresses and expands only the original settlement relative namespace.</summary>
    /// <param name="path">Frozen or configured artwork address, independent of subsequently changed tables.</param>
    /// <returns>The exact imported PNG address, or the unchanged address for the normal loader to validate.</returns>
    public static string Resolve(string path)
    {
        if (path != null && path.StartsWith(settlement, StringComparison.Ordinal))
            return widgets + path + ".png";

        return path;
    }

    /// <summary>Populates the existing UI cache before the first synchronous list binding.</summary>
    /// <param name="paths">Sprite addresses used by the requested catalog.</param>
    /// <param name="complete">Receives the aggregate load result, including joined requests.</param>
    internal static void Prepare(IEnumerable<string> paths, Action<bool> complete)
    {
        var addresses = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        int remaining = addresses.Length;
        if (remaining == 0)
        {
            complete(true);

            return;
        }

        bool loaded = true;
        var manager = UIResourceManager.GetSingleton();
        foreach (string address in addresses)
            manager.PreloadAsync<Sprite>(address, OnSprite);

        /// <summary>Counts completions because an in-flight request may have multiple consumers.</summary>
        /// <param name="value">Cached sprite or the loader's failure result.</param>
        void OnSprite(UnityEngine.Object value)
        {
            loaded &= value is Sprite;
            if (--remaining == 0)
                complete(loaded);
        }
    }

}
