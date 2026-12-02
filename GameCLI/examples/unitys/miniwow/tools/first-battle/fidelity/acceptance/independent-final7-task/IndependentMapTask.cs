using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Tools-only observations and detached TaskEntity presentation samples.</summary>
public static class IndependentMapTask
{
    private static TaskEntity staged;
    private static string sample = "actual";
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Projects a detached valid task state; Claiming is an explicitly synthetic transient state.</summary>
    public static string Sample(string state, int id)
    {
        sample = state;
        if (staged != null) staged.Destroy();
        staged = null;
        if (state != "null")
        {
            staged = new TaskEntity(Config.Excel.taskConfig[id]);
            TaskStatus status = (TaskStatus)Enum.Parse(typeof(TaskStatus), state);
            staged.Restore(status == TaskStatus.Active ? 0 : staged.configuration.FinishValue,
                status == TaskStatus.Claiming ? TaskStatus.Completed : status);
            if (status == TaskStatus.Claiming)
                typeof(TaskEntity).GetField("<status>k__BackingField", flags).SetValue(staged, status);
        }
        Object.FindObjectOfType<UIBattleEntry>().InvalidateTask(staged);
        return Snapshot();
    }

    /// <summary>Returns the page to the actual tracked task without changing its state.</summary>
    public static string RestoreActual()
    {
        sample = "actual";
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var definition = Config.Excel.battleEntryConfig.Values.Single();
        Object.FindObjectOfType<UIBattleEntry>().InvalidateTask(tasks.GetTask(definition.TutorialTaskID));
        return Snapshot();
    }

    /// <summary>Reads the visible native fields and actual persistent/domain state.</summary>
    public static string Snapshot()
    {
        var page = Object.FindObjectOfType<UIBattleEntry>();
        var root = (RectTransform)typeof(UIBattleEntry).GetField("mapTaskRoot", flags).GetValue(page);
        var text = (Text)typeof(UIBattleEntry).GetField("mapTaskLabel", flags).GetValue(page);
        var backing = (Image)typeof(UIBattleEntry).GetField("mapTaskBacking", flags).GetValue(page);
        var icon = (Image)typeof(UIBattleEntry).GetField("mapTaskIcon", flags).GetValue(page);
        var tick = (Image)typeof(UIBattleEntry).GetField("mapTaskTick", flags).GetValue(page);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var live = tasks.GetTask(Config.Excel.battleEntryConfig.Values.Single().TutorialTaskID);
        var saved = home.village.Snapshot();
        var active = sample == "actual" ? live : staged;
        return JsonConvert.SerializeObject(new {
            sample, projectedId = active == null ? 0 : active.configuration.ID,
            projectedStatus = active == null ? "null" : active.status.ToString(),
            liveStatus = live.status.ToString(), liveProgress = live.progress,
            visible = root.gameObject.activeInHierarchy, selfActive = root.gameObject.activeSelf,
            text = text.text, expectedText = active == null || active.status == TaskStatus.Claimed ? "" :
                Config.Excel.propLanguageById(int.Parse(active.configuration.Description))
                + " ( " + active.progress + "/" + active.configuration.FinishValue + " )",
            font = AssetDatabase.GetAssetPath(text.font), text.fontSize, text.resizeTextForBestFit,
            color = Color(text.color), outlineOrShadowCount = text.GetComponents<Shadow>().Length,
            preferredWidth = text.preferredWidth, labelWidth = text.rectTransform.rect.width,
            rootSize = new[] { root.rect.width, root.rect.height },
            labelPosition = new[] { text.rectTransform.anchoredPosition.x, text.rectTransform.anchoredPosition.y },
            icon = new { path = AssetDatabase.GetAssetPath(icon.sprite), color = Color(icon.color),
                position = new[] { icon.rectTransform.anchoredPosition.x, icon.rectTransform.anchoredPosition.y },
                size = new[] { icon.rectTransform.rect.width, icon.rectTransform.rect.height } },
            tick = new { path = AssetDatabase.GetAssetPath(tick.sprite), selfActive = tick.gameObject.activeSelf,
                visible = tick.gameObject.activeInHierarchy,
                position = new[] { tick.rectTransform.anchoredPosition.x, tick.rectTransform.anchoredPosition.y },
                size = new[] { tick.rectTransform.rect.width, tick.rectTransform.rect.height } },
            backing = new { path = AssetDatabase.GetAssetPath(backing.sprite), type = backing.type.ToString(),
                size = new[] { backing.rectTransform.rect.width, backing.rectTransform.rect.height },
                border = new[] { backing.sprite.border.x, backing.sprite.border.y,
                    backing.sprite.border.z, backing.sprite.border.w } },
            gold = saved.items[70001], receipts = saved.fightReceipts.Count,
            durableJsonHash = Hash128.Compute(JsonConvert.SerializeObject(saved)).ToString()
        });
    }

    private static float[] Color(Color color)
    {
        return new[] { color.r, color.g, color.b, color.a };
    }
}
