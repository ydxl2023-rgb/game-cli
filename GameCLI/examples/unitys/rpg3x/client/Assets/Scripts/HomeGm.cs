#if UNITY_EDITOR
using System;
using System.Linq;
using Config;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Editor actions are available only for the active local session.</summary>
public partial class GamePlugin
{
    /// <summary>Queue an editor grant on the same server that owns the login.</summary>
    public void GrantForEditor(int id, int count, int power, bool currency, Action<string> report)
    {
        localServer.GrantForEditor(id, count, power, currency, report);
    }
}

/// <summary>Apply a local grant in request order and return the committed values on the client thread.</summary>
public sealed partial class LocalServer
{
    /// <summary>Use the existing FIFO without adding a privileged network protocol.</summary>
    internal void GrantForEditor(int id, int count, int power, bool currency, Action<string> report)
    {
        Enqueue(() =>
        {
            try
            {
                if (string.IsNullOrEmpty(sessionToken))
                    throw new InvalidOperationException("请先登录本地服务器");

                var result = database.GrantForEditor(id, count, power, currency);
                client.Post(_ =>
                {
                    if (disposed)
                        return;

                    var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                    if (result.revision > master.revision)
                    {
                        master.ApplyRewards(result);
                        var ui = UISystem.GetSingleton();
                        if (ui.TryGetWidget<UIHome>(out var hud))
                            hud.RefreshCurrencies(master);

                        if (result.bag != null && ui.TryGetWidget<UICharacter>(out var page))
                            page.RefreshProgress(result);
                    }

                    report($"已发放 {id} × {count}");
                }, null);
            }
            catch (Exception error)
            {
                client.Post(_ => report(error.Message), null);
            }
        });
    }
}

/// <summary>Grant loose items and currencies atomically in the signed-in profile.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Use production gear templates and the installed bag capacity.</summary>
    internal KillRewards GrantForEditor(int id, int count, int power, bool currency)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        return database.Transaction(session =>
        {
            var result = new KillRewards();
            if (currency)
            {
                if (id != 70001 && id != Excel.RESOURCE_WOOD && id != Excel.RESOURCE_DIAMOND)
                    throw new InvalidOperationException("未知货币");

                result.balance = new TaskResource { id = id, number = AddResource(session, id, count) };
            }
            else
            {
                var template = Excel.itemConfig[id];
                var bag = ReadBag(session);
                int capacity = BagEntity.baseCapacity + bag.packs.Sum(pack => Excel.itemConfig[pack.propId].Value);
                if (count > capacity - bag.items.Count)
                    throw new InvalidOperationException($"背包剩余 {capacity - bag.items.Count} 格，本次未发放");

                for (int i = 0; i < count; i++)
                {
                    var item = template.PartType > 0 ? CreateDrop(id, power) : new ItemData
                    {
                        guid = Guid.NewGuid().ToString("N"),
                        propId = id,
                        quality = template.Quality,
                        level = template.Level
                    };

                    InsertItem(session, item, null, 0);
                    bag.items.Add(item);
                }

                result.bag = bag;
                result.balance = new TaskResource
                {
                    id = 70001,
                    number = (long)session.Scalar(
                        "SELECT COALESCE(MAX(number),0) FROM master_resources WHERE prop_id=70001")
                };
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            result.revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1");

            return result;
        });
    }
}

/// <summary>Keep Home ownership in the game system.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Queue a configured invasion for the running village.</summary>
    public bool SpawnForEditor(int groupId, Action<string> report)
    {
        return world != null && world.SpawnForEditor(groupId, report);
    }
}

/// <summary>Submit debug inputs through the normal fixed-step handoff.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Keep the battle state and random stream on the simulation thread.</summary>
    internal bool SpawnForEditor(int groupId, Action<string> report)
    {
        if (state != PlayWorldState.Fight || isClosing || isClosed || departure != null)
            return false;

        var runner = battleThread;
        var target = inputWorld;
        runner.SendInput(() =>
        {
            bool spawned = target.SpawnForEditor(groupId);
            runner.Dispatch(() => report(spawned ? $"已生成怪物组 {groupId}" : "当前没有可用出生点"));
        });

        return true;
    }
}

/// <summary>Keep forced invasions in the same save stream as scheduled ones.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Mark a successful manual wave for the next checkpoint.</summary>
    internal bool SpawnForEditor(int groupId)
    {
        if (!SpawnGroup(groupId))
            return false;

        eventRevision++;

        return true;
    }
}
#endif
