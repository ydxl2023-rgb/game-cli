using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Village pickups, their shared mail flight and the floating fuel control.</summary>
public sealed partial class HomeDisplayWorld
{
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

        /// <summary>Whether the arc is running.</summary>
        public bool active
        {
            get { return icon.gameObject.activeSelf; }
        }

        /// <summary>Allocate a reusable arc.</summary>
        /// <param name="hud">Active village HUD.</param>
        public ItemFlight(UIHome hud)
        {
            icon = Object.Instantiate(hud.mailIcon, hud.transform, false);
            icon.raycastTarget = false;
            icon.transform.SetAsFirstSibling();
            icon.rectTransform.sizeDelta = new Vector2(90f, 90f);
        }

        /// <summary>Sample the arc.</summary>
        /// <param name="hud">Active village HUD.</param>
        /// <param name="start">World origin.</param>
        /// <param name="end">World destination.</param>
        /// <param name="toChief">Track chief on arrival.</param>
        /// <param name="resource">Resource icon, or zero for an envelope.</param>
        public void Launch(UIHome hud, Vector3 start, Vector3 end, bool toChief, int resource)
        {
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
                var sprite = hud.DeliveryIcon(resource);
                var rect = sprite.textureRect;
                icon.texture = sprite.texture;
                icon.uvRect = new Rect(rect.x / icon.texture.width, rect.y / icon.texture.height,
                    rect.width / icon.texture.width, rect.height / icon.texture.height);
            }

            icon.gameObject.SetActive(true);
            if (follow)
                end += Vector3.up * 1.15f;

            float height = Mathf.Lerp(1.2f, 0.3f, Mathf.Abs(start.y - end.y) / 2f);
            var control = (start + end) * 0.5f + Vector3.up * (height * 2.5f);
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

            var screen = camera.WorldToScreenPoint(point);
            var canvas = icon.canvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var parent = (RectTransform)icon.transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var local);
            var rect = icon.rectTransform;
            rect.localPosition = local;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, 14f, t));
            float scale = Mathf.SmoothStep(0.4f, 1f, t / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.24f);
            rect.localScale = Vector3.one * scale;
            if (t >= 1f)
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

    /// <summary>Reusable pooled arcs.</summary>
    private readonly List<ItemFlight> flights = new List<ItemFlight>();

    /// <summary>Village HUD.</summary>
    private UIHome pickupHud;

    /// <summary>One prop per candidate.</summary>
    private Transform[] planks;

    /// <summary>Nonblocking task pickup attached to the village.</summary>
    private GameObject herb;

    /// <summary>Visible pile bits.</summary>
    private int visibleBoards;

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
        hearthRules = rules;
        fireView = sceneBindings.gameObject.scene.GetRootGameObjects()
            .SelectMany(item => item.GetComponentsInChildren<CampfireView>(true)).Single();
        planks = new Transform[rules.points.Length];
        var group = new GameObject("CollectiblePlanks").transform;
        group.SetParent(root.transform, false);
        herb = Object.Instantiate(hud.herbPrefab, root.transform, false);
        herb.SetActive(false);

        for (int i = 0; i < planks.Length; i++)
        {
            var plank = Object.Instantiate(hud.woodPickup, group, false);
            plank.name = "WoodPile_" + i;
            var point = rules.points[i];
            plank.transform.position = new Vector3(point.x, 0.035f, point.z);
            plank.transform.rotation = Quaternion.Euler(0f, (i * 73) % 180, 0f);
            planks[i] = plank.transform;
            plank.SetActive(false);
        }

        var template = repairWidgetTemplate.transform.Find("RoundRepair").GetComponent<Button>();
        fuelButton = Object.Instantiate(template, hud.transform, false);
        fuelButton.name = "CampfireFuel";
        fuelButton.transform.SetAsFirstSibling();
        ShowActionIcon(fuelButton, "ProduceItem");
        var icon = fuelButton.transform.Find("ActivityIcon").GetComponent<RawImage>();
        icon.texture = hud.woodSprite.texture;
        icon.uvRect = new Rect(0f, 0f, 1f, 1f);
        fuelLabel = ActionLabel(fuelButton);
        fuelLabel.font = hud.GetComponentInChildren<Text>(true).font;
        fuelLabel.rectTransform.sizeDelta = new Vector2(300f, 65f);
        fuelLabel.rectTransform.anchoredPosition += Vector2.down * 18f;
        fuelMask = fuelButton.transform.Find("RepairMask").GetComponent<Image>();
        fuelButton.onClick.AddListener(() => press());
        fuelButton.gameObject.SetActive(false);
    }

    /// <summary>Update only changed slots and integer fuel levels.</summary>
    /// <param name="mask">Visible pickup bits.</param>
    /// <param name="fuel">Whole remaining units.</param>
    /// <param name="lit">Whether the fire burns.</param>
    /// <param name="interact">Whether in range.</param>
    /// <param name="pending">Awaiting server reply.</param>
    internal void SetCampfire(int mask, int fuel, bool lit, bool interact, bool pending)
    {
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
        if (herb && herb.activeSelf)
        {
            var center = herb.transform.position + Vector3.up * 0.8f;
            if (new Bounds(center, Vector3.one * 1.7f).IntersectRay(ray))
            {
                destination = herb.transform.position;

                return true;
            }
        }

        if (visibleBoards == 0)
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
    internal void DeliverFacilityWood(int id)
    {
        var bounds = facilityBounds[id];
        if (TryGetView(actorId, out var view))
            FlyItem(view.position + Vector3.up, bounds.center, false, Config.Excel.RESOURCE_WOOD);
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
    internal void FlyItem(Vector3 start, Vector3 end, bool follow, int resource = 0)
    {
        var flight = flights.Find(item => !item.active);
        if (flight == null)
        {
            flight = new ItemFlight(pickupHud);
            flights.Add(flight);
        }

        if (!follow && resource == Config.Excel.RESOURCE_WOOD && end == fireCenter)
            fuelDelay = flightTime;

        if (resource == 70001)
            payment = flight;

        flight.Launch(pickupHud, start, end, follow, resource);
        flight.Update(0f, end, npcCamera);
    }

    /// <summary>Show only the current uncollected herb.</summary>
    /// <param name="task">Ground coordinates or null after collection.</param>
    internal void ShowHerb(TaskParameters task)
    {
        if (task != null)
            herb.transform.position = new Vector3(task.pickupX, 0.035f, task.pickupZ);

        herb.SetActive(task != null);
    }

    /// <summary>Project the action after camera motion.</summary>
    /// <param name="deltaTime">Presentation seconds.</param>
    /// <param name="chief">Current chief position.</param>
    private void UpdatePickups(float deltaTime, Vector3 chief)
    {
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
        foreach (var item in flights)
            item.Release();

        flights.Clear();
        payment = null;
        if (fuelButton)
            Object.Destroy(fuelButton.gameObject);
    }
}
