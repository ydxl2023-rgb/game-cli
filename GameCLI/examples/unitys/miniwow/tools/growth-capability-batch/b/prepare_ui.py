from pathlib import Path
import difflib,json
root=Path.cwd();out=root/'tools/growth-capability-batch/b';candidate=out/'candidate'
def update(rel,old,new):
 p=candidate/rel;s=p.read_text(encoding='utf8');assert old in s,rel+' missing '+old[:80];p.write_text(s.replace(old,new,1),encoding='utf8')
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs'
update(rel,'/// <summary>Displays recipes, saved equipment and the recruited hero.</summary>', '''/// <summary>Requests a forge upgrade from the level actually displayed by this page.</summary>
public sealed class ReqBlacksmithUpgrade : UIRequestEvent
{
    /// <summary>Committed input level captured by the displayed original building panel.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Closes only the already committed forge upgrade result.</summary>
public sealed class ReqBlacksmithUpgradeClose : UIRequestEvent { }

/// <summary>Displays recipes, saved equipment and the recruited hero.</summary>''')
update(rel,'        vm.RepairVisible = village.buildings.Level(setting.ID) == 0;', '''        vm.DisplayedLevel = village.buildings.Level(setting.ID);
        vm.BuildingTitle = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_LEVEL, vm.DisplayedLevel);
        vm.RepairVisible = vm.DisplayedLevel == 0;
        var tasks = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var requirement = village.GetBuildingUpgradeRequirement(setting.ID, tasks);
        int nextLevelId = setting.ID * 1000 + vm.DisplayedLevel + 1;
        bool nextExists = Config.Excel.homeBuildingLevelConfig.ContainsKey(nextLevelId);
        vm.UpgradeVisible = !vm.RepairVisible && nextExists;
        vm.UpgradeAvailable = vm.UpgradeVisible && requirement == null;
        vm.UpgradeRequirementVisible = vm.UpgradeVisible && requirement != null;
        vm.UpgradeRequirement = string.Empty;
        vm.UpgradeCost = string.Join(" / ", Config.Excel.homeBuildingCostConfig.Values
            .Where(row => row.LevelID == nextLevelId).OrderBy(row => row.ID).Select(row => row.Amount.ToString()));
        if (requirement != null)
            vm.UpgradeRequirement = requirement.Type == (int)HomeBuildingConditionType.PassedBoss
                ? CommonText.Get(Config.Excel.TEXT_BUILDING_BOSS_REQUIREMENT, requirement.Value)
                : CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT, requirement.Value);''')
update(rel,'        vm.CollectClick = OnCollectClick;', '        vm.CollectClick = OnCollectClick;\n        vm.UpgradeClick = OnUpgradeClick;')
update(rel,'    /// <summary>Requests collection of earned income.</summary>', '''    /// <summary>Requests the displayed upgrade without spending in the view.</summary>
    /// <param name="button">Original upgrade control.</param>
    /// <returns>Whether this fresh intention was dispatched.</returns>
    private bool OnUpgradeClick(Button button)
    {
        if (!vm)
            return false;

        return Send(new ReqBlacksmithUpgrade { expectedLevel = vm.DisplayedLevel });
    }

    /// <summary>Requests collection of earned income.</summary>''')
rel='client/Assets/Scripts/Systems/Blacksmith/VM/VMBlacksmith.cs'
update(rel,'    /// <summary>Displays or submits entries.</summary>', '''    /// <summary>Committed input level displayed by the original building panel.</summary>
    public int DisplayedLevel
    { get; set; }

    /// <summary>Displays or submits entries.</summary>''')
# Append bindings to preserve existing Metadata field indices.
p=candidate/rel;s=p.read_text(encoding='utf8');pos=s.rfind('}')
s=s[:pos]+'''    /// <summary>Original building title including its actual committed level.</summary>
    [Binding(typeof(SyncText))]
    string buildingTitle;

    /// <summary>Whether another configured forge level exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original cost and upgrade control shown when prerequisites are met.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeAvailable;

    /// <summary>Original requirement region shown when prerequisites are unmet.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeRequirementVisible;

    /// <summary>Actual next-level cost from the existing shared building source table.</summary>
    [Binding(typeof(SyncText))]
    string upgradeCost;

    /// <summary>First actual unmet requirement of the displayed next level.</summary>
    [Binding(typeof(SyncText))]
    string upgradeRequirement;

    /// <summary>Requests upgrading the displayed current level.</summary>
    [Binding]
    ButtonClick upgradeClick;
'''+s[pos:];p.write_text(s,encoding='utf8')
rel='client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs'
update(rel,'        Subscribe<ReqBlacksmithCancel>(OnCancel);', '''        Subscribe<ReqBlacksmithCancel>(OnCancel);
        Subscribe<ReqBlacksmithUpgrade>(OnUpgrade);
        Subscribe<ReqBlacksmithUpgradeClose>(OnUpgradeClose);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);''')
update(rel,'    /// <summary>Handles the page back intention.</summary>', '''    /// <summary>Forwards a displayed forge upgrade to the unique village transaction owner.</summary>
    /// <param name="message">Displayed input level captured by the actual original control.</param>
    private void OnUpgrade(ReqBlacksmithUpgrade message)
    {
        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested {
            buildingId = 60002,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Shows the original new-formula result only after a successful forge commit.</summary>
    /// <param name="message">Exact successful transaction output.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        if (message.buildingId == 60002)
            OpenUpgradeResult(message);
    }

    /// <summary>Opens the framework-owned result using the already committed level pair.</summary>
    /// <param name="result">Immutable successful building output.</param>
    /// <returns>Whether the asynchronous page request was accepted.</returns>
    private bool OpenUpgradeResult(HomeBuildingUpgraded result)
    {
        if (!IsActive())
            return false;

        UISystem.GetSingleton().OpenWidget<UIBlacksmithUpgrade>(widget =>
        {
            if (widget)
                widget.Invalidate(result.previousLevel, result.level);
        });

        return true;
    }

    /// <summary>Displays a real unchanged transaction result without granting or reverting resources.</summary>
    /// <param name="message">Rejected building request.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        if (message.buildingId == 60002 && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            page.ShowFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
    }

    /// <summary>Closes only the original forge upgrade result.</summary>
    /// <param name="message">Completed-result background intention.</param>
    private void OnUpgradeClose(ReqBlacksmithUpgradeClose message)
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIBlacksmithUpgrade)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Handles the page back intention.</summary>''')
update(rel,'            typeof(UIBlacksmithConfirm),\n            typeof(UIBlacksmith)','            typeof(UIBlacksmithUpgrade),\n            typeof(UIBlacksmithConfirm),\n            typeof(UIBlacksmith)')
# Generate UI delta relative to core candidate, including shared additions kept separate.
paths=['client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs','client/Assets/Scripts/Systems/Blacksmith/VM/VMBlacksmith.cs','client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs']
patch=''.join(''.join(difflib.unified_diff((out/'base'/rel).read_text(encoding='utf8').splitlines(True),(candidate/rel).read_text(encoding='utf8').splitlines(True),fromfile='a/'+rel,tofile='b/'+rel)) for rel in paths)
(out/'blacksmith-ui.patch').write_text(patch,encoding='utf8');print('Prepared forge UI and committed result handlers')
