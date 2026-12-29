using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Sql;

/// <summary>Shared counters use the existing production queue and task revision.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Catalog for the active session.</summary>
    private TownProducts products;

    /// <summary>Read available stock without creating an inventory row.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="id">Resource identity.</param>
    /// <returns>Available units.</returns>
    private static long ProductBalance(ISqlSession session, int id)
    {
        return (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?", id);
    }

    /// <summary>Settle eligible purchases and party supplies in the inventory transaction.</summary>
    /// <param name="session">Player transaction containing the latest inventory.</param>
    /// <param name="tasks">Task records shared with the outgoing snapshot.</param>
    /// <param name="stock">World receipts need explicit balances. Full snapshots already include them.</param>
    /// <returns>Foreground objective after resolving owned goods.</returns>
    private static TaskData CompleteStockTasks(ISqlSession session, Dictionary<int, TaskData> tasks,
        List<TaskResource> stock = null)
    {
        var available = new HashSet<int>();
        while (true)
        {
            available.Clear();
            var current = DirectorSystem.Current(tasks, out _, available);
            bool completed = false;
            foreach (int id in available)
            {
                var step = tasks[id];
                var task = Config.Excel.taskConfig[id];
                if (step.claimed || step.failed || task.AutoReceive == 0)
                    continue;

                if (task.Condition == "UseFood")
                {
                    var order = TaskParameters.Definition(id);
                    if (order.costs.Count == 0 || (long)session.Scalar(
                        "SELECT count(*) FROM master_facilities WHERE facility_id=?", order.facilityId) == 0)
                        continue;

                    var costs = order.costs.GroupBy(item => item.id)
                        .Select(group => new TaskResource { id = group.Key, number = group.Sum(item => item.number) }).ToArray();
                    if (costs.Any(cost => cost.number <= 0 || ProductBalance(session, cost.id) < cost.number))
                        continue;

                    foreach (var cost in costs)
                    {
                        long left = AddResource(session, cost.id, -cost.number);
                        stock?.Add(new TaskResource { id = cost.id, number = left });
                    }

                    session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", task.Target, id);
                    ReceiveTaskReward(session, id);
                    foreach (var reward in task.Rewards)
                        stock?.Add(new TaskResource { id = reward.Id, number = ProductBalance(session, reward.Id) });
                }
                else
                {
                    if (task.Condition != "PurchaseItem" || step != current && !step.waitingForNpc
                        || task.Rewards.Count == 0 || task.Rewards.Any(item => ProductBalance(session, item.Id) < item.Num))
                        continue;

                    session.Execute("UPDATE master_tasks SET progress=?,claimed=1 WHERE task_id=?", task.Target, id);
                }

                step.progress = task.Target;
                step.claimed = true;
                step.waitingForNpc = false;
                completed = true;
            }

            if (!completed)
                return current;
        }
    }

    /// <summary>Validate the visit and atomically settle the counter action.</summary>
    /// <param name="request">Authenticated interaction.</param>
    /// <returns>Committed snapshot or null for a rejected order.</returns>
    private TaskResponse TradeProduct(ReqTaskInteract request)
    {
        int site = request.facilityId;
        if (!Config.Excel.facilityConfig.TryGetValue(site, out var facility))
            return null;

        var x = f64.FromRaw(request.xRaw) - f64.FromFloat(facility.X);
        var z = f64.FromRaw(request.zRaw) - f64.FromFloat(facility.Z);
        var radius = f64.FromFloat(facility.Radius);
        if (x * x + z * z > radius * radius || statistics.night && !DirectorSystem.WorksAtNight(facility))
            return null;

        return database.Transaction(session =>
        {
            if (request.revision != (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1")
                || (long)session.Scalar("SELECT COUNT(*) FROM master_facilities WHERE facility_id=?"
                    + " AND NOT EXISTS(SELECT 1 FROM world_buildings WHERE building_id=? AND hp_raw<=0)",
                    site, facility.BuildingId) == 0)
                return null;

            var product = Array.Find(products.Menu(site), value => value.id == request.itemId);
            var tasks = ReadTasks(session);
            int purchaseTask = 0;
            long portions = 0;
            if (request.operation == TaskOperation.BuyIngredient)
            {
                if (site != products.shop || !products.offers.TryGetValue(request.itemId, out var offer))
                    return null;

                int current = CurrentTask(tasks);
                long reserve = TaskParameters.GetReserve(tasks, products.gold);
                long included = 0;
                if (offer.MatchesTask(current, site))
                {
                    purchaseTask = current;
                    included = Config.Excel.taskConfig[current].Rewards[0].Num;
                    reserve = offer.ReservedGold(reserve, current);
                }

                if (ProductBalance(session, products.gold) < offer.price + reserve)
                    return null;

                AddResource(session, products.gold, -offer.price);
                RecordTrade(session, statistics.calendarDay, site, 0, -offer.price);
                if (purchaseTask != 0)
                {
                    var task = Config.Excel.taskConfig[purchaseTask];
                    session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", task.Target, purchaseTask);
                    if (task.AutoReceive != 0)
                        ReceiveTaskReward(session, purchaseTask);
                }

                if (offer.count > included)
                    AddResource(session, offer.material.id, offer.count - included);
            }
            else if (product == null)
                return null;
            else if (request.operation == TaskOperation.MakeProduct)
            {
                portions = DeliverProducts(session, site, product, tasks);
                if (portions == 0)
                    return null;
            }
            else
            {
                long reserve = TaskParameters.GetReserve(tasks, product.id);
                if (product.id == mealSupply.materialId
                    && mealSupply.reserveTaskId > 0 && !tasks.Any(t => t.taskId == mealSupply.reserveTaskId && t.claimed))
                    reserve = Math.Max(reserve, mealSupply.reservedQuantity);

                if (ProductBalance(session, product.id) <= reserve)
                    return null;

                if (request.operation != TaskOperation.BuyProduct
                    || ProductBalance(session, products.gold) < product.price + TaskParameters.GetReserve(tasks, products.gold))
                    return null;

                AddResource(session, products.gold, -product.price);
                RecordTrade(session, statistics.calendarDay, site, 0, -product.price);
                AddResource(session, product.bagId, 1);
                AddResource(session, product.id, -1);
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            var response = ReadOrderResponse(session, request);
            response.productId = request.itemId;
            response.deliveredPortions = portions;
            response.accounts = ReadAccounts(session, statistics.calendarDay);
            response.taskId = purchaseTask;

            return response;
        });
    }

    /// <summary>Commit all complete recipes in one transaction, preserving other task ingredients.</summary>
    private long DeliverProducts(ISqlSession session, int site, TownProduct product, List<TaskData> tasks)
    {
        long portions = long.MaxValue;
        foreach (var cost in product.costs)
        {
            long available = ProductBalance(session, cost.id) - TaskParameters.GetReserve(tasks, cost.id);
            if (available < cost.number)
                return 0;

            portions = Math.Min(portions, available / cost.number);
        }

        foreach (var cost in product.costs)
            AddResource(session, cost.id, -cost.number * portions);

        long first = ProductionStart(session, site) + product.seconds * 1000L;
        session.Execute("INSERT INTO production_orders(facility_id,task_id,finish_at,output_id,quantity)"
            + " VALUES(?,?,?,?,?)", site, -product.id, first, product.id, portions);

        return portions;
    }

    /// <summary>Counter orders store the next finish time and the number of remaining portions.</summary>
    private static long ProductionStart(ISqlSession session, int site)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var tail = session.Query("SELECT task_id,finish_at,quantity FROM production_orders"
            + " WHERE facility_id=? ORDER BY finish_at DESC,id DESC LIMIT 1", site).FirstOrDefault();
        if (tail == null)
            return now;

        int task = Int(tail, "task_id");
        long end = tail.GetInt64("finish_at");
        if (task < 0)
            end += (tail.GetInt64("quantity") - 1) * TownProducts.current.products[-task].seconds * 1000L;

        return Math.Max(end, now);
    }

    /// <summary>Debit a newly opened portion once, even when the same checkpoint is submitted again.</summary>
    private void SettlePortions(ISqlSession session, HomeWorldCheckpoint checkpoint, List<TaskResource> stock)
    {
        if (!checkpoint.nutrition.Values.Any(food => food.portions > 0 || food.fruitSaved > 0))
            return;

        var row = session.Query("SELECT nutrition FROM world_clock WHERE world_id=?", checkpoint.worldId).FirstOrDefault();
        var previous = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int, HeroNutrition>>(
            row?.GetString("nutrition") ?? "{}");

        foreach (var pair in checkpoint.nutrition)
        {
            long opened = previous.TryGetValue(pair.Key, out var saved) ? saved.portions : 0;
            long fruit = pair.Value.fruitSaved - (saved?.fruitSaved ?? 0);
            if (fruit > 0)
            {
                int id = Config.Excel.deathConfig.Values.First(rule => rule.Reason == "Hunger").ItemId;
                stock.Add(new TaskResource { id = id, number = AddResource(session, id, fruit) });
            }

            if (pair.Value.portions <= opened)
                continue;

            if (pair.Value.portions != opened + 1 || !products.products.TryGetValue(pair.Value.portionId, out var dish)
                || ProductBalance(session, dish.bagId) < 1)
                throw new InvalidOperationException("Unmatched consumable receipt");

            stock.Add(new TaskResource { id = dish.bagId, number = AddResource(session, dish.bagId, -1) });
        }
    }

    /// <summary>Spend one actual portion and return the final stock of that item.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="product">Committed product.</param>
    /// <param name="stock">Final quantities by output.</param>
    /// <returns>Remaining inventory.</returns>
    private static TaskResource ServeProduct(ISqlSession session, TownProduct product, List<TaskResource> stock)
    {
        long count = AddResource(session, product.id, -1);
        var balance = stock.Find(value => value.id == product.id);
        if (balance == null)
        {
            balance = new TaskResource { id = product.id };
            stock.Add(balance);
        }

        balance.number = count;

        return balance;
    }
}
