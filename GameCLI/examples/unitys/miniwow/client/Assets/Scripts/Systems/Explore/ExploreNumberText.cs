using System;

/// <summary>Preserves the original exploration pages' abbreviated inventory-number presentation.</summary>
public static class ExploreNumberText
{
    /// <summary>Truncates the source inventory magnitude to one decimal at the original unit thresholds.</summary>
    /// <param name="count">Actual inventory balance; this formatting never changes economic values.</param>
    /// <returns>Localized original display text for this batch's two exploration cost labels.</returns>
    public static string Format(long count)
    {
        double magnitude = Math.Abs((double)count);
        string text = count.ToString();
        if (magnitude >= 10000)
        {
            int textID = magnitude < 100000000 ? Config.Excel.TEXT_EXPLORE_NUMBER_WAN
                : magnitude < 1000000000000 ? Config.Excel.TEXT_EXPLORE_NUMBER_YI
                : Config.Excel.TEXT_EXPLORE_NUMBER_ZHAO;
            double divisor = magnitude < 100000000 ? 1000
                : magnitude < 1000000000000 ? 10000000 : 100000000000;
            double display = Math.Floor(magnitude / divisor) / 10;
            if (count < 0)
                display = -display;

            text = string.Format(CommonText.Get(textID), display.ToString("F1"));
        }

        return text;
    }
}
