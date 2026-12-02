using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External read-only acceptance telemetry for the actual map-cell instance and clips.</summary>
public static class IndependentMapCell
{
    /// <summary>Private delivery fields inspected for source-lifecycle acceptance.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads an actual private field without modifying it.</summary>
    private static T Field<T>(object host, string name)
    {
        return (T)host.GetType().GetField(name, flags).GetValue(host);
    }

    /// <summary>Captures current captions, opacity and both animation layers.</summary>
    public static string Snapshot()
    {
        var cell = UnityEngine.Object.FindObjectOfType<BattleMapCellView>();
        var page = UnityEngine.Object.FindObjectOfType<UIBattleEntry>();
        if (!cell || !page) return JsonConvert.SerializeObject(new { present = false });
        var motion = Field<Animation>(cell, "motion");
        var entrance = motion[BattleMapCellAnimationNames.entrance];
        var idle = motion[BattleMapCellAnimationNames.idle];
        var scene = Field<Text>(cell, "sceneName");
        var stage = Field<Text>(cell, "stageName");
        var backing = Field<RectTransform>(cell, "stageBacking");
        var definition = Config.Excel.battleEntryConfig[page.DisplayedStage()];
        return JsonConvert.SerializeObject(new {
            present = true, frame = Time.frameCount, realTime = Time.realtimeSinceStartup,
            cellInstance = cell.GetInstanceID(), pageInstance = page.GetInstanceID(),
            elapsed = Field<float>(cell, "elapsed"), idleStarted = Field<bool>(cell, "idleStarted"),
            entranceTime = entrance.time, entranceEnabled = entrance.enabled, entranceLayer = entrance.layer,
            idleTime = idle.time, idleEnabled = idle.enabled, idleLayer = idle.layer,
            sceneName = scene.text, stageName = stage.text,
            expectedSceneName = CommonText.Get(definition.TitleTextID),
            expectedStageName = CommonText.Get(definition.NameTextID),
            sceneAlpha = scene.canvasRenderer.GetInheritedAlpha(),
            stageAlpha = stage.canvasRenderer.GetInheritedAlpha(),
            stagePosition = stage.rectTransform.anchoredPosition.ToString(),
            stageWidth = stage.rectTransform.rect.width, backingWidth = backing.rect.width
        });
    }

    /// <summary>Repeats the actual existing business invalidation without calling presentation Open.</summary>
    public static string Invalidate()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIBattleEntry>();
        page.Invalidate(Config.Excel.battleEntryConfig[page.DisplayedStage()], false);
        return Snapshot();
    }
}
