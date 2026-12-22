using System.Collections.Generic;
using System.Linq;
using Oathx.Sql;

/// <summary>Settle a sale and reserve the next opening in one village transaction.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Settle each hero once per slot without consuming reserved expedition supplies.</summary>
    private TaskResource ServeMeals(ISqlSession session, HomeWorldCheckpoint checkpoint, out List<int> diners)
    {
        diners = null;
        if (checkpoint.meals.Count == 0)
            return null;

        var previous = session.Query("SELECT hero_id,slot FROM world_meals WHERE world_id=?", checkpoint.worldId)
            .ToDictionary(row => Int(row, "hero_id"), row => row.GetInt64("slot"));
        List<int> arrivals = null;
        foreach (var meal in checkpoint.meals)
        {
            if (previous.TryGetValue(meal.Key, out long slot) && slot >= meal.Value)
                continue;

            session.Execute("INSERT OR REPLACE INTO world_meals VALUES(?,?,?)", checkpoint.worldId, meal.Key, meal.Value);
            arrivals ??= new List<int>();
            arrivals.Add(meal.Key);
        }

        if (arrivals == null)
            return null;

        int id = mealSupply.materialId;
        int task = mealSupply.reserveTaskId;
        long reserve = 0;
        if (task > 0 && (long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=? AND claimed=0", task) > 0)
            reserve = mealSupply.reservedQuantity;

        long stock = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?", id);
        if (stock <= reserve)
            return null;

        diners = arrivals.OrderBy(hero => hero).Take((int)System.Math.Min(arrivals.Count, stock - reserve)).ToList();
        session.Execute("UPDATE master_resources SET number=number-? WHERE prop_id=?", diners.Count, id);

        return new TaskResource { id = id, number = stock - diners.Count };
    }

    /// <summary>Only the specified hero buying the specified product can complete a directed sale.</summary>
    private bool RecordMeal(ISqlSession session, List<int> diners)
    {
        var tasks = ReadTasks(session);
        int id = CurrentTask(tasks);
        if (id == 0 || Config.Excel.taskConfig[id].Condition != "ServeCustomers")
            return false;

        var order = TaskParameters.Definition(id);
        if (order.senderRecruitId == 0 || order.facilityId != mealSupply.facilityId
            || order.materialId != mealSupply.materialId)
            return false;

        int buyer = (int)(long)session.Scalar("SELECT COALESCE(MAX(id),0) FROM server_hero WHERE recruit_task_id=?",
            order.senderRecruitId);
        if (!diners.Contains(buyer))
            return false;

        return AdvanceSale(session, tasks.First(task => task.taskId == id));
    }

    /// <summary>Count one settled transaction and commit the configured reward.</summary>
    private static bool AdvanceSale(ISqlSession session, TaskData sale)
    {
        var config = Config.Excel.taskConfig[sale.taskId];
        session.Execute("UPDATE master_tasks SET progress=progress+1 WHERE task_id=?", sale.taskId);
        if (sale.progress + 1 >= config.Target && config.AutoReceive != 0)
            ReceiveTaskReward(session, sale.taskId);

        return true;
    }

    /// <summary>Credit only settled purchases, including the original wood route.</summary>
    private void RecordSale(ISqlSession session, System.Collections.Generic.List<TaskData> tasks,
        VillageMailResponse result, ref long gold)
    {
        bool changed = false;
        foreach (var sale in tasks)
        {
            var config = Config.Excel.taskConfig[sale.taskId];
            if (sale.claimed || config.Condition != "ServeCustomers" || sale.progress >= config.Target)
                continue;

            var terms = TaskParameters.Definition(sale.taskId);
            if (terms.senderRecruitId != 0 || terms.facilityId != 0 && terms.facilityId != result.paidShop)
                continue;

            changed |= AdvanceSale(session, sale);
        }

        if (changed)
        {
            gold = (long)session.Scalar("SELECT number FROM master_resources WHERE prop_id=70001");
            result.payment = ReadTaskResponse(session);
        }
    }

    private static void ServeShops(ISqlSession session, ReqVillageMail request, VillageMailResponse result,
        TownBusiness[] shops, ref long gold)
    {
        if (request.action == MailAction.ShopPayment)
            result.checkoutShop = request.option;

        var openings = session.Query("SELECT * FROM town_shop")
            .ToDictionary(row => Int(row, "facility_id"), row => row.GetInt64("next_visit"));
        var facilities = ReadFacilities(session);

        foreach (var shop in shops)
        {
            int id = shop.facilityId;
            if (!facilities.Contains(id))
                continue;

            openings.TryGetValue(id, out long next);
            if (request.action == MailAction.ShopPayment && request.option == id
                && request.quantity == next && request.villageMinute >= next)
            {
                bool supplied = shop.materialId == 0 || session.Execute(
                    "UPDATE master_resources SET number=number-1 WHERE prop_id=? AND number>0", shop.materialId) == 1;
                if (supplied)
                {
                    gold = AddResource(session, 70001, shop.price);
                    next = request.villageMinute + shop.intervalMinutes;
                    session.Execute("INSERT OR REPLACE INTO town_shop VALUES(?,?)", id, next);
                    session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
                    result.paidShop = id;
                }
            }

            result.openings.Add(new TaskResource { id = id, number = next });
            if (shop.materialId > 0)
            {
                long stock = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
                    shop.materialId);
                result.balances.Add(new TaskResource { id = shop.materialId, number = stock });
            }
        }
    }
}
