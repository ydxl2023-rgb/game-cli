using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
/// <summary>Independent live reward presentation observations and declared view replays, outside product Assets.</summary>
public static class TaskRewardFlowReviewObserver
{
    /// <summary>Reads page ownership, transient children, exact sprites and captions without advancing them.</summary>
    /// <returns>Actual current reward presentation state.</returns>
    public static string Snapshot()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHome>();
        if (!page)
            return JsonConvert.SerializeObject(new { exists = false });

        var root = Read<RectTransform>(page, "rewardRoot");
        var template = Read<Image>(page, "rewardIcon");
        var caption = Read<Text>(page, "rewardCaption");
        var pending = Read<object>(page, "pendingRewards");
        var instances = Read<IList>(page, "rewardInstances");
        return JsonConvert.SerializeObject(new {
            exists = true,
            instance = page.GetInstanceID(),
            playback = Read<Coroutine>(page, "rewardPlayback") != null,
            queue = (int)pending.GetType().GetProperty("Count").GetValue(pending),
            tracked = instances.Count,
            rootChildren = root.childCount,
            covered = Read<bool>(page, "rewardsCovered"),
            rootActive = root.gameObject.activeInHierarchy,
            icons = root.GetComponentsInChildren<Image>(true).Where(image => image != template).Select(image => new {
                image.name, active = image.gameObject.activeInHierarchy && image.enabled,
                path = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                guid = image.sprite ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(image.sprite)) : null
            }),
            captions = root.GetComponentsInChildren<Text>(true).Where(text => text != caption).Select(text => new {
                text.name, text.text, active = text.gameObject.activeInHierarchy && text.enabled
            })
        });
    }

    /// <summary>Replays an already paid configuration only in the existing view, without a claim or inventory write.</summary>
    /// <param name="taskId">Existing task configuration used as a declared presentation boundary.</param>
    /// <returns>Whether one existing page received the view-only replay.</returns>
    public static bool Replay(int taskId)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHome>();
        if (!page)
            return false;

        page.PlayTaskRewards(Config.Excel.taskConfig[taskId]);

        return true;
    }

    /// <summary>Retries a duplicate claim after its original durable receipt.</summary>
    /// <returns>True when the duplicate business intention was delivered.</returns>
    public static bool DuplicateClaim()
    {
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = 60325 });

        return true;
    }

    /// <summary>Reads a named authored private field without replacing production state.</summary>
    /// <typeparam name="T">Actual stored field type.</typeparam>
    /// <param name="owner">Current UI page.</param>
    /// <param name="name">Existing field name.</param>
    /// <returns>Actual field value.</returns>
    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

        return (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }
}
