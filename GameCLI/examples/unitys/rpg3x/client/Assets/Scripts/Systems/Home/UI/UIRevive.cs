using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One casualty per transaction. History is read-only.</summary>
internal sealed class UIRevive : UIServicePanel
{
    private readonly Button pending;
    private readonly Button past;
    private readonly Button submit;
    private readonly Text name;
    private readonly Text reason;
    private readonly Text cost;
    private readonly Text hint;
    private readonly Image icon;
    private readonly Action<HeroDeath> restore;
    private readonly Action<Config.Death> acquire;
    private MasterEntity master;
    private HeroDeath selected;
    private bool history;
    private long revision = -1;
    private System.Collections.Generic.IReadOnlyList<HeroDeath> snapshot;

    internal UIRevive(UIHome owner, GameObject visit, Action close, Action<HeroDeath> revive,
        Action<Config.Death> find) : base(owner, visit, close)
    {
        restore = revive;
        acquire = find;
        Label(frame, "墓地", 240, 153, 160, 60, 33).alignment = TextAnchor.MiddleRight;
        pending = Click(frame, "待复活", -215, 269, 418, 89, () => Show(false), ink);
        past = Click(frame, "死亡记录", 215, 269, 418, 89, () => Show(true), ink);
        Box(frame, "Divider", 0, 1175, 850, 2, ink);
        name = Label(frame, "", 0, 1235, 850, 64, 40);
        StyleHeading(name);
        reason = Label(frame, "", 0, 1308, 850, 60, 33);
        icon = Box(frame, "Material", -392, 1384, 62, 62, Color.white).GetComponent<Image>();
        icon.preserveAspect = true;
        cost = Label(frame, "", 42, 1384, 766, 65, 35);
        hint = Label(frame, "", -228, 1490, 394, 98, 31);
        CounterAction("Close", "关闭", 103, 173, close).image.sprite = hud.mailTemplate.secondarySprite;
        submit = CounterAction("Restore", "", 320, 207, Submit);
    }

    private void Submit()
    {
        var rule = RevivalRules.For(selected);
        if (RevivalRules.Count(master, rule) < rule.Amount)
            acquire(rule);
        else
            restore(selected);
    }

    internal void Refresh(MasterEntity player)
    {
        master = player;
        if (revision == master.revision && snapshot == master.casualties)
            return;

        revision = master.revision;
        snapshot = master.casualties;
        Show(history);
    }

    private string HeroName(int id)
    {
        var hero = master.GetHero(id);

        return hero.recruitTaskId > 0 ? CommonText.GetConfigured(TaskParameters.Read(hero.recruitTaskId).heroName) : CommonText.RoleName(master, hero);
    }

    private void Show(bool records)
    {
        if (records != history)
            content.anchoredPosition = Vector2.zero;

        history = records;
        pending.image.color = history ? new Color32(146, 114, 83, 255) : ink;
        past.image.color = history ? ink : new Color32(146, 114, 83, 255);
        while (content.childCount > 0)
        {
            var child = content.GetChild(0);
            child.SetParent(null, false);
            UnityEngine.Object.Destroy(child.gameObject);
        }

        var entries = master.casualties ?? Array.Empty<HeroDeath>();
        pending.GetComponentInChildren<Text>().text = $"待复活  {entries.Count(item => !item.revived)}";
        var list = entries.Where(item => records || !item.revived).ToArray();
        content.sizeDelta = new Vector2(850, list.Length * 162);
        selected = list.FirstOrDefault(item => item.heroId == selected?.heroId && item.stamp == selected.stamp)
            ?? list.FirstOrDefault();
        if (selected == null)
        {
            Label(content, records ? "暂无死亡记录" : "所有英雄均已平安归队", 0, 350, 830, 70, 38)
                .alignment = TextAnchor.MiddleCenter;
            name.text = reason.text = hint.text = cost.text = "";
            icon.enabled = false;
            submit.gameObject.SetActive(false);

            return;
        }

        for (int i = 0; i < list.Length; i++)
        {
            var entry = list[i];
            var rule = RevivalRules.For(entry);
            var hero = master.GetHero(entry.heroId);
            var row = Click(content, "", 0, 81 + i * 162, 850, 160, () => Select(entry), Color.clear);
            row.name = "Hero_" + entry.heroId + "_" + entry.stamp;
            var root = row.transform;
            var portrait = Box(root, "Portrait", -348, 80, 126, 126, Color.white).GetComponent<Image>();
            portrait.sprite = hud.ExpeditionPortrait(hero);
            portrait.preserveAspect = true;
            string title = HeroName(entry.heroId);
            string role = CommonText.RoleName(master, hero);
            if (title != role)
                title += "  ·  " + role;

            StyleHeading(Label(root, title, -61, 48, 390, 62, 39));
            Label(root, CommonText.GetConfigured(rule.Title), -61, 111, 390, 58, 32);
            bool ready = RevivalRules.Count(master, rule) >= rule.Amount;
            var state = Label(root, entry.revived ? "已复活" : rule.Amount == 0 ? "免费复活"
                : ready ? "可复活" : "缺材料", 294, 80, 222, 65, 35);
            state.alignment = TextAnchor.MiddleRight;
            state.color = entry.revived ? ink : ready ? new Color32(49, 104, 28, 255) : new Color32(164, 51, 25, 255);
            Box(root, "Rule", 0, 161, 850, 2, new Color(0.3f, 0.18f, 0.1f, 0.25f));
        }

        Select(selected);
    }

    private void Select(HeroDeath entry)
    {
        selected = entry;
        foreach (Transform child in content)
            child.GetComponent<Image>().color = child.name == "Hero_" + entry.heroId + "_" + entry.stamp
                ? new Color32(255, 220, 135, 150) : Color.clear;

        var rule = RevivalRules.For(entry);
        var near = Config.Excel.facilityConfig.Values.Where(site => master.IsFacilityUnlocked(site.ID)).OrderBy(site =>
            Mathf.Pow(site.X - entry.x, 2) + Mathf.Pow(site.Z - entry.z, 2)).First();
        string place = Mathf.Abs(near.X - entry.x) + Mathf.Abs(near.Z - entry.z) < 12
            ? CommonText.GetConfigured(near.Name) + "附近" : "小镇野外";
        name.text = HeroName(entry.heroId) + (entry.day > 0 ?
            $"   {place}   {entry.year}年{entry.month}月{entry.day}日 {entry.minute / 60 % 24:00}:{entry.minute % 60:00}" : "");
        string enemy = Config.Excel.characterConfig.TryGetValue(entry.killer, out var unit)
            ? CommonText.GetLegacy(unit.Name) : "";
        reason.text = CommonText.GetConfigured(rule.Title);
        if (entry.killer != 0 && string.IsNullOrEmpty(enemy))
            enemy = "怪物";

        if (!string.IsNullOrEmpty(enemy))
            reason.text += "   ·   " + enemy;

        if (entry.damage > 0)
            reason.text += $"   ·   致命伤害 {entry.damage}";

        bool free = rule.Amount == 0;
        long count = RevivalRules.Count(master, rule);
        var catalog = TownProducts.current;
        var product = catalog.BagProduct(rule.ItemId);
        bool meal = rule.CostType == "Food";
        string material = meal ? "食物" : product?.name ?? catalog.materials.FirstOrDefault(item => item.id == rule.ItemId)?.name
            ?? CommonText.GetConfigured(rule.Source);
        icon.sprite = free ? null : hud.Delivery(meal ? catalog.foods[0].id : product?.id ?? rule.ItemId)?.icon;
        icon.enabled = icon.sprite != null;
        cost.rectTransform.anchoredPosition = new Vector2(icon.enabled ? 42 : -42, -1384);
        cost.text = free ? $"免费复活   ·   恢复 {rule.HpPercent}% 生命"
            : $"{material} × {rule.Amount}   ·   恢复 {rule.HpPercent}% 生命" + (history ? "" : $"   ·   持有 {count}");
        hint.text = history ? entry.revived ? "已复活" : "待复活" : CommonText.GetConfigured(rule.Source);
        submit.gameObject.SetActive(!history);
        submit.GetComponentInChildren<Text>(true).text = free ? "立即复活" : count < rule.Amount ? "前往获取" : "复活英雄";
    }
}
