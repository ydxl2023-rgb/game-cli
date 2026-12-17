using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Displays all configured difficulties and preserves the selected identity.</summary>
[Config("Assets/Data/Widgets/ManorDungeon/UIManorDungeonSelectStage.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIManorDungeonSelectStage : UIWidget<VMManorDungeonSelectStage>
{
    /// <summary>Original common feedback strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Remaining entries and wallet values.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>View of all stage entries.</summary>
    [SerializeField]
    private ScrollRect scroll;

    /// <summary>Ticket cost under the caption.</summary>
    [SerializeField]
    private GameObject cost;

    /// <summary>Selected original difficulty.</summary>
    private int selected;

    /// <summary>Version shown to the player.</summary>
    private long revision;

    /// <summary>Display a localized denial without changing the current page.</summary>
    /// <param name="message">Translated feedback.</param>
    public void ShowTip(string message)
    {
        notice.Show(message);
    }

    /// <summary>Refresh the unlocked range and fee.</summary>
    /// <param name="state">Current realm snapshot.</param>
    public void Invalidate(MysticRealmSave state)
    {
        revision = state.revision;
        labels[0].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_TIMES), "27130c", state.exploreTimes);
        labels[1].text = state.tickets.ToString();
        labels[2].text = state.badges.ToString();
        cost.SetActive(state.exploreTimes <= 0);
        labels[3].rectTransform.anchoredPosition = new Vector2(139, state.exploreTimes <= 0 ? -30 : -50) * 1.5f;
        if (selected == 0)
            selected = state.maxMainId;

        int index = 0;
        foreach (var stage in Excel.mysticRealmMainConfig.Values.OrderBy(row => row.ID))
        {
            int id = stage.ID;
            if (index == vm.Stages.Count)
            {
                vm.Stages.Add(new VMManorDungeonStage
                {
                    StageName = int.TryParse(stage.Name, out int key) ? Excel.propLanguageById(key) : stage.Name,
                    ChooseClick = button => Select(id)
                });
            }

            var item = vm.Stages[index++];
            item.LockedName = item.StageName;
            item.Unlocked = id <= state.maxMainId;
            item.Locked = !item.Unlocked;
            item.Selected = selected == id;
            item.Normal = !item.Selected;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((selected - 1f) / (index - 1));
    }

    /// <summary>Bind the controls and initialize the list.</summary>
    /// <returns>Whether button registration succeeded.</returns>
    protected override bool Bind()
    {
        vm.CloseBtnClick = button => Submit(MysticControl.CloseBtn);
        vm.EnterBtnClick = button => Submit(MysticControl.EnterBtn);
        vm.Stages = new VList<VMManorDungeonStage>();

        return true;
    }

    /// <summary>Move the selected frame without recreating rows.</summary>
    /// <param name="id">Original difficulty.</param>
    /// <returns>Whether the selection was handled.</returns>
    private bool Select(int id)
    {
        selected = id;
        int index = 0;
        foreach (int key in Excel.mysticRealmMainConfig.Keys.OrderBy(value => value))
        {
            var item = vm.Stages[index++];
            item.Selected = key == id;
            item.Normal = !item.Selected;
        }

        return true;
    }

    /// <summary>Send the current selection to the owning system.</summary>
    /// <param name="action">Authored action.</param>
    /// <returns>Whether dispatch succeeded.</returns>
    private bool Submit(MysticControl action)
    {
        if (action == MysticControl.EnterBtn)
        {
            var item = vm.Stages[selected - 1];
            if (item.Locked)
            {
                ShowTip(string.Format(CommonText.Get(Excel.TEXT_MYSTIC_LOCKED), item.StageName));

                return false;
            }
        }

        return Send(new ReqManorExplore
        {
            page = MysticPage.SelectStage,
            control = action,
            index = selected,
            revision = revision
        });
    }
}
