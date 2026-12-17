using Config;

/// <summary>Explain refusals against the fresh balance returned by the owner.</summary>
public sealed partial class UIManor
{
    /// <summary>Match the original order of eligibility and material checks.</summary>
    /// <param name="request">Declined operation.</param>
    /// <returns>Localized reason.</returns>
    private string Rejection(ReqManor request)
    {
        var level = Excel.manorLevelConfig[state.level];
        if (request.command == ManorCommand.Bless)
        {
            if (!Excel.manorAuraConfig.TryGetValue(state.auraLevel + 1, out var aura))
                return CommonText.Get(Excel.TEXT_MANOR_FULL);

            if (aura.UnlockLevel > state.level)
                return Format(Excel.TEXT_MANOR_LOCK, aura.UnlockLevel);

            for (int i = 0; i < aura.NeedItemIDs.Count; ++i)
                if (Count(aura.NeedItemIDs[i]) < aura.NeedAmounts[i])
                    return MissingMaterial(aura.NeedItemIDs[i], level.NeedItem2ID);
        }
        else if (request.command == ManorCommand.Upgrade)
        {
            if (!Excel.manorLevelConfig.TryGetValue(state.level + 1, out var next))
                return CommonText.Get(Excel.TEXT_MANOR_FULL);

            for (int i = 0; i < level.NeedItemIDs.Count; ++i)
                if (Count(level.NeedItemIDs[i]) < level.NeedAmounts[i])
                    return MissingMaterial(level.NeedItemIDs[i], level.NeedItem2ID);

            if (Count(level.NeedItem2ID) < level.NeedAmount2)
                return MissingMaterial(level.NeedItem2ID, level.NeedItem2ID);

            if (level.BossLevelLimit > 0 && !state.bossCleared)
                return Format(Excel.TEXT_MANOR_BOSS, level.BossLevelLimit);

            if (next.SuperCard != level.SuperCard && Count(level.SuperCard) > 0)
                return Format(Excel.TEXT_MANOR_WASTE, Count(level.SuperCard));
        }

        return CommonText.Get(Excel.TEXT_MANOR_REJECT);
    }

    /// <summary>Choose the actual acquisition route for the missing cost.</summary>
    /// <param name="id">Missing material.</param>
    /// <param name="currency">Current level tax currency.</param>
    /// <returns>Acquisition tip.</returns>
    private static string MissingMaterial(int id, int currency)
    {
        int text = id == currency ? Excel.TEXT_MANOR_LACK_TAX : Excel.TEXT_MANOR_LACK_GATHER;

        return Format(text, Local(Excel.manorItemConfig[id].Name));
    }
}
