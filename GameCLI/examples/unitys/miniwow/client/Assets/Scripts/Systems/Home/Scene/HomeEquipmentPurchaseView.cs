using Oathx.Widget;
using System.Collections.Generic;
using System.Globalization;
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original equipment purchase bubbles and coin motion without owning a transaction.</summary>
[DefaultExecutionOrder(120)]
public sealed class HomeEquipmentPurchaseView : MonoBehaviour
{
    /// <summary>Tax icons currently waiting to launch or in flight.</summary>
    private readonly Dictionary<RectTransform, UIAsset> deliveries = new Dictionary<RectTransform, UIAsset>();

    /// <summary>Scene camera already used by the existing Home presentation.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Original Type controller pages indexed by the configured equipment slot.</summary>
    [SerializeField]
    private RectTransform[] bubbleTemplates;

    /// <summary>Inactive native BuyAnimIcon template using the original big_gold image.</summary>
    [SerializeField]
    private RectTransform coinTemplate;

    /// <summary>Inactive native gold-only MoneyFloatCom template with its sole amount Text.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption moneyTemplate;

    /// <summary>Native clip made from the complete original MoneyFloatCom.in transition.</summary>
    [SerializeField]
    private AnimationClip moneyAnimation;

    /// <summary>Original number of staggered BuyAnimIcon instances.</summary>
    [SerializeField]
    private int coinCount;

    /// <summary>Original interval between coin starts.</summary>
    [SerializeField]
    private float coinInterval;

    /// <summary>Original duration of each linear-parameter Bezier flight.</summary>
    [SerializeField]
    private float coinDuration;

    /// <summary>Original time from arrival to hiding the purchase bubble.</summary>
    [SerializeField]
    private float bubbleSeconds;

    /// <summary>Original half-second trade delay plus PopupMoneyCom's tenth-second delay.</summary>
    [SerializeField]
    private float moneyDelay;

    /// <summary>Original power-feedback artwork containing the honest local attribute projection.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption attributesTemplate;

    /// <summary>Original successful equipment bubble and its source CommonEquipment controls.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseResult resultTemplate;

    /// <summary>Actual hero identities for following existing visual transforms after the purchase wait.</summary>
    [SerializeField]
    private int[] resultHeroIds;

    /// <summary>Already bound Home actor shapes; no second actor or entity lookup is created.</summary>
    [SerializeField]
    private Transform[] resultHeroPoints;

    /// <summary>Original power-feedback duration before the equipment bubble.</summary>
    [SerializeField]
    private float attributesSeconds;

    /// <summary>Original subsequent equipment-bubble display duration.</summary>
    [SerializeField]
    private float resultSeconds;

    /// <summary>Source-table-selected native equipment inputs for currently supported product recipes.</summary>
    [SerializeField]
    private EquipmentVisual[] equipment;

    /// <summary>Separate visual ownership for each current hero supplied by the owning runtime.</summary>
    private readonly Dictionary<int, PurchaseVisual> visuals = new Dictionary<int, PurchaseVisual>();

    /// <summary>Success feedback continues independently after the purchasing route is removed.</summary>
    private readonly Dictionary<int, ResultVisual> results = new Dictionary<int, ResultVisual>();

    /// <summary>Completed sale feedback removed after the current projection pass.</summary>
    private readonly List<int> finished = new List<int>();

    /// <summary>Original static equipment presentation copied from the reviewed source configuration.</summary>
    [Serializable]
    private sealed class EquipmentVisual
    {
        /// <summary>Supported product recipe identity.</summary>
        public int recipeId;

        /// <summary>Original recipe equipment icon already installed by the product.</summary>
        public Sprite icon;

        /// <summary>Original configured quality-controller frame for this actual recipe.</summary>
        public Sprite qualityFrame;

        /// <summary>Original configuration tier, displayed as tier multiplied by ten.</summary>
        public int tier;

        /// <summary>Original visible star count for this equipment.</summary>
        public int stars;
    }

    /// <summary>Persistent direction and local translation for one real transaction only.</summary>
    private struct FeedbackOffset
    {
        /// <summary>Selected once at the first encounter with the shop.</summary>
        public Vector2 side;

        /// <summary>Shift still present on the child controls before animation sampling.</summary>
        public Vector3 applied;

        /// <summary>Previous visible offset retained across animation resets.</summary>
        public Vector3 displayed;
    }

    /// <summary>Presentation-only elapsed time and native handles for one successful sale.</summary>
    private sealed class ResultVisual
    {
        /// <summary>Existing hero shape supplying its current feet position.</summary>
        public Transform hero;

        /// <summary>Original feedback artwork with explicitly labeled local attributes.</summary>
        public HomeEquipmentPurchaseCaption attributes;

        /// <summary>Original equipment bubble displayed after the attribute stage.</summary>
        public HomeEquipmentPurchaseResult equipment;

        /// <summary>Previous presentation-only child translation in the original mount's units.</summary>
        public FeedbackOffset clearance;

        /// <summary>Elapsed successful-result display time, unrelated to transaction submission.</summary>
        public float elapsed;
    }

    /// <summary>Native scene instances for one hero, containing no business state.</summary>
    private sealed class PurchaseVisual
    {
        /// <summary>Container released when this hero's presentation ends.</summary>
        public RectTransform root;

        /// <summary>Original weapon-intent bubble.</summary>
        public RectTransform bubble;

        /// <summary>Original ten independent coin images.</summary>
        public RectTransform[] coins;

        /// <summary>Animated original building-income float.</summary>
        public HomeEquipmentPurchaseCaption money;

        /// <summary>Previous presentation-only child translation in the original mount's units.</summary>
        public FeedbackOffset clearance;

        /// <summary>Whether the world endpoints were captured at actual arrival.</summary>
        public bool arrived;

        /// <summary>Frozen hero tips position plus the original one-unit offset.</summary>
        public Vector3 start;

        /// <summary>Frozen building tips position minus the original one-unit offset.</summary>
        public Vector3 end;
    }

    /// <summary>Samples the original visuals from the runtime's actual arrival clock.</summary>
    /// <param name="heroId">Owned hero whose current purchase owns these visuals.</param>
    /// <param name="actorPosition">Authoritative feet position of the existing Home actor.</param>
    /// <param name="walking">Whether the actor is still traveling to the original counter.</param>
    /// <param name="arrivedSeconds">Seconds since actual counter arrival, starting at zero.</param>
    /// <param name="price">Actual frozen equipment price, without changing any wallet.</param>
    /// <param name="slot">Reserved equipment type.</param>
    /// <param name="title">Actual building tips mount in world coordinates.</param>
    public void Present(int heroId, Vector3 actorPosition, bool walking, float arrivedSeconds, long price,
        int slot, Vector3 title)
    {
        if (!visuals.TryGetValue(heroId, out var visual))
        {
            visual = CreateVisual(heroId, slot);
            visuals.Add(heroId, visual);
        }

        visual.bubble.gameObject.SetActive(walking || arrivedSeconds < bubbleSeconds);
        Place(visual.bubble, actorPosition + Vector3.up * 2.1f);
        if (walking)
            return;

        if (!visual.arrived)
        {
            visual.arrived = true;
            visual.start = actorPosition + Vector3.up;
            visual.end = title - Vector3.up;
        }

        Vector3 middle = (visual.start + visual.end) * .5f + Vector3.up * 2f;
        for (int index = 0; index < visual.coins.Length; index++)
        {
            float progress = (arrivedSeconds - (index + 1) * coinInterval) / coinDuration;
            var coin = visual.coins[index];
            bool visible = progress >= 0 && progress < 1;
            coin.gameObject.SetActive(visible);
            if (!visible)
                continue;

            float inverse = 1 - progress;
            Vector3 point = inverse * inverse * visual.start + 2 * inverse * progress * middle
                + progress * progress * visual.end;
            Place(coin, point);
        }

        float moneySeconds = arrivedSeconds - moneyDelay;
        bool moneyVisible = moneySeconds >= 0 && moneySeconds < moneyAnimation.length;
        visual.money.gameObject.SetActive(moneyVisible);
        if (moneyVisible)
        {
            visual.money.SetCaption(price.ToString(price > 0 ? "+0" : "0", CultureInfo.InvariantCulture));
            var caption = (RectTransform)visual.money.transform;
            Place(caption, title + Vector3.up * .5f);
            TranslateArt(caption, -visual.clearance.applied);
            visual.clearance.applied = Vector3.zero;
            moneyAnimation.SampleAnimation(visual.money.gameObject, moneySeconds);
        }
    }

    /// <summary>Releases only the specified hero's current native purchase effects.</summary>
    /// <param name="heroId">Exact hero whose current visual ownership ends.</param>
    public void Remove(int heroId)
    {
        if (!visuals.TryGetValue(heroId, out var visual))
            return;

        visual.root.gameObject.SetActive(false);
        Destroy(visual.root.gameObject);
        visuals.Remove(heroId);
    }

    /// <summary>Starts the original two-second feedback and four-second equipment bubble after a real sale.</summary>
    /// <param name="heroId">Hero whose actual transaction just committed.</param>
    /// <param name="recipeId">Original equipment definition that was actually equipped.</param>
    /// <param name="before">Actual original-unit attributes before the committed transaction.</param>
    /// <param name="after">Actual original-unit attributes after the committed transaction.</param>
    public void Complete(int heroId, int recipeId, BlacksmithAttributes before, BlacksmithAttributes after)
    {
        RemoveResult(heroId);
        var source = Array.Find(equipment, item => item.recipeId == recipeId);
        int heroIndex = Array.IndexOf(resultHeroIds, heroId);
        if (source == null || !source.icon || heroIndex < 0 || !resultHeroPoints[heroIndex])
        {
            Debug.LogWarning("Equipment purchase result has no authored equipment or hero binding: "
                + heroId + "/" + recipeId);

            return;
        }

        var attributes = Instantiate(attributesTemplate, transform, false);
        attributes.SetCaption(string.Format(CommonText.Get(Config.Excel.TEXT_EQUIPMENT_ATTRIBUTES),
            before.baseAttack + before.equipmentAttack, after.baseAttack + after.equipmentAttack,
            before.baseHealth + before.equipmentHealth, after.baseHealth + after.equipmentHealth,
            before.baseArmor + before.equipmentArmor, after.baseArmor + after.equipmentArmor));
        var result = Instantiate(resultTemplate, transform, false);
        result.Show(source.icon, source.qualityFrame, source.tier, source.stars,
            CommonText.Get(Config.Excel.TEXT_EQUIPMENT_PURCHASE_PRAISE));
        result.gameObject.SetActive(false);
        attributes.gameObject.SetActive(true);

        var visual = new ResultVisual
        {
            hero = resultHeroPoints[heroIndex],
            attributes = attributes,
            equipment = result
        };

        results.Add(heroId, visual);
        Place((RectTransform)attributes.transform, visual.hero.position + Vector3.up * 2.4f);
    }

    /// <summary>Releases all effects when the existing Home owner is detached.</summary>
    public void Clear()
    {
        foreach (var visual in visuals.Values)
        {
            visual.root.gameObject.SetActive(false);
            Destroy(visual.root.gameObject);
        }

        visuals.Clear();
        foreach (var delivery in deliveries.Values)
            UIResourceManager.GetSingleton().Release(delivery);

        deliveries.Clear();
        foreach (int heroId in new List<int>(results.Keys))
            RemoveResult(heroId);
    }

    /// <summary>Reuses the original BuyAnimIcon geometry and canvas for a tax bag item.</summary>
    /// <param name="path">Original item sprite address from the village item table.</param>
    /// <returns>Inactive scene instance owned by the calling delivery.</returns>
    public RectTransform CreateDeliveryIcon(string path)
    {
        var icon = Instantiate(coinTemplate, transform, false);
        var image = icon.GetComponentInChildren<Image>(true);
        image.enabled = false;

        deliveries.Add(icon, null);
        var resources = UIResourceManager.GetSingleton();

        resources.LoadAsync<Sprite>(path, loaded =>
        {
            var asset = resources.GetLoadedAsset(path, loaded);
            if (image && loaded is Sprite sprite && deliveries.ContainsKey(icon))
            {
                deliveries[icon] = asset;

                image.sprite = sprite;
                image.enabled = true;
            }
            else
            {
                resources.Release(asset);
            }
        });

        return icon;
    }

    /// <summary>Retire a tax icon even when the flight was cancelled before launch.</summary>
    /// <param name="icon">Instance created for this individual flight.</param>
    public void ReleaseDeliveryIcon(RectTransform icon)
    {
        if (deliveries.TryGetValue(icon, out var asset))
        {
            deliveries.Remove(icon);
            UIResourceManager.GetSingleton().Release(asset);
        }
    }

    /// <summary>Projects the original world mount through the existing Home camera and canvas.</summary>
    /// <param name="target">Center-anchored native visual instance.</param>
    /// <param name="world">Original or authoritative world point.</param>
    public void Place(RectTransform target, Vector3 world)
    {
        var root = (RectTransform)transform;
        Vector3 screen = sceneCamera.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
        target.anchoredPosition = local;
    }

    /// <summary>Creates native instances exclusively from the author's fixed serialized templates.</summary>
    /// <param name="heroId">Diagnostic identity of the existing hero.</param>
    /// <returns>Independent visual handles with no transaction or actor lookup.</returns>
    /// <param name="slot">Reserved equipment type.</param>
    private PurchaseVisual CreateVisual(int heroId, int slot)
    {
        var root = new GameObject("EquipmentPurchaseHero" + heroId, typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var visual = new PurchaseVisual
        {
            root = rect,
            bubble = Instantiate(bubbleTemplates[slot], rect, false),
            money = Instantiate(moneyTemplate, rect, false),
            coins = new RectTransform[coinCount]
        };

        for (int index = 0; index < coinCount; index++)
            visual.coins[index] = Instantiate(coinTemplate, rect, false);

        return visual;
    }

    /// <summary>Follows the existing hero during the complete original successful-feedback lifetime.</summary>
    private void LateUpdate()
    {
        foreach (var visual in visuals.Values)
            if (visual.money.gameObject.activeSelf)
                ClearEntrance((RectTransform)visual.money.transform, true, ref visual.clearance);

        finished.Clear();
        foreach (var entry in results)
        {
            var visual = entry.Value;
            visual.elapsed += Time.deltaTime;
            if (visual.elapsed >= attributesSeconds + resultSeconds)
            {
                finished.Add(entry.Key);
                continue;
            }

            bool attributesVisible = visual.elapsed < attributesSeconds;
            visual.attributes.gameObject.SetActive(attributesVisible);
            visual.equipment.gameObject.SetActive(!attributesVisible);
            Vector3 point = visual.hero.position + Vector3.up * 2.4f;
            var active = attributesVisible ? visual.attributes.transform : visual.equipment.transform;
            Place((RectTransform)active, point);
            if (!attributesVisible)
                ClearEntrance((RectTransform)active, false, ref visual.clearance);
        }
        foreach (int heroId in finished)
            RemoveResult(heroId);
    }

    /// <summary>Releases only successful feedback, independently from route-owned purchase visuals.</summary>
    /// <param name="heroId">Exact successful-feedback owner.</param>
    private void RemoveResult(int heroId)
    {
        if (!results.TryGetValue(heroId, out var result))
            return;

        result.attributes.gameObject.SetActive(false);
        result.equipment.gameObject.SetActive(false);
        Destroy(result.attributes.gameObject);
        Destroy(result.equipment.gameObject);
        results.Remove(heroId);
    }

    /// <summary>Clears scene-owned instances without changing persisted purchase intentions.</summary>
    private void OnDisable()
    {
        Clear();
    }

    /// <summary>Separates local sale feedback from the active shop and activity buttons after projection.</summary>
    /// <param name="root">Unchanged original title or hero mount.</param>
    /// <param name="money">Keep the upward amount animation to one side of the shop.</param>
    /// <param name="previous">Retained local child displacement for this instance.</param>
    private static void ClearEntrance(RectTransform root, bool money, ref FeedbackOffset previous)
    {
        Vector2 min = root.TransformPoint(root.rect.min);
        Vector2 max = root.TransformPoint(root.rect.max);
        Vector2 old = root.TransformVector(previous.applied);
        for (int index = 0; index < root.childCount; index++)
        {
            var child = (RectTransform)root.GetChild(index);
            if (!child.gameObject.activeSelf)
                continue;

            Vector2 a = (Vector2)child.TransformPoint(child.rect.min) - old;
            Vector2 b = (Vector2)child.TransformPoint(child.rect.max) - old;
            min = Vector2.Min(min, Vector2.Min(a, b));
            max = Vector2.Max(max, Vector2.Max(a, b));
        }

        Rect art = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        Vector2 origin = art.position;
        var ui = UISystem.GetSingleton();
        ui.TryGetWidget<UIHome>(out var hud);
        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entries))
        {
            Rect shop = entries.ShopOverlap(art);
            if (shop.width > 0)
            {
                if (previous.side == Vector2.zero)
                {
                    Rect above = art;
                    above.y = shop.yMax;
                    Rect left = art;
                    left.x = shop.xMin - art.width;
                    if (!money && (!hud || hud.ActivityClearance(above) == 0))
                        previous.side = Vector2.up;
                    else if (left.xMin >= 0 && (!hud || hud.ActivityClearance(left) == 0)
                        || shop.xMax + art.width > Screen.width)
                        previous.side = Vector2.left;
                    else
                        previous.side = Vector2.right;
                }

                if (previous.side == Vector2.up)
                    art.y = shop.yMax;
                else
                    art.x = previous.side == Vector2.left ? shop.xMin - art.width : shop.xMax;
            }
        }
        if (hud)
            art.y -= hud.ActivityClearance(art);

        Vector3 offset = root.InverseTransformVector(art.position - origin);
        if (offset == Vector3.zero && previous.displayed != Vector3.zero)
        {
            float speed = Mathf.Max(root.rect.width, root.rect.height) / .2f;
            offset = Vector3.MoveTowards(previous.displayed, Vector3.zero, speed * Time.unscaledDeltaTime);
        }
        TranslateArt(root, offset - previous.applied);
        previous.applied = offset;
        previous.displayed = offset;
    }

    /// <summary>Moves all direct artwork as one group, preserving the root, child order and original animation.</summary>
    /// <param name="root">Original transaction mount.</param>
    /// <param name="delta">Difference from the last applied local shift.</param>
    private static void TranslateArt(RectTransform root, Vector3 delta)
    {
        if (delta == Vector3.zero)
            return;

        for (int index = 0; index < root.childCount; index++)
            root.GetChild(index).localPosition += delta;
    }
}
