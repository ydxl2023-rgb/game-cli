using System;
using Newtonsoft.Json.Linq;

/// <summary>Exercises real UI-created entry retirement in the same call stack before resource completion.</summary>
public static class AcceptanceLoadingLifecycle
{
    /// <summary>Starts through the real gathering pointer and retires its actual production owner before readiness.</summary>
    /// <returns>The actual loading boundary and owner-checked close observation.</returns>
    public static string EnterAndRetire()
    {
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("The actual stage gathering control was not hit.");

        var loading = JObject.Parse(MiniwowBattleSessionProbe.RememberEntrance());
        if (!(bool)loading["wasLoading"])
            throw new InvalidOperationException("The real preparation window was missed.");

        return new JObject
        {
            ["loading"] = loading,
            ["closed"] = JObject.Parse(MiniwowBattleSessionProbe.Close())
        }.ToString();
    }
}
