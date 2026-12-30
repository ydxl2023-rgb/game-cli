using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Configured hero tree with a shared allocation budget.</summary>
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

    [SerializeField]
    private Button refund;

    [SerializeField]
    private Button recommend;

    [SerializeField]
    private Text suggestion;

    [SerializeField]
    private GameObject connectors;

    private RectTransform linksRoot;
    private int linksOwner;
    private HeroData hero;
    private Dictionary<int, int> slots;
    private int branch;
    private int selected;
    private bool confirming;
    private bool preview;
    private int clickedTalent;
    private int shownLesson;
    private string normalSuggestion;

    /// <summary>Point at the configured cell before offering the real learn button.</summary>
    internal RectTransform LessonTarget(int heroId, int lesson)
    {
        if (preview || hero == null || hero.heroId != heroId || confirming)
            return null;

        if (shownLesson != lesson)
        {
            if (lesson != 0 && clickedTalent == 0 && selected != lesson)
            {
                selected = lesson;
                Draw();
            }

            shownLesson = lesson;
            suggestion.text = lesson == 0 ? normalSuggestion
                : CommonText.Get(Excel.GUARD_GUIDE, hero.level, CommonText.Get(Excel.talentConfig[lesson].Name));
        }

        if (lesson == 0)
            return null;

        if (clickedTalent == lesson && selected == lesson && book.actionTarget.gameObject.activeInHierarchy)
            return book.actionTarget;

        foreach (var slot in slots)
        {
            if (slot.Value == lesson)
                return (RectTransform)cells[slot.Key - 1].transform;
        }

        return null;
    }

    /// <summary>Inspect a configured tree without creating a persistent hero.</summary>
    internal void Preview(int characterId)
    {
        preview = true;
        book.Preview(characterId);
        slots = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int, int>>(Excel.characterConfig[characterId].Talents);
        hero = new HeroData { configurationId = characterId, level = 1 };
        foreach (int id in slots.Values)
            hero.talents[id] = 0;

        SelectBranch(0);
    }

    /// <summary>Open the first branch of an unlocked hero.</summary>
    public void Show(HeroEntity entry)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        book.Roster(master, entry.heroId, Show);
        clickedTalent = 0;
        slots = entry.GetTalentSlots();
        hero = entry.Capture();

        SelectBranch(0);
    }

    /// <summary>Ignore replies for another roster selection.</summary>
    public void Refresh(HeroData data)
    {
        if (!preview && data.heroId == hero.heroId)
        {
            hero = data;
            clickedTalent = 0;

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
        refund.onClick.AddListener(() => Submit(false, TalentAction.Refund));
        recommend.onClick.AddListener(() => Submit(false, TalentAction.Recommend));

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
                clickedTalent = selected;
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

    private int Title()
    {
        if (TalentRules.Contracts.TryGetValue(hero.configurationId, out var rule) && rule.specializationTitle != 0)
            return rule.specializationTitle;

        return TalentRules.SingleTree(hero.configurationId) ? TalentRules.Rule(slots[1])[3] : Excel.BOOK_TALENT;
    }

    /// <summary>Reuse the existing shaft and tip artwork for the companion prerequisites.</summary>
    private void ShowConnections()
    {
        connectors.SetActive(hero.configurationId == Excel.CHAR_WARRIOR);
        bool show = TalentRules.CompanionTree(hero.configurationId);
        if (linksRoot)
        {
            linksRoot.gameObject.SetActive(show);
            if (!show || linksOwner == hero.configurationId)
                return;

            linksRoot.gameObject.SetActive(false);
            Destroy(linksRoot.gameObject);
        }

        if (!show)
            return;

        linksOwner = hero.configurationId;
        linksRoot = new GameObject("TalentLinks", typeof(RectTransform)).GetComponent<RectTransform>();
        linksRoot.SetParent(connectors.transform.parent, false);
        linksRoot.SetSiblingIndex(connectors.transform.GetSiblingIndex());
        var line = connectors.GetComponentInChildren<Image>(true);
        var arrow = connectors.GetComponentInChildren<RawImage>(true);
        var links = Newtonsoft.Json.JsonConvert.DeserializeObject<int[][]>(Excel.characterConfig[hero.configurationId].TalentLinks);
        foreach (var pair in links)
        {
            var start = cells[slots.First(value => value.Value == pair[0]).Key - 1].GetComponent<RectTransform>().anchoredPosition;
            var end = cells[slots.First(value => value.Value == pair[1]).Key - 1].GetComponent<RectTransform>().anchoredPosition;
            var tip = Instantiate(arrow, linksRoot).rectTransform;
            tip.localRotation = Quaternion.identity;
            if (Mathf.Approximately(start.y, end.y))
            {
                float direction = Mathf.Sign(end.x - start.x);
                var head = end - Vector2.right * (direction * 72f);
                Segment(start + Vector2.right * (direction * 60f), head);
                tip.anchoredPosition = head;
                tip.localRotation = Quaternion.Euler(0, 0, direction * 90f);

                continue;
            }

            var from = start + Vector2.down * 101f;
            var to = end + Vector2.up * 88f;
            if (!Mathf.Approximately(start.x, end.x))
            {
                float gutter = start.x + Mathf.Sign(end.x - start.x)
                    * Mathf.Abs(cells[1].GetComponent<RectTransform>().anchoredPosition.x
                        - cells[0].GetComponent<RectTransform>().anchoredPosition.x) * .5f;
                from = new Vector2(gutter, start.y);
                Segment(start, from);
                Segment(from, new Vector2(gutter, to.y));
                from = new Vector2(gutter, to.y);
            }

            Segment(from, to);
            tip.anchoredPosition = new Vector2(end.x, end.y + 74f);
        }

        void Segment(Vector2 start, Vector2 end)
        {
            var shaft = Instantiate(line, linksRoot).rectTransform;
            shaft.sizeDelta = new Vector2(Mathf.Max(6, Mathf.Abs(start.x - end.x)),
                Mathf.Max(6, Mathf.Abs(start.y - end.y)));
            shaft.anchoredPosition = (start + end) * .5f;
        }
    }

    /// <summary>Render ranks, local requirements and the next effect from the same snapshot.</summary>
    private void Draw()
    {
        confirming = false;
        int spent = TalentRules.Spent(hero);
        int balance = TalentRules.Remaining(hero);
        bool single = TalentRules.SingleTree(hero.configurationId);
        reset.gameObject.SetActive(!preview);
        refund.gameObject.SetActive(!preview);
        vm.Points = preview ? TalentRules.Contracts[hero.configurationId].heroName + " · 天赋预览"
            : single ? CommonText.Get(Excel.GUARD_POINTS, spent, spent + balance, balance)
            : CommonText.Get(Excel.BOOK_POINTS, balance, spent + balance);
        refund.interactable = TalentRules.CanRefund(hero, selected);
        refund.GetComponentInChildren<Text>().text = CommonText.Get(Excel.GUARD_BACK);
        recommend.gameObject.SetActive(single && !preview);
        suggestion.gameObject.SetActive(single && !preview);
        ShowConnections();

        if (single && !preview)
        {
            int next = balance > 0 ? TalentRules.Next(hero) : 0;
            recommend.interactable = next != 0;
            recommend.GetComponentInChildren<Text>().text = CommonText.Get(Excel.GUARD_RECOMMEND);
            shownLesson = 0;
            normalSuggestion = next == 0 ? CommonText.Get(Excel.GUARD_DONE)
                : CommonText.Get(Excel.GUARD_TIP, CommonText.Get(Excel.talentConfig[next].Name));
            suggestion.text = normalSuggestion;
        }

        reset.interactable = spent > 0;
        reset.GetComponentInChildren<Text>().text = CommonText.Get(Excel.BOOK_RESET);

        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].gameObject.SetActive(!single);
            if (single)
                continue;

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
            var rule = TalentRules.Rule(id);
            int tile = rule[4];
            var icon = button.transform.Find("Icon").GetComponent<RawImage>();

            button.gameObject.SetActive(true);
            button.image.color = id == selected ? new Color32(28, 115, 98, 255)
                : hero.talents[id] == TalentRules.Limit(id) ? new Color32(200, 145, 58, 255)
                : new Color32(114, 95, 72, 255);
            var marker = button.transform.Find("Marker");
            marker.gameObject.SetActive(rule.Length > 5 && rule[5] == 1);
            var manual = marker.GetComponentInChildren<Text>(true);
            manual.text = CommonText.Get(Excel.GUARD_MANUAL);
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

        book.Describe(Title(), CommonText.Get(node.Name), CommonText.Get(Excel.BOOK_LEVEL, rank, max),
            CommonText.Get(rank == max ? Excel.BOOK_NOW : Excel.BOOK_NEXT, CommonText.GetConfigured(attr.Prompt)),
            message ?? (preview || rank == max ? string.Empty : error == 0 ? CommonText.Get(Excel.BOOK_COST, TalentRules.cost) : CommonText.Get(error)),
            label, !preview && error == 0 ? () => Submit(false) : null);
    }

    /// <summary>Require a second explicit action before refunding all branches.</summary>
    private bool Confirm()
    {
        if (confirming)
            return Submit(true);

        confirming = true;
        recommend.interactable = false;
        refund.interactable = false;
        reset.GetComponentInChildren<Text>().text = CommonText.Get(Excel.BOOK_CONFIRM);
        book.Describe(Title(), CommonText.Get(Excel.BOOK_RESET), string.Empty,
            CommonText.Get(Excel.BOOK_REFUND, TalentRules.Spent(hero)), string.Empty, Excel.BOOK_CANCEL, Draw);

        return true;
    }

    /// <summary>Send the selected rank or the full refund request.</summary>
    private bool Submit(bool refund, TalentAction action = TalentAction.Learn)
    {
        return Send(new ReqAllocateTalent
        {
            heroId = hero.heroId,
            talentId = refund || action == TalentAction.Recommend ? 0 : selected,
            action = action,
            reset = refund
        });
    }
}
