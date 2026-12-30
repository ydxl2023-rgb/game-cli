using System.Collections.Generic;
using System.Linq;
using Oathx.Sql;

/// <summary>Settle a sale and reserve the next opening in one village transaction.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Book only confirmed business payments inside their original transaction.</summary>
    /// <param name="session">Active local transaction.</param>
    /// <param name="day">Absolute game date.</param>
    /// <param name="site">Facility or zero for payroll.</param>
    /// <param name="units">Units sold to visitors.</param>
    /// <param name="gold">Signed gold movement excluding rewards and loot.</param>
    private static void RecordTrade(ISqlSession session, long day, int site, long units, long gold)
    {
        session.Execute("INSERT INTO town_accounts VALUES(?,?,?,?,?) ON CONFLICT(day,site) DO UPDATE SET"
            + " units=units+excluded.units,income=income+excluded.income,expenses=expenses+excluded.expenses",
            day, site, units, System.Math.Max(0, gold), System.Math.Max(0, -gold));
    }

    /// <summary>Read a detached report without counting inventory transfers as sales.</summary>
    /// <param name="session">Active local transaction.</param>
    /// <param name="day">Absolute game date.</param>
    /// <returns>Totals for the current game day.</returns>
    private static TownAccounts ReadAccounts(ISqlSession session, long day)
    {
        var result = new TownAccounts { day = day };
        foreach (var row in session.Query("SELECT * FROM town_accounts WHERE day=?", day))
        {
            int site = Int(row, "site");
            result.units[site] = row.GetInt64("units");
            result.income[site] = row.GetInt64("income");
            result.expenses += row.GetInt64("expenses");
        }

        return result;
    }

    /// <summary>Settle each hero once per slot without consuming reserved expedition supplies.</summary>
    private TaskResource ServeMeals(ISqlSession session, HomeWorldCheckpoint checkpoint, SaveWorldResponse receipt,
        out List<int> diners, out bool soldOut)
    {
        soldOut = false;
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
            if (!checkpoint.nutrition.TryGetValue(meal.Key, out var state) || !mealSupply.NeedsMeal(state))
                continue;

            arrivals ??= new List<int>();
            arrivals.Add(meal.Key);
        }

        if (arrivals == null)
            return null;

        int id = mealSupply.materialId;
        int task = mealSupply.reserveTaskId;
        long reserve = 0;
        if (task > 0 && (long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=? AND claimed=1", task) == 0)
            reserve = mealSupply.reservedQuantity;

        var order = DirectorSystem.MealOrder(ReadTasks(session), mealSupply);
        int invited = order == null ? 0 : (int)(long)session.Scalar(
            "SELECT COALESCE(MAX(id),0) FROM server_hero WHERE recruit_task_id=?",
            TaskParameters.Definition(order.taskId).senderRecruitId);
        TaskResource balance = null;
        diners = new List<int>();
        foreach (int hero in arrivals.OrderByDescending(value => value == invited).ThenBy(value => value))
        {
            var meal = products.foods.Where(value => hero != invited || value.id == id)
                .OrderByDescending(value => value.satiety)
                .FirstOrDefault(value => ProductBalance(session, value.id) > (value.id == id ? reserve : 0));
            if (meal == null)
            {
                soldOut = true;
                continue;
            }

            if (!SpendMealFee(session, hero))
                continue;

            balance = ServeProduct(session, meal, receipt.stock);
            receipt.servings.Add(hero, meal.id);
            diners.Add(hero);
            checkpoint.nutrition[hero].Eat(meal);
        }

        return balance;
    }

    /// <summary>Charge the available coins and cover the rest as emergency care.</summary>
    /// <param name="session">Active sale transaction.</param>
    /// <param name="hero">Patient roster identity.</param>
    /// <param name="fee">Configured treatment fee.</param>
    /// <returns>Actual revenue credited to the village.</returns>
    private long ChargeMedicine(ISqlSession session, int hero, int fee)
    {
        OpenWallet(session, hero);
        long balance = (long)session.Scalar("SELECT COALESCE(MAX(coins),0) FROM hero_wallet WHERE hero_id=?", hero);
        long payment = System.Math.Min(balance, fee);
        if (payment > 0)
            session.Execute("UPDATE hero_wallet SET coins=coins-? WHERE hero_id=?", payment, hero);

        return payment;
    }

    /// <summary>Open a recruit wallet on first use and debit only a confirmed serving.</summary>
    private bool SpendMealFee(ISqlSession session, int hero)
    {
        OpenWallet(session, hero);

        return session.Execute("UPDATE hero_wallet SET coins=coins-? WHERE hero_id=? AND coins>=?",
            mealSupply.mealFee, hero, mealSupply.mealFee) == 1;
    }

    /// <summary>Initialize an employed hero's purse only once.</summary>
    /// <param name="session">Active shop transaction.</param>
    /// <param name="hero">Roster identity.</param>
    private void OpenWallet(ISqlSession session, int hero)
    {
        session.Execute("INSERT OR IGNORE INTO hero_wallet SELECT id,? FROM server_hero"
            + " WHERE id=? AND unlocked=1 AND recruit_task_id>0", mealSupply.startingGold, hero);
    }

    /// <summary>Only the specified hero buying the specified product can complete a directed sale.</summary>
    private bool RecordMeal(ISqlSession session, List<int> diners)
    {
        var sale = DirectorSystem.MealOrder(ReadTasks(session), mealSupply);
        if (sale == null)
            return false;

        var order = TaskParameters.Definition(sale.taskId);
        int buyer = (int)(long)session.Scalar("SELECT COALESCE(MAX(id),0) FROM server_hero WHERE recruit_task_id=?",
            order.senderRecruitId);
        if (!diners.Contains(buyer))
            return false;

        return AdvanceSale(session, sale);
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
                    RecordTrade(session, request.villageMinute / 1440, id, 1, shop.price);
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
