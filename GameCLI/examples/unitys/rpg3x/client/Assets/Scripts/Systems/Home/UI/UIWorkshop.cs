using System;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using static CommonText;
using static Config.Excel;
using Object = UnityEngine.Object;

/// <summary>Shared village workshop catalog, recipe estimates and live customer ledger.</summary>
internal sealed class UIWorkshop : UIServicePanel
{
    /// <summary>Sections of the workshop counter.</summary>
    private enum Page
    {
        /// <summary>Product samples and bag counts.</summary>
        Goods,

        /// <summary>Material and coin estimates.</summary>
        Craft,

        /// <summary>Visitors and resupply progress.</summary>
        Orders,

        /// <summary>Capabilities by workshop level.</summary>
        Upgrade
    }

    /// <summary>One catalog row shared between the goods and crafting lists.</summary>
    private sealed class Row
    {
        /// <summary>Selects this sample.</summary>
        public Button button;

        /// <summary>Existing inventory widget for this item.</summary>
        public UIItemSlot slot;

        /// <summary>Reference price or amount of material.</summary>
        public Text amount;

        /// <summary>Owned quantity or missing costs.</summary>
        public Text status;
    }

    /// <summary>Height of one item, including its separator.</summary>
    private const int rowHeight = 148;

    /// <summary>Subtle highlight used by the village service menus.</summary>
    private static readonly Color highlight = new Color32(248, 212, 139, 176);

    /// <summary>Fine separator over the parchment.</summary>
    private static readonly Color rule = new Color32(104, 65, 33, 77);

    /// <summary>Positive stock or completed service.</summary>
    private static readonly Color green = new Color32(45, 105, 51, 255);

    /// <summary>Outstanding workshop supplies.</summary>
    private static readonly Color red = new Color32(153, 54, 25, 255);

    /// <summary>Quality names indexed by equipment quality.</summary>
    private static readonly int[] qualityNames =
    {
        WORKSHOP_QUALITY1, WORKSHOP_QUALITY2, WORKSHOP_QUALITY3, WORKSHOP_QUALITY4, WORKSHOP_QUALITY5
    };

    /// <summary>Original slot prefab reused by visits while it remains loaded.</summary>
    private static GameObject slotPrefab;

    /// <summary>Source of inventory and visitor settlement rules.</summary>
    private readonly TownBusiness business;

    /// <summary>Resupply letter linked to this workshop.</summary>
    private readonly int letterId;

    /// <summary>Products in authored display order.</summary>
    private readonly Config.WorkshopItem[] items;

    /// <summary>Preview tiers independent of actual village progression.</summary>
    private readonly Config.WorkshopTier[] tiers;

    /// <summary>Section selectors.</summary>
    private readonly Button[] tabs;

    /// <summary>Reusable catalog controls.</summary>
    private readonly Row[] rows;

    /// <summary>Workshop tier selectors.</summary>
    private readonly Button[] levels;

    /// <summary>Clipped product list.</summary>
    private readonly ScrollRect list;

    /// <summary>Workshop material and village gold balances.</summary>
    private readonly Text balance;

    /// <summary>Current section heading.</summary>
    private readonly Text heading;

    /// <summary>Middle column heading.</summary>
    private readonly Text amount;

    /// <summary>Last column heading.</summary>
    private readonly Text status;

    /// <summary>Live order report.</summary>
    private readonly RectTransform orders;

    /// <summary>Activity of the current customer.</summary>
    private readonly Text visitor;

    /// <summary>Orders settled today.</summary>
    private readonly Text sales;

    /// <summary>Revenue received today.</summary>
    private readonly Text income;

    /// <summary>Supply letter progress.</summary>
    private readonly Text restock;

    /// <summary>Available material count.</summary>
    private readonly Text supply;

    /// <summary>Selected entry heading.</summary>
    private readonly Text title;

    /// <summary>Description of the selected entry.</summary>
    private readonly Text detail;

    /// <summary>Recipe or source details.</summary>
    private readonly Text note;

    /// <summary>Preview limitations of the selected section.</summary>
    private readonly Text hint;

    /// <summary>Caption of the current navigation action.</summary>
    private readonly Text caption;

    /// <summary>Last received inventory and current selection.</summary>
    private MasterEntity player;

    /// <summary>Selected section.</summary>
    private Page page;

    /// <summary>Selected product index.</summary>
    private int selected;

    /// <summary>Selected tier index.</summary>
    private int level;

    /// <summary>Latest business material quantity.</summary>
    private long stock;

    /// <summary>Latest village gold balance.</summary>
    private long gold;

    /// <summary>Last displayed inventory revision.</summary>
    private long revision = -1;

    /// <summary>Last displayed task revision.</summary>
    private int tasks;

    /// <summary>Visitor state shown on the order report.</summary>
    private HomeWorld.VisitPhase? phase;

    /// <summary>Whether the shop owner is delivering a letter.</summary>
    private bool posting;

    /// <summary>Settled units for this day.</summary>
    private long sold;

    /// <summary>Coins credited for these orders.</summary>
    private long earned;

    /// <summary>Build controls once for the current NPC visit.</summary>
    /// <param name="owner">Village HUD.</param>
    /// <param name="visit">Modal owned by Home.</param>
    /// <param name="shop">Configured workshop.</param>
    /// <param name="route">Live town service.</param>
    /// <param name="close">Leave the NPC.</param>
    internal UIWorkshop(UIHome owner, GameObject visit, Config.Workshop shop, TownBusiness route, Action close)
        : base(owner, visit, close)
    {
        business = route;
        letterId = shop.RestockMail;
        items = workshopItemConfig.Values.Where(item => item.FacilityId == shop.ID).OrderBy(item => item.ID).ToArray();
        tiers = workshopTierConfig.Values.Where(tier => tier.FacilityId == shop.ID).OrderBy(t => t.Tier).ToArray();
        balance = Right(frame, 62, 153, 514, 33);
        int[] names = { WORKSHOP_GOODS, WORKSHOP_BUILD, WORKSHOP_ORDERS, WORKSHOP_UPGRADE };
        tabs = new Button[names.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            var target = (Page)i;
            tabs[i] = Click(frame, Get(names[i]), (i - 1.5f) * 214, 269, 205, 89, () => Show(target), ink);
            tabs[i].GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
        }

        heading = Label(frame, "", -135, 360, 580, 58, 35);
        StyleHeading(heading);
        amount = Right(frame, 103, 360, 232, 31);
        status = Right(frame, 315, 360, 202, 31);
        Box(frame, "HeaderRule", 0, 396, 850, 2, rule);
        list = content.parent.GetComponent<ScrollRect>();
        list.viewport.sizeDelta = new Vector2(850, rowHeight * 5);
        list.viewport.anchoredPosition = new Vector2(0, -768);
        content.sizeDelta = new Vector2(850, rowHeight * items.Length);
        rows = new Row[items.Length];
        for (int i = 0; i < items.Length; i++)
            rows[i] = Product(i);

        orders = Box(frame, "Ledger", 0, 768, 850, 740, Color.clear);
        visitor = Record(0, Get(WORKSHOP_TRADE));
        Label(orders, Get(WORKSHOP_TRADE_RULE, route.materialName, route.price), 0, 163, 814, 66, 34);
        sales = Record(1, Get(WORKSHOP_DAY));
        income = Label(orders, "", 0, 409, 814, 66, 34);
        restock = Record(2, Get(WORKSHOP_SUPPLY, route.materialName));
        supply = Label(orders, "", 0, 655, 814, 66, 34);
        levels = new Button[tiers.Length];
        for (int i = 0; i < tiers.Length; i++)
            levels[i] = Stage(i);

        Box(frame, "DetailRule", 0, 1161, 850, 2, ink);
        title = Label(frame, "", 0, 1221, 850, 66, 43);
        StyleHeading(title);
        detail = Label(frame, "", 0, 1304, 850, 76, 35);
        note = Label(frame, "", 0, 1382, 850, 75, 33);
        hint = Label(frame, "", -156, 1490, 538, 86, 32);
        var action = CounterAction("Inspect", "", 270, 303, Inspect);
        caption = action.GetComponentInChildren<Text>(true);
        if (slotPrefab)
            BindSlots(slotPrefab);
        else
            UIResourceManager.GetSingleton().LoadAsync<GameObject>(
                "Assets/Data/Widgets/Character/ItemSlot.prefab", BindSlots);
    }

    /// <summary>Refresh visible figures only when the saved state or visitor changes.</summary>
    /// <param name="master">Authoritative inventory.</param>
    /// <param name="customer">Customer activity from the village simulation.</param>
    /// <param name="day">Current absolute village day.</param>
    /// <param name="delivering">Whether the shopkeeper is away on mail duty.</param>
    internal void Refresh(MasterEntity master, HomeWorld.VisitPhase? customer, long day, bool delivering)
    {
        long units = 0;
        long coins = 0;
        if (master.accounts?.day == day)
        {
            master.accounts.units.TryGetValue(business.facilityId, out units);
            master.accounts.income.TryGetValue(business.facilityId, out coins);
        }

        long materials = master.GetResourceValue(business.materialId);
        long funds = master.GetResourceValue(TownProducts.current.gold);
        if (player == master && revision == master.revision && tasks == master.tasks.snapshotRevision
            && phase == customer && posting == delivering && stock == materials && gold == funds
            && sold == units && earned == coins)
            return;

        player = master;
        revision = master.revision;
        tasks = master.tasks.snapshotRevision;
        stock = materials;
        gold = funds;
        phase = customer;
        posting = delivering;
        sold = units;
        earned = coins;
        balance.text = Get(WORKSHOP_BALANCE, business.materialName, stock, gold);
        Show(page);
    }

    /// <summary>Release bound item slots before the visit container is destroyed.</summary>
    internal void Close()
    {
        foreach (var row in rows)
        {
            if (row.slot)
                row.slot.Unref(row.slot.vm);
        }
    }

    /// <summary>Create a right-aligned figure in the counter grid.</summary>
    /// <param name="root">Parent control.</param>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the top edge.</param>
    /// <param name="width">Column width.</param>
    /// <param name="size">Text size.</param>
    /// <returns>Value label.</returns>
    private Text Right(Transform root, float x, float y, float width, int size)
    {
        var label = Label(root, "", x, y, width, 62, size);
        label.alignment = TextAnchor.MiddleRight;

        return label;
    }

    /// <summary>Bind one original item slot per row, leaving pointer events to the row.</summary>
    /// <param name="asset">Original Character item slot prefab.</param>
    private void BindSlots(Object asset)
    {
        if (!frame || !frame.gameObject.activeInHierarchy)
            return;

        slotPrefab = (GameObject)asset;
        var template = slotPrefab.GetComponent<UIItemSlot>();

        Color32[] colors = { new(83, 67, 54, 255), new(43, 106, 38, 255), new(22, 78, 156, 255),
            new(108, 46, 148, 255), new(168, 65, 9, 255) };

        for (int i = 0; i < rows.Length; i++)
        {
            var slot = Object.Instantiate(template, rows[i].button.transform, false);
            rows[i].slot = slot;
            var rect = (RectTransform)slot.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-359, 0);
            rect.localScale = Vector3.one * 0.8f;
            slot.GetComponent<CanvasGroup>().blocksRaycasts = false;
            slot.gameObject.SetActive(true);
            slot.Ref(new VMItemSlot());
            var item = itemConfig[items[i].ItemId];
            var bindings = slot.GetComponent<Metadata>().metadatas;
            var icon = bindings.First(field => field.name == "icon").targets[0];
            icon.transform.localScale = Vector3.one * (items[i].IconScale / 100f);
            slot.vm.IconVisible = true;
            slot.vm.Icon = UICharacter.ItemIcon(item);
            slot.vm.Edge = colors[Quality(item)];
            slot.vm.Text = "";
            slot.vm.Amount = 0;
            slot.vm.Select = false;
            slot.vm.Arrow = false;
            slot.vm.Locked = false;
        }
    }

    /// <summary>Map equipment and ungraded crafting materials to the item border palette.</summary>
    /// <param name="item">Original item definition.</param>
    /// <returns>Palette index.</returns>
    private static int Quality(Config.Item item)
    {
        return Mathf.Clamp(item.Quality - 1, 0, qualityNames.Length - 1);
    }

    /// <summary>Build a selectable sample with aligned price and inventory columns.</summary>
    /// <param name="index">Catalog index.</param>
    /// <returns>Reusable row.</returns>
    private Row Product(int index)
    {
        var item = items[index];
        var button = Click(content, GetConfigured(item.Title), 0, (index + 0.5f) * rowHeight, 850, rowHeight,
            () => Select(index), Color.clear);
        var root = button.transform;
        var name = button.GetComponentInChildren<Text>();
        name.rectTransform.sizeDelta = new Vector2(274, 60);
        name.rectTransform.anchoredPosition = new Vector2(-147, -48);
        name.alignment = TextAnchor.MiddleLeft;
        StyleHeading(name);
        var quality = Get(qualityNames[Quality(itemConfig[item.ItemId])]);
        Label(root, Get(WORKSHOP_SUB, GetConfigured(item.Category), quality), -147, 102, 274, 46, 29);
        Box(root, "Rule", 0, rowHeight - 1, 850, 2, rule);

        return new Row
        {
            button = button,
            amount = Right(root, 103, 74, 232, 33),
            status = Right(root, 315, 74, 202, 33)
        };
    }

    /// <summary>Build an order metric with a matching baseline for its status.</summary>
    /// <param name="index">Summary position.</param>
    /// <param name="label">Metric title.</param>
    /// <returns>Status field.</returns>
    private Text Record(int index, string label)
    {
        float y = 246 * index;
        StyleHeading(Label(orders, label, -198, y + 77, 418, 66, 40));
        Box(orders, "Rule", 0, y + 245, 850, 2, rule);

        return Right(orders, 204, y + 77, 406, 37);
    }

    /// <summary>Build one selectable workshop level with its planned benefit.</summary>
    /// <param name="index">Tier within this shop.</param>
    /// <returns>Level selection control.</returns>
    private Button Stage(int index)
    {
        var tier = tiers[index];
        float height = 740f / tiers.Length;
        var button = Click(frame, Get(WORKSHOP_TIER, tier.Tier), 0, 398 + (index + 0.5f) * height,
            850, height, () => Select(index), Color.clear);
        var name = button.GetComponentInChildren<Text>();
        name.rectTransform.anchoredPosition = new Vector2(-254, -79);
        name.rectTransform.sizeDelta = new Vector2(300, 62);
        name.alignment = TextAnchor.MiddleLeft;
        StyleHeading(name);
        var technology = Right(button.transform, 177, 79, 454, 37);
        technology.text = GetConfigured(tier.Title);
        technology.color = green;
        Label(button.transform, GetConfigured(tier.Benefit), 0, 165, 808, 72, 33);
        Box(button.transform, "Rule", 0, height - 1, 850, 2, rule);

        return button;
    }

    /// <summary>Keep the selected item when comparing its reference price with its recipe.</summary>
    /// <param name="next">Section to show.</param>
    private void Show(Page next)
    {
        page = next;
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].image.color = (Page)i == page ? ink : new Color32(146, 111, 80, 255);

        bool catalog = page == Page.Goods || page == Page.Craft;
        list.gameObject.SetActive(catalog);
        amount.gameObject.SetActive(catalog);
        status.gameObject.SetActive(catalog);
        orders.gameObject.SetActive(page == Page.Orders);
        foreach (var button in levels)
            button.gameObject.SetActive(page == Page.Upgrade);

        if (catalog)
            Catalog();
        else if (page == Page.Orders)
            Orders();
        else
            Upgrade();
    }

    /// <summary>Read the actual loose quantity rather than inventing a finished shop stock.</summary>
    /// <param name="item">Catalog entry.</param>
    /// <returns>Number in the player's bag.</returns>
    private int Owned(Config.WorkshopItem item)
    {
        return player.bag.items.Where(entry => entry.configurationId == item.ItemId).Sum(entry => entry.number);
    }

    /// <summary>Update estimates without changing the list position or consuming inventory.</summary>
    private void Catalog()
    {
        bool craft = page == Page.Craft;
        heading.text = Get(craft ? WORKSHOP_DESIGN : WORKSHOP_CATALOG);
        amount.text = craft ? Get(WORKSHOP_MATERIALS, business.materialName) : Get(WORKSHOP_PRICES);
        status.text = Get(craft ? WORKSHOP_GRADE : WORKSHOP_OWNED);
        for (int i = 0; i < items.Length; i++)
        {
            var row = rows[i];
            var item = items[i];
            row.amount.text = craft ? item.Amount.ToString() : Get(WORKSHOP_COINS, item.Price);
            row.status.color = ink;
            if (!craft)
                row.status.text = Get(WORKSHOP_OWN, Owned(item));
            else if (stock < item.Amount)
            {
                row.status.text = Get(WORKSHOP_LACK, item.Amount - stock);
                row.status.color = red;
            }
            else if (gold < item.Fee)
            {
                row.status.text = Get(WORKSHOP_NEED_GOLD, item.Fee - gold);
                row.status.color = red;
            }
            else
            {
                row.status.text = Get(WORKSHOP_READY);
                row.status.color = green;
            }
        }

        Select(selected);
    }

    /// <summary>Show the true visitor, committed sales and the resupply route for this business.</summary>
    private void Orders()
    {
        note.color = ink;
        heading.text = Get(WORKSHOP_LETTER);
        int progress = phase switch
        {
            null => WORKSHOP_NOT_OPEN,
            _ when posting => WORKSHOP_MAIL_RUN,
            HomeWorld.VisitPhase.Arriving => WORKSHOP_ARRIVAL,
            HomeWorld.VisitPhase.Serving => WORKSHOP_SERVE,
            HomeWorld.VisitPhase.Paying => WORKSHOP_PAY,
            HomeWorld.VisitPhase.Leaving => WORKSHOP_LEAVE,
            _ => stock > 0 ? WORKSHOP_AWAY : WORKSHOP_SHORTAGE
        };
        visitor.text = Get(progress);
        visitor.color = progress == WORKSHOP_SHORTAGE ? red : phase.HasValue ? green : ink;
        sales.text = Get(WORKSHOP_RECEIPTS, sold);
        income.text = Get(WORKSHOP_INCOME, earned);
        var letter = TaskParameters.Definition(letterId);
        int task = letter.followUps.First();
        var trip = TaskParameters.Definition(task);
        restock.text = Get(Restock(task));
        supply.text = Get(WORKSHOP_DEPOT, stock);
        title.text = Get(WORKSHOP_ORIGIN, trip.levelChapter, trip.levelNumber);
        detail.text = Get(WORKSHOP_FROM, business.materialName, GetConfigured(letter.subject));
        note.text = Get(WORKSHOP_DELIVER);
        hint.text = "";
        caption.text = Get(WORKSHOP_BOOK);
    }

    /// <summary>Resolve the letter before the trip because the director creates both records together.</summary>
    /// <param name="task">Expedition attached to the letter.</param>
    /// <returns>Current supply status text identifier.</returns>
    private int Restock(int task)
    {
        var mail = player.tasks.GetStatus(letterId);
        if (mail == TaskStatus.Locked || mail == TaskStatus.Failed)
            return WORKSHOP_NONE;

        if (mail != TaskStatus.Claimed)
            return WORKSHOP_PICK;

        return player.tasks.GetStatus(task) switch
        {
            TaskStatus.Claimed => WORKSHOP_DONE,
            TaskStatus.Ready => WORKSHOP_READY_TRIP,
            TaskStatus.Locked or TaskStatus.Failed => WORKSHOP_NONE,
            _ => WORKSHOP_GO
        };
    }

    /// <summary>Show the capabilities of each planned tier.</summary>
    private void Upgrade()
    {
        heading.text = Get(WORKSHOP_PLAN);
        Select(level);
    }

    /// <summary>Highlight a row and display its reference details.</summary>
    /// <param name="index">Row or upgrade tier index.</param>
    private void Select(int index)
    {
        note.color = ink;
        if (page == Page.Upgrade)
        {
            level = index;
            for (int i = 0; i < levels.Length; i++)
                levels[i].image.color = i == level ? highlight : Color.clear;

            var tier = tiers[level];
            var group = items.Where(value => value.Tier == tier.Tier);
            var names = group.Select(value => GetConfigured(value.Title)).ToArray();
            title.text = Get(WORKSHOP_UNLOCK, names.Length);
            detail.text = string.Join("  ", names);
            note.text = "";
            hint.text = Get(WORKSHOP_FUTURE);
            caption.text = Get(WORKSHOP_BACK);

            return;
        }

        selected = index;
        for (int i = 0; i < rows.Length; i++)
            rows[i].button.image.color = i == index ? highlight : Color.clear;

        var item = items[index];
        title.text = Get(WORKSHOP_TITLE, GetConfigured(item.Title), item.Tier);
        if (page == Page.Craft)
        {
            detail.text = Get(WORKSHOP_RECIPE, business.materialName, item.Amount, item.Fee);
            note.text = Get(WORKSHOP_STOCK, business.materialName, stock, gold);
            hint.text = Get(WORKSHOP_READ_ONLY);
            caption.text = Get(WORKSHOP_SOURCE);
        }
        else
        {
            detail.text = Get(WORKSHOP_SUMMARY, GetConfigured(item.Category), Owned(item));
            ShowMatch(item);
            hint.text = Get(WORKSHOP_UNAVAILABLE);
            caption.text = Get(WORKSHOP_BOOK);
        }
    }

    /// <summary>Show the largest power gap among owned heroes with a matching profession.</summary>
    /// <param name="entry">Selected reference item, without a rolled equipment instance.</param>
    private void ShowMatch(Config.WorkshopItem entry)
    {
        var item = itemConfig[entry.ItemId];
        if (item.PartType == 0)
        {
            note.text = Get(WORKSHOP_RECIPE, business.materialName, entry.Amount, entry.Fee);

            return;
        }

        var hero = player.GetUnlockHeros()
            .Where(value => item.ProfessionType.Count == 0
                || item.ProfessionType.Contains(characterConfig[value.configurationId].ProfessionType))
            .OrderByDescending(value => value.growth.TargetPower - value.combatPower)
            .ThenBy(value => value.heroId)
            .FirstOrDefault();

        if (hero == null)
        {
            note.text = Get(WORKSHOP_EMPTY);

            return;
        }

        var name = hero.recruitTaskId > 0 ? GetConfigured(TaskParameters.Definition(hero.recruitTaskId).heroName)
            : RoleName(player, hero);
        int current = hero.combatPower;
        int target = hero.growth.TargetPower;
        note.color = current < target ? red : green;
        note.text = Get(current < target ? WORKSHOP_SHORT : WORKSHOP_FIT, name, current, target);
    }

    /// <summary>Follow the selected offer to its recipe, source or matching tier.</summary>
    private void Inspect()
    {
        if (page == Page.Upgrade)
        {
            selected = Array.FindIndex(items, item => item.Tier == tiers[level].Tier);
            Show(Page.Goods);
            list.StopMovement();
            float offset = Mathf.Min(rowHeight * selected, content.sizeDelta.y - list.viewport.sizeDelta.y);
            content.anchoredPosition = new Vector2(0, Mathf.Max(0, offset));
        }
        else
            Show(page == Page.Craft ? Page.Orders : Page.Craft);
    }
}

