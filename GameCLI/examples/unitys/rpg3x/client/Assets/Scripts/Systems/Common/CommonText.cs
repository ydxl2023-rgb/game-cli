using System;
using Config;

/// <summary>
/// Resolves fixed UI text through CommonText and the active language table.
/// </summary>
public static class CommonText
{
    /// <summary>Resolve a configuration string exported as a language identity or literal text.</summary>
    /// <param name="text">Exported configuration text.</param>
    /// <returns>Localized display text.</returns>
    public static string GetConfigured(string text)
    {
        return int.TryParse(text, out var id) ? Excel.propLanguageById(id) : text;
    }

    /// <summary>Resolve a legacy gameplay text through the migrated language catalog.</summary>
    /// <param name="id">Original language identifier, or zero for omitted source text.</param>
    /// <returns>The migrated Chinese text, or empty when the source has no entry.</returns>
    public static string GetLegacy(int id)
    {
        if (!Excel.legacyLanguageConfig.TryGetValue(id, out var entry))
            return string.Empty;

        return int.TryParse(entry.CN, out var languageId) ? Excel.propLanguageById(languageId) : entry.CN;
    }

    /// <summary>
    /// Read a localized CommonText entry and substitute its placeholders.
    /// </summary>
    /// <param name="id">Stable business identifier generated from propCommonText.</param>
    /// <param name="args">Values for the complete phrase's format placeholders.</param>
    /// <returns>The localized and formatted display text.</returns>
    public static string Get(int id, params object[] args)
    {
        var entry = Excel.propCommonTextById(id);
        if (entry == null)
            throw new InvalidOperationException($"CommonText entry {id} is missing.");

        string text = entry.Context;
        if (int.TryParse(text, out int languageId))
            text = Excel.propLanguageById(languageId);

        if (text == null)
            throw new InvalidOperationException($"CommonText entry {id} has no language text.");

        if (args == null || args.Length == 0)
            return text;

        return string.Format(text, args);
    }
}
