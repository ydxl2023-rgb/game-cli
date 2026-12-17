using System.Collections;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Owns the committed forging, result and arrival transitions.</summary>
public sealed partial class UIBlacksmith
{
    /// <summary>Original per-shop model owners.</summary>
    [SerializeField]
    private SkeletonGraphic[] forgeModels;

    /// <summary>Source building corresponding to each model mount.</summary>
    [SerializeField]
    private int[] forgeBuildings;

    /// <summary>Modal progress layer.</summary>
    [SerializeField]
    private GameObject forging;

    /// <summary>Original progress fill.</summary>
    [SerializeField]
    private Image forgingProgress;

    /// <summary>Reward panel and click blocker, independent from the flying items.</summary>
    [SerializeField]
    private GameObject forgeFinish;

    /// <summary>Source background opacity track.</summary>
    [SerializeField]
    private CanvasGroup finishPanel;

    /// <summary>Source title plate opacity and horizontal scale track.</summary>
    [SerializeField]
    private CanvasGroup finishBanner;

    /// <summary>Source title text track.</summary>
    [SerializeField]
    private CanvasGroup finishCaption;

    /// <summary>Up to the configured ten committed items in the original four-column layout.</summary>
    [SerializeField]
    private RectTransform[] resultItems;

    /// <summary>Recovered one-shot at the original storage destination.</summary>
    [SerializeField]
    private BuildingUpgradeEffect stockArrival;

    /// <summary>Only the displayed instances, never a second inventory.</summary>
    private BlacksmithEquipment[] finishedItems;

    /// <summary>Begins the progress transition after the complete batch was saved.</summary>
    /// <param name="items">Committed instances in manufacture order.</param>
    /// <param name="buildingId">Actual producing shop.</param>
    public void PlayProduction(BlacksmithEquipment[] items, int buildingId)
    {
        ReleaseProduction();
        finishedItems = items;
        production = StartCoroutine(AnimateProduction(buildingId));
    }

    /// <summary>Attaches one reusable model to each fixed original result slot.</summary>
    private void BindProduction()
    {
        vm.ResultClose = button => FinishProduction();
        var entries = new VList<VMForgeResult>();
        for (int index = 0; index < resultItems.Length; index++)
        {
            int position = index;
            entries.Add(new VMForgeResult { ResultClick = button => ViewResult(position) });
        }

        vm.ProductionItems = entries;
        ReleaseProduction();
    }

    /// <summary>Opens the specific manufactured instance without regenerating any attribute.</summary>
    /// <param name="position">Visible result index.</param>
    /// <returns>Whether the detail could open.</returns>
    private bool ViewResult(int position)
    {
        if (finishedItems == null || position >= finishedItems.Length || !forgeFinish.activeSelf)
            return false;

        ShowDetail(finishedItems[position]);

        return true;
    }

    /// <summary>Advances the source progress bar while the actual shop NPC idles.</summary>
    /// <param name="buildingId">Producing building.</param>
    /// <returns>One page-owned animation.</returns>
    private IEnumerator AnimateProduction(int buildingId)
    {
        var npc = forgeModels[System.Array.IndexOf(forgeBuildings, buildingId)];
        forgingProgress.fillAmount = 0;
        forging.SetActive(true);
        npc.gameObject.SetActive(true);
        npc.Initialize(false);
        npc.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
        float seconds = Config.Excel.blacksmithSettingConfig[60002].ForgeSeconds;
        // The commit frame can include a blocking save and the first skeletal upload.
        // Start the visible interval after that frame has reached the display.
        yield return new WaitForEndOfFrame();

        double start = Time.realtimeSinceStartupAsDouble;
        for (float time = 0; time < seconds; time = (float)(Time.realtimeSinceStartupAsDouble - start))
        {
            forgingProgress.fillAmount = time / seconds;

            yield return null;
        }

        forgingProgress.fillAmount = 1;

        yield return new WaitForEndOfFrame();

        npc.gameObject.SetActive(false);
        forging.SetActive(false);
        forgeFinish.SetActive(true);
        ShowFeedback(Config.Excel.TEXT_BLACKSMITH_SUCCESS);
        for (int index = 0; index < finishedItems.Length; index++)
        {
            var item = finishedItems[index];
            var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];
            var model = vm.ProductionItems[index];
            model.ResultIcon = recipe.IconPath;
            model.ResultQuality = recipe.QualityFramePath;
            model.ResultTier = string.Format(CommonText.Get(Config.Excel.TEXT_HERO_PAGE_LEVEL), recipe.Tier * 10);
            model.FirstStar = recipe.Stars > 0;
            model.SecondStar = recipe.Stars > 1;
            model.ThirdStar = recipe.Stars > 2;
            var cell = resultItems[index];
            cell.anchoredPosition = StartPoint(index);
            cell.localScale = Vector3.zero;
            cell.gameObject.SetActive(finishedItems.Length > 1);
        }

        if (finishedItems.Length == 1)
            ShowDetail(finishedItems[0]);

        float end = Mathf.Max(13f / 24f, .25f + .07f * (finishedItems.Length - 1));
        for (float time = 0; time < end; time += Time.unscaledDeltaTime)
        {
            RewardEntrance(time);

            yield return null;
        }

        RewardEntrance(end);
        production = null;
    }

    /// <summary>Maps the original centered four-column list and the single equipPos into design pixels.</summary>
    /// <param name="index">Result index.</param>
    /// <returns>Anchor relative to the center of the page.</returns>
    private Vector2 StartPoint(int index)
    {
        if (finishedItems.Length == 1)
            return new Vector2(234 - 360, 780 - 682) * 1.5f;

        int rows = (finishedItems.Length + 3) / 4;
        int columns = Mathf.Min(4, finishedItems.Length);
        float x = (index % 4 - (columns - 1) * .5f) * 143 - 1;
        float y = ((rows - 1) * .5f - index / 4) * 155 + 17;

        return new Vector2(x, y) * 1.5f;
    }

    /// <summary>Samples RewardPanel.in and the per-item delayed ScaleEquipment.in tracks.</summary>
    /// <param name="time">Elapsed seconds from progress completion.</param>
    private void RewardEntrance(float time)
    {
        float banner = Mathf.Clamp01(time * 24f / 7f);
        float panel = Mathf.Clamp01((time - 2f / 24f) * 4f);
        float title = Mathf.Clamp01((time - 5f / 24f) * 3f);
        finishBanner.alpha = banner * (2 - banner);
        finishBanner.transform.localScale = new Vector3(.1f + .9f * EntranceScale(banner), 1, 1);
        finishPanel.alpha = panel * (2 - panel);
        finishCaption.alpha = Mathf.Clamp01((time - 5f / 24f) * 24f / 5f);
        finishCaption.transform.localScale = Vector3.one * EntranceScale(title);
        for (int index = 0; index < finishedItems.Length; index++)
        {
            float elapsed = time - .07f * index;
            float up = Mathf.Clamp01(elapsed * 8f);
            float down = Mathf.Clamp01((elapsed - .125f) * 8f);
            resultItems[index].localScale = Vector3.one * (up * (2 - up) - .2f * down * (2 - down));
        }
    }

    /// <summary>Samples the original back-out curve.</summary>
    /// <param name="progress">Normalized transition time.</param>
    /// <returns>Scale with the original overshoot.</returns>
    private static float EntranceScale(float progress)
    {
        float offset = progress - 1f;

        return 1f + offset * offset * (2.70158f * offset + 1.70158f);
    }

    /// <summary>Only dismissing a single-item detail dismisses its underlying result.</summary>
    private void FinishSingleProduction()
    {
        if (finishedItems?.Length == 1 && forgeFinish.activeSelf)
            FinishProduction();
    }

    /// <summary>Dismisses the result while preserving the committed inventory.</summary>
    /// <returns>Whether the result started flying into storage.</returns>
    private bool FinishProduction()
    {
        if (!forgeFinish.activeSelf || finishedItems == null)
            return false;

        if (production != null)
            StopCoroutine(production);

        forgeFinish.SetActive(false);
        production = StartCoroutine(FlyToStorage());

        return true;
    }

    /// <summary>Moves and shrinks the real result artwork together, then starts the native arrival effect.</summary>
    /// <returns>Original 0.6-second transition.</returns>
    private IEnumerator FlyToStorage()
    {
        for (int index = 0; index < finishedItems.Length; index++)
            resultItems[index].gameObject.SetActive(true);

        Vector2 local = ((RectTransform)resultItems[0].parent).InverseTransformPoint(stockArrival.transform.position);
        for (float time = 0; time < .6f; time += Time.unscaledDeltaTime)
        {
            float progress = Mathf.Pow(time / .6f, 4f);
            for (int index = 0; index < finishedItems.Length; index++)
            {
                var cell = resultItems[index];
                cell.anchoredPosition = Vector2.Lerp(StartPoint(index), local, progress);
                cell.localScale = Vector3.one * (.8f * (1f - progress));
            }

            yield return null;
        }

        foreach (var cell in resultItems)
            cell.gameObject.SetActive(false);

        stockArrival.Play();
        finishedItems = null;
        production = null;
    }

    /// <summary>Releases all transient artwork and callbacks without touching the transaction.</summary>
    private void ReleaseProduction()
    {
        if (production != null)
            StopCoroutine(production);

        production = null;
        finishedItems = null;
        foreach (var model in forgeModels)
            model.gameObject.SetActive(false);

        foreach (var cell in resultItems)
            cell.gameObject.SetActive(false);

        stockArrival.gameObject.SetActive(false);
        forging.SetActive(false);
        forgeFinish.SetActive(false);
    }
}
