using System.Collections.Generic;
using Config;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One hero's three specializations share the same point budget.</summary>
[Config("Assets/Data/Widgets/Talent/UITalent.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UITalent : UIWidget<VMTalent>
{
    [SerializeField]
    private HeroBook book;

    [SerializeField]
    private Button[] tabs;

    [SerializeField]
    private Button[] cells;

    [SerializeField]
    private Sprite activeTab;

    [SerializeField]
    private Sprite normalTab;

    [SerializeField]
    private Texture2D[] sheets;

    [SerializeField]
    private Button reset;

    private HeroData hero;
    private Dictionary<int, int> slots;
    private int branch;
    private int selected;
    private bool confirming;

    /// <summary>Open the first branch of an unlocked hero.</summary>
    public void Show(HeroEntity entry)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        book.Roster(master, entry.heroId, Show);
        slots = entry.GetTalentSlots();
        hero = entry.Capture();

        SelectBranch(0);
    }

    /// <summary>Ignore replies for another roster selection.</summary>
    public void Refresh(HeroData data)
    {
        if (data.heroId == hero.heroId)
        {
            hero = data;
            Draw();
        }
    }

    /// <summary>Show server errors until the next selection.</summary>
    public bool Feedback(int message, params object[] args)
    {
        vm.Points = CommonText.Get(message, args);

        return false;
    }

    /// <summary>Use the existing request path for both allocation and reset.</summary>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqCloseTalent>;
        vm.ResetClick = button => Confirm();

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => SelectBranch(index));
        }

        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            cells[i].onClick.AddListener(() =>
            {
                selected = slots[branch * cells.Length + index + 1];
                Draw();
            });
        }

        return true;
    }

    /// <summary>Branch slots use the original four by seven layout.</summary>
    private void SelectBranch(int index)
    {
        branch = index;
        selected = slots[branch * cells.Length + 1];

        Draw();
    }

    /// <summary>Render ranks, local requirements and the next effect from the same snapshot.</summary>
    private void Draw()
    {
        confirming = false;
        int spent = TalentRules.Spent(hero);
        int balance = TalentRules.Remaining(hero);
        vm.Points = CommonText.Get(Excel.BOOK_POINTS, balance, spent + balance);
        reset.interactable = spent > 0;
        reset.GetComponentInChildren<Text>().text = CommonText.Get(Excel.BOOK_RESET);

        for (int i = 0; i < tabs.Length; i++)
        {
            int first = slots[i * cells.Length + 1];
            var name = CommonText.Get(TalentRules.Rule(first)[3]);
            tabs[i].image.sprite = i == branch ? activeTab : normalTab;
            tabs[i].GetComponentInChildren<Text>().text = name + " " + TalentRules.Invested(hero, i);
        }

        foreach (var cell in cells)
            cell.gameObject.SetActive(false);

        foreach (var pair in slots)
        {
            int index = pair.Key - 1 - branch * cells.Length;
            if (index < 0 || index >= cells.Length)
                continue;

            var button = cells[index];
            int id = pair.Value;
            var config = Excel.talentConfig[id];
            int tile = TalentRules.Rule(id)[4];
            var icon = button.transform.Find("Icon").GetComponent<RawImage>();

            button.gameObject.SetActive(true);
            button.image.color = id == selected ? new Color32(255, 184, 38, 255) : new Color32(117, 76, 41, 255);
            icon.texture = System.Array.Find(sheets, value => value.name == config.Icon);
            icon.uvRect = new Rect((tile % 5 + .04f) / 5, (8 - tile / 5 + .04f) / 9, .92f / 5, .92f / 9);
            icon.color = TalentRules.Unlocked(hero, id) ? Color.white : Color.gray;
            button.transform.Find("Name").GetComponent<Text>().text = CommonText.Get(config.Name);
            button.transform.Find("Rank/Text").GetComponent<Text>().text = hero.talents[id] + "/" + TalentRules.Limit(id);
        }

        int rank = hero.talents[selected];
        int max = TalentRules.Limit(selected);
        var node = Excel.talentConfig[selected];
        var attr = Excel.talentAttrConfig[node.AttrId * 100 + Mathf.Min(rank + 1, max)];
        string message = TalentRules.Requirement(hero, selected);
        int error = TalentRules.Check(hero, selected);
        int label = rank == max ? Excel.BOOK_FULL : rank == 0 ? Excel.BOOK_LEARN : Excel.BOOK_UP;

        book.Describe(Excel.BOOK_TALENT, CommonText.Get(node.Name), CommonText.Get(Excel.BOOK_LEVEL, rank, max),
            CommonText.Get(rank == max ? Excel.BOOK_NOW : Excel.BOOK_NEXT, CommonText.GetConfigured(attr.Prompt)),
            message ?? (error == 0 ? CommonText.Get(Excel.BOOK_COST, TalentRules.cost) : CommonText.Get(error)),
            label, error == 0 ? () => Submit(false) : null);
    }

    /// <summary>Require a second explicit action before refunding all branches.</summary>
    private bool Confirm()
    {
        if (confirming)
            return Submit(true);

        confirming = true;
        reset.GetComponentInChildren<Text>().text = CommonText.Get(Excel.BOOK_CONFIRM);
        book.Describe(Excel.BOOK_TALENT, CommonText.Get(Excel.BOOK_RESET), string.Empty,
            CommonText.Get(Excel.BOOK_REFUND, TalentRules.Spent(hero)), string.Empty, Excel.BOOK_CANCEL, Draw);

        return true;
    }

    /// <summary>Send the selected rank or the full refund request.</summary>
    private bool Submit(bool refund)
    {
        return Send(new ReqAllocateTalent
        {
            heroId = hero.heroId,
            talentId = refund ? 0 : selected,
            reset = refund
        });
    }
}
