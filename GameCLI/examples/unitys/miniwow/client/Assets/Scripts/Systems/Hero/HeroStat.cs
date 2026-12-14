using System;
using System.Linq;
using Config;

/// <summary>One original hero attribute with its localized description and formatted value.</summary>
public sealed class HeroStat
{
    /// <summary>Base, additive or special group in original display order.</summary>
    public int group { get; private set; }

    /// <summary>Localized attribute name.</summary>
    public string name { get; private set; }

    /// <summary>Source tooltip, empty when the attribute has no explanation.</summary>
    public string description { get; private set; }

    /// <summary>Original icon path, if configured.</summary>
    public string icon { get; private set; }

    /// <summary>Display value with original percentage precision.</summary>
    public string value { get; private set; }

    /// <summary>Projects all three source groups without granting additional progression.</summary>
    /// <param name="card">Selected card with equipment already included in core stats.</param>
    /// <returns>Ordered groups with exact level and star inputs.</returns>
    internal static HeroStat[] Capture(HeroCard card)
    {
        var hero = Excel.heroGrowthConfig[card.heroId];
        var level = Excel.heroLevelConfig[hero.LevelGroup * 1000 + card.level];
        int current = card.star == 0 ? hero.InitStar : card.star;
        var star = Excel.heroStarConfig[hero.StarGroup * 1000 + current];
        var values = level.AttributeIDs.Zip(level.Values, (id, amount) => new { id, amount })
            .ToDictionary(pair => pair.id, pair => (long)pair.amount);
        values[4112] = star.Attack;
        values[4113] = star.Health;
        values[4114] = star.Armor;
        values[4101] = card.attributes[0];
        values[4100] = card.attributes[1];
        values[4107] = card.attributes[2];
        var totals = card.modifiers.GroupBy(pair => Excel.blacksmithAttributeConfig[pair.Key].TypeID)
            .ToDictionary(group => group.Key, group => group.Sum(pair => (long)pair.Value));

        return Excel.heroStatConfig.Values.OrderBy(row => row.Section).ThenBy(row => row.Position).Select(row =>
        {
            values.TryGetValue(row.SourceID, out long amount);
            if (row.SourceID != 4100 && row.SourceID != 4101 && row.SourceID != 4107
                && totals.TryGetValue(row.ID, out long extra))
                amount += extra;

            var result = new HeroStat {
                group = row.Section,
                name = Localize(row.Name),
                description = Localize(row.Description),
                icon = row.Icon,
                value = row.DataType == 0 ? amount.ToString()
                    : (amount / 100.0).ToString("0.##") + "%"
            };

            return result;
        }).ToArray();
    }

    /// <summary>Resolves an exported language key or the original nonlocalized content.</summary>
    /// <param name="source">Exported attribute caption.</param>
    /// <returns>Localized caption.</returns>
    private static string Localize(string source)
    {
        return int.TryParse(source, out int id) ? Excel.propLanguageById(id) : source;
    }
}
