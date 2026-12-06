using System;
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

    /// <summary>Receipt currently projected by the page.</summary>
    private HeroRewardReceipt receipt;

    /// <summary>Projects committed identity, initial-star skills and actual duplicate conversion.</summary>
    /// <param name="result">Detached authoritative reward result.</param>
    public void Invalidate(HeroRewardReceipt result)
    {
        if (!vm)
            return;

        receipt = result;
        var definition = Config.Excel.recruitHeroConfig[result.heroId];
        var presentation = Config.Excel.recruitResultConfig[result.heroId];
        vm.NewHeroVisible = result.newHero;
        vm.FragmentsVisible = result.fragments > 0;
        vm.FragmentIcon = presentation.ChipIconPath;
        vm.HeroName = CommonText.Get(definition.NameTextID);
        vm.HeroProfession = CommonText.Get(presentation.RewardTradeTextID);
        vm.HeroProfessionIcon = presentation.TradeIconPath;
        vm.HeroQuality = presentation.RewardQualityIconPath;
        vm.SkillName0 = CommonText.Get(presentation.RewardSkillTextIDs[0]);
        vm.SkillName1 = CommonText.Get(presentation.RewardSkillTextIDs[1]);
        vm.SkillName2 = CommonText.Get(presentation.RewardSkillTextIDs[2]);
        vm.SkillIcon0 = presentation.RewardSkillIconPaths[0];
        vm.SkillIcon1 = presentation.RewardSkillIconPaths[1];
        vm.SkillIcon2 = presentation.RewardSkillIconPaths[2];
        vm.SkillLevel0 = SkillLevel(presentation, 0);
        vm.SkillLevel1 = SkillLevel(presentation, 1);
        vm.SkillLevel2 = SkillLevel(presentation, 2);
        vm.SkillShade1 = presentation.InitialStar < presentation.RewardSkillUnlockStars[1];
        vm.SkillShade2 = presentation.InitialStar < presentation.RewardSkillUnlockStars[2];
        vm.SkillLock1 = vm.SkillShade1;
        vm.SkillLock2 = vm.SkillShade2;
        vm.Fragments = result.fragments == 0 ? string.Empty
            : string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_CALL_FRAGMENTS), result.fragments);

        if (!result.newHero)
            return;

        hero.skeletonDataAsset = skeletons[Array.IndexOf(heroIds, result.heroId)];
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

        return true;
    }

    /// <summary>Uses the configured initial unlock star instead of recommended-skill availability.</summary>
    /// <param name="result">Configured hero presentation.</param>
    /// <param name="index">Original ordered skill slot.</param>
    /// <returns>The original unlocked or locked label.</returns>
    private static string SkillLevel(Config.RecruitResult result, int index)
    {
        int requiredStar = result.RewardSkillUnlockStars[index];

        return result.InitialStar >= requiredStar
            ? CommonText.Get(Config.Excel.TEXT_HERO_REWARD_SKILL_LEVEL)
            : string.Format(CommonText.Get(Config.Excel.TEXT_HERO_REWARD_SKILL_LOCKED), requiredStar);
    }

    /// <summary>Sends the exact displayed receipt without awarding or recruiting again.</summary>
    /// <param name="button">Original full-page close button.</param>
    /// <returns>Whether the framework accepted the acknowledgement intention.</returns>
    private bool Acknowledge(Button button)
    {
        return Send(new ReqRecruitCloseHeroReward { taskId = receipt.taskId, itemId = receipt.itemId });
    }
}
