using System;

/// <summary>Preserves the original UIUtils.FormatTime3 single-unit upward-rounded countdown.</summary>
public static class ExploreAreaTimeText
{
    /// <summary>Formats only the highest remaining source unit without changing an unlock deadline.</summary>
    /// <param name="remainingTicks">Actual remaining presentation time from the saved unlock deadline.</param>
    /// <returns>Original localized day, hour, minute or second caption.</returns>
    public static string Format(long remainingTicks)
    {
        remainingTicks = Math.Max(0, remainingTicks);
        long unit = TimeSpan.TicksPerSecond;
        int textId = Config.Excel.TEXT_EXPLORE_AREA_TIME_SECOND;
        if (remainingTicks >= TimeSpan.TicksPerDay)
        {
            unit = TimeSpan.TicksPerDay;
            textId = Config.Excel.TEXT_EXPLORE_AREA_TIME_DAY;
        }
        else if (remainingTicks >= TimeSpan.TicksPerHour)
        {
            unit = TimeSpan.TicksPerHour;
            textId = Config.Excel.TEXT_EXPLORE_AREA_TIME_HOUR;
        }
        else if (remainingTicks >= TimeSpan.TicksPerMinute)
        {
            unit = TimeSpan.TicksPerMinute;
            textId = Config.Excel.TEXT_EXPLORE_AREA_TIME_MINUTE;
        }

        return string.Format(CommonText.Get(textId), (remainingTicks + unit - 1) / unit);
    }
}
