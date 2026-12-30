using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Oathx.Widget;
using Oathx.Battle;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the player snapshot and current task without changing progression.</summary>
[Config("Assets/Data/Widgets/Home/UIHome.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed class UIHome : UIWidget<VMHome>
{
    /// <summary>Permission sampled after the latest completed Home batch.</summary>
    internal bool canGuide;

    /// <summary>Existing bottom hero menu entry.</summary>
    internal RectTransform heroEntry { get; private set; }

    /// <summary>Shared parchment from the talent screen.</summary>
    [SerializeField]
    internal Sprite counterPaper;

    /// <summary>Original overhead layouts for the active world.</summary>
    [SerializeField]
    internal RectTransform heroPlate;

    [SerializeField]
    internal RectTransform monsterPlate;

    [SerializeField]
    internal RectTransform bossPlate;

    /// <summary>Modal conversation owned by the current Home view.</summary>
    private GameObject dialogue;

    /// <summary>Whether gameplay input is captured by the dialogue.</summary>
    internal bool dialogueOpen
    {
        get { return dialogue; }
    }

    /// <summary>Resource presentation shared by collection, deliveries and guest payments.</summary>
    [System.Serializable]
    internal sealed class DeliveryAsset
    {
        /// <summary>Inventory resource key.</summary>
        public int resource;

        /// <summary>Icon used in the delivery arc.</summary>
        public Sprite icon;

        /// <summary>Optional walk-up pickup.</summary>
        public GameObject prefab;
    }

    /// <summary>Resource artwork authored on the Home prefab.</summary>
    [SerializeField]
    private DeliveryAsset[] deliveries;

    /// <summary>Shared repair defaults used by the interaction and its task label.</summary>
    private CampfireRules constructionRules;

    /// <summary>Chapter parts use the same icon for combat, settlement and construction.</summary>
    private readonly Dictionary<int, DeliveryAsset> parts = new Dictionary<int, DeliveryAsset>();

    /// <summary>Authored mail page using the same canvas as the Home controls.</summary>
    [SerializeField]
    internal UIMail mailTemplate;

    /// <summary>Open the report at the village summary.</summary>
    internal System.Func<bool> openVillage;

    /// <summary>Shared illustrated header and service symbols for the village report.</summary>
    [SerializeField]
    private Sprite[] villageArt;

    /// <summary>Village controls hidden during combat.</summary>
    [SerializeField]
    private GameObject village;

    /// <summary>Landing point on the bottom hero menu.</summary>
    [SerializeField]
    internal RectTransform heroMenuIcon;

    /// <summary>Button center in HUD coordinates, retained if the counter closes before settlement.</summary>
    internal Vector3 purchaseOrigin;

    /// <summary>Hero portrait shortcut.</summary>
    [SerializeField]
    private Button portrait;

    /// <summary>Bottom-up hunger overlay clipped to the chief portrait.</summary>
    [SerializeField]
    private Image hungerMask;

    /// <summary>Last value painted on this portrait.</summary>
    private (int units, int capacity, bool starving) displayedSatiety;

    /// <summary>Menu entries without an installed system.</summary>
    [SerializeField]
    private Button[] pending;

    /// <summary>Local feedback authored on the prefab.</summary>
    [SerializeField]
    private Text unavailable;

    /// <summary>Expanded list of village shortcuts.</summary>
    [SerializeField]
    private GameObject overflow;

    /// <summary>Toggle the expanded shortcuts.</summary>
    [SerializeField]
    private Button more;

    /// <summary>Village overview toggle.</summary>
    [SerializeField]
    private Button overview;

    /// <summary>Unlocked facility names.</summary>
    [SerializeField]
    private Text facilities;

    /// <summary>Initial village state before the first unlock.</summary>
    [SerializeField]
    private Text emptyVillage;

    /// <summary>Selected player level.</summary>
    [SerializeField]
    private Text level;

    /// <summary>Manual skill controls.</summary>
    [SerializeField]
    private Button[] skills;

    /// <summary>Radial cooldown overlays.</summary>
    [SerializeField]
    private Image[] cooldowns;

    /// <summary>Manual threat control stays available without replacing the village menu.</summary>
    private readonly Button[] guardButtons = new Button[2];
    private readonly Image[] guardCooldowns = new Image[2];
    private int[] guardSkills;

    /// <summary>Skill art shared with the learning page.</summary>
    [SerializeField]
    private Sprite[] icons;

    /// <summary>Combat controls and health meters.</summary>
    [SerializeField]
    private GameObject battle;

    /// <summary>Player health, mana and target health.</summary>
    [SerializeField]
    private Image[] meters;

    /// <summary>Current opponent name.</summary>
    [SerializeField]
    private Text opponent;

    /// <summary>Slot identity in the active weapon catalog.</summary>
    private readonly int[] slots = new int[5];

    /// <summary>Last displayed skill per control.</summary>
    private readonly int[] displayed = new int[5];

    /// <summary>Last opponent template used to resolve the localized name.</summary>
    private int opponentId;

    /// <summary>Allow a fallen mayor to call for help without navigating.</summary>
    private bool spiritGuide;

    /// <summary>Calendar hour shared by the task bar and inbox.</summary>
    internal int dayStartHour { get; set; }

    /// <summary>Shade the missing satiety without affecting portrait input.</summary>
    /// <param name="units">Chief satiety in sixtieths of a point.</param>
    /// <param name="capacity">Current maximum in the same units as satiety.</param>
    /// <param name="starving">Active hunger penalty.</param>
    /// <returns>Whether the portrait changed.</returns>
    public bool ShowSatiety(int units, int capacity, bool starving)
    {
        if (displayedSatiety == (units, capacity, starving))
            return false;

        displayedSatiety = (units, capacity, starving);
        var rules = TownProducts.current;
        hungerMask.fillAmount = 1f - (float)units / capacity;
        if (starving)
            hungerMask.color = new Color32(212, 32, 16, 148);
        else if (units * 100L < capacity * (long)rules.hungry)
            hungerMask.color = new Color32(224, 107, 12, 120);
        else
            hungerMask.color = new Color32(27, 17, 14, 115);

        return true;
    }

    /// <summary>Explain a blocked visit using the configured attendant and opening hour.</summary>
    internal string RestNotice(int facilityId)
    {
        var facility = Config.Excel.facilityConfig[facilityId];
        string name = CommonText.GetConfigured(facility.NpcName);

        return $"{name}已休息，{dayStartHour:00}:00 后可继续任务。";
    }

    /// <summary>Authored HUD controls in front of projected scene actions.</summary>
    private RectTransform[] foreground;

    /// <summary>Screen areas shared by all markers in the current frame.</summary>
    private readonly System.Collections.Generic.List<Rect> occupied = new System.Collections.Generic.List<Rect>();

    private int layoutFrame = -1;

    /// <summary>Envelope atlas region shared with the pickup animation.</summary>
    internal RawImage mailIcon { get; private set; }

    /// <summary>Read collected letters without returning to the mailbox.</summary>
    public System.Func<bool> openMail { private get; set; }

    /// <summary>Browse the current expedition chapter from the exploration entry.</summary>
    internal System.Func<bool> openExpedition;

    /// <summary>Use the chief's circular silhouette for the village roster.</summary>
    /// <returns>Round mask from the Home portrait.</returns>
    internal Sprite PortraitDisc()
    {
        return hungerMask.sprite;
    }

    /// <summary>Read an illustration in the order supplied by the village art preset.</summary>
    /// <param name="index">Banner, inn, clinic, shop, or generic facility.</param>
    /// <returns>Illustration for this part of the report.</returns>
    internal Sprite VillageArt(int index)
    {
        return villageArt[index];
    }

    /// <summary>Resolve a roster portrait from the shared Home icon collection.</summary>
    internal Sprite ExpeditionPortrait(HeroEntity hero)
    {
        return ExpeditionPortrait(hero.configurationId);
    }

    /// <summary>Resolve the configured portrait before an offer has a persistent hero.</summary>
    internal Sprite ExpeditionPortrait(int characterId)
    {
        var name = System.IO.Path.GetFileName(Config.Excel.characterConfig[characterId].HeadUrl);

        return icons.FirstOrDefault(icon => icon && icon.name == name);
    }

    /// <summary>Show only committed gains, including bag overflow and level changes.</summary>
    /// <param name="player">Updated player.</param>
    /// <param name="rewards">Server receipt.</param>
    /// <param name="promoted">Heroes that gained levels.</param>
    public void ShowRewards(MasterEntity player, KillRewards rewards, List<int> promoted)
    {
        RefreshCurrencies(player);
        level.text = player.GetHero(player.mainHeroId).level.ToString(CultureInfo.InvariantCulture);
        var text = rewards.gold > 0 ? $"金币 +{rewards.gold}" : string.Empty;
        if (rewards.heroes.Count > 0)
        {
            long gain = rewards.heroes[0].gained;
            text += rewards.heroes.All(entry => entry.gained == gain)
                ? $"   每人经验 +{gain}" : $"   队伍经验 +{rewards.heroes.Sum(entry => entry.gained)}";
        }

        foreach (var pair in rewards.items.Take(2))
        {
            string name = Config.Excel.itemConfig.TryGetValue(pair.Key, out var item)
                ? CommonText.GetLegacy(item.Name)
                : TownProducts.current.BagProduct(pair.Key)?.name ?? TownProducts.current.Ingredient(pair.Key).name;
            text += $"   {name} ×{pair.Value}";
        }

        if (rewards.items.Count > 2)
            text += $" 等{rewards.items.Count}种";

        if (rewards.overflow > 0)
            text += $"   背包已满，含折价 {rewards.overflow} 金币";

        if (promoted.Count == 1)
        {
            var hero = player.GetHero(promoted[0]);
            var name = hero.heroId == player.mainHeroId ? "村长"
                : CommonText.GetLegacy(Config.Excel.characterConfig[hero.configurationId].Name);
            text += $"   {name}升至 {hero.level} 级";
        }
        else if (promoted.Count > 1)
            text += $"   {promoted.Count} 人升级";

        if (text.Length > 0)
            ShowSkillFeedback(text.TrimStart());
    }

    /// <summary>Resolve shared visual assets for a configured resource.</summary>
    /// <param name="resource">Inventory resource key.</param>
    /// <returns>Matching asset or null for a resource without a delivery visual.</returns>
    internal DeliveryAsset Delivery(int resource)
    {
        if (parts.TryGetValue(resource, out var part))
            return part;

        return System.Array.Find(deliveries, item => item.resource == resource);
    }

    /// <summary>Prepare the construction arcs when entering the village.</summary>
    /// <param name="rules">Village repair costs.</param>
    internal void LoadParts(CampfireRules rules)
    {
        constructionRules = rules;
        foreach (int id in Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs))
        {
            var rule = TaskParameters.Definition(id);
            if (rule.buildFor == 0 || string.IsNullOrEmpty(rule.cargoIcon))
                continue;

            UIResourceManager.GetSingleton().LoadAsync<Sprite>(rule.cargoIcon, asset =>
            {
                if (this && asset is Sprite sprite)
                    parts[rule.materialId] = new DeliveryAsset { resource = rule.materialId, icon = sprite };
            });
        }
    }

    /// <summary>Read one line per tap and resume the interaction after the last line.</summary>
    /// <param name="lines">Ordered speakers and text.</param>
    /// <param name="complete">Continue the pending interaction.</param>
    /// <returns>Whether a conversation opened.</returns>
    internal bool ShowDialogue(DialogueLine[] lines, System.Action complete)
    {
        if (dialogue || lines.Length == 0)
            return false;

        int index = 0;
        dialogue = CreateNpcVisit("Dialogue", lines[0].speaker, null, lines[0].text);
        var frame = (RectTransform)dialogue.transform.Find("Window");
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0f);
        frame.anchoredPosition = new Vector2(0f, 400f);
        frame.sizeDelta = new Vector2(950f, 360f);
        var title = frame.Find("Title").GetComponent<Text>();
        title.rectTransform.anchoredPosition = new Vector2(0, 113f);
        title.alignment = TextAnchor.MiddleLeft;
        title.color = new Color32(92, 48, 22, 255);
        title.fontSize = 39;
        var body = frame.Find("Message").GetComponent<Text>();
        body.rectTransform.sizeDelta = new Vector2(820f, 152f);
        body.alignment = TextAnchor.MiddleLeft;
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.color = title.color;
        body.fontSize = 35;
        var hint = Instantiate(title, frame, false);
        hint.name = "Continue";
        hint.fontSize = 26;
        hint.rectTransform.anchoredPosition = new Vector2(0f, -119f);
        hint.alignment = TextAnchor.MiddleRight;
        hint.text = lines.Length > 1 ? "点击继续  »" : "点击关闭";
        var advance = frame.gameObject.AddComponent<Button>();
        advance.transition = Selectable.Transition.None;
        advance.onClick.AddListener(() =>
        {
            index++;
            if (index < lines.Length)
            {
                title.text = lines[index].speaker;
                body.text = lines[index].text;
                if (index == lines.Length - 1)
                    hint.text = "点击关闭";
            }
            else
            {
                CloseTaskDialogue();
                complete?.Invoke();
            }
        });

        return true;
    }

    /// <summary>Dismiss an interrupted scene dialogue without accepting the next step.</summary>
    internal void CloseTaskDialogue()
    {
        if (dialogue)
        {
            dialogue.SetActive(false);
            Destroy(dialogue);
            dialogue = null;
        }
    }

    /// <summary>Present the village panel skin with the selected service title.</summary>
    /// <param name="service">Service identifier.</param>
    /// <param name="caption">Localized title.</param>
    /// <param name="message">Optional empty state.</param>
    /// <param name="close">Dismiss the visit when the player taps outside an action.</param>
    /// <returns>Modal root for the service controls.</returns>
    internal GameObject CreateNpcVisit(string service, string caption, System.Action close, string message = null)
    {
        var panel = new GameObject("NpcVisit_" + service, typeof(RectTransform), typeof(Image));
        var mask = (RectTransform)panel.transform;
        mask.SetParent(transform, false);
        mask.anchorMin = Vector2.zero;
        mask.anchorMax = Vector2.one;
        mask.offsetMin = mask.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.42f);

        if (close != null)
        {
            var dismiss = panel.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(() => close());
        }

        var frame = new GameObject("Window", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        frame.transform.SetParent(mask, false);
        frame.rectTransform.sizeDelta = new Vector2(900, 760);
        var skin = facilities.transform.parent.GetComponent<Image>();
        frame.sprite = message == null ? skin.sprite : counterPaper;
        frame.type = message == null ? skin.type : Image.Type.Simple;
        frame.color = message == null ? skin.color : Color.white;

        var title = Instantiate(facilities, frame.transform, false);
        title.name = "Title";
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        title.rectTransform.sizeDelta = new Vector2(820, 90);
        title.rectTransform.anchoredPosition = new Vector2(0, 304);
        title.alignment = TextAnchor.MiddleCenter;
        title.resizeTextForBestFit = false;
        title.fontSize = 44;
        title.text = caption;
        title.gameObject.SetActive(true);

        if (!string.IsNullOrEmpty(message))
        {
            var body = Instantiate(title, frame.transform, false);
            body.name = "Message";
            body.rectTransform.anchoredPosition = Vector2.zero;
            body.fontSize = 32;
            body.text = message;
        }

        return panel;
    }

    /// <summary>Hide the entire action, including its caption, when it would overlap a HUD control.</summary>
    internal bool CanShowMarker(RectTransform marker, RectTransform joystick)
    {
        if (layoutFrame != Time.frameCount)
        {
            layoutFrame = Time.frameCount;
            occupied.Clear();

            foreach (var control in foreground)
            {
                if (control.gameObject.activeInHierarchy)
                    occupied.Add(ScreenArea(control));
            }

            if (joystick && joystick.gameObject.activeInHierarchy)
                occupied.Add(ScreenArea(joystick));

            if (UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock) && clock.clockArea.gameObject.activeInHierarchy)
                occupied.Add(ScreenArea(clock.clockArea));
        }

        var area = ScreenArea(marker);
        area.yMin -= area.height * 0.25f;
        if (area.xMin < 0 || area.yMin < 0 || area.xMax > Screen.width || area.yMax > Screen.height)
            return false;

        foreach (var control in occupied)
        {
            if (area.Overlaps(control))
                return false;
        }

        return true;
    }

    /// <summary>Compare axis-aligned controls across the Home and joystick canvases in pixels.</summary>
    private static Rect ScreenArea(RectTransform control)
    {
        var canvas = control.GetComponentInParent<Canvas>(true);
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var min = RectTransformUtility.WorldToScreenPoint(camera, control.TransformPoint(control.rect.min));
        var max = RectTransformUtility.WorldToScreenPoint(camera, control.TransformPoint(control.rect.max));

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>Manual input uses the same path as the number keys.</summary>
    public System.Func<int, bool> cast { private get; set; }

    /// <summary>Move the existing button between village and expedition controls.</summary>
    internal void PlaceChallenge(Transform panel)
    {
        for (int i = 0; i < guardButtons.Length; i++)
        {
            var button = guardButtons[i];
            button.gameObject.SetActive(false);
            var rect = (RectTransform)button.transform;
            rect.SetParent(panel ? panel : village.transform, false);
            rect.anchorMin = rect.anchorMax = panel ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 0f);
            rect.anchoredPosition = panel ? new Vector2(-160f * i, 0f) : new Vector2(-114f - 160f * i, 324f);
        }
    }

    /// <summary>Show only learned manual talents and their current simulation cooldowns.</summary>
    internal void ShowChallenge(IActor actor, bool visible)
    {
        for (int i = 0; i < guardButtons.Length; i++)
        {
            var button = guardButtons[i];
            if (!visible || !actor.TryGetSkill(guardSkills[i], out var owned)
                || owned is not ActorSkill skill || !skill.isEnabled)
            {
                button.gameObject.SetActive(false);
                continue;
            }

            button.gameObject.SetActive(true);
            button.interactable = skill.remainingCooldown <= Oathx.Battle.Maths.f64.Zero;
            guardCooldowns[i].fillAmount = skill.remainingCooldown.Float / skill.cooldown.Float;
        }
    }

    /// <summary>Update the HUD after a completed simulation batch.</summary>
    /// <param name="actor">Main hero at the synchronization point.</param>
    /// <param name="target">Current hostile or null outside combat.</param>
    /// <param name="characterId">Current weapon skill catalog.</param>
    /// <param name="enemyId">Opponent configuration identity.</param>
    /// <returns>Whether the combat controls are in use.</returns>
    public bool ShowCombat(IActor actor, IActor target, int characterId, int enemyId)
    {
        if (spiritGuide && actor.GetPropertyValue((int)UnitProperty.Hp).Raw <= 0)
        {
            vm.TaskAction = "求助";
            vm.TaskText = "呼唤灵魂医者，复活队伍";
            spiritGuide = false;
        }

        bool active = target != null;

        if (active != battle.activeSelf)
        {
            overflow.SetActive(false);
            facilities.transform.parent.gameObject.SetActive(false);
            village.SetActive(!active);
            battle.SetActive(active);

            if (UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
                clock.SetVisible(!active);
        }

        if (!active)
            return false;

        meters[0].fillAmount = Ratio(actor, UnitProperty.Hp, UnitProperty.MaxHp);
        meters[1].fillAmount = Ratio(actor, UnitProperty.Mp, UnitProperty.MaxMp);
        meters[2].fillAmount = Ratio(target, UnitProperty.Hp, UnitProperty.MaxHp);

        if (opponentId != enemyId)
        {
            opponentId = enemyId;
            opponent.text = CommonText.GetLegacy(Config.Excel.characterConfig[enemyId].Name);
        }

        var catalog = Config.Excel.characterConfig[characterId].SkillList;
        int index = 0;

        // Give manual abilities priority over attacks also available to automatic combat.
        for (int pass = 0; pass < 2 && index < skills.Length; pass++)
            index = ShowSkills(actor, catalog, index, pass == 1);

        for (; index < skills.Length; index++)
            skills[index].gameObject.SetActive(false);

        return true;
    }

    /// <summary>Display learned skills in keyboard order, keeping the original slot indices.</summary>
    private int ShowSkills(IActor actor, System.Collections.Generic.IReadOnlyList<int> catalog, int index, bool automatic)
    {
        for (int i = 0; i < catalog.Count && i < 10 && index < skills.Length; i++)
        {
            int id = catalog[i];

            if (!actor.TryGetSkill(id, out var owned) || owned is not ActorSkill skill
                || skill.autoCast != automatic || !skill.isEnabled || skill.isPassive
                || skill.targetMode == SkillTargetMode.Point)
                continue;

            slots[index] = i;
            var button = skills[index];

            if (displayed[index] != id)
            {
                displayed[index] = id;
                var name = System.IO.Path.GetFileName(Config.Excel.skillConfig[id].Icon);
                button.image.sprite = icons.FirstOrDefault(value => value.name == name);
            }

            button.gameObject.SetActive(true);
            button.interactable = skill.remainingCooldown.Float <= 0;
            cooldowns[index].fillAmount = skill.cooldown.Float > 0
                ? skill.remainingCooldown.Float / skill.cooldown.Float : 0;
            index++;
        }

        return index;
    }

    /// <summary>Read a normalized meter without retaining simulation state.</summary>
    private static float Ratio(IActor actor, UnitProperty current, UnitProperty maximum)
    {
        float limit = actor.GetPropertyValue((int)maximum).Float;

        return limit > 0 ? actor.GetPropertyValue((int)current).Float / limit : 0;
    }

    /// <summary>Update only the three Home currency balances.</summary>
    /// <param name="entity">Player holding the committed balances.</param>
    public void RefreshCurrencies(MasterEntity entity)
    {
        vm.GoldText = entity.GetResourceValue(70001).ToString(CultureInfo.InvariantCulture);
        vm.WoodText = entity.GetResourceValue(Config.Excel.RESOURCE_WOOD).ToString(CultureInfo.InvariantCulture);
        vm.DiamondText = entity.GetResourceValue(Config.Excel.RESOURCE_DIAMOND).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Show the action that the task bar will perform at the building.</summary>
    /// <param name="ready">Whether the chief can interact at the current position.</param>
    /// <param name="caption">The available facility action.</param>
    internal void ShowFacilityAction(bool ready, string caption)
    {
        vm.TaskAction = ready ? caption : CommonText.Get(Config.Excel.HOME_TASK_GO);
    }

    private (int id, long wood, bool building, bool nearby) rebuildGuide;

    /// <summary>Present a prerequisite without replacing the task or its saved progress.</summary>
    internal void ShowRebuild(MasterEntity master, int id, CampfireRules rules, bool building, bool nearby)
    {
        if (id == 0)
        {
            if (rebuildGuide.id != 0)
                Invalidate(master);

            return;
        }

        long wood = master.GetResourceValue(rules.resource);
        if (rebuildGuide == (id, wood, building, nearby))
            return;

        rebuildGuide = (id, wood, building, nearby);
        string name = id == rules.buildingId ? "火堆" : CommonText.GetConfigured(
            Config.Excel.facilityConfig.Values.First(site => site.BuildingId == id).Name);
        bool shortage = wood < rules.repairWood;
        vm.TaskText = building ? name + "修复中" : shortage ? "拾取木材，修复" + name : "修复" + name;
        vm.TaskProgress = building ? string.Empty : $"木材 {wood}/{rules.repairWood}";
        vm.TaskAction = building ? "等待" : nearby && !shortage ? "修复" : CommonText.Get(Config.Excel.HOME_TASK_GO);
    }

    /// <summary>Refresh resource balances and the current task.</summary>
    /// <param name="entity">Player data owned by Master.</param>
    /// <returns>True when the view was refreshed.</returns>
    public bool Invalidate(MasterEntity entity)
    {
        if (!vm)
            return false;

        rebuildGuide = default;
        var unlocked = entity.GetUnlockedFacilities();
        facilities.text = unlocked.Count == 0 ? emptyVillage.text : string.Join("    ",
            unlocked.Select(id => CommonText.GetConfigured(Config.Excel.facilityConfig[id].Name)));

        level.text = entity.GetHero(entity.mainHeroId).level.ToString(CultureInfo.InvariantCulture);
        RefreshCurrencies(entity);
        vm.PlayerName = CommonText.Get(Config.Excel.HOME_PLAYER_ID, entity.pid);

        var task = entity.tasks.GetCurrentTask();
        spiritGuide = false;
        vm.TaskVisible = true;
        if (task == null && entity.tasks.restingFacility != 0)
        {
            var site = Config.Excel.facilityConfig[entity.tasks.restingFacility];
            vm.TaskText = CommonText.GetConfigured(site.NpcName) + "已休息";
            vm.TaskProgress = $"{dayStartHour:00}:00 上班";
            vm.TaskAction = "详情";
            vm.ChapterText = string.Empty;
        }
        else if (task == null)
        {
            vm.TaskText = CommonText.Get(Config.Excel.HOME_STOCK_GUIDE);
            vm.TaskProgress = string.Empty;
            vm.TaskAction = CommonText.Get(Config.Excel.HOME_STOCK_VIEW);
            vm.ChapterText = string.Empty;
        }
        else
        {
            var config = Config.Excel.taskConfig[task.taskId];
            var chapter = Config.Excel.taskChapterConfig.Values.First(value => value.TaskIDs.Contains(task.taskId));
            vm.ChapterText = chapter.ID + "-" + (chapter.TaskIDs.IndexOf(task.taskId) + 1);
            vm.TaskText = CommonText.GetConfigured(config.Description);
            vm.TaskProgress = task.progress.ToString(CultureInfo.InvariantCulture) + "/" + config.Target;
            vm.TaskAction = CommonText.Get(entity.tasks.GetStatus(task.taskId) == TaskStatus.Ready
                ? Config.Excel.HOME_TASK_RECEIVE : Config.Excel.HOME_TASK_GO);
            var parameters = TaskParameters.Definition(task.taskId);
            if (!string.IsNullOrEmpty(parameters.waterHint))
            {
                if (parameters.wetHint != null && entity.crops.ContainsValue(FarmRules.Wet))
                    vm.TaskText = CommonText.GetConfigured(parameters.wetHint);
                else if (entity.GetResourceValue(FarmRules.Read().waterId) == 0)
                    vm.TaskText = CommonText.GetConfigured(parameters.waterHint);
                else if (parameters.pourHint != null)
                    vm.TaskText = CommonText.GetConfigured(parameters.pourHint);
            }

            if (!string.IsNullOrEmpty(parameters.actionLabel))
                vm.TaskAction = CommonText.GetConfigured(parameters.actionLabel);

            if (parameters.hideProgress)
            {
                vm.TaskProgress = string.Empty;
                if (parameters.guide == "Raid" && entity.tasks.restingFacility != 0)
                {
                    var site = Config.Excel.facilityConfig[entity.tasks.restingFacility];
                    vm.TaskProgress = $"{CommonText.GetConfigured(site.NpcName)} {dayStartHour:00}:00 上班";
                }
            }

            if (parameters.facilityAction || parameters.activity)
            {
                spiritGuide = parameters.trigger == "HeroDeath";
                if (parameters.unlockFacilities.Count > 0 && parameters.costs.Count > 0)
                {
                    var missing = parameters.costs.Find(cost => entity.GetResourceValue(cost.id) < cost.number);
                    if (missing != null)
                    {
                        vm.TaskProgress = missing.Shortage(entity);
                    }
                    else
                    {
                        constructionRules ??= CampfireRules.Load();
                        int wood = constructionRules.RequiredWood(config.Condition, parameters);
                        vm.TaskProgress = wood > 0
                            ? $"木材 {entity.GetResourceValue(Config.Excel.RESOURCE_WOOD)}/{wood}"
                            : CommonText.Get(parameters.costs.Last().id) + " ✓";

                        var fee = parameters.costs.Find(cost => cost.id == TownProducts.current.gold);
                        if (fee != null)
                            vm.TaskProgress += " · " + CommonText.Get(Config.Excel.TEXT_BUILDING_COST,
                                CommonText.Get(fee.id), fee.number);
                    }
                }
                else
                {
                    if (parameters.repairWood > 0)
                    {
                        long wood = entity.GetResourceValue(Config.Excel.RESOURCE_WOOD);
                        vm.TaskProgress = $"木材 {wood}/{parameters.repairWood}";
                    }

                    foreach (var cost in parameters.costs)
                        vm.TaskProgress += " · " + CommonText.Get(cost.id) + " " + cost.number;
                }

                if (parameters.readyLabel != null && entity.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
                    vm.TaskAction = CommonText.GetConfigured(parameters.readyLabel);
            }
        }

        return true;
    }

    /// <summary>Display the result of the latest skill shortcut.</summary>
    /// <param name="message">Localized feedback supplied by the Home flow.</param>
    /// <returns>Whether the open HUD accepted the message.</returns>
    public bool ShowSkillFeedback(string message)
    {
        if (!vm)
            return false;

        vm.SkillFeedback = message;
        CancelInvoke(nameof(ClearFeedback));
        Invoke(nameof(ClearFeedback), 3f);

        return true;
    }

    /// <summary>Dismiss temporary feedback after the player has read it.</summary>
    private void ClearFeedback()
    {
        vm.SkillFeedback = string.Empty;
    }

    /// <summary>Bind the task button to its UI intent.</summary>
    /// <returns>True when the action is bound.</returns>
    protected override bool Bind()
    {
        int chief = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_ID).Value);
        guardSkills = Config.Excel.characterConfig[chief].SkillList.ToArray();
        for (int i = 0; i < guardButtons.Length; i++)
        {
            int slot = i;
            var button = Instantiate(skills[0], village.transform);
            var icon = System.IO.Path.GetFileName(Config.Excel.skillConfig[guardSkills[i]].Icon);
            button.name = icon;
            button.image.sprite = icons.First(sprite => sprite && sprite.name == icon);
            button.onClick.AddListener(() => cast(slot));
            guardButtons[i] = button;
            guardCooldowns[i] = button.transform.GetChild(0).GetComponent<Image>();
        }

        PlaceChallenge(null);

        foreground = village.transform.Cast<RectTransform>()
            .Concat(battle.transform.Cast<RectTransform>())
            .Concat(GetComponentsInChildren<Button>(true).Select(button => (RectTransform)button.transform))
            .Distinct().ToArray();

        vm.TaskClick = Send<ReqHomeTask>;
        heroEntry = (RectTransform)GetComponent<Metadata>().metadatas.Find(value => value.name == "skillClick").targets[0].transform;
        vm.SkillClick = Send<ReqOpenCharacter>;
        portrait.onClick.AddListener(() => Send<ReqOpenCharacter>(portrait));

        overview.onClick.AddListener(() => openVillage());
        more.onClick.AddListener(() => overflow.SetActive(!overflow.activeSelf));

        foreach (var button in pending)
        {
            if (button.name == "邮件")
            {
                mailIcon = button.GetComponentInChildren<RawImage>(true);

                button.onClick.AddListener(() =>
                {
                    overflow.SetActive(false);
                    openMail();
                });
            }
            else if (button.name == "探索")
            {
                button.onClick.AddListener(() => openExpedition());
            }
            else
                button.onClick.AddListener(() => ShowSkillFeedback(unavailable.text));
        }

        for (int i = 0; i < skills.Length; i++)
        {
            int index = i;
            skills[i].onClick.AddListener(() => cast(slots[index]));
        }

        return true;
    }
}

/// <summary>Requests the current task action from the Home HUD.</summary>
public sealed class ReqHomeTask : UIRequestEvent
{
}
