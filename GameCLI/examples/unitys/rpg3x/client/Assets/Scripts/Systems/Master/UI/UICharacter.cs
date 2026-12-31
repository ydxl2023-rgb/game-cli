using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Combines the selected roster entry and shared inventory without owning either.</summary>
[Config("Assets/Data/Widgets/Character/UICharacter.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UICharacter : UIWidget<VMCharacter>
{
    /// <summary>Only the village chief is eligible for the introductory lessons.</summary>
    internal bool chiefSelected => hero != null && hero.heroId == master.mainHeroId;

    /// <summary>Original talent entry on the character sheet.</summary>
    internal RectTransform talentEntry { get; private set; }

    /// <summary>Hero selection and appearance.</summary>
    public UICharacterInfo info;

    /// <summary>Shared item grid.</summary>
    public UICharacterBag inventory;

    /// <summary>Modal item card.</summary>
    public GameObject detail;

    /// <summary>Selected item description.</summary>
    public Text description;

    /// <summary>Contextual item action.</summary>
    public Button action;

    /// <summary>Close the item card.</summary>
    public Button dismiss;

    /// <summary>Owner of the shared bag and roster.</summary>
    private MasterEntity master;

    /// <summary>Selected hero snapshot.</summary>
    private HeroData hero;

    /// <summary>Last submitted action.</summary>
    private BagAction operation;

    /// <summary>Keep the selected hero and preview while new rewards arrive.</summary>
    /// <param name="rewards">Server-owned gains.</param>
    public void RefreshProgress(KillRewards rewards)
    {
        var entity = master.GetHero(hero.heroId);
        if (hero.level != entity.level)
        {
            hero = entity.Capture();
            info.ShowStats(entity);
        }

        if (rewards.bag != null || rewards.lootBalances.Count > 0)
            inventory.Show(master);

        if (!IsInvoking(nameof(ClearResult)))
            ClearResult();
    }

    /// <summary>Update only the hero whose tree was edited.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    public void RefreshTalent(int id)
    {
        if (hero.heroId == id)
            Select(id);
    }

    /// <summary>Connect commands once per page.</summary>
    protected override bool Bind()
    {
        vm.CloseClick = button =>
        {
            MasterSystem.CloseCharacter();

            return true;
        };
        talentEntry = (RectTransform)GetComponent<Metadata>().metadatas.Find(value => value.name == "talentClick").targets[0].transform;
        vm.TalentClick = button => Send(new ReqOpenTalent { heroId = hero.heroId });
        vm.WearClick = button =>
        {
            if (EquipmentSystem.Recommend(hero, master.bag.Capture()).Any())
                return Submit(BagAction.WearBest);

            NotifyResult("没有更好的装备");

            return false;
        };
        dismiss.onClick.AddListener(() => detail.SetActive(false));
        inventory.Bind(this);

        return true;
    }

    /// <summary>Bind owned heroes, keeping preview selection separate from the Home actor.</summary>
    public void Show(MasterEntity player)
    {
        master = player;
        info.Bind(player.GetUnlockHeros(), Select);
        Select(master.mainHeroId);
    }

    /// <summary>Refresh both panes against the same hero snapshot.</summary>
    private void Select(int id)
    {
        var entity = master.GetHero(id);
        hero = entity.Capture();
        info.Show(entity, hero, this);
        inventory.Show(master);
        detail.SetActive(false);
        ClearResult();
    }

    /// <summary>Resolve an original item icon for the shared slot.</summary>
    internal static string ItemIcon(Config.Item config)
    {
        return "Assets/Data/Widgets/Character/Icons/"
            + System.IO.Path.GetFileName(config.Icon).ToLowerInvariant() + ".png";
    }

    /// <summary>Apply the shared slot bindings to worn, loose and pack instances.</summary>
    public void Present(UIItemSlot slot, ItemData item, bool worn = false, bool pack = false)
    {
        if (!slot.vm)
            slot.Ref(new VMItemSlot());

        var model = slot.vm;
        var button = slot.GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.interactable = item != null && !pack;
        model.IconVisible = item != null && !string.IsNullOrEmpty(Config.Excel.itemConfig[item.propId].Icon);
        model.Select = false;
        model.Locked = pack && item == null;
        model.Arrow = false;
        model.Text = string.Empty;
        model.Amount = 0;
        model.Edge = Color.white;
        slot.GetComponent<CanvasGroup>().alpha = 1;
        if (item != null)
        {
            var config = Config.Excel.itemConfig[item.propId];
            model.type = config.PartType;
            if (model.IconVisible)
                model.Icon = ItemIcon(config);

            model.Text = item.number > 1 ? item.number.ToString() : config.Type == 2 ? "+" + config.Value : "";
            model.Arrow = !worn && EquipmentSystem.Improves(hero, item);
            if (!worn && config.PartType > 0 && !EquipmentSystem.CanWear(hero, item))
                slot.GetComponent<CanvasGroup>().alpha = 0.5f;

            button.onClick.AddListener(() => Inspect(slot, item, worn));
        }
    }

    /// <summary>Inspect a stack or recipe without offering an equipment action.</summary>
    internal void InspectStock(string text)
    {
        action.gameObject.SetActive(false);
        description.text = text;
        detail.SetActive(true);
    }

    /// <summary>Inspect without moving a slot. Batch selection never opens the detail card.</summary>
    private void Inspect(UIItemSlot slot, ItemData item, bool worn)
    {
        if (inventory.resolving)
        {
            if (!worn && item.resolvePrice != null)
                inventory.Toggle(slot, item);

            return;
        }

        var config = Config.Excel.itemConfig[item.propId];
        bool pack = config.Type == 2;
        action.gameObject.SetActive(pack || config.PartType != 0);
        if (!pack && config.PartType == 0)
        {
            description.text = CommonText.GetLegacy(config.Name) + " ×" + item.number;
            detail.SetActive(true);
            return;
        }

        var intent = pack ? BagAction.Expand : worn ? BagAction.Remove : BagAction.Wear;
        bool allowed = pack ? master.bag.packs.Count < BagEntity.packSlots
            : worn ? master.bag.items.Count < master.bag.capacity : EquipmentSystem.CanWear(hero, item);
        string stats = string.Join("   ", item.mainAttrs.Concat(item.viceAttrs)
            .Select(value => UICharacterInfo.Attribute((UnitProperty)value.attrId) + " +" + value.value));
        description.text = (pack ? "扩容背包" : CommonText.GetLegacy(config.Name)) + "\n" + (pack
            ? "安装后永久增加 " + config.Value + " 格背包容量"
            : stats + $"\n装备评分  {EquipmentSystem.Score(item):0.##}    耐久 {item.durability}%");
        action.interactable = allowed;
        action.GetComponentInChildren<Text>().text = allowed
            ? pack ? "扩容" : worn ? "卸下" : "穿戴"
            : pack ? "已满" : worn ? "背包已满" : "不可穿戴";
        action.onClick.RemoveAllListeners();
        action.onClick.AddListener(() => Submit(intent, item.guid));
        detail.SetActive(true);
    }

    /// <summary>Deliver inventory and equipment intentions to their respective systems.</summary>
    public bool Submit(BagAction intent, params string[] ids)
    {
        operation = intent;
        ReqBagAction command = intent == BagAction.Resolve || intent == BagAction.Expand
            ? new ReqBagAction() : new ReqEquipment();
        command.heroId = hero.heroId;
        command.action = intent;
        command.items = ids;

        return Send(command);
    }

    /// <summary>Display only acknowledged updates.</summary>
    public void OnResult(bool success)
    {
        if (success)
        {
            Select(hero.heroId);
            NotifyResult(operation switch
            {
                BagAction.Expand => "背包已扩容至 " + master.bag.capacity + " 格",
                BagAction.Remove => "已卸下装备",
                BagAction.Resolve => "分解完成，材料已入库",
                _ => "装备已更新"
            });
        }
        else
            NotifyResult("操作未完成，请重新选择");
    }

    /// <summary>Keep the original header clear between actions.</summary>
    private void NotifyResult(string message)
    {
        CancelInvoke(nameof(ClearResult));
        vm.Status = message;
        Invoke(nameof(ClearResult), 1.5f);
    }

    /// <summary>Restore the current hero's progress after temporary action feedback.</summary>
    private void ClearResult()
    {
        var entity = master.GetHero(hero.heroId);
        int key = Config.Excel.characterConfig[entity.configurationId].Attr + entity.level;
        string progress = Config.Excel.attrConfig.ContainsKey(key + 1)
            ? $"经验  {entity.experience} / {Config.Excel.attrConfig[key].MaxExp}" : "已达满级";
        vm.Status = $"{progress}　饱食度 {entity.satiety}/{entity.satietyMax}";
    }
}

/// <summary>Home hero button.</summary>
public sealed class ReqOpenCharacter : UIRequestEvent
{
}
