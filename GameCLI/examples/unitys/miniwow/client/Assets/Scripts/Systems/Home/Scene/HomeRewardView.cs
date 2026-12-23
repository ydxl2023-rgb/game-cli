using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original task-reward scatter and collection, independent of the reward transaction.</summary>
public sealed class HomeRewardView : MonoBehaviour
{
    /// <summary>Authored root owned by this page.</summary>
    [SerializeField]
    private RectTransform rewardRoot;

    /// <summary>Original 46 by 47 reward icon template.</summary>
    [SerializeField]
    private Image rewardIcon;

    /// <summary>Original received-quantity label template.</summary>
    [SerializeField]
    private Text rewardCaption;

    /// <summary>Configured item identities matching the imported sprites.</summary>
    [SerializeField]
    private int[] rewardItemIds;

    /// <summary>Original item sprites in the configured identity order.</summary>
    [SerializeField]
    private Sprite[] rewardSprites;

    /// <summary>Successful claims waiting for the Home scene to be visible.</summary>
    private readonly Queue<HomeReward[]> pendingRewards = new Queue<HomeReward[]>();

    /// <summary>Transient authored instances owned by the current animation.</summary>
    private readonly List<GameObject> rewardInstances = new List<GameObject>();

    /// <summary>Dynamic icons owned by the current reward batch, excluding serialized sprites.</summary>
    private UIAsset[] rewardAssets;

    /// <summary>Owned playback released with the page.</summary>
    private Coroutine rewardPlayback;

    /// <summary>Whether a facility page currently covers the scene.</summary>
    private bool rewardsCovered;

    /// <summary>Current Home world projection, released with the owning HUD.</summary>
    private HomeScene scene;

    /// <summary>Attaches the scene without taking ownership of its actors.</summary>
    /// <param name="context">Current Home world.</param>
    public void BindScene(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Queues only a committed task reward configuration.</summary>
    /// <param name="configuration">The successfully claimed task.</param>
    public void PlayTaskRewards(Config.Task configuration)
    {
        PlayRewards(configuration.Rewards.Where(reward => !Config.Excel.recruitResultConfig.Values
            .Any(result => result.AutoUseItemID > 0 && result.AutoUseItemID == reward.Id))
            .Select(reward => new HomeReward { itemId = reward.Id, amount = reward.Num }).ToArray());
    }

    /// <summary>Queues committed event or tax rewards on the existing scatter and collection playback.</summary>
    /// <param name="rewards">Actual inventory rewards already committed by their rule owner.</param>
    public void PlayRewards(HomeReward[] rewards)
    {
        if (rewards.Length == 0)
            return;

        pendingRewards.Enqueue(rewards.Select(reward => new HomeReward
        {
            itemId = reward.itemId,
            amount = reward.amount
        }).ToArray());
        if (rewardPlayback == null)
            rewardPlayback = StartCoroutine(PlayRewardQueue());
    }

    /// <summary>Defers world presentation while an interior owns the screen.</summary>
    /// <param name="covered">Whether a facility covers Home.</param>
    public void CoverTaskRewards(bool covered)
    {
        rewardsCovered = covered;
        rewardRoot.gameObject.SetActive(!covered);
    }

    /// <summary>Stops presentation without undoing committed rewards.</summary>
    public void Clear()
    {
        if (rewardPlayback != null)
            StopCoroutine(rewardPlayback);

        rewardPlayback = null;
        pendingRewards.Clear();
        ClearRewardInstances();
    }

    /// <summary>Releases transient animation when the Home HUD is disabled.</summary>
    private void OnDisable()
    {
        Clear();
        scene = null;
    }

    /// <summary>Plays each receipt once without mutating its inventory.</summary>
    /// <returns>The owned sequential presentation.</returns>
    private IEnumerator PlayRewardQueue()
    {
        while (pendingRewards.Count > 0)
        {
            while (rewardsCovered)
                yield return null;

            var rewards = pendingRewards.Dequeue();
            var assets = new UIAsset[rewards.Length];
            rewardAssets = assets;
            var sprites = new Sprite[rewards.Length];
            var names = new int[rewards.Length];
            int loading = 0;
            for (int index = 0; index < rewards.Length; index++)
            {
                int itemId = rewards[index].itemId;
                string path;
                if (Config.Excel.homeBuildingItemConfig.TryGetValue(itemId, out var item))
                {
                    names[index] = item.NameTextID;
                    path = item.IconPath;
                }
                else if (Config.Excel.taskRewardDisplayConfig.TryGetValue(itemId, out var display))
                {
                    names[index] = display.NameTextID;
                    path = display.IconPath;
                }
                else
                {
                    Debug.LogError("Missing Home reward display for item " + itemId);
                    continue;
                }

                int slot = System.Array.IndexOf(rewardItemIds, itemId);
                if (slot >= 0 && slot < rewardSprites.Length && rewardSprites[slot])
                {
                    sprites[index] = rewardSprites[slot];
                    continue;
                }

                // Late chapter rewards can exist in the item catalog without a prebound Home sprite.
                if (string.IsNullOrEmpty(path))
                {
                    Debug.LogError("Missing Home reward icon path for item " + itemId);
                    continue;
                }

                int targetIndex = index;
                loading++;

                UIResourceManager.GetSingleton().LoadAsync<Sprite>(path, loaded =>
                {
                    var resources = UIResourceManager.GetSingleton();
                    var asset = resources.GetLoadedAsset(path, loaded);
                    if (ReferenceEquals(assets, rewardAssets))
                    {
                        assets[targetIndex] = asset;
                        sprites[targetIndex] = loaded as Sprite;
                    }
                    else
                    {
                        resources.Release(asset);
                    }

                    loading--;
                });
            }

            while (loading > 0 || rewardsCovered)
                yield return null;

            var icons = new List<Image>();
            var ends = new List<Vector3>();
            var positions = new List<Vector3>();
            Vector3 origin = scene.GetOpeningPlayerPosition();
            var captions = new List<Text>();
            for (int row = 0; row < rewards.Length; row++)
            {
                var reward = rewards[row];
                for (int index = 0; sprites[row] && index < System.Math.Min(6, reward.amount); index++)
                {
                    var icon = Instantiate(rewardIcon, rewardRoot);
                    icon.sprite = sprites[row];
                    icon.gameObject.SetActive(true);
                    rewardInstances.Add(icon.gameObject);
                    icons.Add(icon);
                    Vector2 offset = Random.insideUnitCircle * Random.Range(2f, 3f);
                    ends.Add(origin + new Vector3(offset.x, 0f, offset.y));
                    positions.Add(origin + Vector3.up * 1.5f);
                }

                if (names[row] == 0)
                    continue;

                var caption = Instantiate(rewardCaption, rewardRoot);
                caption.text = CommonText.Get(names[row]) + "+" + reward.amount;
                rewardInstances.Add(caption.gameObject);
                captions.Add(caption);
            }

            float elapsed = 0f;
            float scale = Mathf.Min(((RectTransform)transform).rect.width / 1080f,
                ((RectTransform)transform).rect.height / 2340f);
            while (elapsed < 1.8f + Mathf.Max(0, captions.Count - 1) * 0.83f)
            {
                if (rewardsCovered)
                {
                    yield return null;
                    continue;
                }

                elapsed += Time.deltaTime;
                Vector3 target = scene.GetOpeningPlayerPosition() + Vector3.up;
                for (int index = 0; index < icons.Count; index++)
                {
                    var icon = icons[index];
                    if (!icon.gameObject.activeSelf)
                        continue;

                    if (elapsed < 0.8f)
                    {
                        float time = Mathf.Clamp01(elapsed / 0.75f);
                        Vector3 position = Vector3.Lerp(origin + Vector3.up * 1.5f, ends[index], time);
                        position.y = origin.y + 1.5f * (1f - RewardBounce(time));
                        positions[index] = position;
                        icon.rectTransform.localScale = Vector3.one * scale;
                    }
                    else
                    {
                        positions[index] = Vector3.Lerp(positions[index], target, Time.deltaTime * 20f);
                        icon.rectTransform.localScale = Vector3.Lerp(icon.rectTransform.localScale,
                            Vector3.one * (0.2f * scale), Time.deltaTime * 3f);
                        Vector3 current = scene.ProjectOpeningPoint(positions[index]);
                        Vector3 destination = scene.ProjectOpeningPoint(target);
                        if (Mathf.Abs(current.x - destination.x) < 20f * Screen.height / 1560f
                            && Mathf.Abs(current.y - destination.y) < 20f * Screen.height / 1560f)
                            icon.gameObject.SetActive(false);
                    }

                    Place(icon.rectTransform, positions[index]);
                }

                for (int index = 0; index < captions.Count; index++)
                {
                    float time = elapsed - 0.8f - index * 0.83f;
                    var caption = captions[index];
                    caption.gameObject.SetActive(time >= 0f && time < 1f);
                    caption.rectTransform.localScale = Vector3.one * scale;
                    Place(caption.rectTransform, scene.GetOpeningPlayerPosition() + Vector3.up * 3.5f);
                    caption.rectTransform.anchoredPosition += Vector2.up * (24f * scale * EaseFade((time - 0.5f) * 2f));
                    caption.color = new Color(1f, 245f / 255f, 228f / 255f,
                        1f - EaseFade((time - 0.7083333f) / 0.2916667f));
                }

                yield return null;
            }

            ClearRewardInstances();
        }

        rewardPlayback = null;
    }

    /// <summary>Evaluates the original FairyGUI BounceOut scatter easing.</summary>
    /// <param name="time">Normalized scatter time.</param>
    /// <returns>The normalized ground bounce.</returns>
    private static float RewardBounce(float time)
    {
        if (time < 1f / 2.75f)
            return 7.5625f * time * time;

        if (time < 2f / 2.75f)
        {
            time -= 1.5f / 2.75f;

            return 7.5625f * time * time + 0.75f;
        }

        if (time < 2.5f / 2.75f)
        {
            time -= 2.25f / 2.75f;

            return 7.5625f * time * time + 0.9375f;
        }

        time -= 2.625f / 2.75f;

        return 7.5625f * time * time + 0.984375f;
    }

    /// <summary>Releases only instantiated reward presentation objects.</summary>
    private void ClearRewardInstances()
    {
        foreach (var instance in rewardInstances)
            Destroy(instance);

        rewardInstances.Clear();
        if (rewardAssets != null)
        {
            foreach (var asset in rewardAssets)
                UIResourceManager.GetSingleton().Release(asset);

            rewardAssets = null;
        }
    }

    /// <summary>Positions an authored center-anchored element in the overlay coordinate system.</summary>
    /// <param name="target">Authored presentation element.</param>
    /// <param name="point">Original or authoritative world position.</param>
    private void Place(RectTransform target, Vector3 point)
    {
        Vector3 screenPoint = scene.ProjectOpeningPoint(point);
        var root = (RectTransform)transform;
        target.anchoredPosition = new Vector2((screenPoint.x / Screen.width - 0.5f) * root.rect.width,
            (screenPoint.y / Screen.height - 0.5f) * root.rect.height);
    }

    /// <summary>Evaluates the original quadratic-out alpha transition.</summary>
    /// <param name="value">Normalized transition time.</param>
    /// <returns>Clamped opacity.</returns>
    private static float EaseFade(float value)
    {
        float time = Mathf.Clamp01(value);

        return 1f - (1f - time) * (1f - time);
    }

}
