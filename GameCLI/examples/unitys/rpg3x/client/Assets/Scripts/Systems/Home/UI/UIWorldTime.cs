using Oathx.Battle;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable display of the logical world calendar.</summary>
[Config("Assets/Data/Widgets/Home/UIWorldTime.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed class UIWorldTime : UIWidget<VMWorldTime>
{
    /// <summary>Clock and date container.</summary>
    [SerializeField]
    private GameObject panel;

    /// <summary>Visible clock area reserved for the Home HUD.</summary>
    internal RectTransform clockArea => (RectTransform)panel.transform;

    /// <summary>Day, dusk and night symbols.</summary>
    [SerializeField]
    private Image phaseIcon;

    /// <summary>Clock art in calendar order.</summary>
    [SerializeField]
    private Sprite[] phases;

    /// <summary>Calendar and hour format from the prefab.</summary>
    [SerializeField]
    private Text format;

    /// <summary>Keep time progressing while the combat HUD is visible.</summary>
    public void SetVisible(bool visible)
    {
        panel.SetActive(visible);
    }

    /// <summary>Show the logical calendar without advancing time in the UI.</summary>
    /// <param name="value">Immutable world time sample.</param>
    /// <returns>Whether the HUD accepted the sample.</returns>
    public bool ShowWorldTime(WorldTime value)
    {
        if (!vm)
            return false;

        int season = value.season switch
        {
            WorldSeason.Spring => Config.Excel.HOME_SEASON_SPRING,
            WorldSeason.Summer => Config.Excel.HOME_SEASON_SUMMER,
            WorldSeason.Autumn => Config.Excel.HOME_SEASON_AUTUMN,
            _ => Config.Excel.HOME_SEASON_WINTER
        };

        phaseIcon.sprite = phases[(int)value.phase];
        vm.WorldTimeText = string.Format(format.text, value.year, value.month, value.day,
            value.hour, value.minute, CommonText.Get(season));

        if (value.daysToSeasonEnd == 0 && value.hour < 18)
            vm.WorldTimeText = $"<size=50><b>{value.hour:00}:{value.minute:00}</b></size>\n{CommonText.Get(season)}末 18时首领来袭";

        return true;
    }
}
