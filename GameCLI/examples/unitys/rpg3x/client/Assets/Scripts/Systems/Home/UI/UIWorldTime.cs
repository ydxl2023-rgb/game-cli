using Oathx.Battle;
using Oathx.Widget;

/// <summary>Reusable display of the logical world calendar.</summary>
[Config("Assets/Data/Widgets/Home/UIWorldTime.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed class UIWorldTime : UIWidget<VMWorldTime>
{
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
        int phase = value.phase switch
        {
            WorldDayPhase.Day => Config.Excel.HOME_PHASE_DAY,
            WorldDayPhase.Dusk => Config.Excel.HOME_PHASE_DUSK,
            _ => Config.Excel.HOME_PHASE_NIGHT
        };
        vm.WorldTimeText = CommonText.Get(Config.Excel.HOME_WORLD_TIME, value.year, value.month,
            value.day, value.hour, value.minute, CommonText.Get(season), CommonText.Get(phase));

        return true;
    }

}
