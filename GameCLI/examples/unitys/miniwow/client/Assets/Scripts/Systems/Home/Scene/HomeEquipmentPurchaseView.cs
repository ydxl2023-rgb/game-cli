using System.Collections.Generic;
using System.Globalization;
using System;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original equipment purchase bubbles and coin motion without owning a transaction.</summary>
public sealed class HomeEquipmentPurchaseView : MonoBehaviour
{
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

    /// <summary>Projected sale artwork followed by unobstructed waiting captions in this frame.</summary>
    private readonly List<Rect> occupiedRects = new List<Rect>();

    /// <summary>Reusable geometry buffer for the current bubble's images and labels.</summary>
    private readonly List<Graphic> graphics = new List<Graphic>();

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

    /// <summary>Presentation-only elapsed time and native handles for one successful sale.</summary>
    private sealed class ResultVisual
    {
        /// <summary>Existing hero shape supplying its current feet position.</summary>
        public Transform hero;

        /// <summary>Original feedback artwork with explicitly labeled local attributes.</summary>
        public HomeEquipmentPurchaseCaption attributes;

        /// <summary>Original equipment bubble displayed after the attribute stage.</summary>
        public HomeEquipmentPurchaseResult equipment;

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
            // Keep the original animated children clear of the entrance directly over the counter.
            const float clearance = 150f;
            bool leftFits = caption.position.x - 1.5f * clearance * caption.lossyScale.x >= Screen.safeArea.xMin;
            caption.anchoredPosition += Vector2.right * (leftFits ? -clearance : clearance);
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

    /// <summary>Preserves the source anchor unless a foreground control covers the world entry.</summary>
    /// <param name="mount">Projected world mount, reset from the scene every frame.</param>
    /// <param name="button">Original interactive rectangle moving with its artwork.</param>
    /// <returns>Whether the operation belongs to the visible viewport.</returns>
    public bool PlaceEntry(RectTransform mount, RectTransform button)
    {
        Rect area = Screen.safeArea;
        Rect source = OverlayRect(button);
        // Leave a proportional margin for the artwork extending beyond the button face.
        float inset = Mathf.Min(source.width, source.height) * .08f;
        var safe = Rect.MinMaxRect(area.xMin + inset, area.yMin + inset, area.xMax - inset, area.yMax - inset);
        if (!area.Overlaps(source))
            return false;

        if (safe.width >= source.width && safe.height >= source.height)
            area = safe;

        var target = source;
        target.x = Mathf.Clamp(source.x, area.xMin, area.xMax - source.width);
        target.y = Mathf.Clamp(source.y, area.yMin, area.yMax - source.height);
        if (!Fits(target, area))
        {
            float distance = float.PositiveInfinity;
            var origin = target.position;
            var candidate = target;
            foreach (var obstacle in occupiedRects)
            {
                candidate.position = new Vector2(obstacle.xMin - source.width, origin.y);
                Consider(candidate);
                candidate.x = obstacle.xMax;
                Consider(candidate);
                candidate.position = new Vector2(origin.x, obstacle.yMin - source.height);
                Consider(candidate);
                candidate.y = obstacle.yMax;
                Consider(candidate);
            }

            // At a corner the header and the side rail can block both single-axis moves.
            if (float.IsPositiveInfinity(distance))
                foreach (var side in occupiedRects)
                    foreach (var row in occupiedRects)
                    {
                        candidate.position = new Vector2(side.xMin - source.width, row.yMin - source.height);
                        Consider(candidate);
                        candidate.x = side.xMax;
                        Consider(candidate);
                        candidate.y = row.yMax;
                        Consider(candidate);
                        candidate.x = side.xMin - source.width;
                        Consider(candidate);
                    }

            void Consider(Rect option)
            {
                float square = (option.position - source.position).sqrMagnitude;
                if (square >= distance || !Fits(option, area))
                    return;

                target = option;
                distance = square;
            }
        }

        mount.position += (Vector3)(target.position - source.position);
        occupiedRects.Add(target);

        return true;
    }

    /// <summary>Reserves the entire speech only when it leaves sales and earlier captions readable.</summary>
    /// <param name="speech">Projected waiting caption on the same overlay canvas.</param>
    /// <returns>Whether this caption can appear at its original mount in this frame.</returns>
    public bool TryReserveSpeech(HomeEquipmentPurchaseCaption speech)
    {
        var root = (RectTransform)speech.transform;
        root.GetComponentsInChildren(true, graphics);
        float left = root.position.x;
        float right = left;
        foreach (var part in graphics)
        {
            var bounds = OverlayRect(part.rectTransform);
            left = Mathf.Min(left, bounds.xMin);
            right = Mathf.Max(right, bounds.xMax);
        }

        // Respect the same world-space head clearance used by the original speaker.
        float bottom = root.position.y;
        float top = bottom + root.rect.height * root.lossyScale.y;
        float lift = 0;
        foreach (var actor in resultHeroPoints)
        {
            if (!actor || !actor.gameObject.activeInHierarchy)
                continue;

            var feet = sceneCamera.WorldToScreenPoint(actor.position);
            var head = sceneCamera.WorldToScreenPoint(actor.position + Vector3.up * 2.4f);
            float radius = (head.y - feet.y) * .25f;
            if (feet.z > 0 && feet.y < top && head.x + radius > left && head.x - radius < right)
                lift = Mathf.Max(lift, head.y - bottom);
        }
        root.position += Vector3.up * lift;

        return TryReserveMarker(root);
    }

    /// <summary>Tests all drawn parts together, including icons extending beyond their container.</summary>
    /// <param name="marker">Original passive marker at its current world projection.</param>
    /// <returns>Whether the whole marker fits behind the live HUD.</returns>
    public bool TryReserveMarker(RectTransform marker)
    {
        Rect area = Screen.safeArea;
        marker.GetComponentsInChildren(true, graphics);
        foreach (var graphic in graphics)
            if (!Fits(OverlayRect(graphic.rectTransform), area))
                return false;

        foreach (var graphic in graphics)
            occupiedRects.Add(OverlayRect(graphic.rectTransform));

        return true;
    }

    /// <summary>Releases all effects when the existing Home owner is detached.</summary>
    public void Clear()
    {
        occupiedRects.Clear();
        graphics.Clear();
        foreach (var visual in visuals.Values)
        {
            visual.root.gameObject.SetActive(false);
            Destroy(visual.root.gameObject);
        }

        visuals.Clear();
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

        Oathx.Widget.UIResourceManager.GetSingleton().LoadAsync<Sprite>(path, loaded =>
        {
            if (image && loaded is Sprite sprite)
            {
                image.sprite = sprite;
                image.enabled = true;
            }
        });

        return icon;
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

    /// <summary>Measures an axis-aligned overlay graphic after its authored scale and pivot are applied.</summary>
    /// <param name="target">Actual graphic rectangle in the shared overlay.</param>
    /// <returns>Opposite corners in overlay space, including mirrored images.</returns>
    internal static Rect OverlayRect(RectTransform target)
    {
        Rect rect = target.rect;
        Vector3 min = target.TransformPoint(rect.min);
        Vector3 max = target.TransformPoint(rect.max);

        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y),
            Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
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

    /// <summary>Checks the current device bounds and the earlier, higher priority overlays.</summary>
    /// <param name="rect">Screen rectangle being considered.</param>
    /// <param name="area">Current screen safe area.</param>
    /// <returns>Whether every edge is clear.</returns>
    private bool Fits(Rect rect, Rect area)
    {
        if (rect.xMin < area.xMin || rect.xMax > area.xMax || rect.yMin < area.yMin || rect.yMax > area.yMax)
            return false;

        foreach (var occupied in occupiedRects)
            if (rect.Overlaps(occupied))
                return false;

        return true;
    }

    /// <summary>Follows the existing hero during the complete original successful-feedback lifetime.</summary>
    private void LateUpdate()
    {
        graphics.Clear();
        occupiedRects.Clear();
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud) && hud.isActiveAndEnabled)
            hud.CollectHudBounds(occupiedRects);

        var finished = new List<int>();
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
            Place((RectTransform)visual.attributes.transform, point);
            Place((RectTransform)visual.equipment.transform, point);
            var active = attributesVisible ? visual.attributes.transform : visual.equipment.transform;
            active.GetComponentsInChildren(false, graphics);
            foreach (var graphic in graphics)
                if (graphic.isActiveAndEnabled)
                    occupiedRects.Add(OverlayRect(graphic.rectTransform));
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
}
