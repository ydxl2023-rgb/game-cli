from pathlib import Path
root=Path.cwd();out=root/'tools/growth-capability-batch/b';candidate=out/'candidate';base=out/'base'
def ensure(rel):
 if not (candidate/rel).exists():
  for folder in [candidate,base]:p=folder/rel;p.parent.mkdir(parents=True,exist_ok=True);p.write_text((root/rel).read_text(encoding='utf8'),encoding='utf8')
def update(rel,old,new):
 ensure(rel);p=candidate/rel;s=p.read_text(encoding='utf8');assert old in s,rel+':'+old[:50];p.write_text(s.replace(old,new,1),encoding='utf8')
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs'
update(rel,'    /// <summary>Selected presentation tab, independent of saved game data.</summary>', '''    /// <summary>Original affordability glow released with its page-owned render surface.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeGlow;

    /// <summary>Original successful-upgrade emitters released after completion or page closure.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeEffect;

    /// <summary>Selected presentation tab, independent of saved game data.</summary>''')
update(rel,'        production = null;\n\n        base.Deactive();','        production = null;\n        upgradeGlow.gameObject.SetActive(false);\n        upgradeEffect.gameObject.SetActive(false);\n\n        base.Deactive();')
update(rel,'        vm.UpgradeCost = string.Join(" / ", Config.Excel.homeBuildingCostConfig.Values','        upgradeGlow.gameObject.SetActive(vm.UpgradeAvailable\n            && Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == nextLevelId)\n                .All(row => village.Count(row.ItemID) >= row.Amount));\n        vm.UpgradeCost = string.Join(" / ", Config.Excel.homeBuildingCostConfig.Values')
update(rel,'    /// <summary>Plays the recovered one-second post-commit forge duration.</summary>', '''    /// <summary>Plays only the actual original successful-upgrade particle hierarchy.</summary>
    public void PlayUpgrade()
    {
        upgradeEffect.Play();
    }

    /// <summary>Plays the recovered one-second post-commit forge duration.</summary>''')
rel='client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs'
update(rel,'        if (message.buildingId == 60002)\n            OpenUpgradeResult(message);','''        if (message.buildingId == 60002)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
                page.PlayUpgrade();

            OpenUpgradeResult(message);
        }''')
rel='client/Assets/Scripts/Common/ConsumablePagePresentation.cs'
update(rel,'    /// <summary>Original selectable product card.</summary>', '''    /// <summary>Original affordability glow whose surface follows this page's visible lifetime.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeGlow;

    /// <summary>Original one-shot successful-upgrade presentation.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeEffect;

    /// <summary>Original selectable product card.</summary>''')
update(rel,'        upgradeButton.interactable = true;','''        upgradeButton.interactable = true;
        upgradeGlow.gameObject.SetActive(!blocked
            && Config.Excel.homeBuildingLevelConfig.ContainsKey(level.ID + 1)
            && Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == level.ID + 1)
                .All(row => village.Count(row.ItemID) >= row.Amount));''')
update(rel,'    /// <summary>Installs the product selection interaction.</summary>', '''    /// <summary>Plays the original successful-upgrade effect without changing its already committed result.</summary>
    public void PlayUpgrade()
    {
        upgradeEffect.Play();
    }

    /// <summary>Installs the product selection interaction.</summary>''')
rel='client/Assets/Scripts/Systems/Hospital/UI/UIHomeHospital.cs'
update(rel,'    /// <summary>Displays a real transaction rejection.</summary>', '''    /// <summary>Reports the actual upgrade outcome through this page's existing feedback region.</summary>
    /// <param name="succeeded">Whether the unique village owner committed the upgrade.</param>
    public void ShowUpgrade(bool succeeded)
    {
        if (!vm)
            return;

        vm.Feedback = CommonText.Get(succeeded
            ? Config.Excel.TEXT_BUILDING_UPGRADE_SUCCESS : Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
        if (succeeded)
            presentation.PlayUpgrade();
    }

    /// <summary>Displays a real transaction rejection.</summary>''')
rel='client/Assets/Scripts/Systems/Hospital/HospitalSystem.cs'
update(rel,'        Subscribe<HomeVillageChanged>(OnVillageChanged);','''        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);''')
update(rel,'    /// <summary>Refreshes the task panel after progression or reward changes.</summary>', '''    /// <summary>Plays the original page feedback only for an actually committed hospital upgrade.</summary>
    /// <param name="message">Exact committed building output.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (message.buildingId == home.village.configuration.BuildingID
            && UISystem.GetSingleton().TryGetWidget<UIHomeHospital>(out var page))
            page.ShowUpgrade(true);
    }

    /// <summary>Shows an unchanged hospital after the unique transaction owner rejected an upgrade.</summary>
    /// <param name="message">Exact rejected building identity.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (message.buildingId == home.village.configuration.BuildingID
            && UISystem.GetSingleton().TryGetWidget<UIHomeHospital>(out var page))
            page.ShowUpgrade(false);
    }

    /// <summary>Refreshes the task panel after progression or reward changes.</summary>''')
# Same VM list instance is retained, so repeated projection does not register another container listener.
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmithUpgrade.cs'
update(rel,'        vm.Recipes = entries;', '''        if (vm.Recipes == null)
            vm.Recipes = entries;
        else
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (index == vm.Recipes.Count)
                    vm.Recipes.Add(entries[index]);
                else
                {
                    vm.Recipes[index].Icon = entries[index].Icon;
                    vm.Recipes[index].QualityFrame = entries[index].QualityFrame;
                    vm.Recipes[index].Tier = entries[index].Tier;
                }
            }

            while (vm.Recipes.Count > entries.Count)
                vm.Recipes.RemoveAt(vm.Recipes.Count - 1);
        }''')
for p in candidate.rglob('*.cs'):
 s=p.read_text(encoding='utf-8-sig').replace('    string equipmentTier;\n    ///','    string equipmentTier;\n\n    ///').replace('    string tier;\n    ///','    string tier;\n\n    ///');p.write_text(s,encoding='utf8')
print('Prepared source effects lifecycle and hospital outcome projection')
