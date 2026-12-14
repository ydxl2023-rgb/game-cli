using UnityEngine.AI;
using System.Reflection;
using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Native observations in an isolated review assembly, never included in the player.</summary>
public static partial class PartyReviewObserver
{
    /// <summary>Locates a bound, active row by the business identity of the current VM.</summary>
    private static int ShopIdentity(IWidget widget)
    {
        var model = widget.GetVM();
        if (!model)
            return 0;

        var name = widget.GetType().Name;
        var key = name == "UIHomeEntry" ? "entryId" : name == "UIHospitalItem" ? "productId" : "offerId";
        var prop = model.GetType().GetProperty(key);

        return prop == null ? 0 : (int)prop.GetValue(model);
    }

    /// <summary>Computes physical screen corners, avoiding Vector3 recursive properties.</summary>
    private static float[] ShopRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>();
        var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var left = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        var right = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

        return new[] { left.x, left.y, right.x, right.y };
    }

    /// <summary>Reads top ownership and optionally uses the retained native pointer delivery.</summary>
    public static string ShopPointer(string owner, string name, int identity, bool click)
    {
        var widgets = UnityEngine.Object.FindObjectsOfType<IWidget>()
            .Where(item => item.GetType().Name == owner);
        if (owner == "UIHospitalItem")
        {
            var hospital = UnityEngine.Object.FindObjectOfType<UIHospital>();
            if (!hospital || !hospital.vm || hospital.vm.Materials == null)
                return "null";

            var row = hospital.vm.Materials.Find(item => item.productId == identity);
            widgets = widgets.Where(item => ReferenceEquals(item.GetVM(), row));
        }
        else if (identity != 0)
            widgets = widgets.Where(item => ShopIdentity(item) == identity);

        var buttons = widgets.SelectMany(item => item.GetComponentsInChildren<Button>())
            .Where(item => name.Length == 0 || item.name == name).Distinct().ToArray();
        if (buttons.Length == 0)
            return "null";

        foreach (var button in buttons)
        {
            var bounds = ShopRect((RectTransform)button.transform);
            var point = new Vector2((bounds[0] + bounds[2]) / 2, (bounds[1] + bounds[3]) / 2);
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            bool owns = hits.Count > 0 &&
                ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
            if (!owns || !button.IsInteractable())
                continue;

            if (!click)
                return JsonConvert.SerializeObject(new { owner, name, identity, bounds, owns, frame = Time.frameCount });

            bool observe = name == "RefreshConfirm" || name == "RefreshClick" || name == "ConfirmClick" || name == "BuyClick" || name == "DrawClick"
                || name == "RefreshCancel" || name == "CancelClick" || owner == "UIHospitalItem";
            var reports = new List<object>();
            var tasks = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().QuerySystem<TaskSystem>();
            var token = tasks.Subscribe<TaskProgressReported>(item =>
            {
                if (observe)
                    reports.Add(new { condition = item.condition.ToString(), item.param1, item.value });
            });
            long stamp;
            int frame;
            object result;
            JObject before;
            JObject committed;
            try
            {
                before = observe ? JObject.Parse(ShopState()) : null;
                stamp = DateTime.UtcNow.Ticks;
                frame = Time.frameCount;
                result = Deliver(button, point);
                committed = observe ? JObject.Parse(ShopState()) : null;
            }
            finally
            {
                tasks.Unsubscribe<TaskProgressReported>(token);
            }

            return JsonConvert.SerializeObject(new
            {
                owner, name, identity, bounds, owns, frame, stamp, result, reports, before, committed,
                flights = UnityEngine.Object.FindObjectsOfType<ShopFlight>().Length,
                after = DateTime.UtcNow.Ticks, width = Screen.width, height = Screen.height
            });
        }

        return "null";
    }

    /// <summary>Returns only scalars and detached arrays for diagnosis and geometric review.</summary>
    public static string ShopLayout()
    {
        var entities = XEntityManager.GetSingleton();
        var entity = entities.QueryEntity<ShopEntity>();
        var widgets = UnityEngine.Object.FindObjectsOfType<IWidget>();
        var pages = widgets.Where(w => new[] { "UIShop", "UIMarketShop", "UIShopPurchase" }.Contains(w.GetType().Name));
        var cards = widgets.Where(w => new[] { "UIShopOffer", "UIMarketOffer" }.Contains(w.GetType().Name));
        var result = new
        {
            width = Screen.width, height = Screen.height, frame = Time.frameCount, ticks = DateTime.UtcNow.Ticks,
            entity.selectedId, entity.quantity,
            widgets = widgets.Select(w => w.GetType().Name).Distinct().OrderBy(n => n).ToArray(),
            cards = cards.Select(c => new { id = ShopIdentity(c), rect = ShopRect((RectTransform)c.transform) }).ToArray(),
            pages = pages.Select(p => new
            {
                name = p.GetType().Name, rect = ShopRect((RectTransform)p.transform),
                buttons = p.GetComponentsInChildren<Button>().Select(b =>
                    new { b.name, rect = ShopRect((RectTransform)b.transform), enabled = b.IsInteractable() }).ToArray(),
                labels = p.GetComponentsInChildren<Text>().Where(t => !string.IsNullOrEmpty(t.text))
                    .Select(t => new { t.name, t.text, rect = ShopRect(t.rectTransform) }).ToArray()
            }).ToArray()
        };

        return JsonConvert.SerializeObject(result);
    }

    /// <summary>Temporarily substitute only the qualification input. Never create or edit a task receipt.</summary>
    public static string ShopGate(int expected, int replacement)
    {
        var settings = Config.Excel.shopSettingConfig[60019];
        var property = settings.GetType().GetProperty("MarketTaskID");
        if (property == null || (int)property.GetValue(settings) != expected)
            throw new InvalidOperationException("Unexpected MarketTaskID");

        property.SetValue(settings, replacement);

        return JsonConvert.SerializeObject(new { before = expected, after = (int)property.GetValue(settings) });
    }

    /// <summary>Injects a declared UTC clock through the real reconciliation method; no OS clock change.</summary>
    public static string ShopClock(string ticks)
    {
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
        long now = long.Parse(ticks, System.Globalization.CultureInfo.InvariantCulture);
        var changed = village.AdvanceShop(now);

        return JsonConvert.SerializeObject(new { now, changed });
    }

    /// <summary>Captures the actual detached village and absolute observers without any event replay.</summary>
    public static string ShopState()
    {
        var entities = XEntityManager.GetSingleton();
        var village = entities.QueryEntity<HomeEntity>().village;
        var shop = entities.QueryEntity<ShopEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        var data = village.Snapshot();
        var result = new
        {
            ticks = DateTime.UtcNow.Ticks, frame = Time.frameCount, data.items, data.purchases,
            data.shopPurchases, data.heroGold, data.heroGoldById, tax = data.tax.balance,
            data.settlementLevel, data.hospital.crafts, data.explore.counts,
            dispatchAreas = data.explore.dispatches.Values.Select(d => d.areaId).Distinct().ToArray(),
            data.shop, data.materialTrades, marketAvailable = shop.IsMarketAvailable(tasks),
            tradeAvailable = shop.IsAvailable(tasks), goldOffers = shop.GetOffers(18,village),
            locked = shop.GetOffers(18,village).Where(id => !shop.IsUnlocked(id,village,tasks)).ToArray(),
            itemCounts = shop.GetPurchaseCounts(village),
            typeCounts = shop.GetShopTypeCounts(village), hornCount = shop.GetFreeHornCount(village),
            tier = village.highestShopTier, refreshCount = village.shopRefreshCount,
            nextQuota = village.nextQuotaTicks, nextMarket = village.nextMarketTicks,
            flights = UnityEngine.Object.FindObjectsOfType<ShopFlight>().Length,
            shop.selectedId, shop.quantity
        };

        return JsonConvert.SerializeObject(result);
    }

    /// <summary>Exercises a duplicate request against the real pending selection after successful purchase.</summary>
    public static string ShopReplay()
    {
        var entities = XEntityManager.GetSingleton();
        var village = entities.QueryEntity<HomeEntity>().village;
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        var shop = entities.QueryEntity<ShopEntity>();
        var result = shop.Confirm(village, tasks);

        return JsonConvert.SerializeObject(new { result = result.ToString() });
    }

    /// <summary>Same hospital-only collider and route as the native hospital acceptance.</summary>
    public static string ShopHospitalNavigation()
    {
        const int buildingId = 60018;
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var camera = (Camera)typeof(HomeScene).GetField("sceneCamera", flags).GetValue(scene);
        var collider = (Component)typeof(HomeScene).GetField("hospitalCollider", flags).GetValue(scene);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(scene.GetPlayerId());
        Vector3 destination = collider.transform.position;
        if (!NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("The actual separate hospital entrance has no native ground.");

        var free = new List<float[]>();
        foreach (float x in new[] { .15f, .35f, .55f, .8f })
            foreach (float y in new[] { .3f, .5f, .7f, .85f })
            {
                var point = new Vector2(x * Screen.width, y * Screen.height);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count == 0)
                    free.Add(new[] { point.x, point.y });
            }
        var config = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);

        return JsonConvert.SerializeObject(new
        {
            buildingId,
            player = Vector(player.position),
            target = Vector(ground.position),
            targetScreen = Vector(camera.WorldToScreenPoint(destination)),
            route = scene.CalculateHospitalRoute().Select(Vector),
            right = Vector(Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized),
            forward = Vector(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized),
            horizontalScale = config.HorizontalScale,
            moveSpeed = config.MoveSpeed,
            freePointers = free,
            input = scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            navigationSource = "actual hospitalCollider / HomeScene.CalculateHospitalRoute"
        });
    }

    /// <summary>Measures rendered content and sends a wheel event through the actual viewport.</summary>
    public static string ShopHelp(bool scroll)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIMarketShop>();
        var label = page.GetComponentsInChildren<Text>().Single(t => t.name == "InfoBody");
        var control = label.GetComponentInParent<ScrollRect>();
        var rect = ShopRect(control.viewport);
        if (scroll)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = new Vector2((rect[0] + rect[2]) * .5f, (rect[1] + rect[3]) * .5f),
                scrollDelta = Vector2.down * 1800
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0 || ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer,
                ExecuteEvents.scrollHandler) != control.gameObject)
                throw new InvalidOperationException("Help viewport does not own the scroll event.");
        }

        return JsonConvert.SerializeObject(new
        {
            label.text, viewport = rect, bounds = ShopRect(label.rectTransform),
            visible = label.cachedTextGenerator.characterCountVisible,
            height = control.content.rect.height, window = control.viewport.rect.height,
            offset = control.content.anchoredPosition.y
        });
    }
}
