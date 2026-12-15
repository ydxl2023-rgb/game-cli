using System;
using System.Collections;
using System.Linq;
using Oathx.Widget;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Dismisses sign-in without changing any reward status.</summary>
public sealed class ReqSevenDaySignClose : UIRequestEvent { }

/// <summary>Requests the eligible set or a particular original needDay.</summary>
public sealed class ReqSevenDaySignReceive : UIRequestEvent
{
    /// <summary>Zero for the main button, otherwise the selected threshold.</summary>
    public int day { get; set; }
}

/// <summary>Returns to the refreshed sign page after a committed batch.</summary>
public sealed class ReqSevenDaySignRewardClose : UIRequestEvent { }

/// <summary>Shows the seven original sign slots and their associated previews.</summary>
[Config("Assets/Data/Widgets/SevenDaySign/UISevenDaySign.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UISevenDaySign : UIWidget<VMSevenDaySign>
{
    /// <summary>Previous rendered frame and popup lifetime.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Retains the input shield while loading a common reward popup.</summary>
    [SerializeField]
    private CanvasGroup input;

    /// <summary>Source detail anchor also used by the tips control.</summary>
    [SerializeField]
    private Button heroDetail;

    /// <summary>Original six standard cells and one large day seven cell.</summary>
    [SerializeField]
    private UISevenDaySignDay[] slots;

    /// <summary>Original item images used as flight sources.</summary>
    [SerializeField]
    private Image[] items;

    /// <summary>Source quality plates for the unnumbered flying CommonItem.</summary>
    [SerializeField]
    private Image[] frames;

    /// <summary>Original BagImgCom at the bottom-right destination.</summary>
    [SerializeField]
    private CanvasGroup bag;

    /// <summary>Arrival effect attached to the bag destination.</summary>
    [SerializeField]
    private GameObject bagEffect;

    /// <summary>Latest detached response applied to the current seven cells.</summary>
    private SevenDaySignSnapshot data;

    /// <summary>Hero selected by the current information bubble.</summary>
    private Config.TaskRewardDisplay featured;

    /// <summary>Common preview branches that follow the topmost sign result.</summary>
    [SerializeField]
    private RectTransform detailLayer;

    /// <summary>Safe area to which the borrowed detail layer must return.</summary>
    private RectTransform detailParent;

    /// <summary>Ordinary reward detail.</summary>
    [SerializeField]
    private RectTransform itemTip;

    /// <summary>Ordinary reward pointer.</summary>
    [SerializeField]
    private RectTransform itemArrow;

    /// <summary>Featured hero detail.</summary>
    [SerializeField]
    private RectTransform heroTip;

    /// <summary>Featured hero pointer.</summary>
    [SerializeField]
    private RectTransform heroArrow;

    /// <summary>Hero skill detail.</summary>
    [SerializeField]
    private RectTransform skillBubble;

    /// <summary>Original quality gear of the displayed skill name.</summary>
    [SerializeField]
    private HeroSkillTitle skillTitle;

    /// <summary>Hero skill pointer.</summary>
    [SerializeField]
    private RectTransform skillArrow;

    /// <summary>Glossary bubble.</summary>
    [SerializeField]
    private RectTransform linkBubble;

    /// <summary>Glossary pointer.</summary>
    [SerializeField]
    private RectTransform linkArrow;

    /// <summary>Independently scrollable skill descriptions.</summary>
    [SerializeField]
    private ScrollRect[] descriptions;

    /// <summary>Rich text sources in the skill bubble.</summary>
    [SerializeField]
    private HeroDescriptionText[] links;

    /// <summary>Starts the native previous-frame capture on each uncached opening.</summary>
    /// <returns>Whether this opening accepted the backdrop.</returns>
    public override bool Active()
    {
        return base.Active() && backdrop.Capture(null);
    }

    /// <summary>Stops flight motion and releases the screenshot on every exit.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        RestoreRewardDetails();
        backdrop.Release();
        base.Deactive();
    }

    /// <summary>Detaches the glossary callbacks and drops the detached response.</summary>
    /// <param name="refVM">Current page model.</param>
    public override void Unref(VM refVM)
    {
        foreach (var text in links)
            text.clicked = null;

        data = null;
        featured = null;
        base.Unref(refVM);
    }

    /// <summary>Applies a response without rebinding any button or list.</summary>
    /// <param name="snapshot">Current login data and ordered statuses.</param>
    public void Invalidate(SevenDaySignSnapshot snapshot)
    {
        data = snapshot;
        var banner = Excel.taskRewardDisplayConfig[data.rewards[1].itemId];
        if (banner.ShowType == 14)
        {
            var definition = Excel.blacksmithHeroConfig[banner.HeroID];
            vm.FeaturedName = CommonText.Get(definition.NameTextID);
            vm.TradeIcon = definition.TradeIconPath;
        }

        for (int i = 0; i < slots.Length; i++)
            slots[i].Invalidate(data.day, data.rewards[i]);

        vm.Available = data.rewards.Any(row => row.status == SevenDaySignStatus.Available);
        vm.Waiting = !vm.Available && data.day < slots.Length;
        vm.Complete = data.complete;
        UpdateTime();
    }

    /// <summary>Formats remaining time with the same short final hour as the source.</summary>
    public void UpdateTime()
    {
        long remaining = Math.Max(0L, data.nextTime - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var time = TimeSpan.FromSeconds(remaining);
        vm.Time = time.TotalHours >= 1
            ? $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}"
            : $"{time.Minutes:D2}:{time.Seconds:D2}";
    }

    /// <summary>Checks live presentation before a second authoritative eligibility check.</summary>
    /// <param name="day">Zero or an original threshold.</param>
    /// <returns>Whether this page currently exposes the requested action.</returns>
    public bool CanReceive(int day)
    {
        return HasInput() && backdrop.IsReady() && data != null
            && data.rewards.Any(row => row.status == SevenDaySignStatus.Available && (day == 0 || row.needDay == day));
    }

    /// <summary>Checks the originally displayed item rather than a converted drop.</summary>
    /// <param name="day">Threshold of the accepted single claim.</param>
    /// <returns>Whether the common reward popup is required.</returns>
    public bool IsHero(int day)
    {
        var reward = data.rewards.First(row => row.needDay == day);

        return Excel.taskRewardDisplayConfig[reward.itemId].ShowType == 14;
    }

    /// <summary>Reserves the input surface until the common reward is dismissed.</summary>
    /// <param name="enabled">Whether controls may receive input.</param>
    public void SetInput(bool enabled)
    {
        input.interactable = enabled;
    }

    /// <summary>Checks the actual authored canvas group.</summary>
    /// <returns>Whether the sign page owns its input.</returns>
    public bool HasInput()
    {
        return input.interactable;
    }

    /// <summary>Shows a committed result in the active popup rather than its suspended parent.</summary>
    /// <param name="popup">Live common reward surface.</param>
    /// <param name="itemId">Original item from this committed row.</param>
    /// <param name="button">Current scroll cell hit surface.</param>
    /// <returns>Whether the information bubble opened.</returns>
    public bool InspectReward(Transform popup, int itemId, Button button)
    {
        if (!detailParent)
        {
            detailParent = (RectTransform)detailLayer.parent;
            detailLayer.SetParent(popup, false);
        }

        detailLayer.anchorMin = detailParent.anchorMin;
        detailLayer.anchorMax = detailParent.anchorMax;

        return ShowPreview(Excel.taskRewardDisplayConfig[itemId], button);
    }

    /// <summary>Removes all detail input before either the popup or the sign page closes.</summary>
    public void RestoreRewardDetails()
    {
        if (!detailParent)
            return;

        vm.LinkVisible = false;
        vm.BubbleVisible = false;
        vm.PreviewVisible = false;
        featured = null;
        detailLayer.SetParent(detailParent, false);
        detailLayer.anchorMin = Vector2.zero;
        detailLayer.anchorMax = Vector2.one;
        detailParent = null;
    }

    /// <summary>Plays the ordinary single-slot flight independently of reward persistence.</summary>
    /// <param name="day">Accepted threshold.</param>
    public void FlyToBag(int day)
    {
        int index = Array.FindIndex(data.rewards, row => row.needDay == day);
        StartCoroutine(Fly(index));
    }

    /// <summary>Binds the source controls and fixed heterogeneous cells once.</summary>
    /// <returns>Whether this page accepted its bindings.</returns>
    protected override bool Bind()
    {
        vm.BlurClick = Send<ReqSevenDaySignClose>;
        vm.CloseClick = Send<ReqSevenDaySignClose>;
        vm.GetClick = button => Send(new ReqSevenDaySignReceive { day = 0 });
        vm.HeroDetailClick = OnClickHero;
        vm.TipsClick = OnClickHero;
        vm.WaitingLabel = CommonText.Get(Excel.TEXT_SEVEN_DAY_SIGN_WAIT);
        vm.CompleteLabel = CommonText.Get(Excel.TEXT_SEVEN_DAY_SIGN_COMPLETE);
        vm.GetLabel = CommonText.Get(Excel.TEXT_SEVEN_DAY_SIGN_GET);
        vm.PreviewClose = OnPreviewClose;
        vm.FirstSkill = button => ShowSkill(button, 0);
        vm.SecondSkill = button => ShowSkill(button, 1);
        vm.ThirdSkill = button => ShowSkill(button, 2);
        vm.BubbleDismissClick = DismissDetail;
        vm.LinkDismissClick = DismissDetail;
        foreach (var text in links)
            text.clicked = ShowDescriptionLink;

        var days = new VList<VMSevenDaySignDay>();
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            days.Add(new VMSevenDaySignDay {
                InspectClick = button => ShowPreview(Excel.taskRewardDisplayConfig[data.rewards[index].itemId], button),
                DayGetClick = button => Send(new ReqSevenDaySignReceive { day = data.rewards[index].needDay })
            });
        }

        vm.Days = days;

        return true;
    }

    /// <summary>Reads the source day two or day seven item only when it actually represents a hero.</summary>
    /// <param name="button">Either source information control.</param>
    /// <returns>Whether a hero bubble was opened.</returns>
    private bool OnClickHero(Button button)
    {
        int index = data.rewards[1].status == SevenDaySignStatus.Received ? 6 : 1;
        var item = Excel.taskRewardDisplayConfig[data.rewards[index].itemId];

        return item.ShowType == 14 && ShowPreview(item, heroDetail);
    }

    /// <summary>Flies a noninteractive duplicate with source quartic-in motion and bag feedback.</summary>
    /// <param name="index">Actual received cell, including the large final layout.</param>
    /// <returns>Movement followed by the impact and fade.</returns>
    private IEnumerator Fly(int index)
    {
        var source = items[index];
        var flight = Instantiate(source, bag.transform.parent);
        flight.raycastTarget = false;
        flight.sprite = frames[index].sprite;
        var rect = flight.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.sizeDelta = frames[index].rectTransform.rect.size;
        var icon = Instantiate(source, rect);
        icon.raycastTarget = false;
        var target = Instantiate(bag, bag.transform.parent);
        target.gameObject.SetActive(true);
        var cell = (RectTransform)slots[index].transform;
        var origin = cell.TransformPoint(cell.rect.center);
        float elapsed = 0;
        while (elapsed < .6f)
        {
            float t = Mathf.Pow(elapsed / .6f, 4);
            flight.transform.position = Vector3.Lerp(origin, target.transform.position, t);
            flight.transform.localScale = Vector3.one * (1 - t);
            target.alpha = Mathf.Clamp01(elapsed / .2f);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Destroy(flight.gameObject);
        bagEffect.SetActive(false);
        bagEffect.SetActive(true);
        elapsed = 0;
        while (elapsed < .4f)
        {
            float pulse = Mathf.Max(0, .1f - Mathf.Abs(elapsed - .1f));
            target.transform.localScale = Vector3.one * (1 + pulse);
            target.alpha = 1 - Mathf.Clamp01((elapsed - .2f) / .2f);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Destroy(target.gameObject);
    }

    /// <summary>Dismisses the uppermost skill or glossary without closing the hero information.</summary>
    /// <param name="button">Background dismissal control.</param>
    /// <returns>Whether the detail input was handled.</returns>
    private bool DismissDetail(Button button)
    {
        if (vm.LinkVisible)
            vm.LinkVisible = false;
        else
            vm.BubbleVisible = false;

        return true;
    }

    /// <summary>Dismisses the preview without affecting the underlying scroll positions.</summary>
    /// <param name="button">Native dismissal control.</param>
    /// <returns>Whether the preview is now hidden.</returns>
    private bool OnPreviewClose(Button button)
    {
        vm.PreviewVisible = false;

        return true;
    }

    /// <summary>Shows source item information without invoking the reward transaction.</summary>
    /// <param name="item">Selected reward configuration.</param>
    /// <param name="button">The actual clicked reward cell.</param>
    /// <returns>Whether a preview is visible.</returns>
    private bool ShowPreview(Config.TaskRewardDisplay item, Button button)
    {
        if (!vm || !button || !button.isActiveAndEnabled)
            return false;

        bool hero = item.ShowType == 14;
        vm.ItemVisible = !hero;
        vm.HeroVisible = hero;
        if (hero)
            ShowHero(item);
        else
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            vm.PreviewName = CommonText.Get(item.NameTextID);
            vm.PreviewDescription = item.DescriptionTextID == 0 ? string.Empty : CommonText.Get(item.DescriptionTextID);
            vm.PreviewOwned = string.Format(CommonText.Get(Excel.TEXT_EXPLORE_ITEM_OWNED),
                ExploreNumberText.Format(home.village.Count(item.ID)));
            vm.PreviewIcon = item.IconPath;
            vm.PreviewFrame = item.QualityFramePath;
            vm.PreviewTierVisible = item.Tier > 0;
            vm.PreviewTier = string.Format(CommonText.Get(Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10);
        }

        vm.PreviewVisible = true;
        PlacePreview(button, hero ? heroTip : itemTip, hero ? heroArrow : itemArrow);

        return true;
    }

    /// <summary>Displays the original maximum attributes and highest-star skills without granting ownership.</summary>
    /// <param name="item">Hero activation item.</param>
    private void ShowHero(Config.TaskRewardDisplay item)
    {
        featured = item;
        var definition = Excel.blacksmithHeroConfig[item.HeroID];
        var growth = Excel.heroGrowthConfig[item.HeroID];
        vm.HeroName = CommonText.Get(definition.NameTextID);
        vm.HeroTrade = definition.TradeIconPath;
        vm.HeroFrame = definition.HeadFramePath;
        vm.PreviewHero = definition.HeadIconPath;
        vm.HeroAttack = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_ATTACK), item.MaxAttack);
        vm.HeroArmor = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_ARMOR), item.MaxArmor);
        vm.HeroLife = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LIFE), item.MaxLife);
        var skills = HeroEntity.ReadSkills(item.HeroID, growth.MaxStar)
            .Select(id => Excel.heroAbilityConfig[id]).ToArray();
        vm.PreviewSkill0 = skills[0].Icon;
        vm.PreviewSkill1 = skills[1].Icon;
        vm.PreviewSkill2 = skills[2].Icon;
        string format = CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_LEVEL);
        vm.PreviewLevel0 = string.Format(format, skills[0].Level);
        vm.PreviewLevel1 = string.Format(format, skills[1].Level);
        vm.PreviewLevel2 = string.Format(format, skills[2].Level);
    }

    /// <summary>Aligns the arrow with the real reward rectangle, as in the original common-item preview.</summary>
    /// <param name="button">Current reward button.</param>
    /// <param name="tip">Selected content panel.</param>
    /// <param name="arrow">Arrow inside the panel.</param>
    private static void PlacePreview(Button button, RectTransform tip, RectTransform arrow)
    {
        var viewport = (RectTransform)tip.parent;
        var corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners);
        Vector2 bottom = viewport.InverseTransformPoint((corners[0] + corners[3]) * .5f);
        Vector2 top = viewport.InverseTransformPoint((corners[1] + corners[2]) * .5f);
        bool above = (top.y + bottom.y) * .5f < viewport.rect.center.y;
        float x = Mathf.Clamp(top.x, viewport.rect.xMin + tip.rect.width / 2, viewport.rect.xMax - tip.rect.width / 2);
        float half = tip.rect.height * .5f;
        float y = above ? top.y + 33 + half : bottom.y - 33 - half;
        tip.localPosition = new Vector3(x, Mathf.Clamp(y, viewport.rect.yMin + half, viewport.rect.yMax - half), 0);
        arrow.anchoredPosition = new Vector2(top.x - x, above ? -half : half);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Shows the maximum-star skill and its complete original unlock chain.</summary>
    /// <param name="button">Selected skill anchor.</param>
    /// <param name="index">Skill position in the source maximum-star row.</param>
    /// <returns>Whether the nested preview opened.</returns>
    private bool ShowSkill(Button button, int index)
    {
        int id = featured.HeroID;
        int max = Excel.heroGrowthConfig[id].MaxStar;
        var skill = Excel.heroAbilityConfig[HeroEntity.ReadSkills(id, max)[index]];
        var versions = Enumerable.Range(1, max).SelectMany(value => HeroEntity.ReadSkills(id, value))
            .Distinct().Select(key => Excel.heroAbilityConfig[key]).Where(item => item.Slot == skill.Slot)
            .OrderBy(item => item.Level).ToArray();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        int star = home.village.Snapshot().growth.TryGetValue(id, out var progress) ? progress.star : 0;
        skillTitle.SetQuality(skill.Quality);
        vm.BubbleName = Localized(skill.Name);
        vm.BubbleIcon = skill.Icon;
        vm.BubbleLevel = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_LEVEL), skill.Level);
        vm.BubbleDescription = VersionText(versions[0], star);
        vm.BubbleNext = string.Join("\n\n", versions.Skip(1).Select(item => VersionText(item, star)));
        vm.BubbleVisible = true;
        PlacePreview(button, skillBubble, skillArrow);
        foreach (var scroll in descriptions)
        {
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
        }

        return true;
    }

    /// <summary>Projects each original skill threshold against actual ownership.</summary>
    /// <param name="item">One source skill version.</param>
    /// <param name="star">Owned hero star, or zero.</param>
    /// <returns>Localized effect and unlock requirement.</returns>
    private static string VersionText(Config.HeroAbility item, int star)
    {
        string text = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_DESC),
            item.Level, Localized(item.Description));
        if (star >= item.UnlockStar)
            return "<color=#492e1f>" + text + "</color>";

        string gate = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LOCKED_GATE), item.UnlockStar);

        return "<color=#55504b>" + text + "<color=#b00000>" + gate + "</color></color>";
    }

    /// <summary>Reads a source language reference or its literal fallback.</summary>
    /// <param name="value">Original skill text.</param>
    /// <returns>Resolved skill text.</returns>
    private static string Localized(string value)
    {
        return int.TryParse(value, out int id) ? Excel.propLanguageById(id) : value;
    }

    /// <summary>Positions a glossary explanation above or below its screen anchor.</summary>
    /// <param name="point">Pointer location.</param>
    /// <param name="panel">Explanation body.</param>
    /// <param name="arrow">Native pointer.</param>
    private static void AnchorScreen(Vector2 point, RectTransform panel, RectTransform arrow)
    {
        var frame = (RectTransform)panel.parent;
        var canvas = frame.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, point, camera, out Vector2 local);
        float half = panel.rect.width * .5f;
        float rise = panel.rect.height * .5f;
        float x = Mathf.Clamp(local.x, frame.rect.xMin + half + 8f, frame.rect.xMax - half - 8f);
        float distance = rise + arrow.rect.height;
        bool above = local.y + rise + distance <= frame.rect.yMax;
        float y = Mathf.Clamp(local.y + (above ? distance : -distance),
            frame.rect.yMin + rise + 8f, frame.rect.yMax - rise - 8f);
        panel.anchoredPosition = new Vector2(x, y);
        arrow.anchoredPosition = new Vector2(Mathf.Clamp(local.x - x, 35f - half, half - 35f),
            above ? -rise : rise);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Looks up the original href as a language key and anchors its explanation at the clicked word.</summary>
    /// <param name="href">Original language identity, unrelated to a battle Buff instance.</param>
    /// <param name="point">Visible linked word in screen coordinates.</param>
    private void ShowDescriptionLink(string href, Vector2 point)
    {
        var row = Excel.heroDescriptionLinkConfig.Values.FirstOrDefault(item => item.Href == href);
        if (row == null)
            return;

        vm.LinkDescription = Localized(row.Description);
        vm.LinkVisible = true;
        AnchorScreen(point, linkBubble, linkArrow);
    }
}
