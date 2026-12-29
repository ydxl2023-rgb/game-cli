using System;
using System.Linq;
using Oathx.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gryphon station roster grouped by profession, with one offer per specialization.</summary>
internal sealed class UIHire : UIServicePanel
{
    private readonly TaskParameters[] offers;
    private readonly string[] jobs;
    private readonly Button[] tabs;
    private readonly Button[] rows;
    private readonly Text title;
    private readonly Text profile;
    private readonly Text condition;
    private readonly Button hire;
    private MasterEntity master;
    private TaskParameters selected;

    internal UIHire(UIHome owner, GameObject visit, int facility, Action close, Action<TaskOperation, int> trade)
        : base(owner, visit, close)
    {
        offers = TalentRules.StationOffers(facility)
            .OrderBy(rule => rule.heroConfigId).ToArray();
        jobs = offers.Select(rule => rule.job).Distinct().ToArray();
        tabs = new Button[jobs.Length];
        float width = 850f / jobs.Length;
        for (int index = 0; index < jobs.Length; index++)
        {
            string job = jobs[index];
            tabs[index] = Click(frame, job, (index - (jobs.Length - 1) * .5f) * width, 278,
                width - 4, 84, () => Select(offers.First(rule => rule.job == job)), ink);
        }

        rows = new Button[offers.GroupBy(rule => rule.job).Max(group => group.Count())];
        content.sizeDelta = new Vector2(850, rows.Length * 245);
        for (int i = 0; i < rows.Length; i++)
        {
            var rect = Box(content, "Specialist", 0, 120 + i * 245, 850, 240, Color.clear);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            rows[i] = button;
            Box(rect, "Face", -335, 120, 142, 142, Color.white).GetComponent<Image>().raycastTarget = false;
            StyleHeading(Label(rect, "", -49, 80, 354, 62, 46));
            Label(rect, "", -49, 158, 354, 54, 35);
            Label(rect, "", 206, 80, 150, 54, 34).alignment = TextAnchor.MiddleCenter;
            Label(rect, "", 352, 80, 144, 54, 32).alignment = TextAnchor.MiddleCenter;
            Label(rect, "", 270, 158, 288, 68, 34).alignment = TextAnchor.MiddleRight;
            Box(rect, "Rule", 0, 239, 850, 2, new Color32(121, 80, 42, 85));
        }

        Box(frame, "Rule", 0, 1165, 850, 2, ink);
        title = Label(frame, "", -80, 1230, 690, 64, 44);
        StyleHeading(title);

        var link = Label(frame, "天赋", 355, 1230, 140, 86, 38);
        link.name = "PreviewTalent";
        link.alignment = TextAnchor.MiddleCenter;
        link.color = new Color32(40, 85, 116, 255);
        link.raycastTarget = true;
        var preview = link.gameObject.AddComponent<Button>();
        preview.targetGraphic = link;
        preview.onClick.AddListener(() => XPluginUtility.FireEvent(new ReqOpenTalent { previewId = selected.heroConfigId }));
        Box(link.transform, "Underline", 0, 68, 78, 3, link.color).GetComponent<Image>().raycastTarget = false;

        profile = Label(frame, "", 0, 1333, 850, 130, 36);
        condition = Label(frame, "", -154, 1490, 540, 105, 34);
        hire = CounterAction("Hire", "雇佣", 278, 288, () =>
        {
            hire.interactable = false;
            trade(TaskOperation.HireHero, selected.recruitTaskId);
        });
    }

    internal void Refresh(MasterEntity player)
    {
        master = player;
        Select(selected ?? offers.FirstOrDefault(Available) ?? offers[0]);
    }

    /// <summary>Use the same resource totals as the station settlement.</summary>
    private static string Price(TaskParameters rule)
    {
        if (rule.costs.Count == 0)
            return "免费";

        return string.Join("、", rule.costs.GroupBy(cost => cost.id).Select(group =>
        {
            long amount = group.Sum(cost => cost.number);
            if (group.Key == TownProducts.current.gold)
                return amount + " 金币";

            return CommonText.Get(group.Key) + " × " + amount;
        }));
    }

    private bool Unlocked(TaskParameters rule)
    {
        return rule.openAfter == 0 || master.tasks.GetStatus(rule.openAfter) == TaskStatus.Claimed;
    }

    private bool Available(TaskParameters rule)
    {
        return rule.freeHire && master.GetRecruitedHero(rule.recruitTaskId) == null
            && Unlocked(rule) && rule.costs.GroupBy(cost => cost.id).All(group =>
                master.GetResourceValue(group.Key) - master.GetTaskReserve(group.Key) >= group.Sum(cost => cost.number));
    }

    private void Select(TaskParameters entry)
    {
        selected = entry;
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].image.color = jobs[i] == entry.job ? ink : new Color32(146, 105, 69, 255);

        var group = offers.Where(rule => rule.job == entry.job).ToArray();
        for (int i = 0; i < rows.Length; i++)
        {
            var button = rows[i];
            button.gameObject.SetActive(i < group.Length);
            if (i >= group.Length)
                continue;

            var rule = group[i];
            bool owned = master.GetRecruitedHero(rule.recruitTaskId) != null;
            button.image.color = rule == entry ? new Color32(249, 216, 151, 255) : Color.clear;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => Select(rule));
            button.transform.Find("Face").GetComponent<Image>().sprite = hud.ExpeditionPortrait(rule.heroConfigId);
            var text = button.GetComponentsInChildren<Text>();
            text[0].text = rule.heroName;
            text[1].text = rule.job + " · " + rule.specialization;
            text[2].text = rule.duty;
            bool available = Available(rule);
            text[3].text = owned ? "已雇佣" : available ? "可雇佣" : !rule.freeHire ? "剧情雇佣"
                : Unlocked(rule) ? "不足" : "未解锁";
            text[4].text = "雇佣价 " + Price(rule);
            text[3].color = available ? new Color32(59, 100, 19, 255) : ink;
        }

        var character = Config.Excel.characterConfig[entry.heroConfigId];
        var slots = Newtonsoft.Json.Linq.JObject.Parse(character.Talents);
        var finalSlot = slots.Properties().OrderByDescending(slot => int.Parse(slot.Name)).First();
        var ultimate = Config.Excel.talentConfig[(int)finalSlot.Value];
        title.text = entry.job + " · " + entry.specialization + "    终极天赋  " + CommonText.Get(ultimate.Name);
        profile.text = entry.profile;
        bool hired = master.GetRecruitedHero(entry.recruitTaskId) != null;
        string price = Price(entry);
        condition.text = hired ? "已加入队伍" : !entry.freeHire ? "完成专属剧情后加入"
            : !Unlocked(entry) ? "完成首次出征后开放" : "雇佣价格  " + price;
        hire.interactable = Available(entry);
        var caption = hire.GetComponentInChildren<Text>();
        caption.resizeTextForBestFit = true;
        caption.resizeTextMinSize = 24;
        caption.resizeTextMaxSize = 40;
        caption.text = hired ? "已雇佣" : !entry.freeHire || !Unlocked(entry) ? "雇佣"
            : entry.costs.Count == 0 ? "免费雇佣" : "雇佣 · " + price;
    }
}
