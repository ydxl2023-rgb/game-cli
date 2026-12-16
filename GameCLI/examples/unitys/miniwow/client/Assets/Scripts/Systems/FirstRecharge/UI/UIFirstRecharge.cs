using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Oathx.Entity;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Dismisses the unpaid activity without changing entitlement.</summary>
public sealed class ReqFirstRechargeClose : UIRequestEvent { }

/// <summary>Dismisses the local first gift reward popup.</summary>
public sealed class ReqFirstGiftClose : UIRequestEvent { }

/// <summary>Activates the displayed offer button.</summary>
public sealed class ReqFirstRechargePay : UIRequestEvent { }

/// <summary>Source FirstChargePage in its unlocked activity, unpaid profile.</summary>
[Config("Assets/Data/Widgets/FirstRecharge/UIFirstRecharge.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIFirstRecharge : UIWidget<VMFirstRecharge>
{
    /// <summary>Original screenshot and black overlay lifetime.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Animated original offer illustration.</summary>
    [SerializeField]
    private SkeletonGraphic actor;

    /// <summary>FirstChargePage entrance tracks in source order.</summary>
    [SerializeField]
    private CanvasGroup[] tracks;

    /// <summary>Source day button click surfaces.</summary>
    [SerializeField]
    private Button[] days;

    /// <summary>Labels constrained to the unobscured region of each overlapping tab.</summary>
    [SerializeField]
    private RectTransform[] captions;

    /// <summary>Frontmost selected day illustrations.</summary>
    [SerializeField]
    private GameObject[] selected;

    /// <summary>Actual bound reward images, also used for presentation checks.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Source high-quality effect at each CommonItem graph.</summary>
    [SerializeField]
    private GameObject[] shines;

    /// <summary>Original pet egg star badges for the reusable reward slots and item bubble.</summary>
    [SerializeField]
    private Text[] eggStars;

    /// <summary>Actual localized offer caption.</summary>
    [SerializeField]
    private Text offer;

    /// <summary>Actual localized name on the portrait.</summary>
    [SerializeField]
    private Text portrait;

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

    /// <summary>Read-only projection of the seven daily configurations.</summary>
    private Func<int, IReadOnlyList<Config.FirstRechargeRewards>> readDay;

    /// <summary>Current hero activation item's existing presentation data.</summary>
    private Config.TaskRewardDisplay featured;

    /// <summary>Stops source motion and detaches all callbacks before releasing the model.</summary>
    /// <param name="refVM">Bound page model.</param>
    public override void Unref(VM refVM)
    {
        StopAllCoroutines();
        backdrop.Release();
        foreach (var day in days)
            day.onClick.RemoveAllListeners();

        foreach (var text in links)
            text.clicked = null;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        giftDate = null;
#endif
        readDay = null;
        featured = null;
        base.Unref(refVM);
    }

    /// <summary>Captures the previous rendered screen before playing the original transition.</summary>
    /// <returns>Whether the native popup accepted a capture.</returns>
    public override bool Active()
    {
        if (!base.Active())
            return false;

        backdrop.presentationReady += OnPresentationReady;

        return backdrop.Capture(null);
    }

    /// <summary>Releases the surface immediately, including cancellation during capture.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        backdrop.Release();
        base.Deactive();
    }

    /// <summary>Projects the unpaid offer with no purchase or reward mutation.</summary>
    /// <param name="heroId">Featured hero identity.</param>
    /// <param name="priceInCents">Original price in minor units.</param>
    /// <param name="rewards">Ordered reward lookup by source day.</param>
    /// <returns>Whether the initial day and offer are valid.</returns>
    public bool Invalidate(int heroId, int priceInCents, Func<int, IReadOnlyList<Config.FirstRechargeRewards>> rewards)
    {
        if (!vm || priceInCents <= 0)
            return false;

        readDay = rewards;
        featured = readDay(1).Select(item => Excel.taskRewardDisplayConfig[item.Id])
            .SingleOrDefault(item => item.HeroID == heroId);
        if (featured == null)
            return false;

        vm.Price = string.Format(CommonText.Get(Excel.TEXT_FIRST_RECHARGE_PRICE), priceInCents / 100);
        vm.FeaturedName = CommonText.Get(Excel.blacksmithHeroConfig[heroId].NameTextID);
        int current = Array.FindIndex(selected, value => value.activeSelf);

        return SelectDay(current < 0 ? 0 : current);
    }

    /// <summary>Checks the actual open surface after the entrance and asynchronous icon loads.</summary>
    /// <returns>Whether the visible unpaid page has rendered its offer and all selected reward icons.</returns>
    public bool IsPresented()
    {
        if (!isActiveAndEnabled || !vm || featured == null || !backdrop.IsReady()
            || !actor.isActiveAndEnabled || !actor.SkeletonDataAsset || actor.Skeleton == null
            || !actor.canvas || !actor.canvas.isActiveAndEnabled || actor.canvasRenderer.cull
            || tracks[5].alpha < 1 || !offer.isActiveAndEnabled || offer.canvasRenderer.cull
            || string.IsNullOrEmpty(offer.text) || string.IsNullOrEmpty(portrait.text))
            return false;

        int index = Array.FindIndex(selected, value => value.activeInHierarchy);
        if (index < 0)
            return false;

        var rewards = readDay(index + 1);
        for (int i = 0; i < rewards.Count; i++)
        {
            if (!icons[i].isActiveAndEnabled || !icons[i].sprite || icons[i].canvasRenderer.cull)
                return false;
        }

        return true;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>Local development gift calendar, released with the page.</summary>
    private Func<int, DateTime?> giftDate;

    /// <summary>Reads the selected one-based reward tab.</summary>
    public int giftDay { get; private set; }

    /// <summary>Shows the earliest unclaimed gift when opening the development page.</summary>
    /// <param name="calendar">Read-only profile calendar.</param>
    public void ShowGifts(Func<int, DateTime?> calendar)
    {
        giftDate = calendar;
        int day = Enumerable.Range(1, days.Length).FirstOrDefault(index => calendar(index).HasValue);
        SelectDay(day > 0 ? day - 1 : 0);
    }

    /// <summary>Updates the selected gift after a claim or a tab change.</summary>
    public void RefreshGift()
    {
        var date = giftDate(giftDay);
        vm.Price = !date.HasValue ? CommonText.Get(Excel.TEXT_GROWTH_TRIAL_RECEIVED)
            : date.Value <= DateTime.Today ? CommonText.Get(Excel.TEXT_SEVEN_DAY_SIGN_GET)
            : date.Value.ToString("MM.dd");
    }
#endif

    /// <summary>Reports that purchases are unavailable without simulating payment.</summary>
    public void ShowPending()
    {
        vm.FeedbackText = CommonText.Get(Excel.TEXT_HOME_PENDING);
        vm.FeedbackVisible = true;
    }

    /// <summary>Binds one set of actions and reusable reward widgets per opening.</summary>
    /// <returns>Whether this page bound its controls.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqFirstRechargeClose>;
        vm.ChargeClick = Send<ReqFirstRechargePay>;
        vm.CloseFeedbackClick = button =>
        {
            vm.FeedbackVisible = false;

            return true;
        };
        vm.InfoClick = button => ShowPreview(featured, button);
        vm.PreviewClose = OnPreviewClose;
        vm.FirstSkill = button => ShowSkill(button, 0);
        vm.SecondSkill = button => ShowSkill(button, 1);
        vm.ThirdSkill = button => ShowSkill(button, 2);
        vm.BubbleDismissClick = DismissDetail;
        vm.LinkDismissClick = DismissDetail;
        vm.StatueClose = DismissDetail;
        foreach (var text in links)
            text.clicked = ShowDescriptionLink;

        for (int i = 0; i < days.Length; i++)
        {
            int index = i;
            days[i].onClick.AddListener(() => SelectDay(index));
        }

        var slots = new VList<VMChapterTaskReward>();
        for (int i = 0; i < icons.Length; i++)
        {
            int index = i;
            slots.Add(new VMChapterTaskReward {
                InspectVisible = true,
                InspectClick = button => Inspect(index, button)
            });
        }

        vm.Rewards = slots;

        return true;
    }

    /// <summary>Follows the source auto-height text, ribbon bottom and information button relation.</summary>
    private void FitName()
    {
        portrait.resizeTextForBestFit = false;
        var label = portrait.rectTransform;
        var ribbon = (RectTransform)tracks[3].transform;
        var details = (RectTransform)tracks[4].transform;
        float change = Mathf.Ceil(portrait.preferredHeight) - label.rect.height;
        label.sizeDelta += Vector2.up * change;
        ribbon.sizeDelta += Vector2.up * change;
        details.anchoredPosition -= Vector2.up * change;
        label.anchoredPosition += Vector2.up * (change * .5f);
    }

    /// <summary>Returns to the owner of the frontmost detail.</summary>
    /// <param name="button">Current background control.</param>
    /// <returns>Whether the top detail was dismissed.</returns>
    private bool DismissDetail(Button button)
    {
        if (vm.LinkVisible)
            vm.LinkVisible = false;
        else if (vm.BubbleVisible)
            vm.BubbleVisible = false;
        else
            vm.StatueVisible = false;

        return true;
    }

    /// <summary>Starts relative time only after the previous frame is captured.</summary>
    private void OnPresentationReady()
    {
        FitName();
        StartCoroutine(Enter());
    }

    /// <summary>Plays the decoded 24 fps source in transition.</summary>
    /// <returns>The original half-second entrance.</returns>
    private IEnumerator Enter()
    {
        float elapsed = 0;
        while (elapsed < .5f)
        {
            ApplyEntrance(elapsed * 24);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        ApplyEntrance(12);
    }

    /// <summary>Restores source linear, quadratic-out and back-out curves.</summary>
    /// <param name="frame">Current fractional source frame.</param>
    private void ApplyEntrance(float frame)
    {
        tracks[0].alpha = Mathf.Clamp01(frame / 11);
        tracks[1].alpha = Mathf.Clamp01(frame / 9);
        tracks[2].transform.localScale = Vector3.one * BackScale(frame - 4, 6, .7f);
        tracks[3].alpha = 1 - Mathf.Pow(1 - Mathf.Clamp01((frame - 6) / 5), 2);
        tracks[3].transform.localScale = new Vector3(1, BackScale(frame - 6, 5, 0), 1);
        tracks[4].alpha = 1 - Mathf.Pow(1 - Mathf.Clamp01((frame - 7) / 5), 2);
        tracks[5].alpha = Mathf.Clamp01((frame - 6) / 6);
        tracks[5].transform.localScale = Vector3.one * BackScale(frame - 6, 6, .5f);
    }

    /// <summary>Evaluates the original back-out easing from its source start scale.</summary>
    /// <param name="frame">Frame relative to the tween start.</param>
    /// <param name="duration">Source duration.</param>
    /// <param name="initial">Authored starting value.</param>
    /// <returns>Current scale including the source overshoot.</returns>
    private static float BackScale(float frame, float duration, float initial)
    {
        if (frame < 0)
            return 0;

        float t = Mathf.Clamp01(frame / duration) - 1;

        return 1 + (1 - initial) * t * t * (2.70158f * t + 1.70158f);
    }

    /// <summary>Switches preview only, including later days with locked art.</summary>
    /// <param name="index">Zero-based source tab position.</param>
    /// <returns>Whether all displayed rewards fit the source list.</returns>
    private bool SelectDay(int index)
    {
        if (readDay == null)
            return false;

        var rewards = readDay(index + 1);
        if (rewards.Count == 0 || rewards.Count > icons.Length)
            return false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        giftDay = index + 1;
        if (giftDate != null)
            RefreshGift();
#endif
        var overlay = (RectTransform)selected[index].transform;
        for (int i = 0; i < selected.Length; i++)
        {
            selected[i].SetActive(i == index);
            var tab = (RectTransform)days[i].transform;
            float left = 0;
            float right = tab.rect.width;
            if (i + 1 < days.Length)
                right = ((RectTransform)days[i + 1].transform).anchoredPosition.x - tab.anchoredPosition.x;

            if (i == index + 1)
                left = tab.InverseTransformPoint(overlay.TransformPoint(overlay.rect.max)).x - tab.rect.xMin;
            else if (i == index - 1)
                right = tab.InverseTransformPoint(overlay.TransformPoint(overlay.rect.min)).x - tab.rect.xMin;

            captions[i].anchoredPosition = new Vector2((left + right) * .5f, -33);
            captions[i].sizeDelta = new Vector2(right - left - 5, captions[i].sizeDelta.y);
        }

        for (int i = 0; i < icons.Length; i++)
        {
            var slot = (RectTransform)icons[i].transform.parent;
            slot.gameObject.SetActive(i < rewards.Count);
            if (i >= rewards.Count)
                continue;

            slot.anchoredPosition = new Vector2((i - (rewards.Count - 1) * .5f) * 126 * 1.5f, -54.95f * 1.5f);
            var item = rewards[i];
            var display = Excel.taskRewardDisplayConfig[item.Id];
            var row = vm.Rewards[i];
            row.Icon = display.IconPath;
            row.Frame = display.QualityFramePath;
            row.FrameVisible = !string.IsNullOrEmpty(row.Frame);
            row.Amount = ExploreNumberText.Format(item.Num);
            row.TierVisible = display.Tier > 0;
            row.Tier = display.Tier == 0 ? string.Empty : string.Format(CommonText.Get(
                display.ShowType == 19 ? Excel.TEXT_FIRST_RECHARGE_TIER : Excel.TEXT_BATTLE_MAP_ITEM_LEVEL),
                display.ShowType == 19 ? display.Tier : display.Tier * 10);
            bool egg = display.ShowType == 29;
            eggStars[i].transform.parent.gameObject.SetActive(egg);
            eggStars[i].text = display.Star.ToString();
            row.StarOneVisible = !egg && display.Star >= 1;
            row.StarTwoVisible = !egg && display.Star >= 2;
            row.StarThreeVisible = !egg && display.Star >= 3;
            shines[i].SetActive(Excel.firstRechargeSettingConfig[1].ShineItems.Contains(item.Id));
        }

        return true;
    }

    /// <summary>Resolves the current selected reward, never a previously bound row.</summary>
    /// <param name="index">Visible slot index.</param>
    /// <param name="button">Actual clicked reward.</param>
    /// <returns>Whether the selected detail opened.</returns>
    private bool Inspect(int index, Button button)
    {
        int day = Array.FindIndex(selected, value => value.activeSelf) + 1;
        var rewards = readDay(day);
        if (index >= rewards.Count)
            return false;

        var item = Excel.taskRewardDisplayConfig[rewards[index].Id];
        if (item.ShowType != 19)
            return ShowPreview(item, button);

        vm.StatueIcon = item.IconPath;
        vm.StatueName = CommonText.Get(item.NameTextID);
        vm.StatueTier = string.Format(CommonText.Get(Excel.TEXT_FIRST_RECHARGE_TIER), item.Tier);
        vm.StatueRibbon = vm.StatueTier;
        vm.StatueVisible = true;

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
            var badge = eggStars[icons.Length];
            badge.transform.parent.gameObject.SetActive(item.ShowType == 29);
            badge.text = item.Star.ToString();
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
