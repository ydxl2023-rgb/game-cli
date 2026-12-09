using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original equipment purchase bubbles and coin motion without owning a transaction.</summary>
public sealed class HomeEquipmentPurchaseView : MonoBehaviour
{
    /// <summary>Scene camera already used by the existing Home presentation.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Original WeaponStore_60002/Bubble transform.</summary>
    [SerializeField]
    private Transform blacksmithTitlePoint;

    /// <summary>Inactive native source weapon-purchase bubble template.</summary>
    [SerializeField]
    private RectTransform bubbleTemplate;

    /// <summary>Inactive native BuyAnimIcon template using the original big_gold image.</summary>
    [SerializeField]
    private RectTransform coinTemplate;

    /// <summary>Inactive native gold-only MoneyFloatCom template with its sole amount Text.</summary>
    [SerializeField]
    private RectTransform moneyTemplate;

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

    /// <summary>Separate visual ownership for each current hero supplied by the owning runtime.</summary>
    private readonly Dictionary<int, PurchaseVisual> visuals = new Dictionary<int, PurchaseVisual>();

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
        public RectTransform money;

        /// <summary>Amount text inside the authored gold-only template.</summary>
        public Text amount;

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
    public void Present(int heroId, Vector3 actorPosition, bool walking, float arrivedSeconds, long price)
    {
        if (!visuals.TryGetValue(heroId, out var visual))
        {
            visual = CreateVisual(heroId);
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
            visual.end = blacksmithTitlePoint.position - Vector3.up;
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
            visual.amount.text = price.ToString(price > 0 ? "+0" : "0", CultureInfo.InvariantCulture);
            Place(visual.money, blacksmithTitlePoint.position + Vector3.up * .5f);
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

    /// <summary>Releases all effects when the existing Home owner is detached.</summary>
    public void Clear()
    {
        foreach (var visual in visuals.Values)
        {
            visual.root.gameObject.SetActive(false);
            Destroy(visual.root.gameObject);
        }

        visuals.Clear();
    }

    /// <summary>Creates native instances exclusively from the author's fixed serialized templates.</summary>
    /// <param name="heroId">Diagnostic identity of the existing hero.</param>
    /// <returns>Independent visual handles with no transaction or actor lookup.</returns>
    private PurchaseVisual CreateVisual(int heroId)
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
            bubble = Instantiate(bubbleTemplate, rect, false),
            money = Instantiate(moneyTemplate, rect, false),
            coins = new RectTransform[coinCount]
        };
        for (int index = 0; index < coinCount; index++)
            visual.coins[index] = Instantiate(coinTemplate, rect, false);

        visual.amount = visual.money.GetComponentInChildren<Text>(true);

        return visual;
    }

    /// <summary>Projects the original world mount through the existing Home camera and canvas.</summary>
    /// <param name="target">Center-anchored native visual instance.</param>
    /// <param name="world">Original or authoritative world point.</param>
    private void Place(RectTransform target, Vector3 world)
    {
        var root = (RectTransform)transform;
        Vector3 screen = sceneCamera.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
        target.anchoredPosition = local;
    }

    /// <summary>Clears scene-owned instances without changing persisted purchase intentions.</summary>
    private void OnDisable()
    {
        Clear();
    }
}
