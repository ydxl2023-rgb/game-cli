using Config;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Current search result and its advertised resources.</summary>
public sealed class UIManorRival : UIWidget<VMManorRival>
{
    /// <summary>Only the first current neighbor owns the guide target.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Enemy pin button.</summary>
    [SerializeField]
    private GameObject pin;

    /// <summary>Original pinned and unpinned states.</summary>
    [SerializeField]
    private GameObject[] pinStates;

    /// <summary>Active raid decoration.</summary>
    [SerializeField]
    private GameObject[] raidParts;

    /// <summary>Local invitation entry.</summary>
    [SerializeField]
    private GameObject invitation;

    /// <summary>Preview slots in the original horizontal list.</summary>
    [SerializeField]
    private GameObject[] slots;

    /// <summary>Resource preview images.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Quality frames for each displayed point.</summary>
    [SerializeField]
    private Image[] borders;

    /// <summary>Quality controller sprites in source order.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Original resource icons.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Search-specific replacements aligned with the original icons.</summary>
    [SerializeField]
    private Sprite[] previews;

    /// <summary>Point level captions.</summary>
    [SerializeField]
    private Text[] levels;

    /// <summary>Release the guide before deferred row removal.</summary>
    /// <param name="model">Removed row.</param>
    public override void Unref(VM model)
    {
        if (guideTarget)
            guideTarget.BindKey(string.Empty);

        base.Unref(model);
    }

    /// <summary>Apply the source row controllers and current point list.</summary>
    /// <returns>Whether the displayed row was bound.</returns>
    protected override bool Bind()
    {
        pin.SetActive(vm.sourceIndex < 0);
        pinStates[0].SetActive(vm.starred);
        pinStates[1].SetActive(!vm.starred);
        invitation.SetActive(vm.invited && vm.sourceIndex >= 0);
        foreach (var part in raidParts)
            part.SetActive(vm.looting);

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].SetActive(i < vm.resources.Length);
            if (i >= vm.resources.Length)
                continue;

            var cfg = Excel.manorResourceConfig[vm.resources[i]];
            string key = cfg.Icon.Substring(cfg.Icon.LastIndexOf('/') + 1);
            int index = System.Array.FindIndex(artwork, sprite => sprite.name == key);
            icons[i].sprite = previews[index];
            borders[i].sprite = frames[cfg.Quality];
            levels[i].text = string.Format(CommonText.Get(Excel.TEXT_MANOR_LEVEL), cfg.Level);
        }

        guideTarget.BindKey(vm.sourceIndex == 0
            ? "Manor/ManorLootPage/scrollCom/neighborCom/playerList/0/goBtn"
            : string.Empty);

        return true;
    }

    /// <summary>Release any binding still owned by this widget.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
