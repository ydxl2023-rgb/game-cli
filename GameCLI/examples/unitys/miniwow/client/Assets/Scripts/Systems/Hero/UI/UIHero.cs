using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using static Config.Excel;
using Ability = Config.HeroAbility;

/// <summary>Returns to the underlying village page.</summary>
public sealed class ReqHeroClose : UIRequestEvent { }

/// <summary>Requests the existing skill explanation from an obtained hero's skill icon.</summary>
public sealed class ReqHeroSkill : UIRequestEvent
{
    /// <summary>Actual obtained hero identity.</summary>
    public int heroId { get; set; }

    /// <summary>Original ordered skill slot.</summary>
    public int slot { get; set; }

    /// <summary>Actual clicked icon center in screen coordinates.</summary>
    public Vector2 point { get; set; }
}

/// <summary>Requests the existing formation page.</summary>
public sealed class ReqHeroDeploy : UIRequestEvent { }

/// <summary>Navigates to the existing equipment flow.</summary>
public sealed class ReqHeroEquipment : UIRequestEvent
{
    /// <summary>Material whose source is requested, zero for an equipment shop.</summary>
    public int itemId
    { get; set; }

    /// <summary>Source selected from the actual enhancement material's Jump list.</summary>
    public int guideId
    { get; set; }

    /// <summary>Shop belonging to the selected slot.</summary>
    public int buildingId
    { get; set; } = 60002;

    /// <summary>Displayed owner.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Requests activation using this hero's fragments.</summary>
public sealed class ReqHeroCompose : UIRequestEvent
{
    /// <summary>Unowned selection.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Submits only the displayed offer to the village transaction.</summary>
public sealed class ReqHeroUpgrade : UIRequestEvent
{
    /// <summary>Owned selection.</summary>
    public int heroId
    { get; set; }

    /// <summary>Star at the time the player saw the offer.</summary>
    public int expectedStar
    { get; set; }

    /// <summary>Explicit consent for matching universal pieces.</summary>
    public bool useGeneral
    { get; set; }
}

/// <summary>Displays the two source rosters and projects detached hero snapshots.</summary>
[Config("Assets/Data/Widgets/Hero/UIHero.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHero : UIWidget<VMHero>
{
    /// <summary>Path plans expire with the corresponding generated ability table.</summary>
    private static readonly ConditionalWeakTable<IReadOnlyDictionary<int, Ability>, DetailArt> detailArt =
        new ConditionalWeakTable<IReadOnlyDictionary<int, Ability>, DetailArt>();

    /// <summary>Deployed horizontal roster.</summary>
    [SerializeField]
    private ScrollRect deployed;

    /// <summary>Reserve vertical grid.</summary>
    [SerializeField]
    private ScrollRect undeployed;

    /// <summary>Scrollable skill versions.</summary>
    [SerializeField]
    private ScrollRect description;

    /// <summary>Original grouped attribute viewport.</summary>
    [SerializeField]
    private ScrollRect statList;

    /// <summary>Scrollable base skill description.</summary>
    [SerializeField]
    private ScrollRect firstLevel;

    /// <summary>Scrollable later skill descriptions.</summary>
    [SerializeField]
    private ScrollRect nextLevels;

    /// <summary>Source skill tooltip panel.</summary>
    [SerializeField]
    private RectTransform skillBubble;

    /// <summary>Original quality gear of the displayed skill name.</summary>
    [SerializeField]
    private HeroSkillTitle skillTitle;

    /// <summary>Source attribute description panel.</summary>
    [SerializeField]
    private RectTransform statBubble;

    /// <summary>Arrow pointing at the selected skill.</summary>
    [SerializeField]
    private RectTransform skillArrow;

    /// <summary>Arrow pointing at the selected attribute.</summary>
    [SerializeField]
    private RectTransform statArrow;

    /// <summary>Nested language explanation above the current skill page.</summary>
    [SerializeField]
    private RectTransform linkBubble;

    /// <summary>Original common explanation pointer.</summary>
    [SerializeField]
    private RectTransform linkArrow;

    /// <summary>Authored rich descriptions on ordinary and confirmation pages.</summary>
    [SerializeField]
    private HeroDescriptionText[] linkTexts;

    /// <summary>Full-page backdrop omitted when this Widget only presents an obtained skill bubble.</summary>
    [SerializeField]
    private GameObject backdrop;

    /// <summary>Whether the current open owns only the shared skill explanation.</summary>
    private bool explanationOnly;

    /// <summary>Confirmation panel constrained to the safe frame.</summary>
    [SerializeField]
    private RectTransform modalPanel;

    /// <summary>Single centered or left side of the changed ability pair.</summary>
    [SerializeField]
    private RectTransform modalIcon;

    /// <summary>Recovered actor on the activation page.</summary>
    [SerializeField]
    private SkeletonGraphic acquiredActor;

    /// <summary>Previous version illustrated on the comparison page.</summary>
    private Ability priorSkill;

    /// <summary>New or upgraded version exposed by the comparison.</summary>
    private Ability targetSkill;

    /// <summary>Original idle presentation.</summary>
    [SerializeField]
    private SkeletonGraphic actor;

    /// <summary>Hero identities with existing runtime skeletons.</summary>
    [SerializeField]
    private int[] modelIds;

    /// <summary>Available source fight models.</summary>
    [SerializeField]
    private SkeletonDataAsset[] models;

    /// <summary>Identities of the projected fragment items.</summary>
    [SerializeField]
    private int[] chipIds;

    /// <summary>Original exclusive fragment sprites.</summary>
    [SerializeField]
    private string[] chipPaths;

    /// <summary>Trade icons in filter order.</summary>
    [SerializeField]
    private string[] trades;

    /// <summary>Rarity backgrounds in controller order.</summary>
    [SerializeField]
    private string[] cards;

    /// <summary>Rarity ribbons in controller order.</summary>
    [SerializeField]
    private string[] ribbons;

    /// <summary>Detail badges in controller order.</summary>
    [SerializeField]
    private string[] qualities;

    /// <summary>Recovered detail art in rarity order.</summary>
    [SerializeField]
    private string[] backgrounds;

    /// <summary>Empty marker and the eight source star tiers.</summary>
    [SerializeField]
    private string[] stars;

    /// <summary>Original refusal motion.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedback;

    /// <summary>Result panel fade.</summary>
    [SerializeField]
    private CanvasGroup rewardPanel;

    /// <summary>Result banner entrance.</summary>
    [SerializeField]
    private CanvasGroup rewardBanner;

    /// <summary>Delayed title entrance.</summary>
    [SerializeField]
    private CanvasGroup rewardTitle;

    /// <summary>Unlock or replacement pulse.</summary>
    [SerializeField]
    private CanvasGroup skillGlow;

    /// <summary>Latest detached roster in configuration order.</summary>
    private HeroCard[] roster;

    /// <summary>Filtered source navigation order.</summary>
    private HeroCard[] ordered;

    /// <summary>Filter index with zero reserved for all professions.</summary>
    private int filter;

    /// <summary>Selected detail snapshot.</summary>
    private HeroCard current;

    /// <summary>Frozen selection for confirmation and the result comparison.</summary>
    private HeroCard offered;

    /// <summary>Universal fragment checkbox, reset on every selection change.</summary>
    private bool useGeneral;

    /// <summary>Start of the current source result transition.</summary>
    private float entrance;

    /// <summary>Actual equipment slot, distinct from its visual tab order.</summary>
    private int equipmentSlot;

    /// <summary>Empty armor, ring and profession-specific weapon artwork in source controller order.</summary>
    [SerializeField]
    private string[] emptyEquipment;

    /// <summary>Source evaluation artwork by affix grade.</summary>
    [SerializeField]
    private string[] grades;

    /// <summary>Full strength sheet centered inside the actual safe frame.</summary>
    [SerializeField]
    private RectTransform strengthPanel;

    /// <summary>Source CommonItemBubble anchored to the selected enhancement cost.</summary>
    [SerializeField]
    private RectTransform ingredientPanel;

    /// <summary>Source pointer aligned to the actual clicked icon.</summary>
    [SerializeField]
    private RectTransform ingredientArrow;

    /// <summary>Displayed item identity for the bubble's source rows.</summary>
    private int ingredient;

    /// <summary>Releases projection references when leaving the page.</summary>
    public override void Deactive()
    {
        foreach (var text in linkTexts)
            text.clicked = null;

        if (vm)
            vm.LinkVisible = false;

        roster = null;
        ordered = null;
        current = null;
        offered = null;
        actor.gameObject.SetActive(false);

        base.Deactive();
    }

    /// <summary>Projects the authoritative roster without resolving or mutating transactions.</summary>
    /// <param name="values">All supported hero identities.</param>
    /// <returns>Whether the roster was projected.</returns>
    public bool Invalidate(HeroCard[] values)
    {
        if (!vm)
            return false;

        bool changed = roster == null || roster.Length != values.Length || values.Where((item, index) =>
            item.heroId != roster[index].heroId || item.deployed != roster[index].deployed
            || item.star != roster[index].star || item.power != roster[index].power
            || item.chips != roster[index].chips || item.level != roster[index].level
            || item.maxDeploy != roster[index].maxDeploy).Any();
        roster = values;
        if (changed)
            RefreshRoster();
        if (current != null)
        {
            current = roster.First(row => row.heroId == current.heroId);
            if (vm.DetailVisible)
                RefreshDetail();
        }

        return true;
    }

    /// <summary>Reuses the original learned/future skill and language bubbles over the obtained page.</summary>
    /// <param name="values">Authoritative detached roster.</param>
    /// <param name="heroId">Actually obtained owner.</param>
    /// <param name="slot">Clicked original skill slot.</param>
    /// <param name="point">Actual icon position in screen coordinates.</param>
    /// <returns>Whether the explanation was shown.</returns>
    public bool ShowReceivedSkill(HeroCard[] values, int heroId, int slot, Vector2 point)
    {
        if (!vm || slot < 0 || slot > 2)
            return false;

        Invalidate(values);
        current = roster.First(item => item.heroId == heroId);
        explanationOnly = true;
        backdrop.SetActive(false);
        vm.RosterVisible = false;
        vm.DetailVisible = false;
        var skill = Preview(slot);
        ProjectSkill(skill);
        AnchorScreen(point, skillBubble, skillArrow);

        return true;
    }

    /// <summary>Shows the existing source TipsBar with the actual refusal reason.</summary>
    /// <param name="text">Localized explanation.</param>
    /// <returns>Whether the feedback was displayed.</returns>
    public bool ShowFeedback(string text)
    {
        if (!vm)
            return false;

        vm.TransientFeedback = text;
        feedback.Play();

        return true;
    }

    /// <summary>Plays the committed activation or before/after comparison once.</summary>
    /// <param name="heroId">Committed identity.</param>
    /// <param name="previousStar">Offered star, or zero for a new hero.</param>
    /// <returns>Whether the actual offer was available to display.</returns>
    public bool ShowResult(int heroId, int previousStar)
    {
        if (!vm)
            return false;

        if (offered == null || offered.heroId != heroId || offered.star != previousStar)
            return false;

        ClearFeedback();
        var before = offered;
        offered = null;
        vm.ModalVisible = false;
        var after = roster.First(card => card.heroId == heroId);
        if (previousStar == 0)
        {
            current = after;
            vm.AcquiredVisible = true;
            vm.AcquiredName = after.name;
            vm.AcquiredTradeIcon = trades[after.profession];
            vm.AcquiredBodyVisible = !ShowModel(acquiredActor);
            vm.AcquiredQuality = qualities[after.quality];
            vm.AcquiredBody = after.portrait.Replace("Illus_", "");
            vm.AcquiredTrade = TradeName(after.profession);
            vm.Acquired0 = Star(after.star, 0);
            vm.Acquired1 = Star(after.star, 1);
            vm.Acquired2 = Star(after.star, 2);
            vm.AcquiredSkill0 = Preview(0).Icon;
            vm.AcquiredSkill1 = Preview(1).Icon;
            vm.AcquiredSkill2 = Preview(2).Icon;
            vm.AcquiredText0 = Localized(Preview(0).Name) + "\n" + SkillLabel(0);
            vm.AcquiredText1 = Localized(Preview(1).Name) + "\n" + SkillLabel(1);
            vm.AcquiredText2 = Localized(Preview(2).Name) + "\n" + SkillLabel(2);

            return true;
        }

        vm.Last0 = Star(before.star, 0);
        vm.Last1 = Star(before.star, 1);
        vm.Last2 = Star(before.star, 2);
        vm.After0 = Star(after.star, 0);
        vm.After1 = Star(after.star, 1);
        vm.After2 = Star(after.star, 2);
        vm.LastPower = Power(before);
        vm.NextPower = Power(after);
        vm.LastAttack = Format(TEXT_HERO_PAGE_ATTACK, before.attributes[1]);
        vm.LastArmor = Format(TEXT_HERO_PAGE_ARMOR, before.attributes[2]);
        vm.LastHealth = Format(TEXT_HERO_PAGE_LIFE, before.attributes[0]);
        vm.NextAttack = Difference(before, after, 1);
        vm.NextArmor = Difference(before, after, 2);
        vm.NextHealth = Difference(before, after, 0);
        var skill = ChangedSkill(before.skills, after.skills);
        var previous = skill == null ? null : before.skills.FirstOrDefault(item => item.Slot == skill.Slot);
        priorSkill = previous;
        targetSkill = skill;
        vm.LastSkillVisible = previous != null;
        vm.NextSkillVisible = skill != null;
        vm.NoChangeVisible = skill == null;
        vm.ResultSkill = skill == null ? string.Empty : CommonText.Get(previous == null
            ? TEXT_HERO_PAGE_SKILL_UNLOCKED : TEXT_HERO_PAGE_SKILL_UPDATED);
        if (skill != null)
        {
            vm.NextSkill = skill.Icon;
            vm.NextSkillLevel = Format(TEXT_HERO_PAGE_VERSION, Localized(skill.Name), skill.Level);
        }

        if (previous != null)
        {
            vm.LastSkill = previous.Icon;
            vm.LastSkillLevel = Format(TEXT_HERO_PAGE_VERSION, Localized(previous.Name), previous.Level);
        }

        entrance = Time.unscaledTime;
        vm.ResultVisible = true;
        AnimateResult(0f);

        return true;
    }

    /// <summary>Binds each intention once for this page lifetime.</summary>
    /// <returns>Whether the metadata supplied a view model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        // Request detail art with the roster so a page turn can bind it alongside the live skeleton.
        var resources = UIResourceManager.GetSingleton();
        var art = detailArt.GetOrCreateValue(heroAbilityConfig);
        foreach (string path in art.Paths(backgrounds, qualities, trades))
            resources.PreloadAsync<Sprite>(path);

        vm.CloseClick = Send<ReqHeroClose>;
        vm.DeployClick = Send<ReqHeroDeploy>;
        vm.PetClick = button => ShowFeedback(CommonText.Get(TEXT_HERO_PAGE_UNAVAILABLE));
        vm.PetDetailClick = button => ShowFeedback(CommonText.Get(TEXT_HERO_PAGE_UNAVAILABLE));
        vm.Filter0Click = button => SelectFilter(0);
        vm.Filter1Click = button => SelectFilter(1);
        vm.Filter2Click = button => SelectFilter(2);
        vm.Filter3Click = button => SelectFilter(3);
        vm.Filter4Click = button => SelectFilter(4);
        vm.Filter5Click = button => SelectFilter(5);
        vm.BackClick = button => ReturnToRoster();
        vm.PreviousClick = button => Step(-1);
        vm.NextClick = button => Step(1);
        vm.GeneralClick = button => ToggleGeneral();
        vm.UpgradeClick = button => Upgrade();
        vm.ComposeClick = button => Compose();
        vm.AttributeClick = button => Attributes();
        vm.PreviewClick = button => Attributes();
        vm.PieceClick = button => PieceHint();
        vm.EquipmentClick = button => Equipment();
        vm.SkillsClick = button => vm.EquipmentPage ? CloseEquipment() : ShowSkill(button, Preview(0));
        vm.Skill0Click = button => ShowSkill(button, Preview(0));
        vm.AcquiredSkill0Click = button => ShowSkill(button, Preview(0));
        vm.Skill1Click = button => ShowSkill(button, Preview(1));
        vm.AcquiredSkill1Click = button => ShowSkill(button, Preview(1));
        vm.Skill2Click = button => ShowSkill(button, Preview(2));
        vm.AcquiredSkill2Click = button => ShowSkill(button, Preview(2));
        vm.ChangeClick = button => ShowSkill(button, ChangedSkill(current.skills, current.nextSkills));
        vm.BlurClick = button => Dismiss();
        vm.ModalSkillClick = button => ShowSkill(button, priorSkill ?? targetSkill);
        vm.ModalNewClick = button => ShowSkill(button, targetSkill);
        vm.LastSkillClick = button => ShowSkill(button, priorSkill);
        vm.NextSkillClick = button => ShowSkill(button, targetSkill);
        vm.BubbleDismissClick = button => HideBubble();
        vm.LinkDismissClick = button => HideBubble();
        foreach (var text in linkTexts)
            text.clicked = ShowDescriptionLink;

        vm.LinkVisible = false;
        vm.StatsDismissClick = button => CloseStats();
        vm.DismissClick = button => Dismiss();
        vm.ConfirmClick = button => Confirm();
        vm.ResultClick = button => CloseResult();
        vm.AcquiredClick = button => CloseResult();
        vm.EquipmentGo = button => Send(new ReqHeroEquipment { heroId = current.heroId });
        vm.GearSlots = CreateEquipmentSlots();
        vm.StrengthSlots = CreateEquipmentSlots();
        vm.GearRows = new VList<VMHeroGearStat>();
        vm.StrengthRows = new VList<VMHeroGearStat>();
        vm.StrengthCosts = new VList<VMHeroGearCost>();
        vm.OpenStrength = button => Strength(true);
        vm.CloseStrength = button => Strength(false);
        vm.BlurStrength = button => Strength(false);
        vm.ConfirmStrength = button => Enhance();
        vm.CloseIngredient = button => CloseIngredient();
        vm.PrimarySource = button => FollowIngredient(0);
        vm.SecondarySource = button => FollowIngredient(1);
        vm.IngredientVisible = false;
        vm.EquipmentPage = false;
        vm.StrengthPage = false;
        vm.GrowthPage = true;
        vm.OwnedGrowth = true;
        vm.StatList = new VList<VMHeroStat>();
        vm.BubbleVisible = false;
        vm.StatsVisible = false;
        vm.Deployed = new VList<VMHeroCard>();
        vm.Undeployed = new VList<VMHeroCard>();
        vm.ResultVisible = false;
        vm.AcquiredVisible = false;
        vm.ModalVisible = false;
        vm.DetailVisible = false;
        vm.RosterVisible = true;

        return true;
    }

    /// <summary>Shares path strings across page instances without retaining widgets or Unity assets.</summary>
    private sealed class DetailArt
    {
        /// <summary>Serialized inputs in their original order, including duplicates.</summary>
        private string[] sources;

        /// <summary>Distinct addresses in first-request order.</summary>
        private string[] paths;

        /// <summary>Rebuilds only when the prefab art changes within this configuration.</summary>
        /// <param name="backs">Detail backgrounds by quality.</param>
        /// <param name="badges">Detail badges by quality.</param>
        /// <param name="icons">Profession icons in filter order.</param>
        /// <returns>The original preload sequence, including configured skill icons.</returns>
        public string[] Paths(string[] backs, string[] badges, string[] icons)
        {
            int offset = backs.Length + badges.Length;
            if (sources == null || sources.Length != offset + icons.Length
                || !sources.AsSpan(0, backs.Length).SequenceEqual(backs)
                || !sources.AsSpan(backs.Length, badges.Length).SequenceEqual(badges)
                || !sources.AsSpan(offset).SequenceEqual(icons))
            {
                sources = backs.Concat(badges).Concat(icons).ToArray();
                paths = sources.Concat(heroAbilityConfig.Values.Select(skill => skill.Icon)).Distinct().ToArray();
            }

            return paths;
        }
    }

    /// <summary>Moves both rosters back to the start only after a filter change.</summary>
    /// <param name="index">Original all or profession controller index.</param>
    /// <returns>Whether the filter was selected.</returns>
    private bool SelectFilter(int index)
    {
        ClearFeedback();
        filter = index;
        RefreshRoster();
        deployed.StopMovement();
        undeployed.StopMovement();
        deployed.normalizedPosition = Vector2.up;
        undeployed.normalizedPosition = Vector2.up;

        return true;
    }

    /// <summary>Sorts deployed heroes, activatable heroes, owned reserves and unavailable entries.</summary>
    private void RefreshRoster()
    {
        vm.Filter0Visible = filter == 0;
        vm.Filter1Visible = filter == 1;
        vm.Filter2Visible = filter == 2;
        vm.Filter3Visible = filter == 3;
        vm.Filter4Visible = filter == 4;
        vm.Filter5Visible = filter == 5;
        int count = roster.Count(item => item.deployed);
        int capacity = roster[0].maxDeploy;
        vm.DeployedTitle = Format(TEXT_HERO_PAGE_DEPLOYED, count, capacity);
        ordered = roster.Where(item => filter == 0 || item.profession == filter - 1)
            .OrderBy(item => item.deployed ? 0 : item.star > 0 ? 2 : CanActivate(item) ? 1 : 3)
            .ThenByDescending(item => item.star == 0 ? item.sort : item.power).ToArray();
        vm.Deployed.Clear();
        vm.Undeployed.Clear();
        if (capacity > count)
        {
            var slot = new VMHeroCard
            {
                EmptySlotVisible = true,
                OpenPositions = Format(TEXT_HERO_PAGE_SLOT, capacity - count),
                CardVisible = false,
                SelectClick = Send<ReqHeroDeploy>
            };

            vm.Deployed.Add(slot);
        }

        foreach (var item in ordered)
        {
            var row = new VMHeroCard
            {
                heroId = item.heroId,
                guideSlot = item.deployed && vm.Deployed.Count == 1,
                SelectClick = button => OnCard(roster.First(card => card.heroId == item.heroId)),
                CardVisible = true,
                EmptySlotVisible = false,
                Frame = cards[item.quality],
                Portrait = item.portrait,
                Ribbon = ribbons[item.quality],
                Profession = trades[item.profession],
                CardName = item.name,
                CardLevel = item.level.ToString(),
                CardOwnedVisible = item.star > 0,
                PiecesVisible = item.star == 0,
                ReadyVisible = CanActivate(item),
                DotVisible = CanActivate(item) || item.star > 0 && item.star < item.maxStar
                    && item.cost > 0 && item.chips >= item.cost,
                CardPower = item.star == 0 ? CommonText.Get(TEXT_HERO_PAGE_UNOWNED) : Power(item),
                PieceCount = Format(TEXT_HERO_PAGE_FRAGMENTS, item.chips, item.unlockCost),
                PieceFill = item.chips / (float)Math.Max(1, item.unlockCost),
                Star0 = Star(item.star, 0),
                Star1 = Star(item.star, 1),
                Star2 = Star(item.star, 2)
            };

            if (item.deployed)
                vm.Deployed.Add(row);
            else
                vm.Undeployed.Add(row);
        }

        vm.EmptyVisible = vm.Undeployed.Count == 0;
    }

    /// <summary>Checks the displayed exclusive-fragment threshold.</summary>
    /// <param name="item">Candidate hero.</param>
    /// <returns>Whether the piece counter is ready.</returns>
    private static bool CanActivate(HeroCard item)
    {
        return item.star == 0 && item.unlockCost > 0 && item.chips >= item.unlockCost;
    }

    /// <summary>Closes detail without changing the selected filter or scrolling.</summary>
    /// <returns>Whether the roster became visible.</returns>
    private bool ReturnToRoster()
    {
        ClearFeedback();
        if (vm.EquipmentPage)
            return CloseEquipment();

        current = null;
        actor.gameObject.SetActive(false);
        vm.DetailVisible = false;
        vm.RosterVisible = true;

        return true;
    }

    /// <summary>Wraps through the visible source order.</summary>
    /// <param name="step">Direction of travel.</param>
    /// <returns>Whether a hero was selected.</returns>
    private bool Step(int step)
    {
        int index = Array.FindIndex(ordered, item => item.heroId == current.heroId);

        return Select(ordered[(index + step + ordered.Length) % ordered.Length]);
    }

    /// <summary>Activates a ready card directly or opens detail for the selected row.</summary>
    /// <param name="item">Actual visible card.</param>
    /// <returns>Whether this click was accepted.</returns>
    private bool OnCard(HeroCard item)
    {
        ClearFeedback();
        if (!CanActivate(item))
            return Select(item);

        offered = item;

        return Send(new ReqHeroCompose { heroId = item.heroId });
    }

    /// <summary>Shows a new detail and clears consent from the prior selection.</summary>
    /// <param name="item">Clicked card snapshot.</param>
    /// <returns>Whether detail was opened.</returns>
    private bool Select(HeroCard item)
    {
        ClearFeedback();
        current = item;
        useGeneral = false;
        vm.RosterVisible = false;
        vm.DetailVisible = true;
        RefreshDetail();

        return true;
    }

    /// <summary>Projects locked previews separately from actual learned versions.</summary>
    private void RefreshDetail()
    {
        bool owned = current.star > 0;
        if (!owned)
        {
            vm.EquipmentPage = false;
            vm.StrengthPage = false;
            vm.GrowthPage = true;
            vm.OwnedGrowth = true;
        }

        if (vm.EquipmentPage)
            RefreshEquipment();

        int shown = owned ? current.star : current.maxStar;
        vm.DetailName = Format(TEXT_HERO_PAGE_NAME, current.name, shown);
        vm.DetailTrade = TradeName(current.profession);
        vm.DetailPower = owned ? Power(current) : Format(TEXT_HERO_PAGE_PREVIEW, shown);
        vm.PowerVisible = !vm.EquipmentPage && (!owned || current.power > 0);
        vm.Quality = qualities[current.quality];
        vm.Background = backgrounds[current.quality];
        vm.Trade = trades[current.profession];
        vm.DetailStar0 = Star(shown, 0);
        vm.DetailStar1 = Star(shown, 1);
        vm.DetailStar2 = Star(shown, 2);
        vm.OwnedVisible = owned;
        vm.ComposeVisible = !owned;
        vm.Skill0 = Preview(0).Icon;
        vm.Skill1 = Preview(1).Icon;
        vm.Skill2 = Preview(2).Icon;
        vm.Skill0Level = SkillLabel(0);
        vm.Skill1Level = SkillLabel(1);
        vm.Skill2Level = SkillLabel(2);
        vm.Skill0Locked = !owned || current.skills.Length == 0;
        vm.Skill1Locked = !owned || current.skills.Length <= 1;
        vm.Skill2Locked = !owned || current.skills.Length <= 2;
        vm.BodyVisible = !ShowModel(actor);
        if (vm.BodyVisible)
            vm.Body = current.portrait.Replace("Illus_", "");

        string chip = chipPaths[Array.IndexOf(chipIds, current.heroId)];
        if (!owned)
        {
            vm.ComposeChip = chip;
            vm.ComposeCount = Format(TEXT_HERO_PAGE_FRAGMENTS, current.chips, current.unlockCost);
            vm.ComposeFill = current.chips / (float)Math.Max(1, current.unlockCost);
            vm.ComposeDisabled = !CanActivate(current);

            return;
        }

        vm.Level = Format(TEXT_HERO_PAGE_LEVEL, current.level);
        vm.Experience = current.maximumLevel ? CommonText.Get(TEXT_RECRUIT_DYNAMIC_HERO_MAX)
            : Format(TEXT_HERO_PAGE_EXPERIENCE, current.exp, current.nextExp);
        vm.ExperienceFill = current.maximumLevel ? 1f
            : Mathf.Clamp01(current.exp / (float)Math.Max(1, current.nextExp));
        vm.ExperienceGate = current.levelBlocked ? CommonText.Get(TEXT_RECRUIT_DYNAMIC_HERO_GATE) : string.Empty;
        vm.Stats = Format(TEXT_HERO_PAGE_STATS, current.attributes[1], current.attributes[0], current.attributes[2]);
        vm.UpgradeVisible = shown < current.maxStar;
        vm.MaximumVisible = shown >= current.maxStar;
        vm.Current0 = Star(shown, 0);
        vm.Current1 = Star(shown, 1);
        vm.Current2 = Star(shown, 2);
        vm.CurrentStar = Format(TEXT_HERO_PAGE_CURRENT, shown);
        if (vm.MaximumVisible)
            return;

        vm.Next0 = Star(shown + 1, 0);
        vm.Next1 = Star(shown + 1, 1);
        vm.Next2 = Star(shown + 1, 2);
        vm.NextStar = Format(TEXT_HERO_PAGE_NEXT, shown + 1);
        vm.Bonus = Format(TEXT_HERO_PAGE_BONUS, current.bonus / 100f, current.nextBonus / 100f);
        var changed = ChangedSkill(current.skills, current.nextSkills);
        vm.ChangeVisible = changed != null;
        vm.Change = string.Empty;
        if (changed != null)
        {
            var previous = current.skills.FirstOrDefault(item => item.Slot == changed.Slot);
            vm.ChangeIcon = changed.Icon;
            vm.Change = previous == null ? Format(TEXT_HERO_PAGE_UNLOCK_CHANGE, Localized(changed.Name),
                changed.Level)
                : Format(TEXT_HERO_PAGE_UPGRADE, Localized(changed.Name), previous.Level, changed.Level);
        }

        vm.Chip = chip;
        vm.GeneralText = Format(TEXT_HERO_PAGE_GENERAL, current.general);
        RefreshPieces();
    }

    /// <summary>Plays the original fight model when the skeleton is installed.</summary>
    /// <param name="surface">Actor surface on the visible page.</param>
    /// <returns>Whether a native skeleton was available.</returns>
    private bool ShowModel(SkeletonGraphic surface)
    {
        int index = Array.IndexOf(modelIds, current.heroId);
        if (index < 0)
        {
            surface.gameObject.SetActive(false);

            return false;
        }

        if (surface.gameObject.activeSelf && surface.skeletonDataAsset == models[index])
            return true;

        surface.skeletonDataAsset = models[index];
        surface.Initialize(true);
        surface.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
        surface.Skeleton.SetToSetupPose();
        surface.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
        float[] vertices = null;
        surface.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
        float available = ((RectTransform)surface.transform.parent).rect.height;
        surface.transform.localScale = Vector3.one * Mathf.Min(available, 580f) / (height * 100f);
        surface.gameObject.SetActive(true);

        return true;
    }

    /// <summary>Switches the opt-in supplement for the current selection only.</summary>
    /// <returns>Whether the display accepted the toggle.</returns>
    private bool ToggleGeneral()
    {
        ClearFeedback();
        useGeneral = !useGeneral;
        RefreshPieces();

        return true;
    }

    /// <summary>Projects exclusive pieces over the optional general fill.</summary>
    private void RefreshPieces()
    {
        long total = (long)current.chips + (useGeneral ? current.general : 0);
        vm.GeneralSelected = useGeneral;
        vm.Fragments = Format(TEXT_HERO_PAGE_FRAGMENTS, total, current.cost);
        vm.SpecificFill = Mathf.Clamp01(current.chips / (float)Math.Max(1, current.cost));
        vm.GeneralFill = Mathf.Clamp01(total / (float)Math.Max(1, current.cost));
    }

    /// <summary>Displays details of the source fragment acquisition rule.</summary>
    /// <returns>Whether the hint was shown.</returns>
    private bool PieceHint()
    {
        Modal(current.name, Format(TEXT_HERO_PAGE_PIECE_HINT, current.unlockCost, current.name));
        vm.ModalIconVisible = true;
        vm.ModalIcon = vm.ComposeChip;

        return true;
    }

    /// <summary>Requests activation only for a sufficient exclusive balance.</summary>
    /// <returns>Whether a hint or a transaction was requested.</returns>
    private bool Compose()
    {
        ClearFeedback();
        if (current.star > 0 || vm.AcquiredVisible)
            return false;

        if (!CanActivate(current))
            return PieceHint();

        offered = current;

        return Send(new ReqHeroCompose { heroId = current.heroId });
    }

    /// <summary>Preserves the source branch for unlock, replacement and unchanged stars.</summary>
    /// <returns>Whether confirmation, a tip or a transaction was requested.</returns>
    private bool Upgrade()
    {
        ClearFeedback();
        if (vm.ResultVisible || vm.ModalVisible || current.star == 0)
            return false;

        if (current.star >= current.maxStar)
            return ShowFeedback(CommonText.Get(TEXT_HERO_PAGE_MAXIMUM));

        offered = current;
        var skill = ChangedSkill(current.skills, current.nextSkills);
        if (skill == null)
            return Confirm();

        string rows = string.Join("\n\n", current.allSkills.Where(item => item.Slot == skill.Slot)
            .OrderBy(item => item.Level).Select(item => VersionText(item, skill.Level)));
        Modal(current.name, rows);
        var previous = offered.skills.FirstOrDefault(item => item.Slot == skill.Slot);
        priorSkill = previous;
        targetSkill = skill;
        vm.ModalIconVisible = true;
        vm.ModalIcon = (previous ?? skill).Icon;
        modalIcon.anchoredPosition = new Vector2(previous == null ? 0 : -198, -318);
        vm.ModalTitle = CommonText.Get(previous == null
            ? TEXT_HERO_PAGE_SKILL_UNLOCKED : TEXT_HERO_PAGE_SKILL_UPDATED);
        vm.ModalName = previous == null ? Format(TEXT_HERO_PAGE_VERSION, Localized(skill.Name), skill.Level)
            : Format(TEXT_HERO_PAGE_UPGRADE, Localized(skill.Name), previous.Level, skill.Level);
        vm.ModalNewVisible = previous != null;
        vm.ModalNewIcon = skill.Icon;
        vm.ConfirmVisible = true;
        vm.ConfirmText = CommonText.Get(TEXT_HERO_PAGE_ENHANCE);

        return true;
    }

    /// <summary>Submits the same identity and star that were offered before opening the modal.</summary>
    /// <returns>Whether the displayed confirmation was used.</returns>
    private bool Confirm()
    {
        ClearFeedback();
        if (offered == null || offered.star == 0)
            return false;

        if ((long)offered.chips + (useGeneral ? offered.general : 0) < offered.cost)
            return ShowFeedback(CommonText.Get(TEXT_HERO_PAGE_INSUFFICIENT));

        var request = new ReqHeroUpgrade
        {
            heroId = offered.heroId,
            expectedStar = offered.star,
            useGeneral = useGeneral
        };

        return Send(request);
    }

    /// <summary>Removes obsolete feedback before selection, retry and success.</summary>
    private void ClearFeedback()
    {
        feedback.gameObject.SetActive(false);
        vm.TransientFeedback = string.Empty;
        vm.LinkVisible = false;
    }

    /// <summary>Opens the source skill bubble at the exact clicked illustration.</summary>
    /// <param name="button">Illustration anchor.</param>
    /// <param name="skill">Illustrated version.</param>
    /// <returns>Whether an ability bubble was displayed.</returns>
    private bool ShowSkill(Button button, Ability skill)
    {
        if (skill == null)
            return false;

        ProjectSkill(skill);
        Anchor(button, skillBubble, skillArrow);

        return true;
    }

    /// <summary>Projects all original skill versions without changing the underlying page.</summary>
    /// <param name="skill">Actually selected skill.</param>
    private void ProjectSkill(Ability skill)
    {
        ClearFeedback();
        skillTitle.SetQuality(skill.Quality);
        vm.BubbleName = Localized(skill.Name);
        vm.BubbleIcon = skill.Icon;
        vm.BubbleLevel = Format(TEXT_HERO_PAGE_SKILL_LEVEL, skill.Level);
        var versions = current.allSkills.Where(item => item.Slot == skill.Slot)
            .OrderBy(item => item.Level).ToArray();
        vm.BubbleDescription = VersionText(versions[0], 0);
        vm.BubbleNext = string.Join("\n\n", versions.Skip(1).Select(item => VersionText(item, 0)));
        vm.StatBubbleVisible = false;
        vm.SkillBubbleVisible = true;
        vm.BubbleVisible = true;
        ResetScroll(firstLevel);
        ResetScroll(nextLevels);
    }

    /// <summary>Distinguishes learned levels, later unlock gates and a confirmation target.</summary>
    /// <param name="item">One source level of the selected slot.</param>
    /// <param name="target">Confirmation version, or zero for the ordinary information bubble.</param>
    /// <returns>Original rich text with its own unlock threshold.</returns>
    private string VersionText(Ability item, int target)
    {
        string text = Format(TEXT_HERO_PAGE_SKILL_DESC, item.Level, Localized(item.Description));
        bool learned = current.star >= item.UnlockStar;
        if (!learned)
            text += "<color=#b00000>" + Format(TEXT_HERO_PAGE_LOCKED_GATE, item.UnlockStar) + "</color>";

        if (target == item.Level)
            return "<b><color=#206100>" + text + "</color></b>";

        if (!learned)
            return "<color=#55504b>" + text + "</color>";

        return "<color=#492e1f>" + text + "</color>";
    }

    /// <summary>Positions a bubble above the selected control or below it near the top edge.</summary>
    /// <param name="button">Real pointer target.</param>
    /// <param name="panel">Centered safe-area child.</param>
    /// <param name="arrow">Actual source arrow.</param>
    private static void Anchor(Button button, RectTransform panel, RectTransform arrow)
    {
        var frame = (RectTransform)panel.parent;
        var target = (RectTransform)button.transform;
        var point = frame.InverseTransformPoint(target.TransformPoint(target.rect.center));
        float half = panel.rect.width * .5f;
        float rise = panel.rect.height * .5f;
        float x = Mathf.Clamp(point.x, frame.rect.xMin + half + 8f, frame.rect.xMax - half - 8f);
        float distance = rise + target.rect.height * .5f + arrow.rect.height;
        bool above = point.y + distance + rise <= frame.rect.yMax;
        float y = Mathf.Clamp(point.y + (above ? distance : -distance),
            frame.rect.yMin + rise + 8f, frame.rect.yMax - rise - 8f);
        panel.anchoredPosition = new Vector2(x, y);
        arrow.anchoredPosition = new Vector2(Mathf.Clamp(point.x - x, 35f - half, half - 35f),
            above ? -rise : rise);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Resets the source scroll position on every new tooltip.</summary>
    /// <param name="scroll">Visible list or text viewport.</param>
    private static void ResetScroll(ScrollRect scroll)
    {
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>Returns to the exact page beneath the tooltip.</summary>
    /// <returns>Whether the bubble closed.</returns>
    private bool HideBubble()
    {
        if (vm.LinkVisible)
        {
            vm.LinkVisible = false;

            return true;
        }

        vm.BubbleVisible = false;
        if (explanationOnly)
            return Send(new ReqHeroClose());

        return true;
    }

    /// <summary>Anchors the shared bubble to a real icon from another Widget.</summary>
    /// <param name="point">Actual screen position.</param>
    /// <param name="panel">Safe-area panel.</param>
    /// <param name="arrow">Original pointer.</param>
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
        var row = heroDescriptionLinkConfig.Values.FirstOrDefault(item => item.Href == href);
        if (row == null)
            return;

        vm.LinkDescription = Localized(row.Description);
        vm.LinkVisible = true;
        AnchorScreen(point, linkBubble, linkArrow);
    }

    /// <summary>Shows equipped art and the actual navigation entry.</summary>
    /// <returns>Whether the equipment panel opened.</returns>
    private bool Equipment()
    {
        if (current.star == 0)
            return false;

        ClearFeedback();
        vm.EquipmentPage = true;
        vm.GrowthPage = false;
        vm.OwnedGrowth = false;
        vm.PowerVisible = false;
        equipmentSlot = 1;
        RefreshEquipment();

        return true;
    }

    /// <summary>Restores the owner's original growth controls.</summary>
    /// <returns>Whether the growth tab was restored.</returns>
    private bool CloseEquipment()
    {
        vm.EquipmentPage = false;
        vm.StrengthPage = false;
        vm.GrowthPage = true;
        vm.OwnedGrowth = true;
        vm.PowerVisible = current.power > 0;

        return true;
    }

    /// <summary>Creates fixed tabs in controller order followed by the enlarged selection.</summary>
    /// <returns>One model per authored child.</returns>
    private VList<VMHeroGear> CreateEquipmentSlots()
    {
        var slots = new VList<VMHeroGear>();
        foreach (int slot in new[] { 1, 0, 2 })
            slots.Add(new VMHeroGear { SelectPiece = button => SelectEquipment(slot) });

        slots.Add(new VMHeroGear { SelectPiece = button => InspectEquipment() });

        return slots;
    }

    /// <summary>Reads a worn instance from the displayed owner's detached data.</summary>
    /// <param name="slot">Original equipment type.</param>
    /// <returns>The worn item, or null for an empty position.</returns>
    private BlacksmithEquipment Worn(int slot)
    {
        return current.equipment.FirstOrDefault(item => blacksmithRecipeConfig[item.recipeId].Slot == slot);
    }

    /// <summary>Retains the previous selection when a preview tab cannot be enhanced.</summary>
    /// <param name="slot">Original equipment type.</param>
    /// <returns>Whether the click was handled.</returns>
    private bool SelectEquipment(int slot)
    {
        var item = Worn(slot);
        if (vm.StrengthPage && (item == null || blacksmithRecipeConfig[item.recipeId].UpgradeLib.Count == 0))
            return ShowFeedback(CommonText.Get(TEXT_FORGE_NO_TARGET));

        equipmentSlot = slot;
        RefreshEquipment();

        return true;
    }

    /// <summary>Opens the empty slot's shop or changes protection on the exact worn instance.</summary>
    /// <returns>Whether the intent was sent.</returns>
    private bool InspectEquipment()
    {
        var item = Worn(equipmentSlot);
        if (item == null)
        {
            int shop = blacksmithShopConfig.Values.Single(row => row.Slot == equipmentSlot).ID;

            return Send(new ReqHeroEquipment { heroId = current.heroId, buildingId = shop });
        }

        return Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Lock,
            ids = new[] { item.id },
            locked = item.locked,
            level = item.level
        });
    }

    /// <summary>Changes the strength overlay while retaining its last selected slot.</summary>
    /// <param name="open">Whether to open the preview.</param>
    /// <returns>Whether the controller changed.</returns>
    private bool Strength(bool open)
    {
        ClearFeedback();
        vm.StrengthPage = open;
        if (open)
            FitStrength();

        RefreshEquipment();

        return true;
    }

    /// <summary>Retains the original proportion when a short safe area would clip the close control.</summary>
    private void FitStrength()
    {
        var frame = (RectTransform)strengthPanel.parent;
        float size = Mathf.Min(1f, frame.rect.height / strengthPanel.rect.height,
            frame.rect.width / strengthPanel.rect.width);
        strengthPanel.localScale = Vector3.one * size;
    }

    /// <summary>Displays actual costs before submitting the exact instance and offered level.</summary>
    /// <returns>Whether a request or a shortage message was issued.</returns>
    private bool Enhance()
    {
        var item = Worn(equipmentSlot);
        if (item == null || !vm.StrengthPreview)
            return false;

        var row = blacksmithEnhanceConfig[item.recipeId * 100 + item.level];
        for (int index = 0; index < row.NeedItems.Count; index++)
        {
            int id = row.NeedItems[index];
            current.inventory.TryGetValue(id, out long count);
            if (count < row.NeedAmounts[index])
                return ShowFeedback(Format(TEXT_FORGE_SHORT, CommonText.Get(blacksmithMaterialConfig[id].NameTextID)));
        }

        return Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Enhance,
            ids = new[] { item.id },
            level = item.level
        });
    }

    /// <summary>Refreshes the original equipment and strength controllers after selection or commit.</summary>
    private void RefreshEquipment()
    {
        var item = Worn(equipmentSlot);
        var recipe = item == null ? null : blacksmithRecipeConfig[item.recipeId];
        bool supports = recipe != null && recipe.UpgradeLib.Count > 0;
        if (!supports || !current.enhancementUnlocked)
            vm.StrengthPage = false;

        var slots = vm.StrengthPage ? vm.StrengthSlots : vm.GearSlots;
        FillEquipment(slots[0], 1, equipmentSlot == 1);
        FillEquipment(slots[1], 0, equipmentSlot == 0);
        FillEquipment(slots[2], 2, equipmentSlot == 2);
        FillEquipment(slots[3], equipmentSlot, false);
        vm.GearEmpty = item == null;
        vm.GearDetails = item != null;
        vm.GearName = recipe == null ? string.Empty : CommonText.Get(recipe.NameTextID);
        vm.EnhancementAvailable = supports && current.enhancementUnlocked;
        vm.EnhancementGate = supports && !current.enhancementUnlocked;
        vm.EnhancementRequirement = item != null && !supports;
        var rows = vm.StrengthPage ? vm.StrengthRows : vm.GearRows;
        rows.Clear();
        vm.StrengthCosts.Clear();
        if (item == null)
            return;

        var row = blacksmithEnhanceConfig[recipe.ID * 100 + item.level];
        bool next = blacksmithEnhanceConfig.TryGetValue(row.ID + 1, out var upgrade);
        vm.StrengthLabel = CommonText.Get(next ? TEXT_FORGE_ENHANCE : TEXT_FORGE_MAX_BUTTON);
        vm.StrengthName = vm.GearName;
        vm.StrengthMax = !next;
        vm.StrengthPreview = next;
        vm.StrengthCurrent = "+" + item.level;
        vm.StrengthNext = "+" + (next ? item.level + 1 : item.level);
        if (!vm.StrengthPage)
        {
            AddEquipmentRow(rows, CommonText.Get(TEXT_FORGE_LEVEL), vm.StrengthCurrent);
            if (next)
            {
                // Warm only the selected piece's costs before opening the enhancement sheet.
                var resources = UIResourceManager.GetSingleton();
                foreach (int id in row.NeedItems)
                    resources.PreloadAsync<Sprite>(blacksmithMaterialConfig[id].FullIconPath);
            }
        }
        else if (next)
            FillStrengthCosts(row);

        if (row.Attack > 0)
            AddBaseRow(rows, 4100, row.Attack, upgrade?.Attack);
        if (row.Armor > 0)
            AddBaseRow(rows, 4107, row.Armor, upgrade?.Armor);

        AddBaseRow(rows, 4101, row.Health, upgrade?.Health);
        int index = 0;
        foreach (int id in item.affixes)
        {
            var affix = blacksmithAffixPackConfig[id];
            var attribute = blacksmithAttributeConfig[affix.AttributeID];
            string value = attribute.Percent == 0 ? affix.AttributeValue.ToString()
                : (affix.AttributeValue / 100.0).ToString("F2") + "%";
            AddEquipmentRow(rows, CommonText.Get(attribute.NameTextID), value, "???", affix.UpgradeNeed);
            index++;
        }

        int unlocked = recipe.InitLib.Count + recipe.UpgradeLevels.Count(level => item.level >= level);
        for (; index < unlocked; index++)
            AddEquipmentRow(rows, "--", string.Empty);

        foreach (int level in recipe.UpgradeLevels.Where(level => level > item.level))
        {
            string text = Format(TEXT_FORGE_UNLOCK_LEVEL, level);
            bool imminent = vm.StrengthPage && level == item.level + 1;
            rows.Add(new VMHeroGearStat {
                UnlockVisible = true,
                ValueVisible = false,
                UnlockText = imminent ? "<color=#70c210>" + text + "</color>" : text
            });
        }
    }

    /// <summary>Displays the source quality, occupation placeholder, lock and enhancement badges.</summary>
    /// <param name="target">Bound slot model.</param>
    /// <param name="slot">Original equipment type.</param>
    /// <param name="selected">Whether to show the active tab frame.</param>
    private void FillEquipment(VMHeroGear target, int slot, bool selected)
    {
        var item = Worn(slot);
        target.SelectedVisible = selected;
        target.FilledVisible = item != null;
        target.LevelVisible = item != null && item.level > 0;
        target.LockVisible = item != null && item.locked;
        if (item == null)
        {
            target.PieceIcon = emptyEquipment[slot == 0 ? 0 : slot == 2 ? 1 : current.profession + 2];

            return;
        }

        var recipe = blacksmithRecipeConfig[item.recipeId];
        target.PieceIcon = recipe.IconPath;
        target.QualityFrame = recipe.QualityFramePath;
        target.PieceTier = Format(TEXT_HERO_PAGE_LEVEL, recipe.Tier * 10);
        target.PieceLevel = "+" + item.level;
        target.StarOne = recipe.Stars > 0;
        target.StarTwo = recipe.Stars > 1;
        target.StarThree = recipe.Stars > 2;
    }

    /// <summary>Appends one guaranteed enhancement attribute from adjacent formal rows.</summary>
    /// <param name="rows">Active list.</param>
    /// <param name="attribute">Original attribute key.</param>
    /// <param name="value">Current guaranteed amount.</param>
    /// <param name="next">Next guaranteed amount when a row exists.</param>
    private void AddBaseRow(VList<VMHeroGearStat> rows, int attribute, int value, int? next)
    {
        int name = blacksmithAttributeConfig[attribute].NameTextID;
        AddEquipmentRow(rows, CommonText.Get(name), value.ToString(), next.ToString());
    }

    /// <summary>Separates a known next base value from a random, still unknown affix result.</summary>
    /// <param name="rows">Current attribute list.</param>
    /// <param name="name">Localized attribute.</param>
    /// <param name="value">Current formatted value.</param>
    /// <param name="next">Next value or an unknown marker.</param>
    /// <param name="grade">Visual evaluation from the source pack.</param>
    private void AddEquipmentRow(VList<VMHeroGearStat> rows, string name, string value,
        string next = "", int grade = -1)
    {
        bool preview = vm.StrengthPage && vm.StrengthPreview;

        var row = new VMHeroGearStat {
            ValueVisible = true,
            UnlockVisible = false,
            AttributeName = name,
            AttributeValue = value,
            UpgradeValue = next,
            ArrowVisible = preview,
            NextVisible = preview,
            GradeVisible = grade >= 0
        };

        if (grade >= 0)
            row.GradeIcon = grades[grade];

        rows.Add(row);
    }

    /// <summary>Renders only the current level's actual inventory requirements.</summary>
    /// <param name="level">Current enhancement row.</param>
    private void FillStrengthCosts(Config.BlacksmithEnhance level)
    {
        for (int index = 0; index < level.NeedItems.Count; index++)
        {
            int id = level.NeedItems[index];
            var material = blacksmithMaterialConfig[id];
            current.inventory.TryGetValue(id, out long count);
            int need = level.NeedAmounts[index];
            string color = count >= need ? "#70c210" : "#fd2b2b";

            var entry = new VMHeroGearCost {
                MaterialIcon = material.FullIconPath,
                MaterialCount = "<color=" + color + ">" + count + "</color>/" + need,
                MissingVisible = count < need,
                MaterialClick = button => ShowIngredient(button, material)
            };

            vm.StrengthCosts.Add(entry);
        }
    }

    /// <summary>Anchors the original CommonItemBubble to the selected enhancement cost.</summary>
    /// <param name="button">Actual item target.</param>
    /// <param name="material">Ingredient with its configured source choices.</param>
    /// <returns>Whether the current cost was displayed.</returns>
    private bool ShowIngredient(Button button, Config.BlacksmithMaterial material)
    {
        ingredient = material.ID;
        var item = homeBuildingItemConfig[ingredient];
        current.inventory.TryGetValue(ingredient, out long count);
        vm.IngredientName = CommonText.Get(item.NameTextID);
        vm.IngredientDescription = CommonText.Get(item.DescriptionTextID);
        vm.IngredientCount = Format(TEXT_HOSPITAL_ITEM_COUNT, count);
        vm.IngredientTier = Format(TEXT_BATTLE_MAP_ITEM_LEVEL, item.Tier * 10);
        vm.IngredientFrame = item.QualityFramePath;
        vm.IngredientIcon = material.FullIconPath;
        vm.PrimarySourceText = CommonText.Get(material.JumpTextIDs[0]);
        vm.ExtraSourceVisible = material.JumpIDs.Count > 1;
        if (vm.ExtraSourceVisible)
            vm.SecondarySourceText = CommonText.Get(material.JumpTextIDs[1]);

        vm.IngredientVisible = true;
        ingredientPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, vm.ExtraSourceVisible ? 618 : 540);
        Anchor(button, ingredientPanel, ingredientArrow);

        return true;
    }

    /// <summary>Dismisses the material bubble without affecting the preview.</summary>
    /// <returns>Whether the bubble was dismissed.</returns>
    private bool CloseIngredient()
    {
        ingredient = 0;
        vm.IngredientVisible = false;

        return true;
    }

    /// <summary>Forwards only the source belonging to the displayed material.</summary>
    /// <param name="index">Displayed source order.</param>
    /// <returns>Whether the selected navigation request was dispatched.</returns>
    private bool FollowIngredient(int index)
    {
        var material = blacksmithMaterialConfig[ingredient];

        return Send(new ReqHeroEquipment {
            heroId = current.heroId,
            itemId = material.ID,
            guideId = material.JumpIDs[index]
        });
    }

    /// <summary>Shows all three original attribute groups in the projected source order.</summary>
    /// <returns>Whether the attribute list opened.</returns>
    private bool Attributes()
    {
        ClearFeedback();
        string interval = current.star > 0 ? Format(TEXT_HERO_PAGE_EXPERIENCE, current.exp, current.nextExp)
            : CommonText.Get(TEXT_HERO_PAGE_UNOWNED);
        vm.StatOwner = Format(TEXT_HERO_PAGE_PREVIEW_LEVEL, Format(TEXT_HERO_PAGE_LEVEL, current.level), interval);
        vm.StatsVisible = true;
        vm.StatList.Clear();

        int[] titles =
        {
            TEXT_HERO_PAGE_BASE_STATS,
            TEXT_HERO_PAGE_BONUS_STATS,
            TEXT_HERO_PAGE_SPECIAL_STATS
        };

        for (int group = 0; group < titles.Length; group++)
        {
            var header = new VMHeroStat
            {
                SectionVisible = true,
                StatValuesVisible = false,
                SectionTitle = CommonText.Get(titles[group])
            };

            vm.StatList.Add(header);
            var entries = current.stats.Where(stat => stat.group == group).ToArray();
            for (int index = 0; index < entries.Length; index += 2)
            {
                var left = entries[index];
                var right = index + 1 < entries.Length ? entries[index + 1] : null;

                var row = new VMHeroStat
                {
                    SectionVisible = false,
                    StatValuesVisible = true,
                    StatIconVisible = !string.IsNullOrEmpty(left.icon),
                    StatValue = Format(TEXT_HERO_PAGE_STAT_VALUE, left.name, left.value),
                    StatClick = button => ShowStat(button, left),
                    StatRightVisible = right != null
                };

                if (row.StatIconVisible)
                    row.StatIcon = left.icon;

                if (right != null)
                {
                    row.StatRightValue = Format(TEXT_HERO_PAGE_STAT_VALUE, right.name, right.value);
                    row.StatRightIconVisible = !string.IsNullOrEmpty(right.icon);
                    if (row.StatRightIconVisible)
                        row.StatRightIcon = right.icon;

                    row.StatRightClick = button => ShowStat(button, right);
                }

                vm.StatList.Add(row);
            }
        }

        ResetScroll(statList);

        return true;
    }

    /// <summary>Displays the original description only for entries providing one.</summary>
    /// <param name="button">Clicked stat label.</param>
    /// <param name="item">Detached source attribute.</param>
    /// <returns>Whether a description exists.</returns>
    private bool ShowStat(Button button, HeroStat item)
    {
        if (string.IsNullOrEmpty(item.description))
            return false;

        vm.StatDescription = item.description;
        vm.SkillBubbleVisible = false;
        vm.StatBubbleVisible = true;
        vm.BubbleVisible = true;
        Anchor(button, statBubble, statArrow);

        return true;
    }

    /// <summary>Closes the grouped attribute view without disturbing detail.</summary>
    /// <returns>Whether the overlay was closed.</returns>
    private bool CloseStats()
    {
        vm.StatsVisible = false;

        return true;
    }

    /// <summary>Projects a fresh overlay without replaying a previous confirmation.</summary>
    /// <param name="title">Popup heading.</param>
    /// <param name="text">Scrollable rich text.</param>
    private void Modal(string title, string text)
    {
        ClearFeedback();
        priorSkill = null;
        targetSkill = null;
        modalPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Min(1277f * 1.5f, ((RectTransform)modalPanel.parent).rect.height - 42f));
        modalIcon.anchoredPosition = new Vector2(0, -318);
        vm.ModalTitle = title;
        vm.ModalName = string.Empty;
        vm.ModalDescription = text;
        vm.ModalIconVisible = false;
        vm.ModalNewVisible = false;
        vm.EquipmentVisible = false;
        vm.ConfirmVisible = false;
        vm.ModalVisible = true;
        ResetScroll(description);
    }

    /// <summary>Discards a displayed offer without issuing any transaction.</summary>
    /// <returns>Whether the overlay was dismissed.</returns>
    private bool Dismiss()
    {
        ClearFeedback();
        offered = null;
        vm.ModalVisible = false;

        return true;
    }

    /// <summary>Returns to the committed detail with no retained checkbox.</summary>
    /// <returns>Whether the result was closed.</returns>
    private bool CloseResult()
    {
        ClearFeedback();
        vm.ResultVisible = false;
        vm.AcquiredVisible = false;
        acquiredActor.gameObject.SetActive(false);
        useGeneral = false;
        if (vm.DetailVisible)
            RefreshDetail();
        else
            current = null;

        return true;
    }

    /// <summary>Projects the learned version, falling back only for a locked preview.</summary>
    /// <param name="slot">Original slot.</param>
    /// <returns>Version to illustrate.</returns>
    private Ability Preview(int slot)
    {
        return current.skills.FirstOrDefault(item => item.Slot == slot)
            ?? current.allSkills.First(item => item.Slot == slot);
    }

    /// <summary>Shows an unlock requirement for each unavailable slot.</summary>
    /// <param name="slot">Original slot.</param>
    /// <returns>Level or unlock caption.</returns>
    private string SkillLabel(int slot)
    {
        var skill = Preview(slot);

        return current.star >= skill.UnlockStar ? Format(TEXT_HERO_PAGE_SKILL_LEVEL, skill.Level)
            : Format(TEXT_HERO_PAGE_UNLOCK, skill.UnlockStar);
    }

    /// <summary>Finds the first new or substituted skill from the actual mapping.</summary>
    /// <param name="before">Prior unlocked versions.</param>
    /// <param name="after">Target unlocked versions.</param>
    /// <returns>The changed version or null when no skill changes.</returns>
    private static Ability ChangedSkill(Ability[] before, Ability[] after)
    {
        return after.FirstOrDefault(next => !before.Any(previous => previous.ID == next.ID));
    }

    /// <summary>Maps three small stars per tier, with the empty controller page at zero.</summary>
    /// <param name="total">Displayed star.</param>
    /// <param name="index">Small-star position.</param>
    /// <returns>Original tier sprite path.</returns>
    private string Star(int total, int index)
    {
        return stars[total > 0 && index <= (total - 1) % 3 ? (total - 1) / 3 + 1 : 0];
    }

    /// <summary>Resolves the source trade order.</summary>
    /// <param name="trade">Configured profession.</param>
    /// <returns>Localized trade.</returns>
    private static string TradeName(int trade)
    {
        int[] ids =
        {
            TEXT_HERO_PAGE_SHIELD,
            TEXT_HERO_PAGE_CAPTAIN,
            TEXT_HERO_PAGE_RANGER,
            TEXT_HERO_PAGE_MAGE,
            TEXT_HERO_PAGE_HEALER
        };

        return CommonText.Get(ids[trade]);
    }

    /// <summary>Formats an actual measured power when one exists.</summary>
    /// <param name="hero">Displayed hero.</param>
    /// <returns>Caption or an empty string.</returns>
    private static string Power(HeroCard hero)
    {
        return hero.power > 0 ? Format(TEXT_HERO_PAGE_POWER, hero.power) : string.Empty;
    }

    /// <summary>Computes the visible result delta from the two actual snapshots.</summary>
    /// <param name="oldCard">Previous value.</param>
    /// <param name="nextCard">Committed value.</param>
    /// <param name="index">Attribute index.</param>
    /// <returns>Colored difference.</returns>
    private static string Difference(HeroCard oldCard, HeroCard nextCard, int index)
    {
        long value = nextCard.attributes[index];

        return Format(TEXT_HERO_PAGE_VALUE, value, value - oldCard.attributes[index]);
    }

    /// <summary>Resolves the language key generated for an original ability string.</summary>
    /// <param name="value">Exported skill name or description.</param>
    /// <returns>Localized artwork caption.</returns>
    private static string Localized(string value)
    {
        return int.TryParse(value, out int id) ? propLanguageById(id) : value;
    }

    /// <summary>Formats one full language-table sentence.</summary>
    /// <param name="id">Stable text identity.</param>
    /// <param name="values">Display arguments.</param>
    /// <returns>Localized caption.</returns>
    private static string Format(int id, params object[] values)
    {
        return string.Format(CommonText.Get(id), values);
    }

    /// <summary>Advances only the visible result.</summary>
    private void Update()
    {
        if (vm && vm.ResultVisible)
            AnimateResult(Time.unscaledTime - entrance);
    }

    /// <summary>Reproduces RewardPanel.in and the HeroStarUpPage skill highlight loop.</summary>
    /// <param name="time">Elapsed unscaled presentation time.</param>
    private void AnimateResult(float time)
    {
        float banner = Mathf.Clamp01(time * 24f / 7f);
        float title = Mathf.Clamp01((time - 5f / 24f) * 3f);
        float pulse = Mathf.PingPong(time / .75f, 1f);
        rewardBanner.alpha = banner * (2f - banner);
        rewardBanner.transform.localScale = new Vector3(.1f + .9f * BackOut(banner), 1f, 1f);
        rewardPanel.alpha = Mathf.Clamp01((time - 2f / 24f) * 4f);
        rewardTitle.alpha = Mathf.Clamp01((time - 5f / 24f) * 24f / 5f);
        rewardTitle.transform.localScale = Vector3.one * BackOut(title);
        skillGlow.alpha = Mathf.Lerp(.9f, 1f, pulse);
        skillGlow.transform.localScale = Vector3.one * Mathf.Lerp(.98f, 1.05f, pulse);
    }

    /// <summary>Evaluates the source back-out easing.</summary>
    /// <param name="time">Normalized time.</param>
    /// <returns>Scale multiplier.</returns>
    private static float BackOut(float time)
    {
        float value = time - 1f;

        return 1f + value * value * (2.70158f * value + 1.70158f);
    }
}
