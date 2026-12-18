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

    /// <summary>Current slot order.</summary>
    private ItemData[] items;

    /// <summary>Current capacity label.</summary>
    private string capacity;

    /// <summary>Resource credited by the starter gear.</summary>
    public int resourceId => int.Parse(Excel.propConstById(Excel.CONST_DISMANTLE_RESOURCE).Value);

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
        foreach (var tab in tabs)
            tab.interactable = tab != selectedTab;
    }

    /// <summary>Grow the grid only when capacity increases.</summary>
    public void Show(BagEntity bag)
    {
        items = bag.items.Select(item => item.Capture()).ToArray();
        capacity = items.Length + "/" + bag.capacity;
        while (slots.Count < bag.capacity)
        {
            var slot = Instantiate(template, template.transform.parent);
            slot.gameObject.SetActive(true);
            slots.Add(slot);
        }

        for (int i = 0; i < packs.Length; i++)
            page.Present(packs[i], i < bag.packs.Count ? bag.packs[i].Capture() : null, false, true);

        SetResolve(false);
        Refresh();
    }

    /// <summary>Bind all visible items after a sort or committed update.</summary>
    private void Refresh()
    {
        for (int i = 0; i < slots.Count; i++)
            page.Present(slots[i], i < items.Length ? items[i] : null);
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
