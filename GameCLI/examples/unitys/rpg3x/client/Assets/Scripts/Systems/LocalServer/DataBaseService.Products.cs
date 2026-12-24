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
                if (purchaseTask != 0)
                {
                    var task = Config.Excel.taskConfig[purchaseTask];
                    session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", task.Target, purchaseTask);
                    if (task.AutoReceive != 0)
                        ReceiveTaskReward(session, purchaseTask);
                }

                if (offer.count > included)
                    AddResource(session, offer.material.id, offer.count - included);

                if (purchaseTask != 0)
                    StartProduction(session);
            }
            else if (product == null)
                return null;
            else if (request.operation == TaskOperation.MakeProduct)
            {
                foreach (var cost in product.costs)
                {
                    if (ProductBalance(session, cost.id) < cost.number + TaskParameters.GetReserve(tasks, cost.id))
                        return null;
                }

                foreach (var cost in product.costs)
                    AddResource(session, cost.id, -cost.number);

                long last = (long)session.Scalar("SELECT COALESCE(MAX(finish_at),0)"
                    + " FROM production_orders WHERE facility_id=?", site);
                long start = Math.Max(last, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                session.Execute("INSERT INTO production_orders(facility_id,task_id,finish_at,output_id,quantity)"
                    + " VALUES(?,?,?,?,1)",
                    site, -product.id, start + product.seconds * 1000L, product.id);
            }
            else
            {
                long reserve = TaskParameters.GetReserve(tasks, product.id);
                if (product.id == mealSupply.materialId
                    && tasks.Any(t => t.taskId == mealSupply.reserveTaskId && !t.claimed))
                    reserve = Math.Max(reserve, mealSupply.reservedQuantity);

                if (ProductBalance(session, product.id) <= reserve)
                    return null;

                if (request.operation != TaskOperation.BuyProduct
                    || ProductBalance(session, products.gold) < product.price + TaskParameters.GetReserve(tasks, products.gold))
                    return null;

                AddResource(session, products.gold, -product.price);
                AddResource(session, product.bagId, 1);
                AddResource(session, product.id, -1);
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            var response = ReadOrderResponse(session, request);
            response.productId = request.itemId;
            response.taskId = purchaseTask;

            return response;
        });
    }

    /// <summary>Debit a newly opened portion once, even when the same checkpoint is submitted again.</summary>
    private void SettlePortions(ISqlSession session, HomeWorldCheckpoint checkpoint, List<TaskResource> stock)
    {
        if (!checkpoint.nutrition.Values.Any(food => food.portions > 0))
            return;

        var row = session.Query("SELECT nutrition FROM world_clock WHERE world_id=?", checkpoint.worldId).FirstOrDefault();
        var previous = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int, HeroNutrition>>(
            row?.GetString("nutrition") ?? "{}");

        foreach (var pair in checkpoint.nutrition)
        {
            long opened = previous.TryGetValue(pair.Key, out var saved) ? saved.portions : 0;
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
