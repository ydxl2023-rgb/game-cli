using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using UnityEngine;
using UnityEngine.UI;
using static Config.Excel;
using static CommonText;

/// <summary>Read-only village report shared by the Home menu and the stock objective.</summary>
internal sealed class UITownStock : UIServicePanel
{
    /// <summary>The stock objective enters Inventory directly.</summary>
    internal enum Page
    {
        /// <summary>Immediate needs and defense calendar.</summary>
        Overview,

        /// <summary>Village party and personal purses.</summary>
        Heroes,

        /// <summary>Reserves and carried supplies.</summary>
        Inventory,

        /// <summary>Daily trade and building status.</summary>
        Business
    }

    /// <summary>Committed actor values, never live references to battle units.</summary>
    internal readonly List<(HeroEntity hero, int life, int state, long coins, int satiety)> party = new();

    /// <summary>Unlocked facilities and their current operating restrictions.</summary>
    internal readonly SortedDictionary<int, int> operation = new();

    /// <summary>Current Home account.</summary>
    private readonly MasterEntity master;

    /// <summary>Business routes assigned in the scene.</summary>
    private readonly TownBusiness[] businesses;

    /// <summary>Configured production counters.</summary>
    private readonly TownProducts rules = TownProducts.current;

    /// <summary>Visible funds in the common header.</summary>
    private readonly Text gold;

    /// <summary>Four fixed report tabs.</summary>
    private readonly Button[] tabs = new Button[4];

    /// <summary>Heterogeneous scroll content reuses the service panel controls across updates.</summary>
    private readonly List<Text> labels = new();

    /// <summary>Backgrounds, separators, portraits and product artwork.</summary>
    private readonly List<Image> graphics = new();

    /// <summary>Invisible entry buttons over complete report rows.</summary>
    private readonly List<Button> links = new();

    /// <summary>Storage keys already accounted for in this report.</summary>
    private readonly HashSet<int> listed = new();

    /// <summary>Latest settled accounts for the displayed calendar date.</summary>
    private TownAccounts ledger;

    /// <summary>Current village time.</summary>
    private WorldTime time;

    /// <summary>First line of the fire reminder.</summary>
    private int fire;

    /// <summary>Configured ignition cost or remaining fuel.</summary>
    private string fuel;

    /// <summary>Current report page.</summary>
    private Page page;

    /// <summary>Expanded workplace, or zero for the compact list.</summary>
    private int expanded;

    /// <summary>Report cursors for the current layout pass.</summary>
    private int top;

    /// <summary>First unused label.</summary>
    private int textIndex;

    /// <summary>First unused background or icon.</summary>
    private int imageIndex;

    /// <summary>First unused navigation target.</summary>
    private int linkIndex;

    /// <summary>Portrait cutouts independent of the row text.</summary>
    private readonly List<Image> portraits = new();

    /// <summary>First unused portrait.</summary>
    private int portraitIndex;

    /// <summary>Throttle the report separately from the simulation.</summary>
    private float nextRefresh;

    /// <summary>Whether to sample the next completed frame.</summary>
    internal bool refreshDue
    {
        get { return Time.unscaledTime >= nextRefresh; }
    }

    /// <summary>Ink for urgent issues.</summary>
    private readonly Color alert = new Color32(159, 48, 22, 255);

    /// <summary>Ink for active workplaces.</summary>
    private readonly Color green = new Color32(50, 99, 31, 255);

    /// <summary>Low-contrast separator on the paper.</summary>
    private readonly Color rule = new Color32(107, 63, 31, 85);

    /// <summary>Quiet row tint.</summary>
    private readonly Color tint = new Color32(107, 63, 31, 21);

    /// <summary>Install a single scroll view under the common service header.</summary>
    /// <param name="owner">Home interface.</param>
    /// <param name="visit">Modal root.</param>
    /// <param name="player">Synchronized account.</param>
    /// <param name="shops">Configured business routes.</param>
    /// <param name="initial">Requested landing page.</param>
    /// <param name="close">Return to Home.</param>
    internal UITownStock(UIHome owner, GameObject visit, MasterEntity player, TownBusiness[] shops, Page initial,
        Action close) : base(owner, visit, close)
    {
        master = player;
        businesses = shops;
        page = initial;
        var coin = Box(frame, "Coin", 130, 153, 56, 56, Color.white).GetComponent<Image>();
        coin.sprite = hud.Delivery(rules.gold).icon;
        coin.preserveAspect = true;
        gold = Label(frame, "", 254, 153, 158, 65, 39);
        StyleHeading(gold);

        int[] names = { VILLAGE_MAIN, VILLAGE_HEROES, VILLAGE_STOCK, VILLAGE_TRADE };
        for (int i = 0; i < tabs.Length; i++)
        {
            var target = (Page)i;
            tabs[i] = Click(frame, Get(names[i]), (i - 1.5f) * 215, 277, 205, 98,
                () => Select(target), tint);
        }

        var viewport = (RectTransform)content.parent;
        viewport.anchoredPosition = new Vector2(0, -960);
        viewport.sizeDelta = new Vector2(850, 1220);
        content.anchoredPosition = Vector2.zero;
    }

    /// <summary>Update the visible page without resetting its scroll position.</summary>
    /// <param name="sample">Completed calendar sample.</param>
    /// <param name="damaged">Current fire pit destruction state.</param>
    /// <param name="remaining">Unspent fuel in sixtieths.</param>
    /// <param name="hearth">Authenticated campfire rules.</param>
    internal void Refresh(WorldTime sample, bool damaged, int remaining, CampfireRules hearth)
    {
        time = sample;
        nextRefresh = Time.unscaledTime + 1f;
        fire = damaged ? VILLAGE_FIRE_BROKEN : remaining > 0 ? VILLAGE_FIRE : VILLAGE_FIRE_OUT;
        fuel = damaged ? "" : remaining > 0 ? Get(VILLAGE_FIRE_LEFT, Math.Ceiling(remaining / (60.0 * hearth.perHour)))
            : Get(VILLAGE_FIRE_NEED, hearth.igniteCost);
        ledger = master.accounts?.day == time.totalMinutes / 1440 ? master.accounts : null;
        Draw();
    }

    /// <summary>Switch sections without submitting a gameplay action.</summary>
    /// <param name="target">Selected report.</param>
    /// <param name="site">Requested shop for direct navigation.</param>
    private void Select(Page target, int site = 0)
    {
        if (page != target)
        {
            content.GetComponentInParent<ScrollRect>().StopMovement();
            content.anchoredPosition = Vector2.zero;
        }

        page = target;
        expanded = site;
        Draw();
    }

    /// <summary>Refresh only active controls, retaining the scroll view and its row objects.</summary>
    private void Draw()
    {
        gold.text = master.GetResourceValue(rules.gold).ToString("N0");
        for (int i = 0; i < tabs.Length; i++)
        {
            bool selected = i == (int)page;
            tabs[i].image.color = selected ? ink : new Color32(108, 64, 31, 44);
            var caption = tabs[i].GetComponentInChildren<Text>();
            caption.color = selected ? new Color32(255, 240, 212, 255) : ink;
            caption.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        top = textIndex = imageIndex = linkIndex = portraitIndex = 0;
        listed.Clear();
        switch (page)
        {
            case Page.Overview:
                Summary();
                break;
            case Page.Heroes:
                Heroes();
                break;
            case Page.Inventory:
                Inventory();
                break;
            case Page.Business:
                Business();
                break;
        }

        for (int i = textIndex; i < labels.Count; i++)
            labels[i].gameObject.SetActive(false);

        for (int i = imageIndex; i < graphics.Count; i++)
            graphics[i].gameObject.SetActive(false);

        for (int i = portraitIndex; i < portraits.Count; i++)
            portraits[i].transform.parent.parent.gameObject.SetActive(false);

        for (int i = linkIndex; i < links.Count; i++)
            links[i].gameObject.SetActive(false);

        content.sizeDelta = new Vector2(850, top);
    }

    /// <summary>Show immediate needs, compact roster, reserves and the first trade routes.</summary>
    private void Summary()
    {
        Picture(hud.VillageArt(0), 0, 109, 850, 218);
        int[] seasons = { HOME_SEASON_SPRING, HOME_SEASON_SUMMER, HOME_SEASON_AUTUMN, HOME_SEASON_WINTER };
        Write(Get(VILLAGE_DATE, Get(seasons[(int)time.season]), time.month, time.day), -186, 52, 422, 45, true);
        string siege = time.daysToSeasonEnd > 0 ? Get(HOME_STOCK_DAYS, time.daysToSeasonEnd)
            : Get(time.hour < 18 ? HOME_STOCK_TODAY : HOME_STOCK_DEFENSE);
        Write(siege, -174, 116, 444, 31, true);
        Write(Get(VILLAGE_CLOCK, time.hour, time.minute), -200, 171, 390, 31);
        top += 219;

        int dead = party.Count(row => row.life == 0);
        Heading(VILLAGE_ROSTER, dead == 0 ? Get(VILLAGE_ALL) : Get(VILLAGE_DEAD, dead), Page.Heroes);
        int count = Math.Min(3, party.Count);
        for (int i = 0; i < count; i++)
        {
            var row = party[i];
            int x = (i * 2 - count + 1) * 141;
            Portrait(row.hero, x, 64, 116);
            Write(HeroName(row.hero), x, 151, 248, 35, true, TextAnchor.MiddleCenter);
            bool hungry = row.life > 0 && row.satiety <= rules.hungry;
            Write(hungry ? Get(VILLAGE_HUNGER, row.satiety) : Get(row.state), x, 199, 258, 31, false,
                TextAnchor.MiddleCenter, hungry || row.life == 0 ? alert : ink);
        }

        Link(232, Page.Heroes);
        top += 232;
        Heading(VILLAGE_RESERVES, Get(VILLAGE_DETAILS), Page.Inventory);
        Band(0, 52, 850, 104, tint);
        Reserve(-284, RESOURCE_WOOD, RESOURCE_WOOD, master.GetResourceValue(RESOURCE_WOOD));
        Reserve(0, rules.foods[0].id, VILLAGE_FOOD, Total(rules.foods));
        Reserve(284, rules.medicines[0].id, VILLAGE_MEDS, Total(rules.medicines));
        Link(104, Page.Inventory);
        top += 104;
        Heading(VILLAGE_TRADE_TITLE, Get(VILLAGE_TODAY, Revenue()), Page.Business);
        int start = top;
        foreach (int site in Stores().Take(3))
            Store(site, true);

        if (top == start)
            Write(Get(VILLAGE_NO_SITE), 0, 53, 800, 33, false, TextAnchor.MiddleCenter);

        top = start + 288;
        Item(RESOURCE_WOOD, -379, 52, 70);
        Write(Get(fire), fuel.Length == 0 ? 40 : -175, 52, fuel.Length == 0 ? 730 : 300, 32, true,
            TextAnchor.MiddleLeft, fire == VILLAGE_FIRE ? green : alert);
        Write(fuel, 202, 52, 435, 31, false, TextAnchor.MiddleRight);
        top += 96;
    }

    /// <summary>Resolve the same identity as the revival and expedition panels.</summary>
    /// <param name="member">Roster entry.</param>
    /// <returns>Configured recruit name or mayor title.</returns>
    private string HeroName(HeroEntity member)
    {
        return member.recruitTaskId > 0 ? GetConfigured(TaskParameters.Read(member.recruitTaskId).heroName)
            : RoleName(master, member);
    }

    /// <summary>Display only deployed or unlocked party members.</summary>
    private void Heroes()
    {
        Heading(VILLAGE_TEAM, Get(VILLAGE_PEOPLE, party.Count));
        foreach (var row in party)
        {
            var member = row.hero;
            string role = GetLegacy(characterConfig[member.configurationId].Name);
            Portrait(member, -337, 107, 144);
            Write(Get(VILLAGE_HERO_LEVEL, HeroName(member), member.level, role), -41, 39, 410, 37, true);
            Write(Get(row.state), 293, 39, 235, 33, true, TextAnchor.MiddleRight, row.life == 0 ? alert : green);
            Write(row.life >= 0 ? Get(VILLAGE_LIFE, row.life) : Get(VILLAGE_PENDING), -96, 101, 300, 31);
            Write(Get(VILLAGE_HUNGER, row.satiety), 260, 101, 300, 31, false, TextAnchor.MiddleLeft,
                row.satiety <= rules.hungry ? alert : ink);
            Meter(-96, 136, row.life, green);
            Meter(260, 136, row.satiety, row.satiety <= rules.hungry ? alert : new Color32(189, 120, 32, 255));
            int purse = member.heroId == master.mainHeroId ? VILLAGE_CHIEF_COINS : VILLAGE_COINS;
            Write(Get(purse, row.coins), -96, 184, 300, 30);
            if (member.growth.Salary > 0)
                Write(Get(VILLAGE_HERO_WAGE, member.growth.Salary), 260, 184, 300, 30);

            int target = member.growth.TargetPower;
            Write(Get(VILLAGE_HERO_POWER, member.combatPower, target), 81, 228, 650, 30, false,
                TextAnchor.MiddleLeft, member.combatPower < target ? alert : green);
            Band(0, 266, 850, 2, rule);
            top += 270;
        }

        if (operation.ContainsKey(rules.inn))
        {
            Heading(VILLAGE_TRADE_TITLE, Get(VILLAGE_GOODS, Total(rules.foods)), Page.Business);
            Store(rules.inn, true);
        }
    }

    /// <summary>Show each balance once, separating carried items from saleable stock.</summary>
    private void Inventory()
    {
        Heading(VILLAGE_RESERVES, Get(HOME_STOCK_NOTE));
        Band(0, 36, 850, 72, tint);
        Write(Get(HOME_STOCK_ITEM), -235, 36, 330, 34, true);
        Write(Get(HOME_STOCK_SITE), 96, 36, 280, 34, true);
        Write(Get(HOME_STOCK_AMOUNT), 320, 36, 154, 34, true, TextAnchor.MiddleRight);
        top += 72;
        Add(RESOURCE_WOOD, Get(RESOURCE_WOOD), Get(HOME_STOCK_TOWN));
        foreach (int id in new[] { rules.inn, rules.clinic })
        {
            foreach (var product in rules.Menu(id))
            {
                if (master.GetResourceValue(product.id) > 0)
                    Add(product.id, product.name, FacilityName(id));
            }
        }

        foreach (var shop in businesses)
        {
            if (shop.materialId > 0 && operation.ContainsKey(shop.facilityId))
            {
                var icon = Array.Find(rules.materials, part => part.name == shop.materialName);
                Add(shop.materialId, shop.materialName, FacilityName(shop.facilityId), icon?.id ?? shop.materialId);
            }
        }

        Heading(VILLAGE_BAG, "");
        int start = top;
        foreach (var item in rules.products.Values)
        {
            if (master.GetResourceValue(item.bagId) > 0)
                Add(item.bagId, item.name, Get(HOME_STOCK_BAG), item.id);
        }

        foreach (var part in rules.materials)
        {
            if (master.GetResourceValue(part.id) > 0)
                Add(part.id, part.name, Get(HOME_STOCK_BAG));
        }

        if (start == top)
        {
            Write(Get(VILLAGE_EMPTY), 0, 56, 810, 33, false, TextAnchor.MiddleCenter);
            top += 110;
        }
    }

    /// <summary>List a distinct resource with its source and current quantity.</summary>
    /// <param name="id">Balance identity.</param>
    /// <param name="name">Item name.</param>
    /// <param name="place">Storage location.</param>
    /// <param name="iconId">Shared icon for a packed product.</param>
    private void Add(int id, string name, string place, int iconId = 0)
    {
        if (!listed.Add(id))
            return;

        if (listed.Count % 2 == 0)
            Band(0, 51, 850, 102, tint);

        Item(iconId == 0 ? id : iconId, -353, 51, 74);
        Write(name, -174, 51, 264, 35, true);
        Write(place, 96, 51, 280, 33);
        Write(master.GetResourceValue(id).ToString("N0"), 300, 51, 193, 37, true, TextAnchor.MiddleRight);
        top += 102;
    }

    /// <summary>Exclude personal inventory and unfinished production from reserve totals.</summary>
    /// <param name="items">Counter products.</param>
    /// <returns>Available units.</returns>
    private long Total(TownProduct[] items)
    {
        return items.Sum(item => master.GetResourceValue(item.id));
    }

    /// <summary>Read today's receipts after the midnight rollover.</summary>
    /// <returns>Total gold received from sales.</returns>
    private long Revenue()
    {
        return ledger?.income.Values.Sum() ?? 0;
    }

    /// <summary>Collect open counters and configured commercial facilities once.</summary>
    /// <returns>Unlocked workplace identities.</returns>
    private IEnumerable<int> Stores()
    {
        return new[] { rules.inn, rules.clinic, rules.shop }
            .Concat(businesses.Select(shop => shop.facilityId))
            .Concat(ledger?.units.Where(pair => pair.Value > 0).Select(pair => pair.Key) ?? Enumerable.Empty<int>())
            .Distinct().Where(operation.ContainsKey);
    }

    /// <summary>Compare committed receipts and payments, then inspect each facility.</summary>
    private void Business()
    {
        long income = Revenue();
        long costs = ledger?.expenses ?? 0;
        Heading(VILLAGE_ACCOUNTS, Get(VILLAGE_CLOCK, time.hour, time.minute));
        Band(0, 65, 850, 130, tint);
        Figure(-282, VILLAGE_INCOME, income);
        Figure(0, VILLAGE_EXPENSE, -costs);
        Figure(282, VILLAGE_NET, income - costs);
        top += 132;
        Heading(VILLAGE_STORES, "");
        var stores = Stores().ToList();
        foreach (int site in stores)
            Store(site, false);

        if (stores.Count == 0)
        {
            Write(Get(VILLAGE_NO_SITE), 0, 53, 820, 34, false, TextAnchor.MiddleCenter);
            top += 106;
        }

        Heading(VILLAGE_FACILITIES, Get(VILLAGE_UNLOCKED, operation.Count));
        foreach (int id in operation.Keys.Except(stores))
        {
            int status = operation[id];
            int ready = facilityConfig[id].Function == "Explore" ? VILLAGE_FLY : VILLAGE_READY;
            Write(FacilityName(id), -167, 42, 470, 34);
            Write(Get(status == 0 ? ready : status), 250, 42, 300, 32, false, TextAnchor.MiddleRight,
                status == 0 ? green : alert);
            top += 85;
        }

        Band(0, 6, 850, 2, rule);
        Write(Get(VILLAGE_DAILY), 0, 49, 846, 28, false, TextAnchor.MiddleCenter);
        top += 85;
    }

    /// <summary>Read the localized name of a configured store.</summary>
    /// <param name="site">Facility identity.</param>
    /// <returns>Display name.</returns>
    private static string FacilityName(int site)
    {
        return GetConfigured(facilityConfig[site].Name);
    }

    /// <summary>Show availability before queue status, using actual order finish times.</summary>
    /// <param name="id">Visited facility.</param>
    /// <param name="compact">Open the detail page when entering from another section.</param>
    private void Store(int id, bool compact)
    {
        var site = facilityConfig[id];
        var menu = rules.Menu(id);
        var shop = Array.Find(businesses, route => route.facilityId == id);
        int art = id == rules.inn ? 1 : id == rules.clinic ? 2 : id == rules.shop ? 3 : 4;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var order = master.GetProductionOrders(id, now).FirstOrDefault();
        int state = operation[id];
        bool active = order.product > 0 && rules.products.ContainsKey(order.product);
        string status = Get(state == 0 ? VILLAGE_OPEN : state);
        bool problem = state == VILLAGE_RUIN || state == VILLAGE_REPAIR;
        if (state == 0 && active)
            status = Get(VILLAGE_MAKING, rules.products[order.product].name);
        else if (state == 0 && shop != null && shop.materialId > 0 && master.GetResourceValue(shop.materialId) == 0)
        {
            status = Get(VILLAGE_NEED, shop.materialName);
            problem = true;
        }
        else if (state == 0 && menu.Length > 0 && Total(menu) == 0)
        {
            var missing = menu[0].costs.FirstOrDefault(cost => master.GetResourceValue(cost.id) < cost.number);
            status = missing == null ? Get(VILLAGE_MISS) : Get(VILLAGE_NEED, rules.Ingredient(missing.id).name);
            problem = true;
        }

        bool show = !compact && expanded == id;
        if (show)
            Band(0, 59, 850, 118, new Color32(236, 181, 72, 95));

        Picture(hud.VillageArt(art), -367, compact ? 50 : 58, 90, 90);
        Write(FacilityName(id), -151, compact ? 50 : 35, 292, 37, true);
        if (!compact)
        {
            string hours = Get(DirectorSystem.WorksAtNight(site) ? VILLAGE_NIGHT : VILLAGE_DAY);
            Write(hours, -151, 86, 292, 29);
        }

        Write(status, 170, compact ? 50 : 58, 375, 34, false, TextAnchor.MiddleRight, problem ? alert : green);
        Write(show ? "−" : compact ? "›" : "+", 391, compact ? 50 : 58, 52, 43, true, TextAnchor.MiddleCenter);
        int height = compact ? 96 : 120;
        Link(height, Page.Business, show ? 0 : id);
        top += height;
        if (show)
        {
            long units = 0;
            long receipt = 0;
            if (ledger != null)
            {
                ledger.units.TryGetValue(id, out units);
                ledger.income.TryGetValue(id, out receipt);
            }

            if (active)
            {
                long left = order.finish - now;
                Item(order.product, -354, 48, 64);
                Write(rules.products[order.product].name, -110, 48, 390, 33, true);
                Write(Get(VILLAGE_LEFT, (left + 999) / 1000), 236, 48, 305, 32, false, TextAnchor.MiddleRight);
                Meter(-157, 90, 100f - left / (10f * order.seconds), green);
                top += 110;
            }

            if (menu.Length > 0)
            {
                var product = active ? rules.products[order.product] : menu[0];
                var material = rules.Ingredient(product.costs[0].id);
                Write(Get(VILLAGE_GOODS, Total(menu)), -220, 41, 320, 32);
                Item(material.id, 19, 41, 60);
                Write(material.name + " × " + master.GetResourceValue(material.id), 220, 41, 330, 32,
                    false, TextAnchor.MiddleLeft);
                top += 75;
            }

            if (shop != null && shop.materialId > 0)
            {
                Write(shop.materialName, -139, 39, 486, 32);
                Write(Get(VILLAGE_ON_HAND, master.GetResourceValue(shop.materialId)), 237, 39, 302, 32,
                    false, TextAnchor.MiddleRight);
                top += 74;
            }

            Write(Get(VILLAGE_SALE, units, receipt), 0, 43, 772, 32, true);
            top += 94;
        }

        Band(0, 0, 850, 2, rule);
    }

    /// <summary>Place one resource summary.</summary>
    /// <param name="x">Horizontal center.</param>
    /// <param name="id">Resource identity.</param>
    /// <param name="title">Localized caption key.</param>
    /// <param name="amount">Displayed quantity.</param>
    private void Reserve(int x, int id, int title, long amount)
    {
        Item(id, x - 61, 52, 87);
        Write(Get(title), x + 49, 28, 139, 30, false, TextAnchor.MiddleCenter);
        Write(amount.ToString("N0"), x + 49, 76, 139, 42, true, TextAnchor.MiddleCenter);
    }

    /// <summary>Show a daily amount with an explicit sign.</summary>
    /// <param name="x">Horizontal center.</param>
    /// <param name="title">Localized caption key.</param>
    /// <param name="value">Displayed value.</param>
    private void Figure(int x, int title, long value)
    {
        Write(Get(title), x, 32, 272, 33, false, TextAnchor.MiddleCenter);
        Write(value.ToString("+#,0;-#,0;0"), x, 91, 272, 43, true, TextAnchor.MiddleCenter, value < 0 ? alert : green);
    }

    /// <summary>Separate sections with a caption and a thin rule.</summary>
    /// <param name="title">Localized caption key.</param>
    /// <param name="detail">Right aligned summary.</param>
    /// <param name="target">Destination page.</param>
    private void Heading(int title, string detail, Page? target = null)
    {
        Write(Get(title), -300, 46, 249, 40, true);
        int width = detail.Length == 0 ? 0 : Mathf.Clamp(detail.Length * 32 + 44, 65, 586);
        int span = 570 - width;
        if (span > 25)
            Band(-164 + span / 2, 46, span, 2, rule);

        if (width > 0)
            Write(target.HasValue ? detail + "  ›" : detail, 424 - width / 2, 46, width, 31, false,
                TextAnchor.MiddleRight);

        if (target.HasValue)
            Link(91, target.Value);

        top += 91;
    }

    /// <summary>Reuse a circular portrait with a thin bronze rim over the parchment.</summary>
    /// <param name="hero">Current roster member.</param>
    /// <param name="x">Column center.</param>
    /// <param name="y">Row offset.</param>
    /// <param name="size">Outer diameter.</param>
    private void Portrait(HeroEntity hero, int x, int y, int size)
    {
        if (portraitIndex == portraits.Count)
        {
            var edge = Box(content, "Portrait", 0, 0, 1, 1, new Color32(129, 75, 28, 255));
            var disc = edge.GetComponent<Image>();
            disc.sprite = hud.PortraitDisc();
            disc.raycastTarget = false;

            var clip = Box(edge, "Circle", 0, 0, 1, 1, Color.white);
            var circle = clip.GetComponent<Image>();
            circle.sprite = disc.sprite;
            circle.raycastTarget = false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var face = Box(clip, "Face", 0, 0, 1, 1, Color.white).GetComponent<Image>();
            face.raycastTarget = false;
            portraits.Add(face);
        }

        var photo = portraits[portraitIndex++];
        var mask = (RectTransform)photo.transform.parent;
        var rim = (RectTransform)mask.parent;
        rim.gameObject.SetActive(true);
        rim.anchoredPosition = new Vector2(x, -top - y);
        rim.sizeDelta = Vector2.one * size;
        mask.anchoredPosition = new Vector2(0, -size / 2);
        mask.sizeDelta = Vector2.one * (size - 8);
        photo.rectTransform.anchoredPosition = new Vector2(0, -size / 2 + 4);
        photo.rectTransform.sizeDelta = mask.sizeDelta;
        photo.sprite = hud.ExpeditionPortrait(hero);
    }

    /// <summary>Use the same art as pickup and delivery.</summary>
    /// <param name="id">Resource identity.</param>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the current row.</param>
    /// <param name="size">Control size.</param>
    private void Item(int id, int x, int y, int size)
    {
        var sprite = hud.Delivery(id)?.icon;
        if (sprite)
            Picture(sprite, x, y, size, size);
    }

    /// <summary>Grow a compact meter from the left edge.</summary>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the current row.</param>
    /// <param name="amount">Completion percentage.</param>
    /// <param name="color">Display tint.</param>
    private void Meter(int x, int y, float amount, Color color)
    {
        Band(x, y, 300, 15, rule);
        int length = Mathf.RoundToInt(3 * Mathf.Clamp(amount, 0, 100));
        Band(x - 150 + length / 2, y, length, 15, color);
    }

    /// <summary>Reuse the next caption in the combined service scroll view.</summary>
    /// <param name="value">Displayed value.</param>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the current row.</param>
    /// <param name="width">Control width.</param>
    /// <param name="size">Control size.</param>
    /// <param name="bold">Use the heading weight.</param>
    /// <param name="align">Caption alignment.</param>
    /// <param name="color">Display tint.</param>
    private void Write(string value, int x, int y, int width, int size, bool bold = false,
        TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
    {
        if (textIndex == labels.Count)
            labels.Add(Label(content, "", 0, 0, 1, 1, size));

        var label = labels[textIndex++];
        label.gameObject.SetActive(true);
        label.text = value;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.color = color ?? ink;
        label.alignment = align;
        label.fontSize = label.resizeTextMaxSize = size;
        label.rectTransform.sizeDelta = new Vector2(width, size + 18);
        label.rectTransform.anchoredPosition = new Vector2(x, -top - y);
    }

    /// <summary>Display a non-blocking illustration beneath the report text.</summary>
    /// <param name="sprite">Shared artwork.</param>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the current row.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    private void Picture(Sprite sprite, int x, int y, int width, int height)
    {
        Band(x, y, width, height, Color.white, sprite);
    }

    /// <summary>Reuse art in a separate layer so a changed row count never covers its labels.</summary>
    /// <param name="x">Horizontal center.</param>
    /// <param name="y">Offset from the current row.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="color">Display tint.</param>
    /// <param name="sprite">Shared artwork.</param>
    private void Band(int x, int y, int width, int height, Color color, Sprite sprite = null)
    {
        if (imageIndex == graphics.Count)
        {
            var image = Box(content, "Art", 0, 0, 1, 1, color).GetComponent<Image>();
            image.raycastTarget = false;
            image.transform.SetSiblingIndex(imageIndex);
            graphics.Add(image);
        }

        var item = graphics[imageIndex++];
        item.gameObject.SetActive(true);
        item.sprite = sprite;
        item.preserveAspect = sprite && sprite != hud.VillageArt(0);
        item.color = color;
        item.rectTransform.sizeDelta = new Vector2(width, height);
        item.rectTransform.anchoredPosition = new Vector2(x, -top - y);
    }

    /// <summary>Attach navigation to the whole section and let ScrollRect handle drags.</summary>
    /// <param name="height">Control height.</param>
    /// <param name="target">Destination page.</param>
    /// <param name="site">Optional destination workplace.</param>
    private void Link(int height, Page target, int site = 0)
    {
        if (linkIndex == links.Count)
        {
            var rect = Box(content, "Section", 0, 0, 850, height, Color.clear);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            links.Add(button);
        }

        var link = links[linkIndex++];
        link.gameObject.SetActive(true);
        link.name = target + "_" + site;
        var area = (RectTransform)link.transform;
        area.sizeDelta = new Vector2(850, height);
        area.anchoredPosition = new Vector2(0, -top - height / 2);
        link.onClick.RemoveAllListeners();
        link.onClick.AddListener(() => Select(target, site));
    }
}
