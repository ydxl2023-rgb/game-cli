using Config;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Render a source log cell in player or resource mode.</summary>
public sealed class UIManorLog : UIWidget<VMManorLog>
{
    /// <summary>Portrait and name for player messages.</summary>
    [SerializeField]
    private GameObject[] playerParts;

    /// <summary>Resource box and label for local rewards.</summary>
    [SerializeField]
    private GameObject[] resourceParts;

    /// <summary>Visit button, only visible for supported destinations.</summary>
    [SerializeField]
    private GameObject visit;

    /// <summary>Source resource art shared by all messages.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Actual reported item.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Resource level.</summary>
    [SerializeField]
    private Text level;

    /// <summary>Choose the matching presentation for this log record.</summary>
    /// <returns>Whether the record was rendered.</returns>
    protected override bool Bind()
    {
        bool resource = vm.resourceId > 0;
        foreach (var item in playerParts)
            item.SetActive(!resource);

        foreach (var item in resourceParts)
            item.SetActive(resource);

        visit.SetActive(vm.jump);
        if (resource)
        {
            var cfg = Excel.manorResourceConfig[vm.resourceId];
            string key = cfg.Icon.Substring(cfg.Icon.LastIndexOf('/') + 1);
            icon.sprite = System.Array.Find(artwork, sprite => sprite.name == key);
            level.text = string.Format(CommonText.Get(Excel.TEXT_MANOR_LEVEL), cfg.Level);
        }

        return true;
    }

    /// <summary>Release the binding when the log closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
