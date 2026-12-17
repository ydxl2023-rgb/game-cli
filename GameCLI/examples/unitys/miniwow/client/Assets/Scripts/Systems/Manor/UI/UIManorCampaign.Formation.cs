using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Local deployment draft independent of the main town formation.</summary>
public sealed partial class UIManorCampaign
{
    /// <summary>Source hero idle animation.</summary>
    private const string pose = "battle_idle";

    /// <summary>Configured hero skeleton catalog.</summary>
    [SerializeField]
    private UIFight fightTemplate;

    /// <summary>Profession buttons in authored order.</summary>
    [SerializeField]
    private Button[] filters;

    /// <summary>Active profession marks.</summary>
    [SerializeField]
    private GameObject[] marks;

    /// <summary>Occupied hero slot hit areas.</summary>
    [SerializeField]
    private Button[] removals;

    /// <summary>Ordered animated models.</summary>
    [SerializeField]
    private SkeletonGraphic[] fighters;

    /// <summary>Shared hero frame art.</summary>
    [SerializeField]
    private string[] cards;

    /// <summary>Shared nameplate art.</summary>
    [SerializeField]
    private string[] ribbons;

    /// <summary>Shared profession art.</summary>
    [SerializeField]
    private string[] trades;

    /// <summary>Shared star art.</summary>
    [SerializeField]
    private string[] stars;

    /// <summary>Actual list viewport.</summary>
    [SerializeField]
    private ScrollRect roster;

    /// <summary>Current formation power.</summary>
    [SerializeField]
    private Text power;

    /// <summary>Uncommitted hero identities.</summary>
    private readonly List<int> draft = new List<int>();

    /// <summary>Enter using the saved team without overwriting town deployment.</summary>
    private void BeginDraft()
    {
        draft.Clear();
        draft.AddRange(state.heroes);
        Filter(0);
        RefreshDraft();
    }

    /// <summary>Render the requested profession sorted by power.</summary>
    /// <param name="index">All or one-based profession.</param>
    private void Filter(int index)
    {
        vm.Heroes.Clear();
        roster.StopMovement();
        roster.content.anchoredPosition = Vector2.zero;
        for (int i = 0; i < marks.Length; i++)
            marks[i].SetActive(i == index);

        foreach (var hero in state.roster.OrderByDescending(h => h.power))
        {
            int id = hero.id;
            int trade = Excel.fightModelConfig[id].TradeType;
            if (index != 0 && trade + 1 != index)
                continue;

            var growth = Excel.heroGrowthConfig[id];
            int group = (hero.star - 1) / 3 + 1;
            int last = (hero.star - 1) % 3;
            vm.Heroes.Add(new VMArenaHero
            {
                heroId = id,
                target = string.Empty,
                ChooseClick = button => Toggle(id),
                CardName = CommonText.Get(Excel.recruitHeroConfig[id].NameTextID),
                CardPower = hero.power.ToString(),
                CardLevel = hero.level.ToString(),
                CardFrame = cards[growth.Quality],
                Ribbon = ribbons[growth.Quality],
                Profession = trades[trade],
                Portrait = growth.Portrait,
                Star0 = stars[group],
                Star1 = stars[last >= 1 ? group : 0],
                Star2 = stars[last >= 2 ? group : 0],
                Selected = draft.Contains(id)
            });
        }
    }

    /// <summary>Toggle an owned hero and preserve the original column order.</summary>
    /// <param name="id">Selected hero.</param>
    /// <returns>Whether the draft changed.</returns>
    private bool Toggle(int id)
    {
        if (!draft.Remove(id))
        {
            if (draft.Count >= fighters.Length)
            {
                ShowTip(CommonText.Get(Excel.TEXT_CAMPAIGN_LIMIT));

                return false;
            }

            draft.Add(id);
        }

        draft.Sort((a, b) => Excel.fightModelConfig[a].Column.CompareTo(Excel.fightModelConfig[b].Column));
        RefreshDraft();

        return true;
    }

    /// <summary>Apply the original formation poses and selection overlays.</summary>
    private void RefreshDraft()
    {
        power.text = state.roster.Where(h => draft.Contains(h.id)).Sum(h => h.power).ToString();
        for (int i = 0; i < vm.Heroes.Count; i++)
            vm.Heroes[i].Selected = draft.Contains(vm.Heroes[i].heroId);

        for (int i = 0; i < fighters.Length; i++)
        {
            var actor = fighters[i];
            removals[i].gameObject.SetActive(i < draft.Count);
            if (i >= draft.Count)
            {
                actor.Clear();
                actor.skeletonDataAsset = null;
                continue;
            }

            var model = fightTemplate.FindModel(draft[i]);
            if (actor.skeletonDataAsset == model && actor.IsValid)
                continue;

            actor.skeletonDataAsset = model;
            actor.Initialize(true);
            actor.AnimationState.SetAnimation(0, pose, true);
            actor.Skeleton.SetToSetupPose();
            actor.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
            float[] vertices = null;
            actor.Skeleton.GetBounds(out _, out _, out _, out float height, ref vertices);
            actor.transform.localScale = Vector3.one * (210f / Mathf.Max(1, height * 100f));
        }
    }
}
