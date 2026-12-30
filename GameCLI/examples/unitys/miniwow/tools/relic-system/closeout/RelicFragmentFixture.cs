using System;
using System.IO;
using System.Reflection;
using Oathx.Entity;
using UnityEngine;

/// <summary>Isolated resource assistance only. No save-file edits, rewards, draws or ownership changes.</summary>
public static class RelicFragmentFixture
{
    /// <summary>Supply one configured recipe's raw material, only before any collection transaction.</summary>
    /// <returns>The committed inventory delta.</returns>
    public static long Supply()
    {
        var expected = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/GameCLI/RelicSystem/isolated-closeout-32"));
        if (!MiniwowStore.isolated || !string.Equals(expected, Path.GetFullPath(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR")),
            StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unexpected namespace");
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
        var type = typeof(HomeVillageEntity);
        const BindingFlags methods = BindingFlags.Instance | BindingFlags.NonPublic;
        var recipe = Config.Excel.relicDefinitionConfig[30003];
        if (recipe.FragmentID != 180003 || recipe.Synthesis != 30 || village.Count(180003) != 0
            || (long)type.GetProperty("relicDrawCount",methods).GetValue(village) != 0
            || (bool)type.GetMethod("TryGetRelic",methods).Invoke(village,new object[]{30003,0,0})
            || !(bool)type.GetProperty("relicOpen",methods).GetValue(village))
            throw new InvalidOperationException("Expected an unlocked empty collection");
        var scope = Enum.Parse(type.Assembly.GetType("VillageWrite"),"Core");
        var candidate = type.GetMethod("Candidate",methods).Invoke(village,new object[]{scope});
        type.GetMethod("Add",BindingFlags.Static | BindingFlags.NonPublic,null,
            new[]{typeof(HomeVillageSave),typeof(int),typeof(long)},null).Invoke(null,new object[]{candidate,180003,30L});
        type.GetMethod("Commit",methods).Invoke(village,new[]{candidate});
        return village.Count(180003);
    }
}
