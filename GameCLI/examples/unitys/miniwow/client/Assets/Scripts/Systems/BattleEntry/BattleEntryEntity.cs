using Oathx.Entity;
using System.Linq;
using System.Collections.Generic;

/// <summary>Business outcome of a stage entry check.</summary>
public enum BattleEntryStatus
{
    /// <summary>Prerequisites are satisfied.</summary>
    Available,
    /// <summary>Required task has not been claimed.</summary>
    Locked,
    /// <summary>No owned hero is available.</summary>
    MissingHero,
    /// <summary>The selected formation is ineligible.</summary>
    InvalidParty
}

/// <summary>Owns first-stage selection independently of battle execution.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class BattleEntryEntity : XEntity
{
    /// <summary>Stage selected for the future battle runtime, or zero before selection.</summary>
    public int selectedId
    { get; private set; }

    /// <summary>Checks the original feature prerequisite and actual roster.</summary>
    /// <param name="definition">Configured stage.</param>
    /// <param name="tasks">Actual reward receipts.</param>
    /// <param name="heroes">Actually recruited heroes.</param>
    /// <param name="passedStages">Durable victories used by subsequent configured boss entries.</param>
    /// <returns>Zero when available, otherwise a localized rejection.</returns>
    public BattleEntryStatus Check(Config.BattleEntry definition, TaskCollectionEntity tasks,
        HeroCollectionEntity heroes, IReadOnlyCollection<int> passedStages = null)
    {
        if (!tasks.IsClaimed(definition.RequiredTaskID))
            return BattleEntryStatus.Locked;

        if (heroes.count == 0)
            return BattleEntryStatus.MissingHero;

        var previous = Config.Excel.battleEntryConfig.Values.TakeWhile(row => row.ID != definition.ID).LastOrDefault();
        if (previous != null && (passedStages == null || !passedStages.Contains(previous.ID)))
            return BattleEntryStatus.Locked;

        return BattleEntryStatus.Available;
    }

    /// <summary>Selects a reachable stage without reporting a battle victory.</summary>
    /// <param name="definition">Requested stage.</param>
    /// <param name="tasks">Current prerequisites.</param>
    /// <param name="heroes">Current roster.</param>
    /// <param name="passedStages">Durable prerequisite stage victories.</param>
    /// <returns>Zero on successful selection, otherwise a localized rejection.</returns>
    public BattleEntryStatus Select(Config.BattleEntry definition, TaskCollectionEntity tasks,
        HeroCollectionEntity heroes, IReadOnlyCollection<int> passedStages = null)
    {
        var result = Check(definition, tasks, heroes, passedStages);
        if (result != 0)
            return result;

        selectedId = definition.ID;

        return BattleEntryStatus.Available;
    }

    /// <summary>Freezes the ordered, eligible owned roster for the selected stage.</summary>
    /// <param name="roster">Owned hero collection.</param>
    /// <param name="orderedIds">Requested hero keys in lane order.</param>
    /// <returns>Detached report, or null for an invalid party.</returns>
    public FightReport Gather(HeroCollectionEntity roster, int[] orderedIds)
    {
        int count = Config.Excel.fightLaneConfig.Values.Count(row => row.StageID == selectedId);
        if (count == 0 || orderedIds.Length != count || orderedIds.Distinct().Count() != count)
            return null;

        var party = orderedIds.Select(roster.Find).ToArray();
        if (party.Any(hero => hero == null || hero.configurationId == 0 || hero.healthPercent <= 0
            || hero.recovery == HeroRecoveryPhase.Healing || hero.recovery == HeroRecoveryPhase.Traveling))
            return null;

        var definition = Config.Excel.battleEntryConfig[selectedId];
        var task = Config.Excel.taskConfig[definition.TutorialTaskID];
        if (task.TaskConditionType != Config.ETaskConditionType.AssembleTargetFixBossTimes)
            return FightResolver.Resolve(selectedId, party);

        var result = new FightReport {
            attemptId = System.Guid.NewGuid().ToString("N"),
            stageId = selectedId,
            formatVersion = 4,
            lanes = party.Length
        };

        var lanes = Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == selectedId)
            .OrderBy(row => row.Lane).ToArray();

        for (int index = 0; index < party.Length; index++)
        {
            var hero = party[index];
            var model = Config.Excel.fightModelConfig[hero.configurationId];
            result.formation.Add(new FightLane {
                id = lanes[index].ID,
                number = lanes[index].Lane,
                displayOrder = lanes[index].DisplayOrder,
                hero = new FightParticipant {
                    instanceId = index + 1,
                    modelId = hero.configurationId,
                    level = model.Level,
                    displayHeight = model.DisplayHeight,
                    column = model.Column,
                    power = model.Power,
                    tradeType = model.TradeType,
                    health = hero.healthPercent,
                    maxHealth = 100
                }
            });
        }

        return result;
    }

    /// <summary>Releases session-local selection.</summary>
    public void Clear()
    {
        selectedId = 0;
    }
}
