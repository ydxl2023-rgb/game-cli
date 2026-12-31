using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Chapter route, encounter preview and station roster for Home expeditions.</summary>
internal sealed class UILevelExpedition
{
    /// <summary>Home owns the shared parchment, controls and portrait sprites.</summary>
    private readonly UIHome hud;

    /// <summary>Coordinates are measured from the top center of the parchment.</summary>
    private readonly RectTransform frame;

    /// <summary>Current Home typeface.</summary>
    private readonly Font font;

    /// <summary>Default parchment ink.</summary>
    private readonly Color ink = new Color32(77, 45, 28, 255);

    /// <summary>Completed stages and deployed companions.</summary>
    private readonly Color green = new Color32(55, 103, 66, 255);

    /// <summary>Place touch targets on the authored map and launch the chosen encounter directly.</summary>
    internal UILevelExpedition(UIHome owner, GameObject panel, MasterEntity master, int mission,
        HeroEntity[] heroes, TownBusiness[] shops, LevelRoute route, Texture2D overview,
        Func<int, int[], bool> depart, Action close)
    {
        hud = owner;
        frame = (RectTransform)panel.transform.Find("Window");
        frame.sizeDelta = new Vector2(1000, 1660);
        var area = ((RectTransform)hud.transform).rect;
        frame.localScale = Vector3.one * Mathf.Min(1f, area.width / 1060, area.height / 1800);
        frame.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        var title = frame.Find("Title").GetComponent<Text>();
        font = title.font;
        title.gameObject.SetActive(false);

        var rule = TaskParameters.Definition(mission);
        int chapter = rule.levelChapter;
        int cleared = route.Cleared(master);
        var task = master.tasks.GetCurrentTask();
        bool active = task?.taskId == mission;
        int current = active ? rule.levelNumber : route.Resume(master);
        var selected = heroes.Take(rule.partySize).Select(hero => hero.heroId).ToList();
        var companions = new List<Image>();
        var nodes = new List<Image>();

        Label("Chapter", $"第 {chapter} 章   {route.stages[0].chapterName}", -146, 149, 560, 48, true)
            .alignment = TextAnchor.MiddleLeft;
        Label("Progress", $"已通关  {cleared}/{route.stages.Count}", 205, 150, 230, 31, true).color = green;
        var dismiss = ActionButton("Close", "×", 383, 149, 82, close);
        dismiss.image.sprite = hud.mailTemplate.secondarySprite;
        Rule(210);

        const float size = 852;
        const float top = 235;
        Block("Border", 0, top + size / 2, size + 6, size + 6, ink).raycastTarget = false;
        var picture = new GameObject("Overview", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        picture.transform.SetParent(frame, false);
        Place(picture.rectTransform, 0, top + size / 2, size, size);
        picture.raycastTarget = false;
        picture.texture = overview;
        var design = route.thumbnail;
        if (design != null)
        {
            var crop = design.frame;
            picture.uvRect = new Rect((float)crop[0] / design.width, 1f - (float)(crop[1] + crop[3]) / design.height,
                (float)crop[2] / design.width, (float)crop[3] / design.height);
        }

        var hint = Label("Hint", "", 0, 1135, 865, 30);
        var party = Label("Party", "", 0, 1224, 845, 34, true);
        Rule(1178);
        foreach (var map in route.stages)
        {
            int number = map.number;
            var center = map.camps[0].center;
            float u = design == null ? (center.x + .5f) / route.terrain.width : design.labels[number - 1][0] / 1280;
            float v = design == null ? 1 - (center.z + .5f) / route.terrain.height : design.labels[number - 1][1] / 1280;
            float width = 58 + 26 * map.roomName.Length;
            float x = Mathf.Clamp((u - .5f) * size, (width - size) / 2, (size - width) / 2);
            float y = top + Mathf.Clamp(v * size, 38, size - 38);
            var hit = Block("Level_" + number, x, y, width, 76, Color.clear);
            var marker = Block("Marker", x, y, width, 54, ink);
            marker.raycastTarget = false;
            nodes.Add(marker);
            bool passed = number <= cleared;
            string caption = passed ? $"{number:00}\n已通" : number.ToString("00");
            var index = Label("Index", caption, x - width / 2 + 25, y, 50, passed ? 19 : 25, true);
            index.rectTransform.sizeDelta = new Vector2(50, 54);
            index.color = new Color32(255, 215, 132, 255);
            var name = Label("Place", map.roomName, x + 21, y, width - 42, 25, true);
            name.color = Color.white;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = marker;
            button.onClick.AddListener(() => Submit(number));
        }

        var view = Block("PartyViewport", 0, 1348, 850, 164, Color.clear).rectTransform;
        view.gameObject.AddComponent<RectMask2D>();
        var strip = new GameObject("Roster", typeof(RectTransform)).GetComponent<RectTransform>();
        strip.SetParent(view, false);
        strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0, .5f);
        strip.sizeDelta = new Vector2(Mathf.Max(850, heroes.Length * 164), 164);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        scroll.content = strip;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        for (int i = 0; i < heroes.Length; i++)
        {
            var hero = heroes[i];
            float x = (i - (heroes.Length - 1) * .5f) * 164;
            var tile = Block("Companion_" + hero.heroId, x, 1348, 145, 148, green);
            var face = Block("Face", x, 1327, 88, 88, Color.white);
            face.sprite = hud.ExpeditionPortrait(hero);
            face.raycastTarget = false;
            var name = Label("Hero", TaskParameters.Definition(hero.recruitTaskId).heroName, x, 1395, 145, 26, true);
            name.color = Color.white;
            tile.transform.SetParent(strip, false);
            Place(tile.rectTransform, x, 82, 145, 148);
            face.transform.SetParent(tile.transform, false);
            Place(face.rectTransform, 0, 53, 88, 88);
            name.transform.SetParent(tile.transform, false);
            Place(name.rectTransform, 0, 120, 145, 42);
            companions.Add(tile);
            tile.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (!selected.Remove(hero.heroId))
                {
                    if (selected.Count == rule.partySize)
                        selected.RemoveAt(0);

                    selected.Add(hero.heroId);
                }

                RefreshParty();
            });
        }

        if (heroes.Length == 0)
            Label("Solo", "暂无随行英雄，村长可单人试炼", 0, 1345, 840, 32);

        bool building = active && rule.buildFor > 0 && !rule.hideBuildCosts;
        Label("Objective", active ? CommonText.GetConfigured(Config.Excel.taskConfig[mission].Description)
            : "点击地图上的地名，直接进入该关", 0, building ? 1460 : 1485, 856, 32, true);
        if (building)
        {
            var site = Config.Excel.facilityConfig[rule.buildFor];
            var bill = TaskParameters.Definition(site.UnlockTask);
            var costs = bill.costs.Select(cost => CommonText.Get(Config.Excel.TEXT_BUILDING_COST,
                CommonText.Get(cost.id), cost.number)).ToList();
            if (bill.repairWood > 0)
                costs.Add(CommonText.Get(Config.Excel.TEXT_BUILDING_COST, CommonText.Get(Config.Excel.RESOURCE_WOOD),
                    bill.repairWood));

            string name = CommonText.GetConfigured(site.Name);
            var line = CommonText.Get(Config.Excel.TEXT_BUILDING_BILL, name, string.Join("   ", costs));
            Fit(Label("BuildCosts", line, 0, 1503, 850, 27));
        }

        if (active)
        {
            string reward = task.cargoOnly ? rule.monsterCargo : Rewards(mission, shops);
            if (rule.nextExpedition > 0)
            {
                var next = TaskParameters.Definition(rule.nextExpedition);
                reward += "    →    " + CommonText.Get(Config.Excel.TEXT_BUILDING_NEXT,
                    next.levelNumber, next.monsterCargo);
            }

            var preview = Label("Reward", "任务奖励    " + reward, 0, 1540, 850, 29);
            preview.color = green;
            Fit(preview);
        }

        RefreshParty();

        void RefreshParty()
        {
            party.text = $"村长带队     随行英雄  {selected.Count} / {rule.partySize}";
            for (int i = 0; i < companions.Count; i++)
                companions[i].color = selected.Contains(heroes[i].heroId) ? green : new Color32(127, 109, 91, 255);

            bool ready = selected.Count >= rule.minimumParty && route.CanSave(current, mission, master);
            hint.text = ready ? "点击地名出发   ·   金色当前   绿色已通   深色试炼"
                : selected.Count < rule.minimumParty ? $"点击地名试炼，不计进度。远征需 {rule.minimumParty} 名英雄"
                : "点击地名试炼，不计进度。正式远征需驿站和补给";
            for (int i = 0; i < nodes.Count; i++)
            {
                bool save = selected.Count >= rule.minimumParty && route.CanSave(i + 1, mission, master);
                bool objective = active && current == i + 1 && rule.buildFor > 0;
                nodes[i].color = i < cleared && !objective ? green : save ? new Color32(161, 82, 23, 255)
                    : new Color32(33, 52, 48, 255);
            }
        }

        void Submit(int number)
        {
            if (!depart(number, selected.ToArray()))
                hint.text = "当前无法出发，请检查队伍状态";
        }
    }

    /// <summary>Render the committed drops or an explicitly unranked trial result.</summary>
    internal UILevelExpedition(UIHome owner, GameObject panel, RawImage emblem, LevelMap map,
        LevelMap next, TaskResponse receipt, string cargo, LevelReport report, Dictionary<int, int> gathered,
        MasterEntity master, Action leave, Action proceed)
    {
        hud = owner;
        frame = (RectTransform)panel.transform.Find("Window");
        var title = frame.Find("Title").GetComponent<Text>();
        font = title.font;
        title.gameObject.SetActive(false);
        bool trial = receipt == null;
        bool final = next == null;
        var settled = receipt?.taskId > 0 ? TaskParameters.Definition(receipt.taskId) : null;
        var drops = receipt?.levelLoot == null ? new Dictionary<int, int>() : new Dictionary<int, int>(receipt.levelLoot);
        foreach (var pair in gathered)
        {
            drops.TryGetValue(pair.Key, out int current);
            drops[pair.Key] = current + pair.Value;
        }

        if (receipt?.levelOverflow > 0)
        {
            int currency = map.encounter.currency;
            drops.TryGetValue(currency, out int amount);
            drops[currency] = amount + receipt.levelOverflow;
        }

        var items = new List<(int id, int count)>();
        if (receipt?.levelDrops != null)
            items.AddRange(receipt.levelDrops.GroupBy(id => id).Select(group => (group.Key, group.Count())));

        items.AddRange(drops.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)));
        const int columns = 6;
        int lines = (items.Count + columns - 1) / columns;
        bool pursuit = !final && settled?.nextExpedition > 0 && master.tasks.foregroundId == settled.nextExpedition;
        bool progress = !string.IsNullOrEmpty(settled?.cargoProgress);
        float table = trial ? 430 : 466 + lines * 140;
        if (progress)
            table += 52;

        float height = table + 310 + report.rows.Count * 82;
        frame.sizeDelta = new Vector2(950, height);
        var area = ((RectTransform)panel.transform.parent).rect;
        frame.localScale = Vector3.one * Mathf.Min(1f, area.width / 1020, area.height / (height + 180));
        var crest = UnityEngine.Object.Instantiate(emblem, frame, false);
        Place(crest.rectTransform, 0, 25, 152, 152);
        crest.rectTransform.localScale = Vector3.one;
        crest.raycastTarget = false;
        crest.gameObject.SetActive(true);

        string heading = trial ? "试炼完成" : final ? "章节通关" : "关卡通关";
        Label("Victory", heading, 0, 151, 550, 62, true);
        foreach (int side in new[] { -1, 1 })
        {
            var gold = new Color32(148, 99, 43, 210);
            Block("Line", 269 * side, 151, 192, 3, gold);
            Block("Diamond", 173 * side, 151, 14, 14, gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        Label("Area", $"第 {map.number} 关   {map.roomName}    ·    击败 {map.EnemyCount()} 名敌人", 0, 232, 815, 35, true);
        Block("Rule", 0, 286, 798, 2, new Color32(108, 73, 49, 130));
        if (trial)
            Label("Practice", "试炼不计入远征进度，不发放奖励", 0, 344, 800, 34);
        else
        {
            Label("Loot", items.Count == 0 ? "本关没有新增掉落" : "本关获得", 0, 335, 780, 35, true);
            if (items.Count > 0)
                ShowRewards(items, columns, settled);

            string note = receipt.levelOverflow > 0 ? "背包已满，放不下的装备已折算为金币" : "";
            if (!string.IsNullOrEmpty(cargo))
                note = settled == null ? "返村领取任务奖励    " + cargo
                    : CommonText.Get(Config.Excel.LEVEL_CARGO_SETTLED, cargo);

            if (progress)
            {
                var caption = settled.cargoProgress;
                if (pursuit)
                    caption += "    →    " + CommonText.Get(Config.Excel.TEXT_BUILDING_NEXT,
                        next.number, next.roomName);

                Fit(Label("Progress", caption, 0, table - 109, 850, 36, true));
            }

            var captionText = Label("Receipt", note, 0, table - 57, 850, 31, true);
            captionText.color = green;
            Fit(captionText);
        }

        Block("Divider", 0, table, 830, 2, new Color32(108, 73, 49, 130));
        ReportRow(table + 52, "英雄", "造成伤害", "有效治疗", "产生仇恨", true);
        int line = 0;
        foreach (var row in report.rows)
        {
            var hero = master.GetHero(row.heroId);
            string name = row.heroId == master.mainHeroId ? "村长" : TaskParameters.Definition(hero.recruitTaskId).heroName;
            float y = table + 134 + line * 82;
            if (line % 2 == 0)
                Block("Stripe", 0, y, 840, 78, new Color32(111, 67, 34, 22));

            var face = Block("HeroPortrait", -384, y, 68, 68, Color.white);
            face.sprite = hud.ExpeditionPortrait(hero);
            face.preserveAspect = true;
            ReportRow(y, name, row.damage.Double.ToString("N0"), row.healing.Double.ToString("N0"),
                row.threat.Double.ToString("N0"), false);
            line++;
        }

        float bottom = height - 130;
        bool returnFirst = final || settled != null && !pursuit;
        string primary = pursuit ? CommonText.Get(Config.Excel.LEVEL_CARGO_FOLLOW) : final ? "留在此地" : "前往下一关";
        string secondary = "返回村庄";
        if (returnFirst)
            (primary, secondary) = (secondary, primary);

        var back = ActionButton("Leave", secondary, -198, bottom, 312, returnFirst ? proceed : leave);
        back.image.sprite = hud.mailTemplate.secondarySprite;
        ActionButton("Proceed", primary, 178, bottom, 352, returnFirst ? leave : proceed);
    }

    private static void Fit(Text text)
    {
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 20;
        text.resizeTextMaxSize = text.fontSize;
    }

    private void ReportRow(float y, string hero, string damage, string healing, string threat, bool header)
    {
        var label = Label("Hero", hero, header ? -310 : -267, y, 140, 32, true);
        if (!header)
            label.alignment = TextAnchor.MiddleLeft;

        Fit(label);
        Fit(Label("Damage", damage, -105, y, 198, 33, header));
        var heal = Label("Healing", healing, 105, y, 198, 33, header);
        heal.color = green;
        Fit(heal);
        Fit(Label("Threat", threat, 317, y, 198, 33, header));
    }

    /// <summary>Use the bag slot's built-in quantity label for every reward.</summary>
    /// <param name="items">All committed rewards grouped by inventory key.</param>
    /// <param name="columns">Maximum number of slots per line.</param>
    /// <param name="settled">Construction contract for a resource without an inventory item.</param>
    private void ShowRewards(List<(int id, int count)> items, int columns, TaskParameters settled)
    {
        UIResourceManager.GetSingleton().LoadAsync<GameObject>("Assets/Data/Widgets/Character/ItemSlot.prefab", asset =>
        {
            if (!frame)
                return;

            var template = ((GameObject)asset).GetComponent<UIItemSlot>();
            Color32[] colors = { new(83, 67, 54, 255), new(43, 106, 38, 255), new(22, 78, 156, 255),
                new(108, 46, 148, 255), new(168, 65, 9, 255) };

            for (int i = 0; i < items.Count; i++)
            {
                int line = i / columns;
                int width = Mathf.Min(columns, items.Count - line * columns);
                float x = (i % columns - (width - 1) * 0.5f) * 140;
                var slot = UnityEngine.Object.Instantiate(template, frame, false);
                Place((RectTransform)slot.transform, x, 445 + line * 140, 116, 116);
                slot.gameObject.SetActive(true);
                slot.GetComponent<CanvasGroup>().blocksRaycasts = false;
                slot.Ref(new VMItemSlot());

                var (id, count) = items[i];
                var product = TownProducts.current.BagProduct(id);
                var delivery = hud.Delivery(product?.id ?? id);
                slot.vm.IconVisible = true;
                if (settled?.materialId == id && !string.IsNullOrEmpty(settled.cargoIcon))
                {
                    slot.vm.Icon = settled.cargoIcon;
                    slot.vm.Edge = colors[0];
                }
                else if (delivery != null)
                {
                    slot.transform.Find("Icon").GetComponent<Image>().overrideSprite = delivery.icon;
                    slot.vm.Edge = colors[0];
                }
                else
                {
                    var item = Config.Excel.itemConfig[id];
                    slot.vm.Icon = UICharacter.ItemIcon(item);
                    slot.vm.Edge = colors[Mathf.Clamp(item.Quality - 1, 0, colors.Length - 1)];
                }

                slot.vm.Select = false;
                slot.vm.Locked = false;
                slot.vm.Arrow = false;
                slot.vm.Amount = 0;
                slot.vm.Text = "×" + count;
            }
        });
    }

    /// <summary>Preview and receipt use the same configured cargo and currency.</summary>
    internal static string Rewards(int id, TownBusiness[] shops)
    {
        var task = TaskParameters.Definition(id);

        return string.Join("    ", Config.Excel.taskConfig[id].Rewards.Select(item =>
        {
            var shop = Array.Find(shops, entry => entry.materialId == item.Id);
            string name = item.Id == task.materialId && !string.IsNullOrEmpty(task.monsterCargo)
                ? task.monsterCargo : item.Id == 70001 ? "金币" : shop?.materialName ?? "物资";

            return $"{name} × {item.Num}";
        }));
    }

    /// <summary>Use the mail action sprite and native button hit area.</summary>
    private Button ActionButton(string name, string caption, float x, float y, float width, Action click = null)
    {
        var button = UnityEngine.Object.Instantiate(hud.mailTemplate.actionTemplate, frame, false);
        button.name = name;
        Place((RectTransform)button.transform, x, y, width, 88);
        var label = button.GetComponentInChildren<Text>(true);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.rectTransform.sizeDelta = Vector2.zero;
        label.text = caption;

        if (click != null)
            button.onClick.AddListener(click.Invoke);

        button.gameObject.SetActive(true);

        return button;
    }

    /// <summary>Light divider between travel, encounter and party sections.</summary>
    private void Rule(float y)
    {
        Block("Rule", 0, y, 850, 2, new Color32(108, 73, 49, 150)).raycastTarget = false;
    }

    /// <summary>Create an image in parchment coordinates.</summary>
    private Image Block(string name, float x, float y, float width, float height, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(frame, false);
        Place(image.rectTransform, x, y, width, height);
        image.color = color;

        return image;
    }

    /// <summary>Leave all pointer input to the underlying controls.</summary>
    private Text Label(string name, string value, float x, float y, float width, int size, bool bold = false)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(frame, false);
        Place(label.rectTransform, x, y, width, size + 24);
        label.raycastTarget = false;
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = ink;
        label.text = value;

        return label;
    }

    /// <summary>Position a control relative to the center of the top edge.</summary>
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
