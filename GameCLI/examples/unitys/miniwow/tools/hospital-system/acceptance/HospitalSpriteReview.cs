using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Bundle.Assets;
using UnityEditor;
using UnityEngine;

/// <summary>Independent runtime resource probe through the actual XRes Sprite loader.</summary>
public static class HospitalSpriteReview
{
    /// <summary>Only external evidence, without retaining or modifying product images.</summary>
    private static readonly Dictionary<int, object> results = new Dictionary<int, object>();

    /// <summary>Starts the existing configured thirteen actual Sprite loads, including gold.</summary>
    /// <returns>Whether a fresh finite observation started.</returns>
    public static bool Begin()
    {
        if (results.Count != 0)
            return false;

        int[] identities = Enumerable.Range(77001, 6).Concat(Enumerable.Range(77101, 6))
            .Concat(new[] { 70001 }).ToArray();
        foreach (int identity in identities)
        {
            int currentId = identity;
            string path = Config.Excel.homeBuildingItemConfig[currentId].IconPath;
            results.Add(currentId, null);
            int startFrame = Time.frameCount;
            XRes.LoadAsync<Sprite>(path, value =>
            {
                results[currentId] = new
                {
                    identity = currentId,
                    path,
                    startFrame,
                    completedFrame = Time.frameCount,
                    loaded = value is Sprite,
                    actualType = value ? value.GetType().FullName : null,
                    actualPath = value ? AssetDatabase.GetAssetPath(value) : null
                };
            });
        }

        return true;
    }

    /// <summary>Reads only completed actual XRes callback results.</summary>
    /// <returns>Pending count and source-bound Sprite identities.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(new { expected = 13, pending = results.Count(row => row.Value == null),
            entries = results.Where(row => row.Value != null).Select(row => row.Value).ToArray(),
            loader = "actual XRes.LoadAsync<Sprite>; no AssetDatabase preload or fallback",
            productImageOrGameplayWrites = false });
    }
}
