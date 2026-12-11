from pathlib import Path
import difflib,json
root=Path.cwd();out=root/'tools/growth-capability-batch/b';base=out/'base';candidate=out/'candidate'
paths=['client/Assets/Scripts/Systems/Building/BuildingEntity.cs','client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs','client/Assets/Scripts/Systems/Home/HomeSystem.Settlement.cs','client/Assets/Scripts/Common/ConsumablePagePresentation.cs','client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs','client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs','client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs','client/Assets/Scripts/Systems/Blacksmith/VM/VMBlacksmith.cs']
for rel in paths:
 for folder in [base,candidate]:
  p=folder/rel;p.parent.mkdir(parents=True,exist_ok=True);p.write_text((root/rel).read_text(encoding='utf8'),encoding='utf8')
def update(rel,old,new):
 p=candidate/rel;s=p.read_text(encoding='utf8');assert old in s,rel+' missing '+old[:80];p.write_text(s.replace(old,new,1),encoding='utf8')
rel=paths[0]
update(rel,'    GuildLevel = 7','    GuildLevel = 7,\n    /// <summary>The authoritative stage-clear collection includes the required boss.</summary>\n    PassedBoss = 8')
update(rel,'/// <param name="tasks">Authoritative chapter reward receipts.</param>','/// <param name="tasks">Authoritative chapter reward receipts.</param>\n    /// <param name="passedStages">Authoritative committed stage clears, without a second pass ledger.</param>')
update(rel,'TaskCollectionEntity tasks)\n    {\n        int nextLevel','TaskCollectionEntity tasks, IReadOnlyCollection<int> passedStages)\n    {\n        int nextLevel')
update(rel,'                default:\n                    throw new NotSupportedException("Unsupported building upgrade condition:', '                case HomeBuildingConditionType.PassedBoss:\n                    if (!passedStages.Contains(condition.Value))\n                        return condition;\n                    break;\n                default:\n                    throw new NotSupportedException("Unsupported building upgrade condition:')
rel=paths[1]
update(rel,'    /// <summary>Commits an available building upgrade with its original costs.</summary>', '''    /// <summary>Evaluates an upgrade against the unique committed task and stage-clear inputs.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="tasks">Authoritative task receipts.</param>
    /// <returns>The first unmet configured requirement, or null.</returns>
    public Config.HomeBuildingCondition GetBuildingUpgradeRequirement(int buildingId, TaskCollectionEntity tasks)
    {
        return buildings.GetUpgradeRequirement(buildingId, state.settlementLevel, tasks, state.passedStages);
    }

    /// <summary>Commits an available zero-duration building upgrade with its original costs.</summary>''')
update(rel,'    public bool UpgradeBuilding(int buildingId, TaskCollectionEntity tasks)','    public bool UpgradeBuilding(int buildingId, TaskCollectionEntity tasks, int expectedLevel)')
update(rel,'    /// <returns>Whether the upgrade was committed.</returns>\n    public bool UpgradeBuilding','    /// <param name="expectedLevel">Displayed input level; a repeated or stale request cannot upgrade again.</param>\n    /// <returns>Whether the upgrade was committed.</returns>\n    public bool UpgradeBuilding')
update(rel,'        if (buildings.GetUpgradeRequirement(buildingId, state.settlementLevel, tasks) != null)','        if (expectedLevel <= 0 || buildings.Level(buildingId) != expectedLevel\n            || GetBuildingUpgradeRequirement(buildingId, tasks) != null)')
update(rel,'        if (!Config.Excel.homeBuildingLevelConfig.ContainsKey(target))','        if (!Config.Excel.homeBuildingLevelConfig.TryGetValue(target, out var definition)\n            || definition.BuildSeconds != 0)')
rel=paths[2]
update(rel,'    public int buildingId\n    { get; set; }\n}', '''    public int buildingId
    { get; set; }

    /// <summary>Displayed current level captured before the intention is sent.</summary>
    public int expectedLevel
    { get; set; }
}''')
update(rel,'        if (home.village.UpgradeBuilding(message.buildingId, tasks))\n            XPluginUtility.FireEvent(new HomeVillageChanged());','''        if (home.village.UpgradeBuilding(message.buildingId, tasks, message.expectedLevel))
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
            XPluginUtility.FireEvent(new HomeBuildingUpgraded {
                buildingId = message.buildingId,
                previousLevel = message.expectedLevel,
                level = home.village.buildings.Level(message.buildingId)
            });
        }
        else
            XPluginUtility.FireEvent(new HomeBuildingUpgradeRejected { buildingId = message.buildingId });''')
update(rel,'/// <summary>Coordinates the village progression page without owning its economic rules.</summary>', '''/// <summary>Reports the exact committed building level change for owned presentation.</summary>
public sealed class HomeBuildingUpgraded : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Committed input level.</summary>
    public int previousLevel
    { get; set; }

    /// <summary>Committed output level.</summary>
    public int level
    { get; set; }
}

/// <summary>Reports an unchanged building after a rejected upgrade intention.</summary>
public sealed class HomeBuildingUpgradeRejected : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Coordinates the village progression page without owning its economic rules.</summary>''')
rel=paths[3]
update(rel,'village.buildings.GetUpgradeRequirement(level.BuildingID, village.settlementLevel, tasks)','village.GetBuildingUpgradeRequirement(level.BuildingID, tasks)')
update(rel,'new HomeBuildingUpgradeRequested { buildingId = buildingLevel.BuildingID }','new HomeBuildingUpgradeRequested {\n            buildingId = buildingLevel.BuildingID,\n            expectedLevel = buildingLevel.Level\n        }')
rel=paths[4]
# Keep the configuration-defined NormalFormula availability in one existing recipe boundary.
update(rel,'    /// <summary>Calculates the original maximum shortcut from recipe costs and available inventory.</summary>', '''    /// <summary>Counts committed instances matching one original tier, quality and slot parameter tuple.</summary>
    /// <param name="totals">Committed manufacture or counter-sale totals keyed by actual recipe.</param>
    /// <param name="tier">Original equipment tier, displayed as ten levels per tier.</param>
    /// <param name="quality">Original equipment quality.</param>
    /// <param name="slot">Original equipment type.</param>
    /// <returns>The cumulative count from the existing unique business ledger.</returns>
    public long CountEquipment(System.Collections.Generic.IReadOnlyDictionary<int, long> totals,
        int tier, int quality, int slot)
    {
        long result = 0;
        foreach (var pair in totals)
        {
            var recipe = Config.Excel.blacksmithRecipeConfig[pair.Key];
            if (recipe.Tier == tier && recipe.Quality == quality && recipe.Slot == slot)
                result = checked(result + pair.Value);
        }

        return result;
    }

    /// <summary>Calculates the original maximum shortcut from recipe costs and available inventory.</summary>''')
rel=paths[5]
update(rel,'        long count = saved.forged.Values.Sum();','''        foreach (var parameters in Config.Excel.blacksmithRecipeConfig.Values
            .Select(recipe => new { recipe.Tier, recipe.Quality, recipe.Slot }).Distinct())
        {
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = Config.ETaskConditionType.CumulativeBuildEquipmentConditionTimes,
                param1 = parameters.Tier,
                param2 = parameters.Quality,
                param3 = parameters.Slot,
                value = blacksmith.CountEquipment(saved.forged,
                    parameters.Tier, parameters.Quality, parameters.Slot)
            });
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = Config.ETaskConditionType.CumulativeTradeEquipmentConditionTimes,
                param1 = parameters.Tier,
                param2 = parameters.Quality,
                param3 = parameters.Slot,
                value = blacksmith.CountEquipment(saved.sold,
                    parameters.Tier, parameters.Quality, parameters.Slot)
            });
        }

        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.BuildingUpLevelTo,
            param1 = Config.Excel.blacksmithSettingConfig[60002].ID,
            value = home.village.buildings.Level(60002)
        });
        long count = saved.forged.Values.Sum();''')
rel=paths[6]
update(rel,'Config.Excel.blacksmithRecipeConfig[item.recipeId].Level * 10','Config.Excel.blacksmithRecipeConfig[item.recipeId].Tier * 10')
# Separate commits of shared files from the UI insertion patch, ready for M's semantic merge.
changes=[]
for rel in paths:
 a=(base/rel).read_text(encoding='utf8');b=(candidate/rel).read_text(encoding='utf8')
 if a!=b:
  changes.append(rel)
patch=''.join(''.join(difflib.unified_diff((base/rel).read_text(encoding='utf8').splitlines(True),(candidate/rel).read_text(encoding='utf8').splitlines(True),fromfile='a/'+rel,tofile='b/'+rel)) for rel in changes)
(out/'core.patch').write_text(patch,encoding='utf8');(out/'core-files.json').write_text(json.dumps(changes,indent=2),encoding='utf8')
print('Prepared',len(changes),'files')
