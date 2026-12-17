using System;
using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Generates and consumes a complete five by five realm floor inside a village candidate.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Choose a source position without assuming normalized weights.</summary>
    /// <param name="weights">Parallel weights for the source list.</param>
    /// <param name="random">Draw stream for this transaction.</param>
    /// <returns>Position in the original list.</returns>
    private static int MysticDraw(List<int> weights, Random random)
    {
        int roll = random.Next(weights.Sum());
        for (int i = 0; i < weights.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
                return i;
        }

        throw new InvalidOperationException("Invalid realm distribution.");
    }

    /// <summary>Freeze both visible events and every branch of a decision before returning control.</summary>
    /// <param name="kind">Original node type.</param>
    /// <param name="scene">Current floor definition.</param>
    /// <param name="random">Local generation stream.</param>
    /// <param name="growth">Current recruitment bonus.</param>
    /// <returns>One unopened event with the original status encoding.</returns>
    private static MysticCell MysticTile(int kind, MysticRealmScene scene, Random random, float growth)
    {
        if (kind < (int)MysticNode.Empty || kind > (int)MysticNode.Worker)
            throw new ArgumentOutOfRangeException(nameof(kind));

        var row = Excel.mysticRealmResourceConfig[scene.ResourceId];

        var cell = new MysticCell
        {
            nodeType = (MysticNode)kind,
            experience = random.Next(row.EmptyMin, row.EmptyMax + 1)
        };

        switch (cell.nodeType)
        {
            case MysticNode.Start:
                cell.status = MysticCellStatus.Explored;
                break;
            case MysticNode.Exit:
                cell.battleId = scene.BattleId;
                cell.nodeValue = scene.BattleNeedPower;
                break;
            case MysticNode.Random:
                int result = row.NodeIds[MysticDraw(row.Weights, random)];
                cell.outcomes = new[] { MysticTile(result, scene, random, growth) };
                break;
            case MysticNode.Decision:
                var options = Excel.mysticRealmChoiceConfig;
                var choice = options.Values.ElementAt(random.Next(options.Count));
                cell.choiceId = choice.ID;
                cell.outcomes = choice.Values.Select(value => MysticTile(value, scene, random, growth)).ToArray();
                break;
            case MysticNode.Treasure:
                int item = MysticDraw(row.ItemWeights, random);
                cell.itemId = row.ItemIds[item];
                cell.nodeValue = row.Amounts[item];
                break;
            case MysticNode.Trap:
                cell.nodeValue = random.Next(row.TrapMin, row.TrapMax + 1);
                break;
            case MysticNode.Spring:
                cell.nodeValue = random.Next(row.SpringMin, row.SpringMax + 1);
                break;
            case MysticNode.Worker:
                cell.workerId = row.WorkerIds[MysticDraw(row.WorkerWeights, random)];
                cell.battleId = row.BattleId;
                var worker = Excel.manorWorkerConfig[cell.workerId];
                int talent = random.Next((int)worker.TalentMin, (int)worker.TalentMax + 1);
                cell.talent = (int)Math.Floor(talent * (1d + growth));
                break;
        }

        return cell;
    }

    /// <summary>Use explicit layout references for both template and fixed scenes.</summary>
    /// <param name="run">Session retaining the temporary inventory.</param>
    /// <param name="scene">Next configured floor.</param>
    /// <param name="growth">Recruitment modifier of the current manor level.</param>
    private static void GenerateMysticFloor(MysticRun run, MysticRealmScene scene, float growth)
    {
        var random = new Random(Guid.NewGuid().GetHashCode());
        int position = scene.Type == 1 ? 0 : MysticDraw(scene.Weights, random);
        run.layoutId = scene.LayoutIds[position];
        run.level = scene.Level;
        run.mainId = scene.MainId;
        run.sceneId = scene.ID;
        var layout = Excel.mysticRealmFixLayoutConfig[run.layoutId];
        run.cells = layout.Node.Select(kind => MysticTile(kind, scene, random, growth)).ToList();
        run.curPos = layout.Node.IndexOf(1);
    }

    /// <summary>Add to the temporary inventory without publishing player income.</summary>
    /// <param name="run">Active session.</param>
    /// <param name="id">Item definition.</param>
    /// <param name="amount">Quantity rolled with this floor.</param>
    private static void PackMysticItem(MysticRun run, int id, int amount)
    {
        run.items.TryGetValue(id, out long previous);
        run.items[id] = checked(previous + amount);
    }

    /// <summary>Consume an event once, retaining pending rescue and exit encounters.</summary>
    /// <param name="run">Active session.</param>
    /// <param name="cell">Frozen tile or chosen branch.</param>
    private static void RevealMysticTile(MysticRun run, MysticCell cell)
    {
        if (cell.status != MysticCellStatus.Unexplored)
            return;

        if (cell.nodeType == MysticNode.Random)
            cell = cell.outcomes[0];

        var original = run.cells[run.curPos];
        cell.experience = original.experience;
        cell.choiceId = original.choiceId;
        run.cells[run.curPos] = cell;
        cell.status = MysticCellStatus.Explored;
        switch (cell.nodeType)
        {
            case MysticNode.Exit:
                if (cell.battleId > 0)
                    cell.status = MysticCellStatus.EndBattle;
                break;
            case MysticNode.Decision:
                cell.status = MysticCellStatus.DecisionPending;
                break;
            case MysticNode.Treasure:
                PackMysticItem(run, cell.itemId, cell.nodeValue);
                break;
            case MysticNode.Trap:
                run.ap = Math.Max(0, run.ap - cell.nodeValue);
                break;
            case MysticNode.Spring:
                run.ap = checked(run.ap + cell.nodeValue);
                break;
            case MysticNode.Worker:
                cell.status = MysticCellStatus.RescueBattle;
                break;
        }
    }

    /// <summary>Validate cardinal adjacency before consuming movement points and granting experience.</summary>
    /// <param name="run">Current map.</param>
    /// <param name="index">Destination in row order.</param>
    /// <returns>Whether the destination was reached.</returns>
    private static bool MoveMystic(MysticRun run, int index)
    {
        int cost = Excel.mysticRealmGlobalConfig[1].CostAp;
        if (run.sweep || index < 0 || index >= run.cells.Count || run.ap < cost
            || run.cells[run.curPos].status == MysticCellStatus.DecisionPending
            || Math.Abs(index % 5 - run.curPos % 5) + Math.Abs(index / 5 - run.curPos / 5) != 1)
            return false;

        run.ap -= cost;
        run.costAp += cost;
        run.curPos = index;
        var scene = Excel.mysticRealmSceneConfig[run.sceneId];
        var row = Excel.mysticRealmResourceConfig[scene.ResourceId];
        PackMysticItem(run, row.EmptyItemId, run.cells[index].experience);
        RevealMysticTile(run, run.cells[index]);

        return true;
    }
}
