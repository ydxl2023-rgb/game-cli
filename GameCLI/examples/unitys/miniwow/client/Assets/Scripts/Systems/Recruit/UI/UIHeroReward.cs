using System;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the source obtained-hero page independently of the initial rescue story.</summary>
[Config("Assets/Data/Widgets/Recruit/UIHeroReward.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHeroReward : UIWidget<VMHeroReward>
{
    /// <summary>Original hero skeleton surface.</summary>
    [SerializeField]
    private SkeletonGraphic hero;

    /// <summary>Original activation hero identities matching the authored skeleton assets.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Recovered model assets owned by the native prefab.</summary>
    [SerializeField]
    private SkeletonDataAsset[] skeletons;

    /// <summary>Original source model surface dimensions after the existing product adaptation.</summary>
    [SerializeField]
    private float modelHeight;

    /// <summary>Original quality labels in source controller order.</summary>
    [SerializeField]
    private string[] qualityPaths;

    /// <summary>Original small-star tier sprites, including the source empty tier.</summary>
    [SerializeField]
    private string[] starPaths;

    /// <summary>Receipt currently projected by the page.</summary>
    private HeroRewardReceipt receipt;

    /// <summary>Actual owned growth projected for the current obtained-hero presentation.</summary>
    private HeroCard current;

    /// <summary>Projects committed identity, initial-star skills and actual duplicate conversion.</summary>
    /// <param name="village">Actual single ownership and growth owner.</param>
    /// <param name="result">Detached authoritative reward result.</param>
    public void Invalidate(HomeVillageEntity village, HeroRewardReceipt result)
    {
        if (!vm)
            return;

        receipt = result;
        current = HeroCard.Capture(village).Single(card => card.heroId == result.heroId);
        var definition = Config.Excel.blacksmithHeroConfig[result.heroId];
        var growth = Config.Excel.heroGrowthConfig[result.heroId];
        var first = Preview(0);
        var second = Preview(1);
        var third = Preview(2);
        vm.NewHeroVisible = result.newHero;
        vm.FragmentsVisible = result.fragments > 0;
        vm.FragmentIcon = growth.ChipIcon;
        vm.HeroName = current.name;
        vm.HeroProfession = TradeName(current.profession);
        vm.HeroProfessionIcon = definition.TradeIconPath;
        vm.HeroQuality = qualityPaths[current.quality];
        vm.LimitedVisible = growth.Limit;
        vm.SkillName0 = Localized(first.Name);
        vm.SkillName1 = Localized(second.Name);
        vm.SkillName2 = Localized(third.Name);
        vm.SkillIcon0 = first.Icon;
        vm.SkillIcon1 = second.Icon;
        vm.SkillIcon2 = third.Icon;
        vm.SkillLevel0 = SkillLevel(first);
        vm.SkillLevel1 = SkillLevel(second);
        vm.SkillLevel2 = SkillLevel(third);
        vm.SkillShade1 = current.star < second.UnlockStar;
        vm.SkillShade2 = current.star < third.UnlockStar;
        vm.SkillLock1 = vm.SkillShade1;
        vm.SkillLock2 = vm.SkillShade2;
        int count = (current.star - 1) % 3 + 1;
        int tier = (current.star - 1) / 3 + 1;
        vm.Star0 = starPaths[tier];
        vm.Star1 = starPaths[tier];
        vm.Star2 = starPaths[tier];
        vm.SecondStarVisible = count > 1;
        vm.ThirdStarVisible = count > 2;
        vm.Fragments = result.fragments == 0 ? string.Empty
            : string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_CALL_FRAGMENTS), result.fragments);
        hero.gameObject.SetActive(false);
        vm.BodyVisible = false;

        if (!result.newHero)
            return;

        int index = Array.IndexOf(heroIds, result.heroId);
        if (index < 0)
        {
            vm.Body = growth.BodyPortrait;
            vm.BodyVisible = true;

            return;
        }

        hero.skeletonDataAsset = skeletons[index];
        hero.Initialize(true);
        hero.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
        hero.Skeleton.SetToSetupPose();
        hero.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
        float[] vertices = null;
        hero.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
        hero.transform.localScale = Vector3.one * modelHeight / (height * 100f);
        hero.gameObject.SetActive(true);
    }

    /// <summary>Binds the original full-page close control.</summary>
    /// <returns>Whether the framework supplied its view model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.CloseClick = Acknowledge;
        vm.SkillDetail0Click = button => ShowSkill(button, 0);
        vm.SkillDetail1Click = button => ShowSkill(button, 1);
        vm.SkillDetail2Click = button => ShowSkill(button, 2);

        return true;
    }

    /// <summary>Requests the existing original skill explanation without acknowledging the obtained reward.</summary>
    /// <param name="button">Actual clicked skill icon.</param>
    /// <param name="slot">Original ordered skill slot.</param>
    /// <returns>Whether the display intention was sent.</returns>
    private bool ShowSkill(Button button, int slot)
    {
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var rect = (RectTransform)button.transform;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));

        return Send(new ReqHeroSkill { heroId = receipt.heroId, slot = slot, point = point });
    }

    /// <summary>Projects a learned version or the original first unlock preview in that slot.</summary>
    /// <param name="slot">Original ordered skill slot.</param>
    /// <returns>Actual current or locked preview version.</returns>
    private Config.HeroAbility Preview(int slot)
    {
        return current.skills.FirstOrDefault(ability => ability.Slot == slot)
            ?? current.allSkills.First(ability => ability.Slot == slot);
    }

    /// <summary>Uses the actual current growth and the original mapped unlock requirement.</summary>
    /// <param name="ability">Actual learned or locked preview version.</param>
    /// <returns>The original unlocked or locked label.</returns>
    private string SkillLevel(Config.HeroAbility ability)
    {
        return current.star >= ability.UnlockStar
            ? string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_SKILL_LEVEL), ability.Level)
            : string.Format(CommonText.Get(Config.Excel.TEXT_HERO_REWARD_SKILL_LOCKED), ability.UnlockStar);
    }

    /// <summary>Uses the same original profession captions as the actual hero details.</summary>
    /// <param name="trade">Original profession controller index.</param>
    /// <returns>Current localized original profession.</returns>
    private static string TradeName(int trade)
    {
        int[] ids =
        {
            Config.Excel.TEXT_HERO_PAGE_SHIELD,
            Config.Excel.TEXT_HERO_PAGE_CAPTAIN,
            Config.Excel.TEXT_HERO_PAGE_RANGER,
            Config.Excel.TEXT_HERO_PAGE_MAGE,
            Config.Excel.TEXT_HERO_PAGE_HEALER
        };

        return CommonText.Get(ids[trade]);
    }

    /// <summary>Resolves an original exported skill name without a second text source.</summary>
    /// <param name="value">Exported language identity.</param>
    /// <returns>Localized original name.</returns>
    private static string Localized(string value)
    {
        return int.TryParse(value, out int id) ? Config.Excel.propLanguageById(id) : value;
    }

    /// <summary>Sends the exact displayed receipt without awarding or recruiting again.</summary>
    /// <param name="button">Original full-page close button.</param>
    /// <returns>Whether the framework accepted the acknowledgement intention.</returns>
    private bool Acknowledge(Button button)
    {
        return Send(new ReqRecruitCloseHeroReward
        {
            taskId = receipt.taskId,
            itemId = receipt.itemId,
            callReceipt = receipt.callReceipt
        });
    }
}
