using System.Linq;
using System;
using System.Collections.Generic;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;

/// <summary>Requests one actual normal recruitment from the open source page.</summary>
public sealed class ReqRecruitCall : UIRequestEvent
{
    /// <summary>Stable transaction identity reused when the same operation is retried.</summary>
    public string transactionId
    { get; set; } = System.Guid.NewGuid().ToString("N");

    /// <summary>Selected equal-value multiplier.</summary>
    public int multiplier { get; set; } = 1;

    /// <summary>Whether the displayed continuation spends premium currency.</summary>
    public bool useDiamond { get; set; }
}

/// <summary>Changes the current untouched pool's multiplier.</summary>
public sealed class ReqRecruitCallMultiply : UIRequestEvent
{
    /// <summary>Desired one-unit or multiple-unit selection.</summary>
    public int multiplier { get; set; }
}

/// <summary>Requests one accounted refresh from its actual source control.</summary>
public sealed class ReqRecruitCallRefresh : UIRequestEvent
{
    /// <summary>Free, paid or explicit post-draw abandon operation.</summary>
    public RecruitRefreshKind kind { get; set; }

    /// <summary>Stable identity for this refresh attempt.</summary>
    public string transactionId { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Explicit original checkbox permission to suppress this warning for the current Beijing day.</summary>
    public bool suppressWarningToday { get; set; }
}

/// <summary>Acknowledges or closes the original normal-call presentation.</summary>
public sealed class ReqRecruitCallClose : UIRequestEvent { }

/// <summary>Reports that the actual reveal has reached its already committed result presentation.</summary>
public sealed class ReqRecruitCallPresentationReady : UIRequestEvent
{
    /// <summary>Exact committed result whose original reveal actually completed or was skipped.</summary>
    public string transactionId { get; set; }
}

/// <summary>Acknowledges only the already committed result displayed by this widget.</summary>
public sealed class ReqRecruitCallResultClose : UIRequestEvent
{
    /// <summary>Durable result identity; empty also identifies an old pending first-call result.</summary>
    public string transactionId
    { get; set; }
}

/// <summary>Displays the original three candidates and the current durable normal-call result.</summary>
[Config("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIRecruitCall : UIWidget<VMRecruitCall>
{
    /// <summary>Source candidate-light reveal with only presentation ownership.</summary>
    [SerializeField]
    private RecruitCallingView calling;

    /// <summary>Original task background controlled by actual task completion.</summary>
    [SerializeField]
    private UnityEngine.UI.Image taskBacking;

    /// <summary>Original incomplete task skin.</summary>
    [SerializeField]
    private Sprite incompleteTaskBacking;

    /// <summary>Original complete task skin.</summary>
    [SerializeField]
    private Sprite completedTaskBacking;

    /// <summary>Original check mark shown for a completed task.</summary>
    [SerializeField]
    private GameObject taskCheck;

    /// <summary>Original task strip elements sharing the Horn building visibility rule.</summary>
    [SerializeField]
    private GameObject[] taskParts;

    /// <summary>Durable result identity associated with the current projection.</summary>
    private string resultReceipt;

    /// <summary>Original candidate skeleton surfaces, one per authored card.</summary>
    [SerializeField]
    private SkeletonGraphic[] candidateActors;

    /// <summary>Actual installed hero identities, independent of ownership or eligibility.</summary>
    [SerializeField]
    private int[] modelIds;

    /// <summary>Actual original skeletons corresponding to modelIds.</summary>
    [SerializeField]
    private SkeletonDataAsset[] models;

    /// <summary>Original candidate body illustrations hidden only when a real skeleton is available.</summary>
    [SerializeField]
    private UnityEngine.UI.Image[] candidatePortraits;

    /// <summary>Configuration keys for the authored body illustration frames.</summary>
    [SerializeField]
    private int[] portraitIds;

    /// <summary>Untrimmed image rectangles relative to the original heroGraph foot point.</summary>
    [SerializeField]
    private Rect[] portraitFrames;

    /// <summary>Original BodyIcon sizes at the calling loader's authored scale.</summary>
    [SerializeField]
    private Vector2[] revealSizes;

    /// <summary>Original summon door reused for accepted candidate replacements.</summary>
    [SerializeField]
    private RecruitCallDoor door;

    /// <summary>Original candidate name fields receiving the original quality-controller colors.</summary>
    [SerializeField]
    private UnityEngine.UI.Text[] nameLabels;

    /// <summary>Original name colors ordered by source hero quality.</summary>
    [SerializeField]
    private Color[] qualityNameColors;

    /// <summary>Result text whose tint follows the same quality controller as the candidates.</summary>
    [SerializeField]
    private UnityEngine.UI.Text resultNameLabel;

    /// <summary>Whistle count on the first draw, colored from the actual inventory.</summary>
    [SerializeField]
    private UnityEngine.UI.Text whistlePrice;

    /// <summary>Discounted diamond price shown only while continuing the same pool.</summary>
    [SerializeField]
    private UnityEngine.UI.Text diamondPrice;

    /// <summary>Original free refresh hit target disabled when no daily attempts remain.</summary>
    [SerializeField]
    private UnityEngine.UI.Button freeRefreshButton;

    /// <summary>Authored free refresh surface, separate from the transparent click area.</summary>
    [SerializeField]
    private UnityEngine.UI.Image freeRefreshSurface;

    /// <summary>Canvas-compatible grayscale material for the exhausted daily allowance.</summary>
    [SerializeField]
    private Material exhaustedRefreshMaterial;

    /// <summary>Left-aligned small stars in the original call result list.</summary>
    [SerializeField]
    private UnityEngine.UI.Image[] resultStars;

    /// <summary>Original nonempty small-star tiers in controller order.</summary>
    [SerializeField]
    private Sprite[] resultStarIcons;

    /// <summary>Latest detached projection used for local popup presentation.</summary>
    private HomeVillageSave projection;

    /// <summary>Current normal-call step used only for view projection.</summary>
    private Config.RecruitStep callStep;

    /// <summary>Latest multiplier copied into the next actual intention.</summary>
    private int multiplier = 1;

    /// <summary>Whether the latest projection is in the continuation state.</summary>
    private bool continuation;

    /// <summary>Transient checkbox selection, persisted only with an accepted abandon operation.</summary>
    private bool suppressWarningToday;

    /// <summary>Original padded head sprite addresses in the same order as the candidate models.</summary>
    [SerializeField]
    private string[] candidateHeads;

    /// <summary>Original CommonShowHeroBubble instance.</summary>
    [SerializeField]
    private RectTransform heroTip;

    /// <summary>Bubble arrow anchored to the actual clicked candidate.</summary>
    [SerializeField]
    private RectTransform heroArrow;

    /// <summary>Original skill detail panel above the candidate.</summary>
    [SerializeField]
    private RectTransform skillBubble;

    /// <summary>Original quality gear of the displayed skill name.</summary>
    [SerializeField]
    private HeroSkillTitle skillTitle;

    /// <summary>Pointer to the active skill icon.</summary>
    [SerializeField]
    private RectTransform skillArrow;

    /// <summary>First effect viewport from the hero page.</summary>
    [SerializeField]
    private UnityEngine.UI.ScrollRect firstLevel;

    /// <summary>Independent viewport for all later effects.</summary>
    [SerializeField]
    private UnityEngine.UI.ScrollRect nextLevels;

    /// <summary>Original explanation panel above the skill.</summary>
    [SerializeField]
    private RectTransform linkBubble;

    /// <summary>Pointer to the clicked description link.</summary>
    [SerializeField]
    private RectTransform linkArrow;

    /// <summary>Hero whose prepared images and three skill slots are actually visible.</summary>
    private int previewHeroId;

    /// <summary>Configuration identities from the last painted cards, including unavailable candidates.</summary>
    private int[] displayedCandidates = Array.Empty<int>();

    /// <summary>Identity of the live preview request, released on close, result or pool change.</summary>
    private object candidateRequest;

    /// <summary>Projects authoritative inventory, original candidates and the saved result.</summary>
    /// <param name="village">Actual shared inventory and hero ownership.</param>
    /// <param name="recruit">Rule owner supplying the current effective call probabilities.</param>
    /// <param name="step">Source-backed first-call rule.</param>
    /// <param name="gems">Current product Home premium-currency balance.</param>
    /// <param name="replace">Whether an accepted refresh or result dismissal requested a new full pool.</param>
    public void Invalidate(HomeVillageEntity village, RecruitEntity recruit, Config.RecruitStep step, long gems,
        bool replace = false)
    {
        if (!vm)
            return;

        var saved = village.CaptureActivity();
        bool opening = projection == null;
        bool full = saved.recruit.pendingCall == 0 && saved.recruit.callDrawn.Count == 0;
        if (replace && full && projection != null
            && projection.recruit.callPoolSequence != saved.recruit.callPoolSequence)
        {
            vm.ResultVisible = false;
            vm.CallVisible = true;
            ClosePopup();
            door.PlayReplacement(() => Invalidate(village, recruit, step, gems));

            return;
        }

        if (door.WaitingForSwap())
            return;

        bool first = recruit.PresentPool(saved.recruit.callPoolSequence);
        projection = saved;
        callStep = step;
        var candidateIds = RecruitEntity.GetCallCandidates(saved, step);
        bool result = saved.recruit.pendingCall != 0;
        bool dynamic = RecruitEntity.IsDynamicCall(saved, step);
        multiplier = dynamic ? saved.recruit.callMultiplier : 1;
        continuation = dynamic && saved.recruit.callDrawn.Count > 0;
        vm.Whistles = village.Count(step.CostItemID).ToString();
        vm.Diamonds = village.Count(Config.Excel.recruitCallSettingConfig[1].DiamondID).ToString();
        vm.Cost = (step.CostCount * multiplier).ToString();
        vm.FirstDrawVisible = !continuation;
        vm.AgainDrawVisible = continuation;
        vm.ChangeVisible = continuation;
        vm.MultipleVisible = dynamic && !continuation;
        vm.RefreshVisible = dynamic && !continuation;
        vm.MultipleText = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_MULTIPLE), multiplier);
        vm.CandidateMultipleVisible = multiplier > 1;
        long price = RecruitEntity.GetCallDiamondCost(saved, multiplier);
        vm.AgainCost = price.ToString();
        whistlePrice.color = village.Count(step.CostItemID) >= step.CostCount * multiplier ? Color.white : Color.red;
        diamondPrice.color = village.Count(Config.Excel.recruitCallSettingConfig[1].DiamondID) >= price
            ? new Color(.31f, .925f, .094f) : Color.red;
        vm.OriginalCost = (Config.Excel.recruitCallSettingConfig[1].WhistleDiamondPrice * multiplier).ToString();
        int level = Math.Max(1, saved.recruit.callLevel);
        var levelRow = Config.Excel.recruitCallLevelConfig[level];
        bool maximum = level == Config.Excel.recruitCallLevelConfig.Keys.Max();
        vm.LevelText = level.ToString();
        vm.ExperienceText = maximum ? CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_MAX)
            : saved.recruit.callExp + "/" + levelRow.NeedExp;
        vm.ExperienceProgress = maximum ? 1 : Mathf.Clamp01(saved.recruit.callExp / (float)levelRow.NeedExp);
        if (!calling.IsPlaying())
            SetCandidates(candidateIds, saved, recruit, step, result);

        resultReceipt = saved.recruit.pendingCallReceipt;
        vm.CallVisible = !result || calling.IsPlaying();
        RefreshResultVisibility();
        vm.CallingVisible = calling.IsPlaying();
        if (opening)
            door.Show(first && full);

        vm.Feedback = string.Empty;
        if (result)
        {
            var hero = Config.Excel.recruitHeroConfig[saved.recruit.pendingCall];
            vm.ResultName = CommonText.Get(hero.NameTextID);
            var growth = Config.Excel.heroGrowthConfig[hero.ID];
            vm.ResultPortrait = growth.BodyPortrait;
            int star = HeroEntity.ReadStar(saved, hero.ID);
            resultNameLabel.color = qualityNameColors[growth.Quality];
            int count = (star - 1) % 3 + 1;
            int tier = (star - 1) / 3;
            for (int index = 0; index < resultStars.Length; index++)
            {
                var image = resultStars[index];
                image.sprite = resultStarIcons[tier];
                image.gameObject.SetActive(index < count);
            }

            var starRow = Config.Excel.heroStarConfig[growth.StarGroup * 1000 + star];
            long pieces = village.Count(growth.ChipID);
            vm.ResultPieces = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_PIECES),
                pieces, starRow.CostValue);
            vm.ResultProgress = starRow.CostValue <= 0 ? 1 : Mathf.Clamp01((float)pieces / starRow.CostValue);
            vm.ResultFragmentText = saved.recruit.pendingCallFragments > 0
                ? string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_CALL_FRAGMENTS),
                    saved.recruit.pendingCallFragments)
                : string.Empty;
            vm.ResultPieceIcon = growth.ChipIcon;
            vm.ResultTradeIcon = Config.Excel.blacksmithHeroConfig[hero.ID].TradeIconPath;
        }

        RefreshClock();
    }

    /// <summary>Starts the source reveal only after one successful durable recruitment.</summary>
    /// <param name="heroId">Already saved result hero.</param>
    /// <param name="useDiamond">Whether the real continuation control supplied the flight origin.</param>
    public void PlayCalling(int heroId, bool useDiamond = false)
    {
        if (!vm)
            return;

        ClosePopup();
        foreach (var actor in candidateActors)
            actor.gameObject.SetActive(false);
        foreach (var portrait in candidatePortraits)
            portrait.gameObject.SetActive(false);

        vm.CallVisible = true;
        vm.ResultVisible = false;
        vm.CallingVisible = true;
        calling.Play(heroId, useDiamond);
    }

    /// <summary>Updates the source countdown without changing any business deadline.</summary>
    public void RefreshClock()
    {
        if (!vm || projection == null)
            return;

        long remaining = Math.Max(0,
            projection.recruit.callExpiresAt - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        vm.ExpireText = RecruitEntity.IsDynamicCall(projection, callStep)
            ? string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_EXPIRE),
                TimeSpan.FromMilliseconds(remaining).ToString(@"mm\:ss")) : string.Empty;
    }

    /// <summary>Shows original probability changes after acknowledgement of the paid result.</summary>
    /// <param name="before">Frozen level before that paid call.</param>
    /// <param name="after">Frozen level after that paid call.</param>
    public void ShowLevelUp(int before, int after)
    {
        if (!vm || after <= before || before <= 0)
            return;

        ClosePopup();
        FillLevels(vm.LevelUpRows, before, after, true);
        vm.LevelUpText = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_LEVELUP), after);
        vm.LevelUpPopupVisible = true;
    }

    /// <summary>Reveals the saved result without acknowledging or awarding it.</summary>
    public void CompleteCalling()
    {
        if (!vm)
            return;

        vm.CallVisible = false;
        vm.CallingVisible = false;
        RefreshResultVisibility();
        Send(new ReqRecruitCallPresentationReady { transactionId = resultReceipt });
    }

    /// <summary>Keeps the result and its dismiss target hidden while the obtained-hero page owns input.</summary>
    public void RefreshResultVisibility()
    {
        if (vm && projection != null)
        {
            vm.ResultVisible = projection.recruit.pendingCall != 0 && !calling.IsPlaying()
                && !UISystem.GetSingleton().TryGetWidget<UIHeroReward>(out _);
        }
    }

    /// <summary>Checks actual visible result ownership before an obtained-hero overlay is opened.</summary>
    /// <param name="transactionId">Committed paid result identity.</param>
    /// <returns>Whether that result is actually presented and no reveal still owns the page.</returns>
    public bool PresentsResult(string transactionId)
    {
        return vm && vm.ResultVisible && !calling.IsPlaying() && resultReceipt == transactionId;
    }

    /// <summary>Shows the first completed or active chapter task only when it belongs to the Horn.</summary>
    /// <param name="tasks">Current chapter in claimable, active and claimed order.</param>
    public void InvalidateTask(TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        var task = tasks.GetChapterTasks().FirstOrDefault(row =>
            row.status == TaskStatus.Completed || row.status == TaskStatus.Active);
        bool relevant = task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.Horn;
        foreach (var part in taskParts)
            part.SetActive(relevant);

        bool complete = relevant && task.status == TaskStatus.Completed;
        taskBacking.sprite = complete ? completedTaskBacking : incompleteTaskBacking;
        taskCheck.SetActive(complete);
        vm.TaskText = !relevant ? string.Empty
            : string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue);
    }

    /// <summary>Displays an explicit rejection without changing inventory or count.</summary>
    /// <param name="textId">Stable public language identifier.</param>
    public void ShowFailure(int textId)
    {
        if (!vm)
            return;

        vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Closes only presentation overlays and retains all paid results.</summary>
    /// <returns>Whether the view model accepted cleanup.</returns>
    public bool ClosePopup()
    {
        if (!vm)
            return false;

        candidateRequest = null;
        previewHeroId = 0;
        vm.LinkVisible = false;
        vm.BubbleVisible = false;
        vm.HeroVisible = false;
        vm.CandidatePreviewVisible = false;
        vm.RefreshPopupVisible = false;
        vm.LevelPopupVisible = false;
        vm.InfoPopupVisible = false;
        vm.AbandonPopupVisible = false;
        vm.LevelUpPopupVisible = false;
        suppressWarningToday = false;
        vm.AbandonWarningSelected = false;

        return true;
    }

    /// <summary>Binds explicit gameplay intentions.</summary>
    /// <returns>Whether the view model was available.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.CloseClick = Send<ReqRecruitCallClose>;
        vm.ResultCloseClick = AcknowledgeResult;
        vm.MultipleClick = button => !door.isActiveAndEnabled && ToggleMultiple(button);
        vm.LevelClick = button => !door.isActiveAndEnabled && ShowLevels();
        vm.InfoClick = button => !door.isActiveAndEnabled && ShowInfo();
        vm.CallingSkipClick = SkipCalling;
        vm.DrawClick = button => !door.isActiveAndEnabled && Call(false);
        vm.AgainClick = button => !door.isActiveAndEnabled && Call(true);
        vm.ChangeClick = button => !door.isActiveAndEnabled && ShowAbandon();
        vm.RefreshClick = button => !door.isActiveAndEnabled && ShowRefresh();
        vm.FreeRefreshClick = button => Refresh(RecruitRefreshKind.Free);
        vm.PaidRefreshClick = button => Refresh(RecruitRefreshKind.Paid);
        vm.AbandonConfirmClick = button => Refresh(RecruitRefreshKind.Abandon);
        vm.AbandonWarningClick = button => ToggleAbandonWarning();
        vm.PopupCloseClick = button => ClosePopup();
        vm.FirstCandidateClick = button => PreviewCandidate(0, button);
        vm.SecondCandidateClick = button => PreviewCandidate(1, button);
        vm.ThirdCandidateClick = button => PreviewCandidate(2, button);
        vm.CandidatePreviewCloseClick = button => ClosePopup();
        vm.PreviewSkill0Click = button => ShowSkill(0, button);
        vm.PreviewSkill1Click = button => ShowSkill(1, button);
        vm.PreviewSkill2Click = button => ShowSkill(2, button);
        vm.BubbleDismissClick = button => HideBubble();
        vm.LinkDismissClick = button => HideBubble();
        firstLevel.content.GetComponent<HeroDescriptionText>().clicked = ShowDescriptionLink;
        nextLevels.content.GetComponent<HeroDescriptionText>().clicked = ShowDescriptionLink;

        var rows = new List<VMRecruitLevelRow>();
        var upRows = new List<VMRecruitLevelRow>();
        for (int index = 0; index < 4; index++)
        {
            rows.Add(new VMRecruitLevelRow());
            upRows.Add(new VMRecruitLevelRow());
        }

        vm.LevelRows = new VList<VMRecruitLevelRow>(rows);
        vm.LevelUpRows = new VList<VMRecruitLevelRow>(upRows);
        ClosePopup();

        return true;
    }

    /// <summary>Opens the original candidate bubble without starting a call or consuming an item.</summary>
    /// <param name="index">Authored card slot.</param>
    /// <param name="button">Clicked card whose projection anchors the bubble.</param>
    /// <returns>Whether the visible candidate accepted a preview request.</returns>
    private bool PreviewCandidate(int index, UnityEngine.UI.Button button)
    {
        if (!vm.CallVisible || vm.CallingVisible || vm.ResultVisible || calling.IsPlaying()
            || door.isActiveAndEnabled || index >= displayedCandidates.Length || vm.CandidatePreviewVisible
            || vm.RefreshPopupVisible || vm.LevelPopupVisible || vm.InfoPopupVisible || vm.AbandonPopupVisible
            || vm.LevelUpPopupVisible || projection == null || projection.recruit.pendingCall != 0)
            return false;

        int id = displayedCandidates[index];
        int modelIndex = Array.IndexOf(modelIds, id);
        if (modelIndex < 0 || modelIndex >= candidateHeads.Length)
            return false;

        string head = candidateHeads[modelIndex];
        var definition = Config.Excel.blacksmithHeroConfig[id];
        var growth = Config.Excel.heroGrowthConfig[id];
        var skills = HeroEntity.ReadSkills(id, growth.MaxStar).Select(key => Config.Excel.heroAbilityConfig[key])
            .ToArray();
        var request = new object();
        candidateRequest = request;
        vm.CandidatePreviewVisible = true;
        WidgetSpritePath.Prepare(new[] { head, definition.HeadFramePath, definition.TradeIconPath,
            skills[0].Icon, skills[1].Icon, skills[2].Icon }, OnPrepared);

        return true;

        /// <summary>Publishes only the still-open card after all six authored images have arrived.</summary>
        /// <param name="loaded">Whether every required image is available.</param>
        void OnPrepared(bool loaded)
        {
            if (!this || !vm || !isActiveAndEnabled || !ReferenceEquals(candidateRequest, request))
                return;

            if (!loaded || !button || !button.isActiveAndEnabled || door.isActiveAndEnabled || calling.IsPlaying())
            {
                ClosePopup();

                return;
            }

            vm.HeroName = CommonText.Get(Config.Excel.recruitHeroConfig[id].NameTextID);
            vm.HeroTrade = definition.TradeIconPath;
            vm.HeroFrame = definition.HeadFramePath;
            vm.PreviewHero = head;
            vm.HeroAttack = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_ATTACK), growth.MaxAttribute[0]);
            vm.HeroArmor = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_ARMOR), growth.MaxAttribute[1]);
            vm.HeroLife = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_LIFE), growth.MaxAttribute[2]);
            vm.PreviewSkill0 = skills[0].Icon;
            vm.PreviewSkill1 = skills[1].Icon;
            vm.PreviewSkill2 = skills[2].Icon;
            string format = CommonText.Get(Config.Excel.TEXT_HERO_PAGE_SKILL_LEVEL);
            vm.PreviewLevel0 = string.Format(format, skills[0].Level);
            vm.PreviewLevel1 = string.Format(format, skills[1].Level);
            vm.PreviewLevel2 = string.Format(format, skills[2].Level);
            previewHeroId = id;
            PlaceCandidate((RectTransform)button.transform);
            vm.HeroVisible = true;
        }
    }

    /// <summary>Applies the original 80-unit inset and up/down selection in the actual overlay viewport.</summary>
    /// <param name="card">Full 223 by 360 candidate surface at the current display scale.</param>
    private void PlaceCandidate(RectTransform card)
    {
        var viewport = (RectTransform)heroTip.parent;
        var rect = card.rect;
        Vector2 center = viewport.InverseTransformPoint(card.TransformPoint(rect.center));
        bool above = center.y < viewport.rect.center.y;
        float inset = rect.height * (80f / 360f);
        float edge = above ? rect.yMax - inset : rect.yMin + inset;
        Vector2 point = viewport.InverseTransformPoint(card.TransformPoint(new Vector2(rect.center.x, edge)));
        PlaceBubble(heroTip, heroArrow, point, above);
    }

    /// <summary>Shows the tapped maximum-star slot using the real owner's learned versions.</summary>
    /// <param name="index">Original zero-based list position.</param>
    /// <param name="button">Actual CommonSkill hit rectangle.</param>
    /// <returns>Whether the candidate owns an open skill bubble.</returns>
    private bool ShowSkill(int index, UnityEngine.UI.Button button)
    {
        if (!vm.HeroVisible || vm.BubbleVisible || previewHeroId == 0)
            return false;

        int maxStar = Config.Excel.heroGrowthConfig[previewHeroId].MaxStar;
        var skill = Config.Excel.heroAbilityConfig[HeroEntity.ReadSkills(previewHeroId, maxStar)[index]];
        var versions = Enumerable.Range(1, maxStar).SelectMany(value => HeroEntity.ReadSkills(previewHeroId, value))
            .Distinct().Select(id => Config.Excel.heroAbilityConfig[id]).Where(item => item.Slot == skill.Slot)
            .OrderBy(item => item.Level).ToArray();
        int star = projection.growth.TryGetValue(previewHeroId, out var progress) ? progress.star : 0;
        int learned = star == 0 ? 0 : HeroEntity.ReadSkills(previewHeroId, star)
            .Select(id => Config.Excel.heroAbilityConfig[id])
            .FirstOrDefault(item => item.Slot == skill.Slot)?.Level ?? 0;

        skillTitle.SetQuality(skill.Quality);
        vm.BubbleName = Localized(skill.Name);
        vm.BubbleLevel = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_SKILL_LEVEL), skill.Level);
        vm.BubbleIcon = skill.Icon;
        vm.BubbleDescription = VersionText(versions[0], star, learned);
        vm.BubbleNext = string.Join("\n", versions.Skip(1).Select(item => VersionText(item, star, learned)));
        vm.BubbleVisible = true;
        firstLevel.StopMovement();
        nextLevels.StopMovement();
        firstLevel.content.anchoredPosition = Vector2.zero;
        nextLevels.content.anchoredPosition = Vector2.zero;

        var viewport = (RectTransform)skillBubble.parent;
        var target = (RectTransform)button.transform;
        Vector2 point = viewport.InverseTransformPoint(target.TransformPoint(new Vector2(target.rect.center.x,
            target.rect.yMax)));
        bool above = point.y + skillBubble.rect.height + skillArrow.rect.height <= viewport.rect.yMax;
        if (!above)
            point = viewport.InverseTransformPoint(target.TransformPoint(new Vector2(target.rect.center.x,
                target.rect.yMin)));

        PlaceBubble(skillBubble, skillArrow, point, above);

        return true;
    }

    /// <summary>Uses the three original learned, available and locked description colors.</summary>
    /// <param name="item">One version in the selected hero's chain.</param>
    /// <param name="star">Real ownership star or zero for an unowned candidate.</param>
    /// <param name="learned">Real learned version or zero.</param>
    /// <returns>Localized rich text retaining the original anchors.</returns>
    private static string VersionText(Config.HeroAbility item, int star, int learned)
    {
        string description = Localized(item.Description);
        string color = learned >= item.Level ? "#5d4e32" : "#271f10";
        if (star < item.UnlockStar)
        {
            color = "#968565";
            description += "<color=#b00000>" + string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_LOCKED_GATE),
                item.UnlockStar) + "</color>";
        }

        string text = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_SKILL_DESC), item.Level, description);

        return $"<color={color}>{text}</color>";
    }

    /// <summary>Resolves original skill and explanation language keys like the hero page.</summary>
    /// <param name="value">Exported localized identity or existing literal.</param>
    /// <returns>Configured language value.</returns>
    private static string Localized(string value)
    {
        return int.TryParse(value, out int id) ? Config.Excel.propLanguageById(id) : value;
    }

    /// <summary>Opens the language explanation at the actual visible word without moving either scroll.</summary>
    /// <param name="href">Original anchor key.</param>
    /// <param name="point">Clicked glyph in screen coordinates.</param>
    private void ShowDescriptionLink(string href, Vector2 point)
    {
        if (!vm.BubbleVisible || vm.LinkVisible)
            return;

        var row = Config.Excel.heroDescriptionLinkConfig.Values.FirstOrDefault(item => item.Href == href);
        if (row == null)
            return;

        var viewport = (RectTransform)linkBubble.parent;
        var canvas = viewport.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, point, camera, out Vector2 local))
            return;

        vm.LinkDescription = Localized(row.Description);
        vm.LinkVisible = true;
        PlaceBubble(linkBubble, linkArrow, local,
            local.y + linkBubble.rect.height + linkArrow.rect.height <= viewport.rect.yMax);
    }

    /// <summary>Dismisses only the topmost explanation or skill detail.</summary>
    /// <returns>Whether the click dismissed a detail.</returns>
    private bool HideBubble()
    {
        if (vm.LinkVisible)
            vm.LinkVisible = false;
        else if (vm.BubbleVisible)
            vm.BubbleVisible = false;
        else
            return false;

        return true;
    }

    /// <summary>Places each original arrow against the actual target in its own overlay.</summary>
    /// <param name="panel">Centered bubble.</param>
    /// <param name="arrow">Authored pointer.</param>
    /// <param name="point">Anchor in the overlay viewport.</param>
    /// <param name="above">Whether the bubble goes above the anchor.</param>
    private static void PlaceBubble(RectTransform panel, RectTransform arrow, Vector2 point, bool above)
    {
        var viewport = (RectTransform)panel.parent;
        float halfWidth = panel.rect.width * .5f;
        float halfHeight = panel.rect.height * .5f;
        float x = Mathf.Clamp(point.x, viewport.rect.xMin + halfWidth, viewport.rect.xMax - halfWidth);
        float y = point.y + (above ? 1 : -1) * (arrow.rect.height + halfHeight);
        panel.localPosition = new Vector3(x, Mathf.Clamp(y, viewport.rect.yMin + halfHeight,
            viewport.rect.yMax - halfHeight), 0);
        arrow.anchoredPosition = new Vector2(point.x - x, above ? -halfHeight : halfHeight);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Projects only the three actual source identities without generating a replacement pool.</summary>
    /// <param name="identities">Current or paid-result frozen candidate identities.</param>
    /// <param name="saved">Detached authoritative result and ownership.</param>
    /// <param name="recruit">Existing source-probability rule owner.</param>
    /// <param name="step">Original first-call definition.</param>
    /// <param name="result">Whether this projection belongs to a frozen result.</param>
    private void SetCandidates(int[] identities, HomeVillageSave saved, RecruitEntity recruit,
        Config.RecruitStep step, bool result)
    {
        if (candidateRequest != null && (result || !displayedCandidates.SequenceEqual(identities)))
            ClosePopup();

        displayedCandidates = identities;
        calling.SetCandidates(identities, portraitIds, revealSizes);
        vm.FirstCandidateVisible = identities.Length > 0;
        vm.SecondCandidateVisible = identities.Length > 1;
        vm.ThirdCandidateVisible = identities.Length > 2;
        for (int index = 0; index < identities.Length; index++)
        {
            int id = identities[index];
            var hero = Config.Excel.recruitHeroConfig[id];
            var growth = Config.Excel.heroGrowthConfig[id];
            float probability = recruit.GetCallProbability(saved, step, id);
            string name = CommonText.Get(hero.NameTextID);
            string chance = FormatProbability(probability);
            if (index == 0)
            {
                vm.FirstName = name;
                vm.FirstPortrait = growth.BodyPortrait;
                vm.FirstTradeIcon = Config.Excel.blacksmithHeroConfig[id].TradeIconPath;
                vm.FirstProbability = chance;
                vm.FirstUnavailableVisible = probability <= 0;
            }
            else if (index == 1)
            {
                vm.SecondName = name;
                vm.SecondPortrait = growth.BodyPortrait;
                vm.SecondTradeIcon = Config.Excel.blacksmithHeroConfig[id].TradeIconPath;
                vm.SecondProbability = chance;
                vm.SecondUnavailableVisible = probability <= 0;
            }
            else
            {
                vm.ThirdName = name;
                vm.ThirdPortrait = growth.BodyPortrait;
                vm.ThirdTradeIcon = Config.Excel.blacksmithHeroConfig[id].TradeIconPath;
                vm.ThirdProbability = chance;
                vm.ThirdUnavailableVisible = probability <= 0;
            }

            candidatePortraits[index].color = Color.white;
            nameLabels[index].color = qualityNameColors[growth.Quality];
            bool model = !result && ShowCandidateModel(index, id);
            candidatePortraits[index].gameObject.SetActive(!model);
            if (result)
                candidateActors[index].gameObject.SetActive(false);
        }
    }

    /// <summary>Uses a source skeleton only when its own identity is actually installed.</summary>
    /// <param name="index">Actual authored candidate slot.</param>
    /// <param name="heroId">Actual candidate configuration identity.</param>
    /// <returns>Whether a matching source skeleton is shown.</returns>
    private bool ShowCandidateModel(int index, int heroId)
    {
        var actor = candidateActors[index];
        int installed = Array.IndexOf(modelIds, heroId);
        if (installed < 0)
        {
            actor.gameObject.SetActive(false);
            var frame = portraitFrames[Array.IndexOf(portraitIds, heroId)];
            var picture = candidatePortraits[index].rectTransform;
            picture.anchorMin = picture.anchorMax = new Vector2(.5f, 0);
            picture.sizeDelta = frame.size;
            picture.anchoredPosition = frame.position;

            return false;
        }

        if (actor.gameObject.activeSelf && actor.skeletonDataAsset == models[installed])
            return true;

        actor.skeletonDataAsset = models[installed];
        actor.Initialize(true);
        actor.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
        actor.Skeleton.SetToSetupPose();
        actor.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
        actor.gameObject.SetActive(true);

        return true;
    }

    /// <summary>Sends the displayed price mode while the entity rechecks its current pool.</summary>
    /// <param name="useDiamond">Whether the actual continuation control was clicked.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool Call(bool useDiamond)
    {
        if (calling.IsPlaying() || useDiamond != continuation)
            return false;

        return Send(new ReqRecruitCall { multiplier = multiplier, useDiamond = useDiamond });
    }

    /// <summary>Requests the other configured multiplier without changing the page's business projection.</summary>
    /// <param name="button">Actual original multiple control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool ToggleMultiple(UnityEngine.UI.Button button)
    {
        return Send(new ReqRecruitCallMultiply
        {
            multiplier = multiplier == 1 ? Config.Excel.recruitCallSettingConfig[1].Multiple : 1
        });
    }

    /// <summary>Shows original current and following level pool probabilities.</summary>
    /// <returns>Whether the comparison was displayed.</returns>
    private bool ShowLevels()
    {
        ClosePopup();
        int level = Math.Max(1, projection.recruit.callLevel);
        int next = Math.Min(Config.Excel.recruitCallLevelConfig.Keys.Max(), level + 1);
        FillLevels(vm.LevelRows, level, next);
        vm.LevelCurrent = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_CURRENT), level);
        vm.LevelNext = level == next ? CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_MAX)
            : string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_NEXT), next);
        vm.LevelPopupVisible = true;

        return true;
    }

    /// <summary>Projects four original ordered Drop rows into their retained child view models.</summary>
    /// <param name="rows">Existing fixed child bindings.</param>
    /// <param name="currentLevel">Original current level.</param>
    /// <param name="nextLevel">Original comparison level.</param>
    /// <param name="result">Whether the obtained-level page displays the new probabilities.</param>
    private static void FillLevels(VList<VMRecruitLevelRow> rows, int currentLevel, int nextLevel, bool result = false)
    {
        var current = Config.Excel.recruitCallLevelConfig[currentLevel];
        var next = Config.Excel.recruitCallLevelConfig[nextLevel];
        for (int index = 0; index < current.PoolIDs.Count; index++)
        {
            var row = (VMRecruitLevelRow)rows.GetAt(index);
            int shown = result ? next.Weights[index] : current.Weights[index];
            row.Current = (shown / 100d).ToString("F2") + "%";
            row.Next = currentLevel == nextLevel ? string.Empty : (next.Weights[index] / 100d).ToString("F2") + "%";
            int difference = next.Weights[index] - current.Weights[index];
            row.Difference = difference <= 0 ? string.Empty : "+" + FormatProbability(difference / 10000f);
        }
    }

    /// <summary>Shows the original free and diamond refresh alternatives.</summary>
    /// <returns>Whether the popup was displayed.</returns>
    private bool ShowRefresh()
    {
        if (continuation || !RecruitEntity.IsDynamicCall(projection, callStep) || calling.IsPlaying())
            return false;

        ClosePopup();
        int count = projection.recruit.callFreeRefreshes;
        freeRefreshButton.interactable = count > 0;
        freeRefreshSurface.material = count > 0 ? null : exhaustedRefreshMaterial;
        string color = count > 0 ? "#4fec18" : "#ff0000";
        vm.FreeRefreshText = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_FREE),
            $"<color={color}>{count}</color>");
        var setting = Config.Excel.recruitCallSettingConfig[1];
        projection.items.TryGetValue(setting.DiamondID, out long diamonds);
        string priceColor = diamonds >= setting.RefreshDiamondCount ? "#ffffff" : "#ff0000";
        vm.PaidRefreshCost = $"<color={priceColor}>{setting.RefreshDiamondCount}</color>";
        vm.RefreshPopupVisible = true;

        return true;
    }

    /// <summary>Shows an explicit confirmation before abandoning paid remaining candidates.</summary>
    /// <returns>Whether confirmation was displayed.</returns>
    private bool ShowAbandon()
    {
        if (!continuation || calling.IsPlaying())
            return false;

        long day = (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 8 * 60 * 60 * 1000L)
            / (24 * 60 * 60 * 1000L);
        bool rareRemaining = projection.recruit.callCandidates
            .Any(id => !projection.recruit.callDrawn.Contains(id) && Config.Excel.heroGrowthConfig[id].Quality >= 4);
        if (!rareRemaining || projection.recruit.callAbandonWarningDay == day)
            return Refresh(RecruitRefreshKind.Abandon);

        ClosePopup();
        suppressWarningToday = false;
        vm.AbandonWarningSelected = false;
        vm.AbandonPopupVisible = true;

        return true;
    }

    /// <summary>Toggles only the original pending confirmation preference.</summary>
    /// <returns>Whether the checkbox selection was updated.</returns>
    private bool ToggleAbandonWarning()
    {
        suppressWarningToday = !suppressWarningToday;
        vm.AbandonWarningSelected = suppressWarningToday;

        return true;
    }

    /// <summary>Shows the original localized recruitment explanation.</summary>
    /// <returns>Whether the explanation was displayed.</returns>
    private bool ShowInfo()
    {
        ClosePopup();
        vm.InfoTitle = CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_INFO_TITLE);
        vm.InfoDescription = CommonText.Get(Config.Excel.TEXT_RECRUIT_DYNAMIC_INFO);
        vm.InfoPopupVisible = true;

        return true;
    }

    /// <summary>Sends the actual refresh source and leaves charging to the transaction owner.</summary>
    /// <param name="kind">Actual free, paid or abandon control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool Refresh(RecruitRefreshKind kind)
    {
        return Send(new ReqRecruitCallRefresh
        {
            kind = kind,
            suppressWarningToday = kind == RecruitRefreshKind.Abandon && suppressWarningToday
        });
    }

    /// <summary>Formats the source rounded basis-point probability without deciding the recruitment rule.</summary>
    /// <param name="fraction">Effective probability supplied by the rule owner.</param>
    /// <returns>The source two-decimal percentage, or no text for the source unavailable state.</returns>
    private static string FormatProbability(float fraction)
    {
        if (fraction <= 0)
            return string.Empty;

        double basisPoints = System.Math.Round(fraction * 10000d);

        return (basisPoints / 100d).ToString("F2") + "%";
    }

    /// <summary>Sends the displayed result identity without starting another economic operation.</summary>
    /// <param name="button">Actual source result-background button.</param>
    /// <returns>Whether the acknowledgement intention was sent.</returns>
    private bool AcknowledgeResult(UnityEngine.UI.Button button)
    {
        return Send(new ReqRecruitCallResultClose { transactionId = resultReceipt });
    }

    /// <summary>Skips only the source animation to the saved result page.</summary>
    /// <param name="button">Actual original background control.</param>
    /// <returns>Whether the presentation skip was accepted.</returns>
    private bool SkipCalling(UnityEngine.UI.Button button)
    {
        calling.Skip();

        return true;
    }

}
