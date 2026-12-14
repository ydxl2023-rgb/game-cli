using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reads actual instantiated controls after layout, without altering production state.</summary>
public static class IdleObserver
{
    /// <summary>Records active geometry, labels and enabled state on the actual canvas.</summary>
    /// <returns>Screen-space lower and upper corners in pixels.</returns>
    public static string Geometry()
    {
        var selected = new[] { "IdleFull", "IdleAmount", "Upgrade", "Duration", "Balance", "ReceiveButton",
            "InfoClick", "ReportClick", "CloseClick", "TaxSafeArea", "InfoBody", "InfoCloseClick", "Panel" };
        var roots = Object.FindObjectsOfType<UIHomeTax>().Select(view => view.transform)
            .Concat(Object.FindObjectsOfType<UIHome>().Select(view => view.transform));
        var nodes = roots.SelectMany(root => root.GetComponentsInChildren<RectTransform>(true))
            .Where(rect => selected.Contains(rect.name)).Select(rect =>
            {
                var points = new Vector3[4];
                rect.GetWorldCorners(points);
                var canvas = rect.GetComponentInParent<Canvas>(true);
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var low = RectTransformUtility.WorldToScreenPoint(camera, points[0]);
                var high = RectTransformUtility.WorldToScreenPoint(camera, points[2]);
                return new { rect.name, active = rect.gameObject.activeInHierarchy, enabled = rect.gameObject.activeSelf,
                    text = rect.GetComponent<Text>()?.text, button = rect.GetComponent<Button>()?.IsInteractable(),
                    box = new[] { low.x, low.y, high.x, high.y } };
            }).ToArray();
        return JsonConvert.SerializeObject(new { Screen.width, Screen.height, Time.frameCount, nodes });
    }

    /// <summary>Observes whether the real income module is installed and ready in Login.</summary>
    /// <returns>Whether dispatch can exercise the pre-village listener.</returns>
    public static bool IncomeReady()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var module = plugin.QuerySystem<TaxSystem>();

        return module != null && module.IsActive() && module.IsReady();
    }

    /// <summary>Dispatches an isolated early teardown event to the active system while still in Login.</summary>
    /// <returns>Preconditions, completed dispatch and remaining popup count.</returns>
    public static string EarlyClosing()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        bool ready = IncomeReady();
        bool missing = home.village == null;
        if (ready && missing)
            plugin.DispatchEvent(new HomeSessionClosing());

        return JsonConvert.SerializeObject(new
        {
            ready,
            missing,
            returned = ready && missing,
            stillMissing = home.village == null,
            pages = Object.FindObjectsOfType<UIHomeTax>().Length + Object.FindObjectsOfType<UIHomeTaxReport>().Length
                + Object.FindObjectsOfType<UIHomeTaxReward>().Length
        });
    }
}
