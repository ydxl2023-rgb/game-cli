using System.Collections.Generic;
using System.Linq;

/// <summary>Shared material order for the healer preview and server transaction.</summary>
internal static class RevivalRules
{
    internal static long Count(MasterEntity master, Config.Death rule)
    {
        return Materials(rule, TownProducts.current).Sum(id => master.GetResourceValue(id));
    }

    internal static Config.Death For(HeroDeath death)
    {
        return Config.Excel.deathConfig.Values.First(rule => rule.Reason == death.cause);
    }

    internal static IEnumerable<int> Materials(Config.Death rule, TownProducts catalog)
    {
        if (rule.ItemId > 0)
            yield return rule.ItemId;

        if (rule.CostType == "Food")
        {
            foreach (var meal in catalog.foods)
                yield return meal.bagId;
        }
    }
}
