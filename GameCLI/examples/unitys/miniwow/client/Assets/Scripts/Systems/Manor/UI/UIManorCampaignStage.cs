using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Projects one stage and registers the guide only for the first displayed challenge.</summary>
public sealed class UIManorCampaignStage : UIWidget<VMManorCampaignStage>
{
    /// <summary>Reusable source challenge.</summary>
    [SerializeField]
    private TaskGuideTarget guide;

    /// <summary>Normal badge and special chapter title variants.</summary>
    [SerializeField]
    private GameObject[] variants;

    /// <summary>Short name, two titles, enemy power, population and bonus.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Original item frame and icon pairs.</summary>
    [SerializeField]
    private Image[] prizes;

    /// <summary>Original reward amounts.</summary>
    [SerializeField]
    private Text[] quantities;

    /// <summary>Resolve exported language keys while retaining literal text.</summary>
    /// <param name="text">Exported name.</param>
    /// <returns>Visible name.</returns>
    public static string Localize(string text)
    {
        return int.TryParse(text, out int key) ? Excel.propLanguageById(key) : text;
    }

    /// <summary>Rebind all row-specific content after recycling.</summary>
    /// <returns>Whether the configured row was presented.</returns>
    protected override bool Bind()
    {
        var row = Excel.manorCampaignConfig[vm.stageId];
        guide.BindKey(vm.index == 0 ? "ManorWarLevel/ManorWarLevelMainPage/list/0/challengeBtn" : "");
        variants[0].SetActive(row.Type == 0);
        variants[1].SetActive(row.Type == 1);
        labels[0].text = Localize(row.ShortName);
        labels[1].text = labels[2].text = Localize(row.Name);
        labels[3].text = row.CombatPower.ToString();
        labels[4].text = row.Pop > 0 ? string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_POP), row.Pop) : "";
        labels[5].text = vm.benefit;
        for (int i = 0; i < quantities.Length; i++)
        {
            prizes[i * 2].sprite = vm.borders[i];
            prizes[i * 2 + 1].sprite = vm.icons[i];
            quantities[i].text = row.RewardAmounts[i].ToString();
        }

        return true;
    }

    /// <summary>Detach list metadata when closing.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
