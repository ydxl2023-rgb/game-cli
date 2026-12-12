using System;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The original random-dungeon result page, distinct from fixed Boss settlement.</summary>
public sealed class UIBattleRandomOutcome : UIWidget<VMBattleRandomOutcome>
{
    /// <summary>Original dead, victorious and surviving defeated member-artwork paths in source order.</summary>
    [SerializeField]
    private string[] memberStatusPaths;

    /// <summary>Current result-page close bridge to the unique battle runtime.</summary>
    private Action close;

    /// <summary>Removes each team while native nested-list ownership is still active.</summary>
    /// <param name="model">Current model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
            while (vm.Teams.Count > 0)
                vm.Teams.RemoveAt(vm.Teams.Count - 1);

        base.Unref(model);
        close = null;
    }

    /// <summary>Populates actual accepted team income, members and drops.</summary>
    /// <param name="report">Already settled frozen report.</param>
    /// <param name="onClose">Runtime-owned return intent.</param>
    /// <param name="statistics">Read-only team-statistic display.</param>
    public void Show(FightReport report, Action onClose, Action<int> statistics)
    {
        if (GetVM() != null)
            Unref(GetVM());
        close = onClose;
        gameObject.SetActive(true);
        if (!Ref(new VMBattleRandomOutcome()))
            throw new InvalidOperationException("Native random-result Metadata could not bind.");

        var context = report.settlement;
        var entry = Config.Excel.battleEntryConfig[report.stageId];
        vm.Title = context == null ? CommonText.Get(entry.TitleTextID) : CommonText.Get(context.mapNameTextId);
        vm.HasGold = context?.teamResults?.Count > 0;
        vm.Gold = (context?.teamResults?.Sum(team => (long)team.grossGold) ?? 0).ToString();
        var lanes = report.formation.OrderBy(lane => lane.displayOrder).ToArray();
        for (int index = 0; index < lanes.Length; index++)
        {
            int selected = index;
            var lane = lanes[index];
            var income = context?.teamResults?.SingleOrDefault(team => team.laneNumber == lane.number);

            var model = new VMBattleRandomTeam {
                Title = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM_HEADER), lane.number),
                Heroes = new VList<VMBattleRandomHero>(), Items = new VList<VMBattleSettlementItem>(),
                StatisticsClick = button => ShowStatistics(statistics, selected), entranceDelay = index * .3f + .2f
            };

            var roster = lane.GetMembers();
            for (int member = 0; member < roster.Length; member++)
            {
                var hero = Config.Excel.blacksmithHeroConfig[roster[member].modelId];
                bool alive = lane.FinalHealth(roster[member].instanceId) > 0;
                string status = !alive ? memberStatusPaths[0] : (lane.won ?? lane.RemainingHealth() > 0)
                    ? memberStatusPaths[1] : memberStatusPaths[2];
                model.Heroes.Add(new VMBattleRandomHero {
                    Head = hero.HeadIconPath, Frame = hero.HeadFramePath, Level = roster[member].level.ToString(),
                    Status = status, Captain = member == 0, Upgraded = false
                });
            }
            var drops = income?.dropItems ?? new System.Collections.Generic.List<FightReward>();
            foreach (var reward in drops.OrderByDescending(item =>
                Config.Excel.homeBuildingItemConfig[item.itemId].Quality))
            {
                var item = Config.Excel.homeBuildingItemConfig[reward.itemId];
                model.Items.Add(new VMBattleSettlementItem {
                    Icon = item.IconPath, Frame = item.QualityFramePath, Quantity = reward.amount.ToString()
                });
            }
            model.Empty = drops.Count == 0;
            vm.Teams.Add(model);
        }
    }

    /// <summary>Creates the original outside-click action and team list.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.Teams = new VList<VMBattleRandomTeam>();
        vm.CloseClick = OnClose;

        return true;
    }

    /// <summary>Opens the selected team's read-only statistic popup.</summary>
    /// <param name="show">Actual popup owner.</param>
    /// <param name="index">Frozen display index.</param>
    /// <returns>Whether the display request was accepted.</returns>
    private static bool ShowStatistics(Action<int> show, int index)
    {
        show(index);

        return true;
    }

    /// <summary>Sends the existing runtime's normal result departure intent.</summary>
    /// <param name="button">Original background return control.</param>
    /// <returns>Whether the intent was accepted by this page.</returns>
    private bool OnClose(Button button)
    {
        close?.Invoke();

        return true;
    }

}
