using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared scrolling counter for the general store, kitchen and clinic.</summary>
internal sealed class UIProductCounter
{
    /// <summary>Configured services and ingredients.</summary>
    private readonly TownProducts rules = TownProducts.current;

    /// <summary>Products offered by this facility.</summary>
    private readonly TownProduct[] menu;

    /// <summary>Request handler owned by the active world.</summary>
    private readonly Action<TaskOperation, int> trade;

    /// <summary>Current facility identity.</summary>
    private readonly int site;

    /// <summary>Parchment panel.</summary>
    private readonly RectTransform frame;

    /// <summary>Scrollable list of products.</summary>
    private readonly RectTransform content;

    /// <summary>Owner of the delivery sprites.</summary>
    private readonly UIHome hud;

    /// <summary>Shared HUD typeface.</summary>
    private readonly Font font;

    /// <summary>Gold remains visible while orders are in progress.</summary>
    private readonly Text status;

    /// <summary>Selected output and duration.</summary>
    private readonly Text recipe;

    /// <summary>Ingredient availability.</summary>
    private readonly Text parts;

    /// <summary>Consumable effects.</summary>
    private readonly Text effect;

    /// <summary>Stock or satiety preview.</summary>
    private readonly Text meter;

    /// <summary>Purchase or delivery action.</summary>
    private readonly Button submit;

    /// <summary>Use one available portion.</summary>
    private readonly Button consume;

    /// <summary>Six complete rows fit in the scrolling viewport.</summary>
    private const float rowHeight = 135f;

    /// <summary>Production controls are attached to their product, independent of selection.</summary>
    private readonly Dictionary<int, (Text stock, Text supply, Text waiting, RectTransform fill)> indicators = new();

    private RectTransform activeFill;
    private long finishAt;
    private long durationMs;

    /// <summary>Product controls indexed by display order.</summary>
    private readonly List<(Button button, Text description, int id)> rows = new();

    /// <summary>Category selectors.</summary>
    private readonly List<Button> tabs = new();

    /// <summary>Parchment text color.</summary>
    private readonly Color ink = new Color32(78, 46, 28, 255);

    /// <summary>Current roster and inventory.</summary>
    private MasterEntity player;

    /// <summary>One reserved recipe may use the materials committed to the current task.</summary>
    private TaskParameters delivery;

    private IEnumerable<TaskResource> Costs(TownProduct product)
    {
        if (delivery?.deliveryProductId == product.id)
            return delivery.costs;

        return product.costs;
    }

    /// <summary>Highlighted item identity.</summary>
    private int selected;

    /// <summary>Build a visit using the Home window and shared artwork.</summary>
    /// <param name="owner">Home widget.</param>
    /// <param name="visit">Active visit root.</param>
    /// <param name="facility">Facility identity.</param>
    /// <param name="close">Dismiss callback.</param>
    /// <param name="submitOrder">Submit a validated order.</param>
    internal UIProductCounter(UIHome owner, GameObject visit, int facility, Action close,
        Action<TaskOperation, int> submitOrder)
    {
        hud = owner;
        if (Oathx.Widget.UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
            clock.SetVisible(false);

        site = facility;
        trade = submitOrder;
        menu = rules.Menu(site);
        frame = (RectTransform)visit.transform.Find("Window");
        var background = frame.GetComponent<Image>();
        background.sprite = hud.counterPaper;
        background.type = Image.Type.Simple;
        background.color = Color.white;
        frame.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        frame.sizeDelta = new Vector2(1000, 1660);
        var area = (RectTransform)hud.transform;
        float scale = Mathf.Min(1f, area.rect.width / 1060, area.rect.height / 1800);
        if (scale > 0)
            frame.localScale = Vector3.one * scale;

        var title = frame.Find("Title").GetComponent<Text>();
        font = title.font;
        title.gameObject.SetActive(false);
        StyleHeading(Label(frame, title.text, 0, 153, 850, 62, 47));
        status = Label(frame, "", 66, 153, 490, 60, 31);
        status.alignment = TextAnchor.MiddleRight;
        var dismiss = Click(frame, "×", 385, 153, 80, 74, close, Color.white);
        dismiss.image.sprite = hud.mailTemplate.secondarySprite;
        dismiss.image.type = Image.Type.Sliced;
        Box(frame, "Rule", 0, 201, 850, 2, ink);
        string[] groups = site == rules.shop ? new[] { "全部", "食材", "药材" }
            : menu.Select(item => item.group).Distinct().Prepend("全部").ToArray();
        float width = 860f / groups.Length;
        for (int i = 0; i < groups.Length; i++)
        {
            int index = i;
            tabs.Add(Click(frame, groups[i], -430 + width * (i + 0.5f), 269, width - 12, 89,
                () => Filter(index, groups[index]), ink));
        }

        var view = Box(frame, "Items", 0, 752, 850, 810, Color.clear);
        view.gameObject.AddComponent<RectMask2D>();
        content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(view, false);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = view;
        scroll.content = content;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        if (site == rules.shop)
        {
            foreach (var part in rules.materials)
            {
                bool food = rules.foods.Any(item => item.costs.Any(cost => cost.id == part.id));
                Add(part.id, part.name, food);
                Add(part.packId, part.name, food);
            }
        }
        else
        {
            foreach (var item in menu)
                Add(item.id, item.name, site == rules.inn);
        }

        Box(frame, "Rule", 0, 1178, 850, 2, ink);
        recipe = Label(frame, "", 0, 1233, 850, 64, 39);
        StyleHeading(recipe);
        parts = Label(frame, "", 0, 1307, 850, 92, 32);
        effect = Label(frame, "", 0, 1395, 850, 82, 32);
        meter = Label(frame, "", -275, 1490, 300, 106, 31);
        consume = CounterAction("Purchase", "购买", -10, 190, TakeProduct);
        submit = CounterAction("Submit", "", 265, 320, Submit);
        if (site != rules.shop)
            submit.image.sprite = hud.mailTemplate.secondarySprite;

        Filter(0, groups[0]);
    }

    /// <summary>Update quantities without moving the scroll position.</summary>
    /// <param name="master">Latest player state.</param>
    internal void Refresh(MasterEntity master)
    {
        if (player == null && master.tasks.GetCurrentTask() is { } task)
        {
            var definition = TaskParameters.Definition(task.taskId);
            if (definition.facilityId == site && definition.deliveryProductId != 0
                && master.tasks.GetStatus(task.taskId) == TaskStatus.Active)
            {
                delivery = definition;
                selected = definition.deliveryProductId;
            }
        }

        player = master;
        long gold = player.GetResourceValue(rules.gold);
        status.text = $"金币  {gold}";
        if (site != rules.shop)
            RefreshQueue();

        foreach (var row in rows)
        {
            row.button.image.color = selected == row.id ? new Color32(255, 220, 147, 164) : Color.clear;
            if (site == rules.shop)
            {
                var part = rules.offers[row.id].material;
                row.description.text = $"持有 {player.GetResourceValue(part.id)}{part.unit}";
            }
            else
            {
                long amount = player.GetResourceValue(row.id);
                var item = Array.Find(menu, value => value.id == row.id);
                string gain = item.satiety > 0 ? $"饱食度 +{item.satiety}" : $"生命 +{item.hp}%";
                int missing = Costs(item).Count(cost => player.GetResourceValue(cost.id) < cost.number);
                var indicator = indicators[row.id];
                row.description.text = gain;
                indicator.stock.text = $"库存 {amount}";
                indicator.supply.text = missing > 0 ? $"缺 {missing} 种材料" : "可交付";
                indicator.supply.color = missing > 0 ? new Color32(146, 45, 25, 255) : new Color32(44, 86, 34, 255);
            }
        }

        var label = submit.GetComponentInChildren<Text>();
        consume.gameObject.SetActive(site != rules.shop);
        if (site == rules.shop)
        {
            var offer = rules.offers[selected];
            var part = offer.material;
            long heldCount = player.GetResourceValue(part.id);
            recipe.text = offer.title;
            parts.text = "用途　" + rules.Uses(part.id);
            effect.text = $"获得 {offer.count}{part.unit}，每{part.unit} {part.price} 金币";
            meter.text = $"持有 {heldCount} → {heldCount + offer.count}{part.unit}";
            label.text = $"购买 · {offer.price} 金币";
            int current = player.tasks.GetCurrentTask()?.taskId ?? 0;
            int purchase = offer.MatchesTask(current, site) ? current : 0;
            submit.interactable = gold >= offer.price + offer.ReservedGold(player.GetTaskReserve(rules.gold), purchase);

            return;
        }

        var product = Array.Find(menu, item => item.id == selected);
        recipe.text = delivery?.deliveryProductId == selected
            ? product.name + " · 任务交付" : product.name + " · 配方　　　" + product.seconds + " 秒 / 份";
        bool missingPart = false;
        bool held = false;
        var lines = new List<string>();
        foreach (var cost in Costs(product))
        {
            long available = player.GetResourceValue(cost.id);
            missingPart |= available < cost.number;
            held |= delivery?.deliveryProductId != selected && available - cost.number < player.GetTaskReserve(cost.id);
            var color = available < cost.number ? "#922D19" : "#2C5622";
            lines.Add($"<color={color}>{rules.Ingredient(cost.id).name} {available}/{cost.number}</color>");
        }

        parts.text = string.Join("　", lines);
        effect.text = "效果　" + TownProducts.Describe(product);
        meter.text = $"{product.price} 金币 / 份\n背包 {player.GetResourceValue(product.bagId)} 份";
        consume.interactable = player.GetResourceValue(selected) > player.GetTaskReserve(selected)
            && gold >= product.price + player.GetTaskReserve(rules.gold);
        label.text = missingPart ? "去采购" : held ? "任务已预留" : "交付材料";
        submit.interactable = missingPart || !held;
    }

    /// <summary>Create a top-anchored background.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="name">Display or control name.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="color">Fill color.</param>
    /// <returns>Created panel.</returns>
    private RectTransform Box(Transform root, string name, float x, float y, float width, float height, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        image.color = color;

        return rect;
    }

    /// <summary>Create non-interactive counter text.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="value">Display text.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="size">Maximum font size.</param>
    /// <returns>Created label.</returns>
    private Text Label(Transform root, string value, float x, float y, float width, float height, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        var rect = text.rectTransform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        text.font = font;
        text.fontSize = size;
        text.text = value;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = ink;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 24;
        text.resizeTextMaxSize = size;

        return text;
    }

    /// <summary>Emphasize product names and headings on the parchment.</summary>
    /// <param name="label">Counter heading.</param>
    private static void StyleHeading(Text label)
    {
        label.fontStyle = FontStyle.Bold;
        label.color = new Color32(49, 27, 16, 255);
    }

    /// <summary>Bind a counter command.</summary>
    /// <param name="root">Parent transform.</param>
    /// <param name="caption">Button label.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Distance from the top.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="handler">Click action.</param>
    /// <param name="color">Fill color.</param>
    /// <returns>Bound button.</returns>
    private Button Click(Transform root, string caption, float x, float y, float width, float height,
        Action handler, Color color)
    {
        var rect = Box(root, caption, x, y, width, height, color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => handler());
        var label = Label(rect, caption, 0, height / 2, width - 12, height, 36);
        label.color = new Color32(255, 242, 209, 255);
        label.alignment = TextAnchor.MiddleCenter;

        return button;
    }

    /// <summary>Allocate one reusable product row.</summary>
    /// <param name="id">Resource identity.</param>
    /// <param name="name">Display or control name.</param>
    /// <param name="food">Meal or ingredient category.</param>
    private void Add(int id, string name, bool food)
    {
        var offer = site == rules.shop ? rules.offers[id] : null;
        var button = Click(content, offer?.title ?? name, 0, 0, 850, rowHeight, () => Select(id), Color.clear);
        var caption = button.GetComponentInChildren<Text>();
        caption.alignment = TextAnchor.MiddleLeft;
        StyleHeading(caption);
        caption.text = name;
        Text description;
        if (offer != null)
        {
            caption.rectTransform.sizeDelta = new Vector2(200, 56);
            caption.rectTransform.anchoredPosition = new Vector2(-190, -40);
            Label(button.transform, offer.sizeLabel, 20, 40, 180, 56, 36);
            Label(button.transform, $"{offer.count}{offer.material.unit}", -190, 95, 200, 52, 31);
            var price = Label(button.transform, $"{offer.price} 金币", 20, 95, 180, 52, 31);
            price.fontStyle = FontStyle.Bold;
            description = Label(button.transform, "", 278, 95, 260, 52, 31);
        }
        else
        {
            caption.rectTransform.sizeDelta = new Vector2(468, 58);
            caption.rectTransform.anchoredPosition = new Vector2(-56, -40);
            description = Label(button.transform, "", -166, 95, 248, 52, 31);
            AddIndicator(button.transform, id);
        }

        var image = Box(button.transform, "Icon", -356, rowHeight / 2, 98, 98, Color.white).GetComponent<Image>();
        image.sprite = hud.Delivery(offer?.material.id ?? id)?.icon;
        image.preserveAspect = true;
        if (!image.sprite)
        {
            image.color = food ? new Color32(163, 95, 47, 255) : new Color32(68, 112, 93, 255);
            var initial = Label(image.transform, name.Substring(0, 1), 0, 49, 88, 88, 46);
            initial.alignment = TextAnchor.MiddleCenter;
            initial.color = new Color32(255, 242, 209, 255);
        }

        Box(button.transform, "Line", 0, rowHeight - 1, 850, 2, new Color(0.3f, 0.15f, 0, 0.2f));
        rows.Add((button, description, id));
    }

    /// <summary>Keep the progress bar and material status on the same right edge.</summary>
    private void AddIndicator(Transform parent, int id)
    {
        var stock = Label(parent, "", 60, 95, 180, 52, 31);
        var supply = Label(parent, "", 290, 95, 228, 52, 30);
        supply.alignment = TextAnchor.MiddleRight;

        var waiting = Label(parent, "排队中", 308, 40, 192, 52, 28);
        waiting.alignment = TextAnchor.MiddleRight;
        waiting.color = new Color32(129, 82, 45, 255);
        waiting.gameObject.SetActive(false);

        var track = Box(parent, "ProductionTrack", 308, 40, 192, 21, new Color32(106, 67, 40, 255));
        var color = site == rules.inn ? new Color32(237, 171, 57, 255) : new Color32(134, 184, 86, 255);
        var fill = Box(track, "Progress", 0, 0, 0, 15, color);
        fill.anchorMin = fill.anchorMax = new Vector2(0, 0.5f);
        fill.pivot = new Vector2(0, 0.5f);
        fill.anchoredPosition = new Vector2(3, 0);
        fill.GetComponent<Image>().raycastTarget = false;
        track.GetComponent<Image>().raycastTarget = false;
        track.gameObject.SetActive(false);
        indicators.Add(id, (stock, supply, waiting, fill));
    }

    /// <summary>Only the first unfinished order runs. Repeated batches share a single indicator.</summary>
    private void RefreshQueue()
    {
        activeFill = null;
        foreach (var item in indicators.Values)
        {
            item.waiting.gameObject.SetActive(false);
            item.fill.parent.gameObject.SetActive(false);
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        foreach (var order in player.GetProductionOrders(site, now))
        {
            var item = indicators[order.product];
            if (activeFill != null)
            {
                if (activeFill != item.fill)
                    item.waiting.gameObject.SetActive(true);

                continue;
            }

            activeFill = item.fill;
            finishAt = order.finish;
            durationMs = order.seconds * 1000L;
            activeFill.parent.gameObject.SetActive(true);
            SetProgress(now);
        }
    }

    /// <summary>Use the order deadline even after closing or filtering the list.</summary>
    internal void UpdateProgress()
    {
        if (activeFill == null)
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (now >= finishAt)
            RefreshQueue();
        else
            SetProgress(now);
    }

    private void SetProgress(long now)
    {
        float progress = Mathf.Clamp01(1f - (finishAt - now) / (float)durationMs);
        activeFill.sizeDelta = new Vector2(Mathf.Round(186f * progress), 15f);
    }

    /// <summary>Arrange the matching rows and select the first product.</summary>
    /// <param name="index">Category position.</param>
    /// <param name="group">Selected category.</param>
    private void Filter(int index, string group)
    {
        for (int i = 0; i < tabs.Count; i++)
            tabs[i].image.color = i == index ? ink : new Color32(143, 108, 77, 255);

        int count = 0;
        foreach (var row in rows)
        {
            int resource = site == rules.shop ? rules.offers[row.id].material.id : row.id;
            bool show = index == 0 || (site == rules.shop
                ? (index == 1 ? rules.foods : rules.medicines).Any(item => item.costs.Any(cost => cost.id == resource))
                : menu.Any(item => item.id == row.id && item.group == group));
            row.button.gameObject.SetActive(show);
            if (!show)
                continue;

            if (count == 0)
                selected = row.id;

            ((RectTransform)row.button.transform).anchoredPosition = new Vector2(0, -rowHeight * (count++ + 0.5f));
        }

        content.sizeDelta = new Vector2(850, rowHeight * count);
        content.anchoredPosition = Vector2.zero;
        Select(selected);
    }

    /// <summary>Update the recipe preview.</summary>
    /// <param name="id">Resource identity.</param>
    private void Select(int id)
    {
        selected = id;
        if (player != null)
            Refresh(player);
    }

    /// <summary>Buy a finished product for the party bag.</summary>
    private void TakeProduct()
    {
        hud.purchaseOrigin = hud.transform.InverseTransformPoint(consume.transform.position);
        trade(TaskOperation.BuyProduct, selected);
    }

    /// <summary>Reuse the original confirmation control for counter transactions.</summary>
    private Button CounterAction(string name, string caption, float x, float width, Action action)
    {
        var button = UnityEngine.Object.Instantiate(hud.mailTemplate.actionTemplate, frame, false);
        button.name = name;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -1490);
        rect.sizeDelta = new Vector2(width, 86);

        var label = button.GetComponentInChildren<Text>(true);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.rectTransform.sizeDelta = new Vector2(-16, 0);
        label.text = caption;
        button.onClick.AddListener(action.Invoke);
        button.gameObject.SetActive(true);

        return button;
    }

    /// <summary>Route a missing ingredient to the shop or submit the order.</summary>
    private void Submit()
    {
        if (site == rules.shop)
        {
            hud.purchaseOrigin = hud.transform.InverseTransformPoint(submit.transform.position);
            trade(TaskOperation.BuyIngredient, selected);
        }
        else
        {
            var item = Array.Find(menu, value => value.id == selected);
            var missing = Costs(item).FirstOrDefault(cost => player.GetResourceValue(cost.id) < cost.number);
            if (missing == null)
                trade(TaskOperation.MakeProduct, selected);
            else
                trade(TaskOperation.BuyIngredient, missing.id);
        }
    }
}
