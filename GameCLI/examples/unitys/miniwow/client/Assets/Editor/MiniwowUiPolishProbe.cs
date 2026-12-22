using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Exercises restored UI controls through production events and actual graphic raycasts.</summary>
public static class MiniwowUiPolishProbe
{
    /// <summary>Cancels guidance while its actual target page is still closed.</summary>
    public static void CancelPendingSettlementGuide()
    {
        var action = new TaskFingerAction("Main/GuildMainPage/UpgradeBtn");
        action.Start();
        action.Cancel();
        if (action.status != TaskActionStatus.Cancelled)
            throw new System.InvalidOperationException("Pending page guide was not canceled.");
    }

    /// <summary>Checks that late target registration cannot revive canceled guidance.</summary>
    public static void ValidateCancelledSettlementGuide()
    {
        var target = TaskGuideTarget.Resolve("Main/GuildMainPage/UpgradeBtn");
        var finger = target.transform.Find("UITaskGuideFinger");
        if (finger.gameObject.activeSelf)
            throw new System.InvalidOperationException("Canceled guidance resumed after page loading.");
    }

    /// <summary>Checks original settlement requirements and rejects an unavailable upgrade through real input.</summary>
    /// <returns>The actual requirement shown by the loaded popup.</returns>
    public static string ValidateSettlement()
    {
        var home = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var before = village.Snapshot();
        var requirement = Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(text => text.name == "Requirement");
        if (!requirement.text.Contains("2-5"))
            throw new System.InvalidOperationException("The original settlement chapter requirement is missing.");

        var cost = Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(text => text.name == "Cost");
        if (cost.text != "1100")
            throw new System.InvalidOperationException("The original settlement upgrade cost is incorrect.");

        MiniwowHospitalProbe.Click("UpgradeClick");
        var after = village.Snapshot();
        if (before.settlementLevel != after.settlementLevel
            || before.items[village.configuration.GoldID] != after.items[village.configuration.GoldID])
            throw new System.InvalidOperationException("Blocked settlement upgrade changed authoritative state.");

        return requirement.text;
    }

    /// <summary>Selects a first-chapter fixture task without invoking business rewards.</summary>
    /// <param name="id">Existing task to expose in the isolated UI replay.</param>
    public static void SelectFixtureTask(int id)
    {
        var tasks = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (var task in tasks.GetTasks())
        {
            bool claimed = task.configuration.ID != id;
            task.Restore(claimed ? task.configuration.FinishValue : 0,
                claimed ? TaskStatus.Claimed : TaskStatus.Active);
        }

        XPluginUtility.FireEvent(new TaskChanged { taskId = id });
    }

    /// <summary>Validates that an applicable facility task is visible with real progress.</summary>
    /// <returns>The actual rendered task caption.</returns>
    public static string ValidateFacilityTask()
    {
        var title = Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(text => text.name == "TaskText" && text.transform.parent.name == "TaskVisible");
        if (!title.text.Contains("/"))
            throw new System.InvalidOperationException("Facility task progress is missing.");

        return title.text;
    }

    /// <summary>Loads only the separate UI fixture while Login owns the session.</summary>
    public static void UseFixture()
    {
        ApplyCheckpoint("Library/OpeningQA/ui-polish-fixture.json");
    }

    /// <summary>Restores the immutable original checkpoint without rewriting any backup file.</summary>
    public static void RestoreUser()
    {
        ApplyCheckpoint("Library/OpeningQA/ui-polish-user-checkpoint.json");
    }

    /// <summary>Checks every original value and originally absent key after teardown.</summary>
    /// <returns>Whether the three original preferences are restored exactly.</returns>
    public static bool VerifyRestored()
    {
        var checkpointData = new MiniwowCheckpoint();
        var data = JObject.Parse(File.ReadAllText("Library/OpeningQA/ui-polish-user-checkpoint.json"));
        foreach (var property in data.Properties())
        {
            if (property.Value.Type == JTokenType.Null && checkpointData.HasKey(property.Name))
                return false;

            if (property.Value.Type == JTokenType.Integer && checkpointData.GetInt(property.Name) != (int)property.Value)
                return false;

            if (property.Value.Type == JTokenType.String
                && checkpointData.GetString(property.Name) != (string)property.Value)
                return false;
        }

        return true;
    }

    /// <summary>Opens an existing facility without modifying inventory or task state.</summary>
    /// <param name="id">Configured system identity.</param>
    public static void Open(int id)
    {
        switch (id)
        {
            case 10007:
                XPluginUtility.FireEvent(new SystemActive { id = id, complete = new InnOpenRequested() });
                break;
            case 10008:
                XPluginUtility.FireEvent(new SystemActive { id = id, complete = new BlacksmithOpenRequested() });
                break;
            case 10011:
                XPluginUtility.FireEvent(new SystemActive { id = id, complete = new BattleEntryOpenRequested() });
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(id));
        }
    }

    /// <summary>Clicks the visible slider at a normalized position through its actual raycast surface.</summary>
    /// <param name="fraction">Horizontal position within the visible control.</param>
    /// <returns>The resulting native slider value.</returns>
    public static float ClickSlider(float fraction)
    {
        var slider = Object.FindObjectsByType<Slider>(FindObjectsInactive.Exclude,
            FindObjectsSortMode.None).Single();
        var rect = (RectTransform)slider.transform;
        var canvas = slider.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var local = new Vector3(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, fraction), rect.rect.center.y);
        Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(local));

        var pointer = new PointerEventData(EventSystem.current) {
            position = point,
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0
            || ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject) != slider.gameObject)
            throw new System.InvalidOperationException("Restored slider is obscured.");

        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerUpHandler);

        return slider.value;
    }

    /// <summary>Inspects actual material images after asynchronous resource loading.</summary>
    /// <returns>Visible ingredient cards and their loaded assets.</returns>
    public static string Materials()
    {
        var cards = Object.FindObjectsByType<UIBlacksmithMaterial>(FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
        var rows = new JArray();
        foreach (var card in cards)
        {
            var icon = card.GetComponentsInChildren<Image>().Single(item => item.name == "Icon");
            var amount = card.GetComponentsInChildren<Text>().Single();
            rows.Add(new JObject {
                ["sprite"] = icon.sprite ? icon.sprite.name : null,
                ["amount"] = amount.text,
                ["width"] = ((RectTransform)card.transform).rect.width,
                ["font"] = amount.font.name
            });
        }

        return rows.ToString();
    }

    /// <summary>Applies a dedicated checkpoint only after Home is fully unloaded.</summary>
    /// <param name="path">Explicit test or immutable original checkpoint.</param>
    private static void ApplyCheckpoint(string path)
    {
        var checkpointData = new MiniwowCheckpoint();
        if (Object.FindObjectsByType<UIHome>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 0)
            throw new System.InvalidOperationException("Return to Login before applying a UI checkpoint.");

        var data = JObject.Parse(File.ReadAllText(path));
        foreach (var property in data.Properties())
        {
            if (property.Value.Type == JTokenType.Null)
                checkpointData.DeleteKey(property.Name);
            else if (property.Value.Type == JTokenType.Integer)
                checkpointData.SetInt(property.Name, (int)property.Value);
            else
                checkpointData.SetString(property.Name, (string)property.Value);
        }

        checkpointData.Save();
    }
}
