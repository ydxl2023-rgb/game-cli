using System;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original three-tab statistic popup projected from frozen per-effect totals.</summary>
public sealed class UIBattleStatistics : UIWidget<VMBattleStatistics>
{
    /// <summary>Existing product screenshot owner for the original BlurBG loader.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Original selected-button controller images in category order.</summary>
    [SerializeField]
    private GameObject[] selectedTabs;

    /// <summary>Original idle-button controller images in category order.</summary>
    [SerializeField]
    private GameObject[] idleTabs;

    /// <summary>Original button labels receiving their selected controller colors.</summary>
    [SerializeField]
    private Text[] tabLabels;

    /// <summary>Original button-label outline controller targets.</summary>
    [SerializeField]
    private Outline[] tabOutlines;

    /// <summary>Original category artwork paths authored from the exact native source catalog.</summary>
    [SerializeField]
    private string[] barPaths;

    /// <summary>Detached member totals for this visible popup.</summary>
    private BattleHeroStatistic[] members;

    /// <summary>Releases dynamic rows before native binding ownership ends.</summary>
    /// <param name="model">Current model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
            while (vm.Rows.Count > 0)
                vm.Rows.RemoveAt(vm.Rows.Count - 1);

        base.Unref(model);
        backdrop.Release();
        members = null;
    }

    /// <summary>Opens only a read-only projection of the selected recorded team.</summary>
    /// <param name="lane">Frozen team.</param>
    public void Show(FightLane lane)
    {
        if (GetVM() != null)
            Unref(GetVM());
        members = BattleSettlementProjection.Statistics(lane);
        gameObject.SetActive(true);
        if (!Ref(new VMBattleStatistics()))
            throw new InvalidOperationException("Native statistics Metadata could not bind.");

        Select(BattleStatisticKind.Damage);
        backdrop.Capture(null);
    }

    /// <summary>Creates original tab actions without gameplay messages.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.Rows = new VList<VMBattleStatisticHero>();
        vm.DamageClick = button => Select(BattleStatisticKind.Damage);
        vm.TakenClick = button => Select(BattleStatisticKind.Taken);
        vm.HealingClick = button => Select(BattleStatisticKind.Healing);
        vm.CloseClick = OnClose;

        return true;
    }

    /// <summary>Reads the original total percentage and maximum-normalized bar values.</summary>
    /// <param name="kind">Original tab category.</param>
    /// <returns>Whether the tab was accepted.</returns>
    private bool Select(BattleStatisticKind kind)
    {
        for (int index = 0; index < selectedTabs.Length; index++)
        {
            bool selected = index == (int)kind;
            selectedTabs[index].SetActive(selected);
            idleTabs[index].SetActive(!selected);
            tabLabels[index].color = selected ? new Color32(255, 248, 230, 255) : new Color32(39, 19, 12, 255);
            tabOutlines[index].effectColor = selected ? new Color32(108, 52, 41, 255) : new Color32(183, 145, 100, 255);
        }

        while (vm.Rows.Count > 0)
            vm.Rows.RemoveAt(vm.Rows.Count - 1);

        long total = Math.Max(1, members.Sum(member => member.Read(kind)));
        long maximum = Math.Max(1, members.Select(member => member.Read(kind)).DefaultIfEmpty().Max());
        foreach (var member in members)
        {
            var hero = Config.Excel.blacksmithHeroConfig[member.participant.modelId];
            long value = member.Read(kind);
            vm.Rows.Add(new VMBattleStatisticHero {
                Head = hero.HeadIconPath,
                Frame = hero.HeadFramePath,
                Name = CommonText.Get(hero.NameTextID),
                Number = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_NUMBER),
                    value, (value * 100d / total).ToString("F0")),
                Bar = barPaths[(int)kind],
                targetRatio = (float)value / maximum
            });
        }

        return true;
    }

    /// <summary>Closes this local popup and its live row animations.</summary>
    /// <param name="button">Original close button.</param>
    /// <returns>Whether closing succeeded.</returns>
    private bool OnClose(Button button)
    {
        Unref(vm);
        gameObject.SetActive(false);

        return true;
    }
}
