using System;
using System.Linq;

/// <summary>Owns the local match response's editable formation and remaining party actions.</summary>
public sealed class BattleDeploymentEntity
{
    /// <summary>Frozen eligible participants in their current logical lane order.</summary>
    private readonly FightParticipant[] party;

    /// <summary>Stage whose local rules resolve the edited formation.</summary>
    private readonly int stageId;

    /// <summary>Stable attempt identity retained until departure or cancellation.</summary>
    private readonly string attemptId;

    /// <summary>Detached resolution configuration retained by the initial match.</summary>
    private readonly FightRuleSnapshot inputs;

    /// <summary>Original detached formation used when this configured stage only supports assembly.</summary>
    private readonly FightReport formation;

    /// <summary>Unspent actions from the product's match response policy.</summary>
    public int remainingActions
    { get; private set; }

    /// <summary>Copies eligible participants from the already frozen match response.</summary>
    /// <param name="report">Original local match response.</param>
    public BattleDeploymentEntity(FightReport report)
    {
        stageId = report.stageId;
        attemptId = report.attemptId;
        inputs = report.inputs;
        formation = report.Capture();
        party = report.formation.OrderBy(lane => lane.number).Select(lane => new FightParticipant {
            instanceId = lane.hero.instanceId,
            modelId = lane.hero.modelId,
            health = lane.hero.health,
            level = lane.hero.level,
            power = lane.hero.power,
            tradeType = lane.hero.tradeType,
            displayHeight = lane.hero.displayHeight,
            maxHealth = lane.hero.maxHealth,
            column = lane.hero.column,
            isBoss = lane.hero.isBoss,
            isElite = lane.hero.isElite
        }).ToArray();
        remainingActions = Config.Excel.battleEntryConfig[stageId].PartyActionCharges;
    }

    /// <summary>Swaps the chosen member with the next occupied lane under the explicit offline policy.</summary>
    /// <param name="modelId">Chosen owned participant's model key.</param>
    /// <returns>A recalculated same-attempt report, or null without spending an action.</returns>
    public FightReport Swap(int modelId)
    {
        int source = Array.FindIndex(party, hero => hero.modelId == modelId);
        if (remainingActions <= 0 || source < 0 || party.Length < 2)
            return null;

        int target = (source + 1) % party.Length;
        var reordered = party.ToArray();
        reordered[source] = party[target];
        reordered[target] = party[source];
        if (inputs == null)
        {
            var assembly = formation.Capture();
            var lanes = assembly.formation.OrderBy(lane => lane.number).ToArray();
            for (int index = 0; index < lanes.Length; index++)
                lanes[index].hero = reordered[index];

            Array.Copy(reordered, party, party.Length);
            remainingActions--;

            return assembly;
        }

        var participants = reordered.Select(hero => new HeroEntity(new HomeVillageSave {
            heroId = hero.modelId,
            healthPercent = hero.health
        })).ToArray();
        FightReport result;
        try
        {
            result = FightResolver.Resolve(stageId, participants, inputs);
        }
        finally
        {
            foreach (var hero in participants)
                hero.Destroy();
        }
        result.attemptId = attemptId;
        Array.Copy(reordered, party, party.Length);
        remainingActions--;

        return result;
    }
}
