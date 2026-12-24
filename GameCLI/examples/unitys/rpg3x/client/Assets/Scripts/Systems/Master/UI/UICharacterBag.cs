using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared bag cells, installed packs and explicit batch dismantling.</summary>
public sealed class UICharacterBag : MonoBehaviour
{
    /// <summary>Inactive original slot template.</summary>
    public UIItemSlot template;

    /// <summary>Expansion pack anchors.</summary>
    public UIItemSlot[] packs;

    /// <summary>Capacity or batch selection totals.</summary>
    public Text count;

    /// <summary>Group by part and score.</summary>
    public Button sort;

    /// <summary>Enter batch mode.</summary>
    public Button resolve;

    /// <summary>Discard the selection.</summary>
    public Button cancel;

    /// <summary>Select all eligible items.</summary>
    public Button selectAll;

    /// <summary>Confirm selected items.</summary>
    public Button confirm;

    /// <summary>Original category buttons.</summary>
    public Button[] tabs;

    /// <summary>Default bag toolbar.</summary>
    public GameObject normal;

    /// <summary>Dismantling toolbar.</summary>
    public GameObject batch;

    /// <summary>Owner of the shared item detail view.</summary>
    private UICharacter page;

    /// <summary>Reusable item cells.</summary>
    private readonly List<UIItemSlot> slots = new List<UIItemSlot>();

    /// <summary>Selected instances indexed by GUID.</summary>
    private readonly Dictionary<string, ItemData> selected = new Dictionary<string, ItemData>();

    /// <summary>Shared inventory and village balances.</summary>
    private MasterEntity master;

    /// <summary>Keep the current category while changing heroes.</summary>
    private BagCategory category;

    /// <summary>Current slot order.</summary>
    private ItemData[] items;

    /// <summary>Current capacity label.</summary>
    private string capacity;

    /// <summary>Whether clicking an item toggles selection.</summary>
    public bool resolving => batch.activeSelf;

    /// <summary>Install the shared window's bag commands.</summary>
    public void Bind(UICharacter owner)
    {
        page = owner;
        foreach (var tab in tabs)
            tab.onClick.AddListener(() => SelectTab(tab));

        SelectTab(tabs[0]);
        sort.onClick.AddListener(() =>
        {
            items = items.OrderBy(item => Excel.itemConfig[item.propId].PartType)
                .ThenByDescending(EquipmentSystem.Score).ThenBy(item => item.propId).ToArray();
            Refresh();
        });
        resolve.onClick.AddListener(() => SetResolve(true));
        cancel.onClick.AddListener(() => SetResolve(false));
        selectAll.onClick.AddListener(() =>
        {
            selected.Clear();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].resolvePrice != null)
                    Toggle(slots[i], items[i]);
            }
        });
        confirm.onClick.AddListener(() => page.Submit(BagAction.Resolve, selected.Keys.ToArray()));
    }

    /// <summary>Apply the original selected button sprite.</summary>
    private void SelectTab(Button selectedTab)
    {
        category = (BagCategory)(System.Array.IndexOf(tabs, selectedTab) + 1);
        foreach (var tab in tabs)
            tab.interactable = tab != selectedTab;

        page.detail.SetActive(false);
        if (master)
        {
            SetResolve(false);
            Refresh();
            var scroll = template.GetComponentInParent<ScrollRect>(true);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    /// <summary>Use the original capacity for loose items and packs only.</summary>
    public void Show(MasterEntity player)
    {
        master = player;
        var bag = player.bag;
        items = bag.GetItems(BagCategory.Equipment).Select(item => item.Capture()).ToArray();
        capacity = bag.items.Count + "/" + bag.capacity;

        for (int i = 0; i < packs.Length; i++)
            page.Present(packs[i], i < bag.packs.Count ? bag.packs[i].Capture() : null, false, true);

        SetResolve(false);
        Refresh();
    }

    /// <summary>Reuse the original item grid for all categories.</summary>
    private UIItemSlot Cell(int index, ItemData item = null)
    {
        if (index == slots.Count)
            slots.Add(Instantiate(template, template.transform.parent));

        var cell = slots[index];
        cell.gameObject.SetActive(true);
        cell.transform.Find("Icon").GetComponent<Image>().overrideSprite = null;
        page.Present(cell, item);

        return cell;
    }

    /// <summary>Equipment operations never act on other categories.</summary>
    private void Refresh()
    {
        bool equipment = category == BagCategory.Equipment;
        sort.gameObject.SetActive(equipment);
        resolve.gameObject.SetActive(equipment);
        foreach (var pack in packs)
            pack.gameObject.SetActive(equipment);

        int index = 0;
        if (equipment)
        {
            foreach (var item in items)
                Cell(index++, item);

            count.text = capacity;
        }
        else
        {
            index = ShowStock();
            count.text = index + " 格";
        }

        int size = equipment ? master.bag.capacity : System.Math.Max(BagEntity.baseCapacity, index);
        while (index < size)
            Cell(index++);

        for (; index < slots.Count; index++)
            slots[index].gameObject.SetActive(false);
    }

    /// <summary>List only owned items and balances on the selected page.</summary>
    private int ShowStock()
    {
        int index = 0;
        if (category == BagCategory.Food || category == BagCategory.Medicine)
            index = ShowProducts();

        var balances = master.GetResources();
        foreach (var entry in master.bag.GetItems(category))
        {
            balances.TryGetValue(entry.configurationId, out long held);
            balances[entry.configurationId] = held + entry.number;
        }

        foreach (var balance in balances)
        {
            if (balance.Value <= 0 || !Excel.itemConfig.TryGetValue(balance.Key, out var item)
                || item.BagCategory != (int)category)
                continue;

            string text = CommonText.GetLegacy(item.Name) + " ×" + balance.Value;
            foreach (int amount in BagEntity.Stacks(balance.Value, BagEntity.StackLimit(item)))
            {
                var slot = Cell(index++);
                slot.vm.Icon = UICharacter.ItemIcon(item);
                PresentStock(slot, null, amount.ToString(), text);
            }
        }

        return index;
    }

    /// <summary>Products and ingredients share the exact balances used at the counters.</summary>
    private int ShowProducts()
    {
        int index = 0;
        UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud);
        var rules = TownProducts.current;
        var products = category == BagCategory.Food ? rules.foods : rules.medicines;
        foreach (var product in products)
        {
            long amount = master.GetResourceValue(product.bagId);
            if (amount == 0)
                continue;

            var costs = product.costs.Select(cost => rules.Ingredient(cost.id).name + " ×" + cost.number);
            string title = product.name + "　持有 " + amount;
            string recipe = "配方　" + string.Join("、", costs);
            string text = title + "\n" + recipe + "\n" + TownProducts.Describe(product);
            foreach (int size in BagEntity.Stacks(amount, product.stackLimit))
                PresentStock(Cell(index++), hud.Delivery(product.id).icon, size.ToString(), text);
        }

        foreach (var part in rules.materials)
        {
            long amount = master.GetResourceValue(part.id);
            if (amount == 0 || !products.Any(product => product.costs.Any(cost => cost.id == part.id)))
                continue;

            string text = $"{part.name}　持有 {amount}{part.unit}\n用途　{rules.Uses(part.id)}";
            foreach (int size in BagEntity.Stacks(amount, part.stackLimit))
                PresentStock(Cell(index++), hud.Delivery(part.id).icon, size.ToString(), text);
        }

        return index;
    }

    /// <summary>Use the shared delivery artwork without replacing the equipment sprite binding.</summary>
    private void PresentStock(UIItemSlot slot, Sprite icon, string amount, string text)
    {
        slot.vm.IconVisible = true;
        slot.vm.Text = amount;
        if (icon)
            slot.transform.Find("Icon").GetComponent<Image>().overrideSprite = icon;

        var button = slot.GetComponent<Button>();
        button.interactable = true;
        button.onClick.AddListener(() => page.InspectStock(text));
    }

    /// <summary>Cancel any selection when changing hero or leaving batch mode.</summary>
    private void SetResolve(bool active)
    {
        selected.Clear();
        foreach (var cell in slots)
        {
            if (cell.vm)
                cell.vm.Select = false;
        }

        normal.SetActive(!active);
        batch.SetActive(active);
        count.horizontalOverflow = active ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        count.text = active ? "选择要分解的装备" : capacity;
        confirm.interactable = false;
    }

    /// <summary>Show total expected return before confirmation.</summary>
    public void Toggle(UIItemSlot cell, ItemData item)
    {
        if (!selected.Remove(item.guid))
            selected.Add(item.guid, item);

        cell.vm.Select = selected.ContainsKey(item.guid);
        confirm.interactable = selected.Count > 0;
        count.text = "已选 " + selected.Count + " 件   晶石 +" + selected.Values.Sum(value => value.resolvePrice.number);
    }
}
