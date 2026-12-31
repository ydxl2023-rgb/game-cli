using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Present unlocked recipes using the existing facility action style.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Visit actions by source task.</summary>
    private readonly Dictionary<int, Text> recipeLabels = new Dictionary<int, Text>();

    /// <summary>Committed material flights waiting for the counter to close.</summary>
    private readonly Queue<(int facility, int item, long count, bool site)> deliveries = new();

    /// <summary>Remaining icon flights for the current ingredient.</summary>
    private long deliveryRemaining;

    /// <summary>Spacing between ingredient icons in the same delivery.</summary>
    private float deliveryDelay;

    /// <summary>Active catalog and its visit controls.</summary>
    private UIProductCounter counter;
    private UIHire hiring;

    internal UIRevive revival;

    /// <summary>Workshop for the current NPC visit.</summary>
    internal UIWorkshop workshop { get; private set; }

    /// <summary>Read-only report opened from the task bar.</summary>
    internal UITownStock stock { get; private set; }

    /// <summary>Container for the visit controls.</summary>
    private GameObject visit;

    /// <summary>Play confirmed deliveries after the active counter closes.</summary>
    /// <param name="facilityId">Recipient facility.</param>
    /// <param name="resource">Delivered resource.</param>
    /// <param name="count">Number of items handed over.</param>
    /// <param name="site">Deliver to the site before its NPC appears.</param>
    internal void QueueDelivery(int facilityId, int resource, long count, bool site = false)
    {
        if (count > 0)
            deliveries.Enqueue((facilityId, resource, count, site));
    }

    /// <summary>Open the stock list without starting an NPC transaction.</summary>
    /// <param name="master">Current village balances.</param>
    /// <param name="page">Initial report tab.</param>
    /// <returns>Whether an available HUD accepted the visit.</returns>
    internal bool OpenTownStock(MasterEntity master, UITownStock.Page page)
    {
        if (visit || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            return false;

        visit = hud.CreateNpcVisit("TownStock", CommonText.Get(Config.Excel.VILLAGE_TITLE), HideRecipes);
        FrameRateDisplay.settlementVisible = true;
        stock = new UITownStock(hud, visit, master, tradeRoute.businesses, page, HideRecipes);

        return true;
    }

    /// <summary>Send the purchased goods above the counter to the hero menu.</summary>
    /// <param name="resource">Purchased resource.</param>
    internal void ShowPurchase(int resource)
    {
        var icon = pickupHud.heroMenuIcon;
        var end = pickupHud.transform.InverseTransformPoint(icon.TransformPoint(icon.rect.center));
        LaunchItem(pickupHud.purchaseOrigin, end, false, resource, true);
    }

    /// <summary>Only a standing kitchen can emit cooking smoke.</summary>
    /// <param name="facilityId">Kitchen facility.</param>
    /// <param name="active">Whether production is running.</param>
    internal void SetCooking(int facilityId, bool active)
    {
        if (facilityRepairs.TryGetValue(facilityId, out var repair))
            repair.SetCooking(active && !buildingRepairs.ContainsKey(Config.Excel.facilityConfig[facilityId].BuildingId));
    }

    /// <summary>Build one action per unlocked recipe.</summary>
    /// <param name="facility">Selected service.</param>
    /// <param name="recipes">Recipe task identifiers.</param>
    /// <param name="order">Order handler.</param>
    /// <param name="close">Dismiss handler.</param>
    /// <param name="trade">Submit a catalog transaction.</param>
    public void ShowRecipes(Config.Facility facility, int[] recipes, Func<int, bool> order, Action close,
        Action<TaskOperation, int> trade, Action<HeroDeath> restore, Action<Config.Death> acquire)
    {
        UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud);
        string title = facility.ID == healerId ? facility.NpcName : facility.Name;
        visit = hud.CreateNpcVisit(facility.Function, CommonText.GetConfigured(title), close);
        if (TalentRules.StationOffers(facility.ID).Any())
        {
            hiring = new UIHire(hud, visit, facility.ID, close, trade);

            return;
        }

        var rules = TownProducts.current;
        if (facility.ID == rules.shop || rules.Menu(facility.ID).Length > 0)
        {
            counter = new UIProductCounter(hud, visit, facility.ID, close, trade);

            return;
        }

        if (Config.Excel.workshopConfig.TryGetValue(facility.ID, out var catalog))
        {
            var business = tradeRoute.businesses.First(shop => shop.facilityId == facility.ID);
            FrameRateDisplay.settlementVisible = true;
            workshop = new UIWorkshop(hud, visit, catalog, business, close);

            return;
        }

        if (facility.ID == healerId)
        {
            revival = new UIRevive(hud, visit, close, restore, acquire);

            return;
        }

        for (int i = 0; i < recipes.Length; i++)
        {
            int id = recipes[i];
            float x = (i % 2 - (recipes.Length == 1 ? 0 : 0.5f)) * 420;
            float y = (i / 2 - (recipes.Length > 2 ? 0.5f : 0f)) * 240 + 48;
            var position = new Vector2(x, y);
            var button = VisitButton(visit, "ProductionRecipe_" + id, position, Config.Excel.taskConfig[id].Condition);
            button.onClick.AddListener(() =>
            {
                hud.purchaseOrigin = hud.transform.InverseTransformPoint(button.transform.position);
                order(id);
            });
            recipeLabels.Add(id, ActionLabel(button));
        }

        var exit = VisitButton(visit, "CloseVisit", new Vector2(0, -267), "Dismiss");
        ActionLabel(exit).text = "离开";
        exit.onClick.AddListener(() => close());
    }

    /// <summary>Advance the active row without rebuilding the counter.</summary>
    internal void UpdateProductionProgress()
    {
        counter?.UpdateProgress();
    }

    /// <summary>Show stock, costs and the time to the next delivery.</summary>
    /// <param name="master">Authoritative inventory.</param>
    /// <param name="count">Pending orders.</param>
    /// <param name="seconds">Next delivery countdown.</param>
    public void RefreshRecipes(MasterEntity master, int count, int seconds)
    {
        if (hiring != null)
        {
            hiring.Refresh(master);

            return;
        }

        if (counter != null)
        {
            counter.Refresh(master);

            return;
        }

        foreach (var pair in recipeLabels)
        {
            var task = Config.Excel.taskConfig[pair.Key];
            var recipe = TaskParameters.Read(pair.Key);
            var item = task.Rewards.First();
            var action = task.Condition == "PurchaseItem" ? "购买" : "制作";
            var costs = recipe.costs.Select(cost => CommonText.Get(cost.id) + " " + cost.number
                + " / 持有 " + master.GetResourceValue(cost.id));
            string label = action + CommonText.Get(item.Id) + "  库存 " + master.GetResourceValue(item.Id);
            label += "\n" + string.Join("  ", costs);
            if (recipe.duration > 0)
                label += count > 0 ? $"\n排队 {count}  剩余 {seconds}秒" : $"\n耗时 {recipe.duration}秒";

            pair.Value.text = label;
        }
    }

    /// <summary>Release all controls for this visit.</summary>
    public void HideRecipes()
    {
        if ((counter != null || revival != null || hiring != null || stock != null || workshop != null)
            && UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
            clock.SetVisible(true);

        if (stock != null || workshop != null)
            FrameRateDisplay.settlementVisible = false;

        workshop?.Close();
        workshop = null;
        stock = null;
        revival = null;
        hiring = null;
        counter = null;
        recipeLabels.Clear();
        visit.SetActive(false);
        UnityEngine.Object.Destroy(visit);
        visit = null;
    }

    /// <summary>Create a container on the portrait HUD.</summary>
    /// <param name="name">Visit identity.</param>
    /// <param name="height">Normalized vertical anchor.</param>
    /// <returns>Container for the visit actions.</returns>
    private GameObject CreateVisit(string name, float height)
    {
        UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud);
        var panel = new GameObject(name, typeof(RectTransform));
        panel.transform.SetParent(hud.transform, false);
        var root = (RectTransform)panel.transform;
        root.anchorMin = root.anchorMax = new Vector2(0.5f, height);

        return panel;
    }

    /// <summary>Reuse the facility button prefab and label.</summary>
    /// <param name="panel">Owner of the action.</param>
    /// <param name="name">Action name.</param>
    /// <param name="position">Local offset.</param>
    /// <param name="action">Task condition or visit action used to choose the icon.</param>
    /// <returns>Created action.</returns>
    private Button VisitButton(GameObject panel, string name, Vector2 position, string action)
    {
        var template = repairWidgetTemplate.transform.Find("RoundRepair").GetComponent<Button>();
        var button = UnityEngine.Object.Instantiate(template, panel.transform, false);
        button.name = name;
        ((RectTransform)button.transform).anchoredPosition = position;
        ShowActionIcon(button, action);

        var label = ActionLabel(button);
        label.font = panel.GetComponentInParent<UIHome>().GetComponentInChildren<Text>(true).font;
        label.rectTransform.sizeDelta = new Vector2(402, 180);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        if (panel == visit)
            label.rectTransform.anchoredPosition = Vector2.down * 56f;

        button.gameObject.SetActive(true);

        return button;
    }
}
