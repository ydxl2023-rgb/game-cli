using System;
using System.IO;
using System.Reflection;
using Oathx.Entity;
using UnityEngine;

/// <summary>Supplement only the current isolated test profile using the existing GM balance API.</summary>
public static class RelicStarSupply
{
    /// <summary>Refuse an already consumed balance or any other namespace.</summary>
    /// <param name="expected">Last observed star stone count.</param>
    /// <param name="amount">Requested top up.</param>
    /// <returns>Whether the audited village transaction succeeded.</returns>
    public static bool SupplyStars(int expected, int amount)
    {
        var root = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/GameCLI/RelicSystem/isolated-113-ui"));
        var conversion = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/GameCLI/RelicSystem/isolated-113-convert"));
        var directory = Path.GetFullPath(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"));
        if (!MiniwowStore.isolated || (!string.Equals(root, directory, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(conversion, directory, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(Path.Combine(Path.GetDirectoryName(root), "isolated-closeout-slider"), directory, StringComparison.OrdinalIgnoreCase))
            || expected < 0 || amount <= 0 || amount > 500)
            throw new InvalidOperationException("Expected the isolated MW-079 checkpoint.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var credit = typeof(HomeVillageEntity).GetMethod("CreditGmBalance", BindingFlags.Instance | BindingFlags.NonPublic);

        return (bool)credit.Invoke(village, new object[] { false, 190009, (long)expected, amount });
    }
}
