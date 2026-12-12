using System;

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
}
