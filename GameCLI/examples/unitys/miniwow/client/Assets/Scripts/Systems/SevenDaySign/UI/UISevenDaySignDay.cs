using Oathx.Widget;
using UnityEngine;
using Excel = Config.Excel;

/// <summary>Displays a normal or special authored sign day without replacing its binding.</summary>
public sealed class UISevenDaySignDay : UIWidget<VMSevenDaySignDay>
{
    /// <summary>Original future-day opacity group, including the inspectable icon.</summary>
    [SerializeField]
    private CanvasGroup surface;

    /// <summary>Projects the current source item and controller state.</summary>
    /// <param name="day">Day reached in this response.</param>
    /// <param name="reward">Ordered source reward.</param>
    public void Invalidate(int day, SevenDaySignReward reward)
    {
        var item = Excel.taskRewardDisplayConfig[reward.itemId];
        bool hero = item.ShowType == 14;
        vm.DayTime = string.Format(CommonText.Get(Excel.TEXT_SEVEN_DAY_SIGN_DAY), reward.needDay);
        vm.DayHeroVisible = hero;
        vm.DayItemVisible = !hero;
        if (hero)
        {
            var definition = Excel.blacksmithHeroConfig[item.HeroID];
            vm.Hero = definition.HeadIconPath;
            vm.DayHeroFrame = definition.HeadFramePath;
        }
        else
        {
            vm.Icon = item.IconPath;
            vm.Frame = item.QualityFramePath;
            vm.Amount = ExploreNumberText.Format(reward.itemNum);
        }

        bool reached = reward.needDay <= day;
        surface.alpha = reached ? 1f : .7f;
        vm.Claimable = reached && reward.status == SevenDaySignStatus.Available;
        vm.Claimed = reached && reward.status == SevenDaySignStatus.Received;
        vm.Effect = vm.Claimable;
    }
}
