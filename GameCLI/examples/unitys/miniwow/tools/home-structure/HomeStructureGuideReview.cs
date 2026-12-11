using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Widget;
using UnityEngine;

/// <summary>Declared guide regression fixture using the installed runner and unchanged exported nodes.</summary>
public static class HomeStructureGuideReview
{
    /// <summary>Starts an actual exported chain without changing any task or economy values.</summary>
    public static string Start(int id)
    {
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<TaskSystem>();
        var runner = (TaskGuideRunner)typeof(TaskSystem).GetField("guides", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(system);
        runner.Start(id);
        return MiniwowTaskGuideProbe.InspectLive();
    }

    /// <summary>Reads native target fingers and the installed guide cursor.</summary>
    public static string Inspect()
    {
        return JsonConvert.SerializeObject(new { guide = JsonConvert.DeserializeObject(MiniwowTaskGuideProbe.InspectLive()),
            targets = Object.FindObjectsOfType<TaskGuideTarget>().Select(value => new {
                key = typeof(TaskGuideTarget).GetField("targetKey", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(value),
                fingerActive = ((GameObject)typeof(TaskGuideTarget).GetField("finger", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(value)).activeInHierarchy,
                name = value.gameObject.name }).ToArray() });
    }

    /// <summary>Requests an opening then immediately cancels it via the actual main-view event.</summary>
    public static string CancelPendingTax()
    {
        var request = new TaxOpenRequested();
        XPluginUtility.FireEvent(request);
        bool readyBeforeCancel = UISystem.GetSingleton().TryGetWidget<UIHomeTax>(out var before);
        XPluginUtility.FireEvent(new HomeMainRequested());
        bool readyAfterCancel = UISystem.GetSingleton().TryGetWidget<UIHomeTax>(out var after);
        return JsonConvert.SerializeObject(new { request.accepted, readyBeforeCancel, readyAfterCancel });
    }

    /// <summary>Reopens through the production intention contract after the cancelled load.</summary>
    public static bool OpenTax()
    {
        var request = new TaxOpenRequested();
        XPluginUtility.FireEvent(request);
        return request.accepted;
    }
}
