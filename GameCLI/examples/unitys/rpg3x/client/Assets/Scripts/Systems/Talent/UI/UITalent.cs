using System.Collections.Generic;
using Config;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Original four-column talent tree for the selected roster entry.</summary>
[Config("Assets/Data/Widgets/Talent/UITalent.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UITalent : UIWidget<VMTalent>
{
    /// <summary>One-based configuration positions stored in numerical order.</summary>
    public UITalentSlot[] slots;

    /// <summary>Original reset label.</summary>
    public Text resetLabel;

    /// <summary>Original close label.</summary>
    public Text closeLabel;

    /// <summary>Displayed hero snapshot.</summary>
    private HeroData hero;

    /// <summary>Position to talent identity.</summary>
    private Dictionary<int, int> tree;

    /// <summary>Localized text from the original footer.</summary>
    private string resetText;

    /// <summary>Original return button label.</summary>
    private string closeText;

    /// <summary>Confirm a refund using the existing two buttons.</summary>
    private bool confirming;

    /// <summary>Build only the configured nodes and visual links.</summary>
    /// <param name="entry">Selected hero.</param>
    public void Show(HeroEntity entry)
    {
        hero = entry.Capture();
        tree = entry.GetTalentSlots();
        foreach (var slot in slots)
            slot.gameObject.SetActive(false);

        foreach (var pair in tree)
        {
            var slot = slots[pair.Key - 1];
            slot.gameObject.SetActive(true);
            slot.BindTalent(pair.Value, () => Learn(pair.Value));
        }

        var links = Excel.characterConfig[hero.configurationId].TalentLinks;
        if (!string.IsNullOrEmpty(links))
        {
            foreach (var link in JsonConvert.DeserializeObject<int[][]>(links))
                slots[link[0] - 1].Link(slots[link[1] - 1]);
        }

        Refresh(hero);
    }

    /// <summary>Refresh every prerequisite after a server reply.</summary>
    /// <param name="data">Committed hero snapshot.</param>
    public void Refresh(HeroData data)
    {
        if (data.heroId != hero.heroId)
            return;

        hero = data;
        foreach (var pair in tree)
            slots[pair.Key - 1].Refresh(hero, pair.Value);

        Confirm(false);
    }

    /// <summary>Explain a rejected request in the point label.</summary>
    /// <param name="message">Localized feedback key.</param>
    /// <param name="args">Formatting arguments.</param>
    /// <returns>False because the action was not applied.</returns>
    public bool Feedback(int message, params object[] args)
    {
        CancelInvoke(nameof(ShowPoints));
        vm.Points = CommonText.Get(message, args);

        Invoke(nameof(ShowPoints), 2f);

        return false;
    }

    /// <summary>Bind the original footer.</summary>
    /// <returns>True when the action was accepted.</returns>
    protected override bool Bind()
    {
        resetText = resetLabel.text;
        closeText = closeLabel.text;
        vm.CloseClick = button => confirming ? Confirm(false) : Send(new ReqCloseTalent());
        vm.ResetClick = button => confirming ? Submit(0, true) : Confirm(true);

        return true;
    }

    /// <summary>Preview the refundable points before sending a reset.</summary>
    /// <param name="active">Whether to show refund confirmation.</param>
    /// <returns>True when the action was accepted.</returns>
    private bool Confirm(bool active)
    {
        if (active && TalentRules.Spent(hero) == 0)
            return Feedback(Excel.TALENT_EMPTY);

        CancelInvoke(nameof(ShowPoints));
        confirming = active;
        resetLabel.text = active ? CommonText.Get(Excel.TALENT_OK) : resetText;
        closeLabel.text = active ? CommonText.Get(Excel.TALENT_BACK) : closeText;
        if (active)
            vm.Points = CommonText.Get(Excel.TALENT_CLEAR, TalentRules.Spent(hero));
        else
            ShowPoints();

        return true;
    }

    /// <summary>Learn a single configured rank.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    private void Learn(int id)
    {
        if (confirming)
            Confirm(false);

        int error = TalentRules.Check(hero, id);
        if (error == Excel.TALENT_LOCKED)
        {
            var group = Newtonsoft.Json.Linq.JArray.Parse(Excel.talentConfig[id].Condition);
            var condition = group[1][0];
            if ((int)condition[1] == (int)UnitProperty.Talent)
            {
                Feedback(Excel.TALENT_REQUIRE, (int)condition[3]);

                return;
            }
        }

        if (error == 0)
            Submit(id, false);
        else
            Feedback(error);
    }

    /// <summary>Send the intention without changing local ranks.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <param name="reset">Whether to refund all ranks.</param>
    /// <returns>True when the action was accepted.</returns>
    private bool Submit(int id, bool reset)
    {
        return Send(new ReqAllocateTalent { heroId = hero.heroId, talentId = id, reset = reset });
    }

    /// <summary>Restore the point balance.</summary>
    private void ShowPoints()
    {
        vm.Points = CommonText.Get(Excel.TALENT_POINTS, TalentRules.Remaining(hero));
    }
}
