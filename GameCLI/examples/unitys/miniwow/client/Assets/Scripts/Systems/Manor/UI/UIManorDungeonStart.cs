using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Displays the manor entrance and the actual advertised worker pool.</summary>
[Config("Assets/Data/Widgets/ManorDungeon/UIManorDungeonStart.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIManorDungeonStart : UIWidget<VMManorDungeonStart>
{
    /// <summary>Original common feedback strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Enter, sweep, exhausted and resume actions.</summary>
    [SerializeField]
    private Button[] actions;

    /// <summary>Story, entry count, range, growth and currency values.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Quality backgrounds in the original controller order.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Version shown to the player.</summary>
    private long revision;

    /// <summary>Display a localized denial without changing the current page.</summary>
    /// <param name="message">Translated feedback.</param>
    public void ShowTip(string message)
    {
        notice.Show(message);
    }

    /// <summary>Refresh the entry state from one committed snapshot.</summary>
    /// <param name="state">Current realm and wallet projection.</param>
    public void Invalidate(MysticRealmSave state)
    {
        revision = state.revision;
        bool resume = state.run != null;
        bool available = state.exploreTimes > 0 || state.tickets > 0;
        actions[0].gameObject.SetActive(!resume && available);
        actions[1].gameObject.SetActive(!resume && available);
        actions[2].gameObject.SetActive(!resume && !available);
        actions[3].gameObject.SetActive(resume);
        labels[0].text = CommonText.Get(Excel.TEXT_MYSTIC_STORY);
        labels[1].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_TIMES), "ffffff", state.exploreTimes);
        var range = Excel.mysticRealmWorkerPreviewConfig.Values.Single(row =>
            row.MinDiff <= state.maxMainId && state.maxMainId <= row.MaxDiff);
        labels[2].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_RANGE), range.MinDiff, range.MaxDiff);
        var manor = Excel.manorLevelConfig[state.manorLevel];
        labels[3].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_GROW),
            (manor.TalentLimit * 100).ToString("F0"));
        labels[4].text = state.tickets.ToString();
        labels[5].text = state.badges.ToString();
        vm.Workers.Clear();
        for (int i = 0; i < range.WorkerIds.Count; i++)
        {
            var worker = Excel.manorWorkerConfig[range.WorkerIds[i]];
            vm.Workers.Add(new VMManorDungeonPreview
            {
                Portrait = "Assets/Data/Widgets/Common/Icons/" +
                    worker.Icon.Substring(worker.Icon.LastIndexOf('/') + 1) + ".png",
                FrameArt = "Assets/Data/Widgets/Common/Icons/" + frames[worker.Quality].name + ".png",
                Probability = (range.Probabilities[i] / 100f).ToString("F1") + "%",
                Population = worker.PersonNum.ToString()
            });
        }
    }

    /// <summary>Connect each distinct intent once.</summary>
    /// <returns>Whether binding completed.</returns>
    protected override bool Bind()
    {
        vm.EnterBtnClick = button => Submit(MysticControl.EnterBtn);
        vm.SweepBtnClick = button => Submit(MysticControl.SweepBtn);
        vm.BlockBtnClick = button => Submit(MysticControl.BlockBtn);
        vm.BackBtnClick = button => Submit(MysticControl.BackBtn);
        vm.TipsBtnClick = button => Submit(MysticControl.TipsBtn);
        vm.WorkerTipsBtnClick = button => Submit(MysticControl.WorkerTipsBtn);
        vm.CloseBtnClick = button => Submit(MysticControl.CloseBtn);
        vm.Workers = new VList<VMManorDungeonPreview>();

        return true;
    }

    /// <summary>Dispatch an entrance action.</summary>
    /// <param name="action">Original source control.</param>
    /// <returns>Whether dispatch succeeded.</returns>
    private bool Submit(MysticControl action)
    {
        return Send(new ReqManorExplore
        {
            page = MysticPage.Start,
            control = action,
            revision = revision
        });
    }
}
