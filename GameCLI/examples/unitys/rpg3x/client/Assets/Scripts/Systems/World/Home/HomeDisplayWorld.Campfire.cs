using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Village pickups, their shared mail flight and the floating fuel control.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>One reusable world button per gathering action.</summary>
    private readonly Dictionary<string, Button> harvestButtons = new Dictionary<string, Button>();

    /// <summary>Keep a click bound to the resource that was on screen.</summary>
    private readonly Dictionary<Button, Vector3> harvestPoints = new Dictionary<Button, Vector3>();

    private Button pressedHarvest;
    private Vector3 pressedPoint;

    /// <summary>Original equipment icon from the task configuration.</summary>
    private Texture axeIcon;

    /// <summary>Reusable timber pickup for confirmed harvests.</summary>
    private GameObject log;

    /// <summary>Drop point between the player and the trunk.</summary>
    private Vector3 dropPoint;

    /// <summary>Log origin at the cut.</summary>
    private Vector3 dropStart;

    /// <summary>Elapsed seconds of the bounce and ground hold.</summary>
    private float dropTime;

    /// <summary>Present a confirmed log before flying it into the inventory.</summary>
    /// <param name="slot">Harvested anchor.</param>
    /// <param name="chief">Player position at confirmation.</param>
    internal void DropTimber(int slot, Vector3 chief)
    {
        var site = hearthRules.logging.sites[slot];
        var right = npcCamera.transform.right;
        var front = -npcCamera.transform.forward;
        front.y = 0f;
        dropPoint = chief + front.normalized * 1.2f + right * 1.6f;
        dropStart = new Vector3(site.x, 1.1f, site.z);
        dropTime = 0f;
        log.transform.position = dropStart;
        log.SetActive(true);
    }

    /// <summary>Discard unprocessed clicks when a task takes control.</summary>
    internal void CancelHarvestClick()
    {
        pressedHarvest = null;
    }

    /// <summary>Reusable six-sample Ranch arc, attached to the existing Home canvas.</summary>
    private sealed class ItemFlight
    {
        /// <summary>Sampled arc positions.</summary>
        private readonly Vector3[] path = new Vector3[6];

        /// <summary>Cumulative sample distances.</summary>
        private readonly float[] lengths = new float[6];

        /// <summary>Noninteractive HUD graphic.</summary>
        private readonly RawImage icon;

        /// <summary>Seconds in flight.</summary>
        private float elapsed;

        /// <summary>Track the moving chief.</summary>
        private bool follow;

        /// <summary>Counter purchases travel entirely in the HUD canvas.</summary>
        private bool purchase;

        /// <summary>Purchase handoff endpoints and optional second leg on this pooled flight.</summary>
        private Transform recipient;
        private Transform seller;
        private int fee;

        private readonly UIHome hud;

        /// <summary>Both the item and return fee track a moving recipient.</summary>
        public bool trading => recipient != null;

        /// <summary>Whether the arc is running.</summary>
        public bool active
        {
            get { return icon.gameObject.activeSelf; }
        }

        /// <summary>Allocate a reusable arc.</summary>
        /// <param name="hud">Active village HUD.</param>
        public ItemFlight(UIHome hud)
        {
            this.hud = hud;
            icon = Object.Instantiate(hud.mailIcon, hud.transform, false);
            icon.raycastTarget = false;
            icon.transform.SetAsFirstSibling();
            icon.rectTransform.sizeDelta = new Vector2(90f, 90f);
        }

        /// <summary>Track a moving customer and reverse the arc once the goods arrive.</summary>
        public void ReturnFee(Transform customer, Transform merchant, int currencyId)
        {
            recipient = customer;
            seller = merchant;
            fee = currencyId;
        }

        /// <summary>Sample the arc.</summary>
        /// <param name="start">World origin.</param>
        /// <param name="end">World destination.</param>
        /// <param name="toChief">Track chief on arrival.</param>
        /// <param name="resource">Resource icon, or zero for an envelope.</param>
        /// <param name="toMenu">Use HUD coordinates and land on the hero icon.</param>
        public void Launch(Vector3 start, Vector3 end, bool toChief, int resource, bool toMenu = false)
        {
            purchase = toMenu;
            if (purchase)
                icon.transform.SetAsLastSibling();
            else
                icon.transform.SetAsFirstSibling();

            follow = toChief;
            elapsed = 0f;
            icon.name = resource == 0 ? "MailboxLetter" : "Delivery_" + resource;
            if (resource == 0)
            {
                icon.texture = hud.mailIcon.texture;
                icon.uvRect = hud.mailIcon.uvRect;
            }
            else
            {
                var sprite = hud.Delivery(resource).icon;
                var rect = sprite.textureRect;
                icon.texture = sprite.texture;
                icon.uvRect = new Rect(rect.x / icon.texture.width, rect.y / icon.texture.height,
                    rect.width / icon.texture.width, rect.height / icon.texture.height);
            }

            icon.gameObject.SetActive(true);
            if (follow)
                end += Vector3.up * 1.15f;

            float height = Mathf.Lerp(1.2f, 0.3f, Mathf.Abs(start.y - end.y) / 2f);
            var control = (start + end) * 0.5f + Vector3.up * (purchase ? 320f : height * 2.5f);
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (float)(path.Length - 1);
                float u = 1f - t;
                path[i] = u * u * start + 2f * u * t * control + t * t * end;
                if (i > 0)
                    lengths[i] = lengths[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            }
        }

        /// <summary>Project the current sample.</summary>
        /// <param name="deltaTime">Presentation seconds.</param>
        /// <param name="chief">Current chief position.</param>
        /// <param name="camera">Village camera.</param>
        public void Update(float deltaTime, Vector3 chief, Camera camera)
        {
            elapsed += deltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);
            int last = path.Length - 1;
            float distance = t * lengths[last];
            int segment = 1;
            while (segment < last && lengths[segment] < distance)
                segment++;

            float fraction = Mathf.InverseLerp(lengths[segment - 1], lengths[segment], distance);
            var point = Vector3.Lerp(path[segment - 1], path[segment], fraction);
            if (follow)
                point += (chief + Vector3.up * 1.15f - path[last]) * Mathf.SmoothStep(0f, 1f, t);
            else if (recipient)
                point += (recipient.position + Vector3.up - path[last]) * Mathf.SmoothStep(0f, 1f, t);

            var rect = icon.rectTransform;
            if (purchase)
                rect.localPosition = point;
            else
            {
                var screen = camera.WorldToScreenPoint(point);
                var canvas = icon.canvas;
                var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var parent = (RectTransform)icon.transform.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var local);
                rect.localPosition = local;
            }

            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, 14f, t));
            float scale = Mathf.SmoothStep(0.4f, 1f, t / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.24f);
            rect.localScale = Vector3.one * scale;
            if (t < 1f)
                return;

            if (purchase)
            {
                float bounce = Mathf.Clamp01((elapsed - flightTime) / 0.2f);
                hud.heroMenuIcon.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Mathf.PI * bounce));
                if (bounce < 1f)
                    return;
            }

            if (seller && recipient && hud.Delivery(fee) != null)
            {
                // Start the coin at the handoff and retain the unused part of this frame.
                float remainder = elapsed - flightTime;
                recipient = seller;
                seller = null;
                Launch(point, recipient.position + Vector3.up, false, fee);
                fee = 0;
                Update(remainder, chief, camera);

                return;
            }

            recipient = null;
            seller = null;
            fee = 0;
            icon.gameObject.SetActive(false);
        }

        /// <summary>Remove the pooled graphic.</summary>
        public void Release()
        {
            if (icon)
                Object.Destroy(icon.gameObject);
        }
    }

    /// <summary>Seconds for mail and wood to reach their destination.</summary>
    internal const float flightTime = 0.68f;

    /// <summary>Active fee animation, shared with the recruitment prompt.</summary>
    private ItemFlight payment;

    /// <summary>Wait for the last coin before starting a story raid.</summary>
    internal bool trading => flights.Exists(item => item.trading);

    /// <summary>Reusable pooled arcs.</summary>
    private readonly List<ItemFlight> flights = new List<ItemFlight>();

    /// <summary>Village HUD.</summary>
    private UIHome pickupHud;

    /// <summary>One prop per candidate.</summary>
    private Transform[] planks;

    /// <summary>Source of the live plants, retained after the objective changes.</summary>
    internal int flowerTaskId { get; private set; }

    /// <summary>Only visible flowers can offer a harvest.</summary>
    internal Vector3? NearbyFlower(Vector3 chief)
    {
        if (flowerTaskId == 0)
            return null;

        float radius = TaskParameters.Definition(flowerTaskId).pickupRadius;
        float nearest = radius * radius;
        Vector3? result = null;
        foreach (var flower in pickups)
        {
            if (!flower.activeSelf)
                continue;

            var point = flower.transform.position;
            point.y = 0f;
            float distance = (point - chief).sqrMagnitude;
            if (distance <= nearest)
            {
                result = point;
                nearest = distance;
            }
        }

        return result;
    }

    /// <summary>Nonblocking task pickup attached to the village.</summary>
    private readonly List<GameObject> pickups = new List<GameObject>();

    /// <summary>Share the bent-knee hand motion without the medical wrap.</summary>
    private BandagePose gathering;

    /// <summary>Sample the gathering pose on the activity clock.</summary>
    internal void Gather(float elapsed, float duration, Vector3 point)
    {
        if (gathering == null && TryGetView(actorId, out var chief))
            gathering = new BandagePose(chief, point, false);

        gathering?.Sample(elapsed, duration);
    }

    /// <summary>Restore animation and weapons on completion or interruption.</summary>
    internal void EndGathering()
    {
        gathering?.Restore();
        gathering = null;
    }

    /// <summary>Nonblocking berry patches use the village interaction layer.</summary>
    internal HomeBerryPatch berries;

    /// <summary>Resource represented by the current scene instance.</summary>
    private int pickupResource;

    /// <summary>Visible pile bits.</summary>
    private int visibleBoards;
    private bool boardsAvailable;

    /// <summary>Round fire action.</summary>
    private Button fuelButton;

    /// <summary>Fuel and cost caption.</summary>
    private Text fuelLabel;

    /// <summary>Remaining fuel fill.</summary>
    private Image fuelMask;

    /// <summary>Authored fire in the village.</summary>
    private CampfireView fireView;

    /// <summary>Current fire configuration.</summary>
    private CampfireRules hearthRules;

    /// <summary>Chief can use the fire.</summary>
    private bool showFuel;

    /// <summary>Last displayed quantity.</summary>
    private int lastFuel = -1;

    /// <summary>Committed burning state.</summary>
    private bool lastLit;

    /// <summary>Delay flame changes until wood lands.</summary>
    private float fuelDelay;

    /// <summary>World drop point inside the stone ring.</summary>
    internal Vector3 fireCenter
    {
        get { return fireView.transform.position + Vector3.up * 0.48f; }
    }

    /// <summary>Create the pooled props and reuse the circular repair control.</summary>
    /// <param name="hud">Active village HUD.</param>
    /// <param name="rules">Shared configuration.</param>
    /// <param name="press">Action callback.</param>
    internal void PrepareCampfire(UIHome hud, CampfireRules rules, Action press)
    {
        pickupHud = hud;
        hud.LoadParts(rules);
        hearthRules = rules;
        fireView = sceneBindings.gameObject.scene.GetRootGameObjects()
            .SelectMany(item => item.GetComponentsInChildren<CampfireView>(true)).Single();
        planks = new Transform[rules.points.Length];
        var group = new GameObject("CollectiblePlanks").transform;
        group.SetParent(root.transform, false);
        var timber = hud.Delivery(rules.resource);

        for (int i = 0; i < planks.Length; i++)
        {
            var plank = Object.Instantiate(timber.prefab, group, false);
            plank.name = "WoodPile_" + i;
            var point = rules.points[i];
            plank.transform.position = new Vector3(point.x, 0.035f, point.z);
            plank.transform.rotation = Quaternion.Euler(0f, (i * 73) % 180, 0f);
            planks[i] = plank.transform;
            plank.SetActive(false);
        }

        var template = repairWidgetTemplate.transform.Find("RoundRepair").GetComponent<Button>();
        berries = new HomeBerryPatch(root.transform, TownProducts.current.forage);
        fuelButton = Object.Instantiate(template, hud.transform, false);
        fuelButton.name = "CampfireFuel";
        fuelButton.transform.SetAsFirstSibling();
        ShowActionIcon(fuelButton, "ProduceItem");
        var icon = fuelButton.transform.Find("ActivityIcon").GetComponent<RawImage>();
        icon.texture = timber.icon.texture;
        icon.uvRect = new Rect(0f, 0f, 1f, 1f);
        fuelLabel = ActionLabel(fuelButton);
        fuelLabel.font = hud.GetComponentInChildren<Text>(true).font;
        fuelLabel.rectTransform.sizeDelta = new Vector2(300f, 65f);
        fuelLabel.rectTransform.anchoredPosition += Vector2.down * 18f;
        fuelMask = fuelButton.transform.Find("RepairMask").GetComponent<Image>();
        fuelButton.onClick.AddListener(() => press());
        fuelButton.gameObject.SetActive(false);

        AddHarvestButton(template, "ChopWood", "砍伐", "ProduceItem", axeIcon);
        AddHarvestButton(template, "Forage", "采" + TownProducts.current.forage.name, "UseFood",
            Resources.Load<Texture2D>("HomeWeather/WildBerries"));
        AddHarvestButton(template, "GatherHerb", "采集", "GatherHerb");
        AddHarvestButton(template, "DrawWater", "打水", "DouseFire");
        AddHarvestButton(template, "Harvest", "收割", "UseFood");
        log = Object.Instantiate(timber.prefab, group, false);
        log.name = "TimberDrop";
        log.transform.localScale *= 1.35f;
        log.SetActive(false);
    }

    /// <summary>Update only changed slots and integer fuel levels.</summary>
    /// <param name="mask">Visible pickup bits.</param>
    /// <param name="fuel">Whole remaining units.</param>
    /// <param name="lit">Whether the fire burns.</param>
    /// <param name="interact">Whether in range.</param>
    /// <param name="pending">Awaiting server reply.</param>
    /// <param name="allowPickup">Whether the current objective accepts wood.</param>
    internal void SetCampfire(int mask, int fuel, bool lit, bool interact, bool pending, bool allowPickup)
    {
        boardsAvailable = allowPickup;
        if (visibleBoards != mask)
        {
            for (int i = 0; i < planks.Length; i++)
                planks[i].gameObject.SetActive((mask & (1 << i)) != 0);

            visibleBoards = mask;
        }

        showFuel = interact;
        fuelButton.interactable = !pending;
        if (lastFuel == fuel && lastLit == lit)
            return;

        lastFuel = fuel;
        lastLit = lit;
        float fraction = (float)fuel / hearthRules.capacity;
        if (!lit || fuelDelay <= 0f)
            fireView.SetFuel(lit ? fraction : 0f);

        fuelMask.enabled = fuel > 0;
        fuelMask.fillAmount = fraction;
        int cost = lit ? hearthRules.refill : hearthRules.igniteCost;
        if (!lit && fuel + cost * hearthRules.perWood > hearthRules.capacity)
            cost = 0;

        fuelLabel.color = lit && fuel <= hearthRules.warning ? new Color(1f, 0.48f, 0.22f) : Color.white;
        fuelLabel.text = lit ? $"添柴 ×{cost}  {Mathf.RoundToInt(fraction * 100f)}%" : cost == 0 ? "重新点燃" : $"点燃 ×{cost}";
    }

    /// <summary>Use a small selection volume without adding a physics or navigation obstacle.</summary>
    /// <param name="ray">World pointer ray.</param>
    /// <param name="destination">Selected ground point.</param>
    /// <returns>Whether the ray selected a ground pickup.</returns>
    internal bool TryPickResource(Ray ray, out Vector3 destination)
    {
        destination = Vector3.zero;
        if (berries != null && berries.Pick(ray, out destination))
            return true;

        foreach (var pickup in pickups)
        {
            if (!pickup.activeSelf)
                continue;

            var center = pickup.transform.position + Vector3.up * 0.8f;
            if (new Bounds(center, Vector3.one * 1.7f).IntersectRay(ray))
            {
                destination = pickup.transform.position;

                return true;
            }
        }

        if (!boardsAvailable || visibleBoards == 0)
            return false;

        for (int i = 0; i < planks.Length; i++)
        {
            if ((visibleBoards & (1 << i)) == 0)
                continue;

            var point = planks[i].position;
            if (new Bounds(point + Vector3.up * 0.25f, new Vector3(1.8f, 0.8f, 1.8f)).IntersectRay(ray))
            {
                destination = point;

                return true;
            }
        }

        return false;
    }

    /// <summary>Hand an inventory resource to a present attendant.</summary>
    /// <param name="id">Recipient facility.</param>
    /// <param name="resource">Resource key.</param>
    internal void DeliverToNpc(int id, int resource)
    {
        if (facilityNpcs.TryGetValue(id, out var npc) && TryGetView(actorId, out var view))
            FlyItem(view.position + Vector3.up, npc.transform.position + Vector3.up, false, resource);
    }

    /// <summary>Deliver materials to the visible site, including noncombat facilities.</summary>
    /// <param name="id">Facility being restored.</param>
    /// <param name="bill">First construction costs, independent of later damage repairs.</param>
    internal void DeliverConstruction(int id, TaskParameters bill)
    {
        if (bill.repairWood > 0 || !bill.activity || bill.costs.Any(cost => cost.id == Config.Excel.RESOURCE_WOOD))
            QueueDelivery(id, Config.Excel.RESOURCE_WOOD, 1, true);

        foreach (var cost in bill.costs)
        {
            if (pickupHud.Delivery(cost.id) != null && cost.id != Config.Excel.RESOURCE_WOOD)
                QueueDelivery(id, cost.id, 1, true);
        }
    }

    /// <summary>Animate a paid repair from the chief to the construction site.</summary>
    /// <param name="id">Building identity.</param>
    internal void DeliverWood(int id)
    {
        var building = buildings.First(item => item.buildingId == id);
        var point = new Vector3(building.position.X.Float, building.max.Y.Float, building.position.Z.Float);
        if (TryGetView(actorId, out var view))
            FlyItem(view.position + Vector3.up, point, false, Config.Excel.RESOURCE_WOOD);
    }

    /// <summary>Start an independent flight so quick consecutive pickups never interrupt each other.</summary>
    /// <param name="start">World origin.</param>
    /// <param name="end">World destination.</param>
    /// <param name="follow">Track the chief.</param>
    /// <param name="resource">Resource key, or zero for mail.</param>
    /// <param name="clinicFee">Hold the follow-up conversation until this payment lands.</param>
    internal void FlyItem(Vector3 start, Vector3 end, bool follow, int resource = 0, bool clinicFee = false)
    {
        if (resource != 0 && pickupHud.Delivery(resource) == null)
            return;

        var flight = LaunchItem(start, end, follow, resource);
        if (clinicFee)
            payment = flight;
    }

    /// <summary>Remove only the flower whose reward was committed.</summary>
    /// <param name="point">Captured plant position at the start of gathering.</param>
    internal void CollectFlower(Vector3 point)
    {
        foreach (var flower in pickups)
        {
            if ((flower.transform.position - point).sqrMagnitude < 0.01f)
            {
                flower.SetActive(false);
                break;
            }
        }
    }

    /// <summary>Present the current pickup using the resource granted on collection.</summary>
    /// <param name="taskId">Active objective.</param>
    /// <param name="task">Configured activity, or null outside an interaction.</param>
    internal void ShowPickup(int taskId, TaskParameters task)
    {
        if (task == null || task.pickupRadius <= 0)
            return;

        flowerTaskId = taskId;
        int count = task.pickupPoints.Length;
        if (count > 0)
        {
            int resource = Config.Excel.taskConfig[taskId].Rewards[0].Id;
            if (pickupResource == resource && pickups.Any(item => item.activeSelf))
            {
                var remaining = task.pickupPoints.Where(site => pickups.Any(item => item.activeSelf
                    && (item.transform.position - new Vector3(site.x, 0f, site.z)).sqrMagnitude < 0.01f)).ToArray();
                if (remaining.Length > 0)
                {
                    task.pickupPoints = remaining;

                    return;
                }
            }

            if (pickupResource != resource)
            {
                foreach (var pickup in pickups)
                    Object.Destroy(pickup);

                pickups.Clear();
                pickupResource = resource;
            }

            while (pickups.Count < count)
                pickups.Add(Object.Instantiate(pickupHud.Delivery(resource).prefab, root.transform, false));
        }

        for (int i = 0; i < pickups.Count; i++)
        {
            if (i < count)
            {
                var site = task.pickupPoints[i];
                pickups[i].transform.position = new Vector3(site.x, 0.035f, site.z);
            }

            pickups[i].SetActive(i < count);
        }
    }

    /// <summary>Share the same circular control and click handling across village resources.</summary>
    private void AddHarvestButton(Button template, string action, string caption, string icon, Texture texture = null)
    {
        var button = Object.Instantiate(template, pickupHud.transform, false);
        button.name = action;
        button.transform.SetAsFirstSibling();
        ShowActionIcon(button, icon);
        if (texture)
        {
            var image = button.transform.Find("ActivityIcon").GetComponent<RawImage>();
            image.texture = texture;
            image.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        var title = ActionLabel(button);
        title.font = fuelLabel.font;
        title.rectTransform.sizeDelta = new Vector2(280f, 65f);
        if (action == "DrawWater")
        {
            var glyph = button.transform.Find("ActionIcon").GetComponent<Text>();
            glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = Vector2.one * 0.5f;
            glyph.rectTransform.anchoredPosition = Vector2.zero;
            glyph.alignment = TextAnchor.MiddleCenter;
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = Vector2.one * 0.5f;
            title.rectTransform.anchoredPosition = Vector2.down * 58f;
            title.alignment = TextAnchor.MiddleCenter;
        }

        title.text = caption;
        button.onClick.AddListener(() =>
        {
            pressedHarvest = button;
            pressedPoint = harvestPoints[button];
        });

        button.gameObject.SetActive(false);
        harvestButtons.Add(action, button);
    }

    /// <summary>Project a nearby resource and consume a click only while it remains eligible.</summary>
    internal bool ShowHarvest(string action, Vector3? point, float offset = 0f, bool shortcut = false)
    {
        if (!harvestButtons.TryGetValue(action, out var button))
            return false;

        bool clicked = pressedHarvest == button;
        if (clicked)
            pressedHarvest = null;

        if (!point.HasValue || clicked && pressedPoint == point.Value)
        {
            button.gameObject.SetActive(false);

            return clicked && point.HasValue;
        }

        harvestPoints[button] = point.Value;
        if (shortcut)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(92f, -272f);
            button.gameObject.SetActive(true);
        }
        else
        {
            var screen = npcCamera.WorldToScreenPoint(point.Value);
            PositionFacilityButton(pickupHud, button, screen, repairOffsetY + offset);
        }

        return false;
    }

    /// <summary>Reserve an independent arc for each customer.</summary>
    private ItemFlight LaunchItem(Vector3 start, Vector3 end, bool follow, int resource, bool toMenu = false)
    {
        var flight = flights.Find(item => !item.active && item != mailboxFlight);
        if (flight == null)
        {
            flight = new ItemFlight(pickupHud);
            flights.Add(flight);
        }

        if (!follow && resource == Config.Excel.RESOURCE_WOOD && end == fireCenter)
            fuelDelay = flightTime;

        flight.Launch(start, end, follow, resource, toMenu);
        flight.Update(0f, end, npcCamera);

        return flight;
    }

    /// <summary>Project the action after camera motion.</summary>
    /// <param name="deltaTime">Presentation seconds.</param>
    /// <param name="chief">Current chief position.</param>
    private void UpdatePickups(float deltaTime, Vector3 chief)
    {
        if (!visit && deliveries.Count > 0)
        {
            deliveryDelay -= deltaTime;
            if (deliveryDelay <= 0f)
            {
                var delivery = deliveries.Peek();
                if (deliveryRemaining == 0)
                    deliveryRemaining = delivery.count;

                if (delivery.site)
                {
                    if (TryGetView(actorId, out var view)
                        && facilityBounds.TryGetValue(delivery.facility, out var bounds))
                        FlyItem(view.position + Vector3.up, bounds.center, false, delivery.item);
                }
                else
                {
                    DeliverToNpc(delivery.facility, delivery.item);
                }

                deliveryRemaining--;
                if (deliveryRemaining == 0)
                    deliveries.Dequeue();

                deliveryDelay = deliveries.Count == 0 ? 0f : 0.14f;
            }
        }

        UpdateLoot(deltaTime, chief);
        UpdateSaleGold(deltaTime);

        if (log && log.activeSelf)
        {
            dropTime += deltaTime;
            float t = Mathf.Clamp01(dropTime / 0.45f);
            log.transform.position = Vector3.Lerp(dropStart, dropPoint, t)
                + Vector3.up * (0.06f + 3f * t * (1f - t));
            if (dropTime >= 1.15f)
            {
                log.SetActive(false);
                FlyItem(log.transform.position, chief, true, hearthRules.resource);
            }
        }

        foreach (var item in flights)
        {
            if (item.active)
                item.Update(deltaTime, chief, npcCamera);
        }

        if (payment != null && !payment.active)
            payment = null;

        if (!fuelButton)
            return;

        if (fuelDelay > 0f)
        {
            fuelDelay -= deltaTime;
            if (fuelDelay <= 0f && lastLit)
                fireView.SetFuel((float)lastFuel / hearthRules.capacity);
        }

        if (showFuel && !buildingRepairs.ContainsKey(hearthRules.buildingId))
            PositionFacilityButton(pickupHud, fuelButton,
                npcCamera.WorldToScreenPoint(fireCenter), repairOffsetY + 80f);
        else if (fuelButton.gameObject.activeSelf)
            fuelButton.gameObject.SetActive(false);
    }

    /// <summary>Release HUD clones when leaving Home.</summary>
    private void ReleasePickups()
    {
        ReleaseLoot();
        EndWater();
        fireJet?.Dispose();
        fireJet = null;
        EndGathering();

        foreach (var item in flights)
            item.Release();

        flights.Clear();
        pickups.Clear();
        flowerTaskId = 0;
        berries?.Dispose();
        berries = null;
        payment = null;
        foreach (var button in harvestButtons.Values)
            Object.Destroy(button.gameObject);

        harvestButtons.Clear();
        harvestPoints.Clear();
        pressedHarvest = null;

        if (fuelButton)
            Object.Destroy(fuelButton.gameObject);
    }
}
