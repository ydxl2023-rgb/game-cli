using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Route visits to the recipes learned at each facility.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Resolve a committed offer or recipe to its inventory resource.</summary>
    internal void ShowPurchase(ProductionChanged receipt)
    {
        if (receipt.operation == TaskOperation.BuyProduct)
        {
            int id = receipt.productId;
            var world = inputWorld;
            battleThread.SendInput(() => world.StorePortion(id));
            presentation.ShowPurchase(id);

            return;
        }

        int resource = receipt.operation == TaskOperation.BuyIngredient
            ? TownProducts.current.offers[receipt.productId].material.id
            : Config.Excel.taskConfig[receipt.taskId].Rewards.First().Id;
        presentation.ShowPurchase(resource);
    }

    /// <summary>Facility currently serving the player.</summary>
    private int productionSite;

    /// <summary>Last inventory revision displayed.</summary>
    private long productionRevision;
    private int productionTasks;

    /// <summary>Remaining time shown on the next delivery.</summary>
    private int productionSeconds;

    /// <summary>Last committed satiety shown at the counter.</summary>
    private int shownSatiety;

    /// <summary>Sales can change stock without advancing the task revision.</summary>
    private long shownGold;

    /// <summary>Visit the selected NPC at a completed simulation boundary.</summary>
    private void UpdateNpcVisit()
    {
        var position = logic.position;
        int busyClinic = care != null && (carePhase == CarePhase.Inside || presentation.payingClinic)
            ? care.facilityId : 0;
        var chief = new UnityEngine.Vector2(position.X.Float, position.Z.Float);
        bool available = !menuVisible && departure == null && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        if (presentation.FinishMailPickup(chief) && available && OpenMail())
            return;

        int selected = presentation.UpdateNpcPrompt(chief, available, busyClinic);
        if (selected != 0)
        {
            pendingFacility = 0;
            StopMove();
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            OpenProduction(master, selected);
        }
    }

    /// <summary>Find recipes unlocked through the tutorial.</summary>
    /// <param name="master">Current player roster.</param>
    /// <param name="facilityId">Visited facility.</param>
    /// <returns>Learned recipes in configuration order.</returns>
    private IEnumerable<int> Recipes(MasterEntity master, int facilityId)
    {
        foreach (var task in Config.Excel.taskConfig.Values)
        {
            if (task.Condition != "PurchaseItem" && task.Condition != "ProduceItem")
                continue;

            if (master.tasks.GetStatus(task.ID) == TaskStatus.Claimed
                && TaskParameters.Definition(task.ID).facilityId == facilityId
                && TaskParameters.Definition(task.ID).productionSeconds == 0)
                yield return task.ID;
        }
    }

    /// <summary>Open service actions after arriving at the entrance.</summary>
    /// <param name="master">Current player.</param>
    /// <param name="facilityId">Destination.</param>
    /// <returns>Whether the visit started.</returns>
    private bool OpenProduction(MasterEntity master, int facilityId)
    {
        productionSite = facilityId;
        productionRevision = -1;
        presentation.ShowRecipes(Config.Excel.facilityConfig[facilityId], Recipes(master, facilityId).ToArray(),
            OrderRecipe, CloseProduction, TradeAtCounter, SubmitRevival, FindMaterial);
        UpdateProduction();

        return true;
    }

    /// <summary>Send the selected product with the last synchronized position.</summary>
    /// <param name="operation">Requested counter action.</param>
    /// <param name="item">Ingredient or product identity.</param>
    private void TradeAtCounter(TaskOperation operation, int item)
    {
        if (operation == TaskOperation.BuyIngredient && productionSite != TownProducts.current.shop)
        {
            InteractFacility(TownProducts.current.shop);

            return;
        }

        if (operation == TaskOperation.MakeProduct && activity?.facilityId == productionSite
            && activity.deliveryProductId == item)
        {
            if (requestedRepair == 0 && presentation.ClinicReady(productionSite))
                BeginActivity(storyId, productionSite, XEntityManager.GetSingleton().QueryEntity<MasterEntity>());

            return;
        }

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            operation = operation,
            itemId = item,
            taskId = operation == TaskOperation.HireHero ? item : 0,
            facilityId = productionSite,
            xRaw = ToFixed(chiefGround.x).Raw,
            zRaw = ToFixed(chiefGround.z).Raw
        });
    }

    /// <summary>Submit a single purchase or production order.</summary>
    /// <param name="taskId">Recipe source.</param>
    /// <returns>Whether the action was handled.</returns>
    private bool OrderRecipe(int taskId)
    {
        var recipe = TaskParameters.Read(taskId);
        if (productionSite != recipe.facilityId || !IsNearFacility(Config.Excel.facilityConfig[productionSite]))
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var cost in recipe.costs)
        {
            long balance = master.GetResourceValue(cost.id);
            if (balance < cost.number)
                return ShowTaskFeedback(CommonText.Get(cost.id) + "不足");

            if (balance - cost.number < master.GetTaskReserve(cost.id))
                return ShowTaskFeedback("需要为主线任务保留" + CommonText.Get(cost.id));
        }

        bool purchase = Config.Excel.taskConfig[taskId].Condition == "PurchaseItem";
        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            operation = purchase ? TaskOperation.Purchase : TaskOperation.Produce,
            taskId = taskId,
            facilityId = productionSite,
            xRaw = logic.position.X.Raw,
            zRaw = logic.position.Z.Raw
        });

        return true;
    }

    /// <summary>Configured meal request, independent of the tracked objective.</summary>
    private int mealTaskId;

    /// <summary>Background requests can change without switching the tracked task.</summary>
    private int diningRevision = -1;

    /// <summary>Keep the delivery queued while another courier is away.</summary>
    private bool kitchenLetterPending;

    /// <summary>Invite the first diner only when a portion can actually be sold.</summary>
    internal void RefreshDining(MasterEntity master)
    {
        bool open = mealOffer.openAfter == 0 || master.tasks.GetStatus(mealOffer.openAfter) == TaskStatus.Claimed;
        var tasks = master.tasks.Capture();
        diningRevision = master.tasks.snapshotRevision;
        kitchenLetterPending = master.kitchenRequest || open && tasks.Any(task => task.taskId == mealTaskId && !task.claimed && !task.failed);
        var sale = DirectorSystem.MealOrder(tasks, mealOffer);
        int reserve = mealOffer.reserveTaskId > 0 && master.tasks.GetStatus(mealOffer.reserveTaskId) != TaskStatus.Claimed
            ? mealOffer.reservedQuantity : 0;
        bool ready = sale != null && master.GetResourceValue(mealOffer.materialId) > reserve;
        logic.SetDiningService(open && sale == null, ready ? TaskParameters.Definition(sale.taskId).senderRecruitId : 0);
    }

    /// <summary>Match the meal configured for visiting heroes.</summary>
    private bool IsMealRecipe(int taskId)
    {
        if (taskId == 0)
            return false;

        if (taskId < 0)
            return TownProducts.current.foods.Any(item => item.id == -taskId);

        var recipe = Config.Excel.taskConfig[taskId];

        return recipe.Condition == "ProduceItem" && recipe.Rewards[0].Id == mealOffer.materialId;
    }

    /// <summary>Sample the party only between completed battle batches. Tab clicks consume this copy.</summary>
    /// <param name="report">Visible village window.</param>
    /// <param name="master">Authenticated roster and balances.</param>
    private void RefreshTownReport(UITownStock report, MasterEntity master)
    {
        report.party.Clear();
        foreach (var member in master.GetUnlockHeros())
        {
            int id = member.heroId;
            bool chief = id == master.mainHeroId;
            bool dining = false;
            long coins = chief ? master.GetResourceValue(TownProducts.current.gold)
                : logic.ReportWallet(id, mealOffer.startingGold, out dining);

            IActor actor = logic.actor;
            bool present = chief || logic.TryGetDefender(id, out actor);
            int life = -1;
            int status = Config.Excel.VILLAGE_ARRIVE;
            if (present)
            {
                var hp = actor.GetPropertyValue((int)UnitProperty.Hp);
                var max = actor.GetPropertyValue((int)UnitProperty.MaxHp);
                life = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.CeilToInt(100 * hp.Float / max.Float), 0, 100);
                if (actor.isReviving)
                    status = Config.Excel.VILLAGE_REVIVE;
                else if (life == 0)
                    status = Config.Excel.VILLAGE_FALLEN;
                else if (chief ? logic.chiefInRange : logic.NeedsWeapon(actor))
                    status = Config.Excel.VILLAGE_FIGHT;
                else if (logic.EatingDish(id) != 0)
                    status = Config.Excel.VILLAGE_EAT;
                else if (member.injured)
                    status = Config.Excel.VILLAGE_CURE;
                else if (dining)
                    status = coins < mealOffer.mealFee ? Config.Excel.VILLAGE_PAY : Config.Excel.VILLAGE_MEAL;
                else if (partnerCutting && partnerHero == id)
                    status = Config.Excel.VILLAGE_CUT;
                else
                    status = chief ? Config.Excel.VILLAGE_WAIT : Config.Excel.VILLAGE_PATROL;
            }
            else if (logic.WasDeployed(id)
                || master.casualties?.Any(death => death.heroId == id && !death.revived) == true)
            {
                status = Config.Excel.VILLAGE_FALLEN;
                life = 0;
            }
            else if (member.injured)
                status = Config.Excel.VILLAGE_CURE;

            int percent = logic.ReportSatiety(id, member.satietyPercent);
            report.party.Add((member, life, status, coins, percent));
        }

        var time = logic.clock.time;
        report.operation.Clear();
        foreach (int id in master.GetUnlockedFacilities())
        {
            var site = Config.Excel.facilityConfig[id];
            int state = 0;
            if (logic.IsRebuilding(site.BuildingId))
                state = Config.Excel.VILLAGE_REPAIR;
            else if (logic.NeedsRebuild(site.BuildingId))
                state = Config.Excel.VILLAGE_RUIN;
            else if (time.phase == WorldDayPhase.Night && site.NpcCharacterId != 0
                && !DirectorSystem.WorksAtNight(site))
                state = Config.Excel.VILLAGE_REST;
            else if (courier != null && courier.facilityId == id)
                state = Config.Excel.VILLAGE_AWAY;
            else if (shops.TryGetValue(id, out var visit) && visit.phase == VisitPhase.Serving)
                state = Config.Excel.VILLAGE_BUSY;

            report.operation[id] = state;
        }

        int fuel = hearth == null ? 0 : fireRules.Remaining(hearth, time.totalMinutes);
        report.Refresh(time, logic.NeedsRebuild(fireRules.buildingId), fuel, fireRules);
    }

    /// <summary>Close on departure and update only changed counters.</summary>
    private void UpdateProduction()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (presentation.stock != null && presentation.stock.refreshDue)
            RefreshTownReport(presentation.stock, master);

        if (master.kitchenRequest)
            kitchenLetterPending = true;

        if (diningRevision != master.tasks.snapshotRevision)
            RefreshDining(master);

        int kitchen = mealOffer.facilityId;
        bool cooking = activeTaskId != 0 && activity.facilityId == kitchen && IsMealRecipe(activeTaskId);
        presentation.SetCooking(kitchen, cooking || IsMealRecipe(master.GetProductionRecipe(kitchen)));

        if (productionSite == 0)
            return;

        if (presentation.revival != null)
        {
            presentation.revival.Refresh(master);

            return;
        }

        var facility = Config.Excel.facilityConfig[productionSite];
        if (!IsNearFacility(facility) || (facility.NpcCharacterId != 0 && !presentation.CanVisit(facility))
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
        {
            CloseProduction();

            return;
        }

        if (presentation.workshop != null)
        {
            shops.TryGetValue(productionSite, out var customer);
            presentation.workshop.Refresh(master, customer?.phase, logic.clock.time.totalMinutes / 1440,
                courier?.facilityId == productionSite);

            return;
        }

        presentation.UpdateProductionProgress();
        int seconds = productionSite == TownProducts.current.inn || productionSite == TownProducts.current.clinic
            ? 0 : master.GetProductionSeconds(productionSite);
        int satiety = master.GetHero(master.mainHeroId).satiety;
        long gold = master.GetResourceValue(TownProducts.current.gold);
        if (productionRevision == master.revision && productionTasks == master.tasks.snapshotRevision
            && productionSeconds == seconds
            && shownSatiety == satiety && shownGold == gold)
            return;

        productionRevision = master.revision;
        productionTasks = master.tasks.snapshotRevision;
        shownGold = gold;
        shownSatiety = satiety;
        productionSeconds = seconds;
        presentation.RefreshRecipes(master, master.GetProductionCount(productionSite), seconds);
    }

    /// <summary>Only close the counter that accepted the materials.</summary>
    internal void FinishDelivery(ProductionChanged receipt)
    {
        IEnumerable<TaskResource> costs = receipt.operation == TaskOperation.MakeProduct
            ? TownProducts.current.products[receipt.productId].costs
            : TaskParameters.Definition(receipt.taskId).costs;
        long portions = receipt.operation == TaskOperation.MakeProduct ? receipt.deliveredPortions : 1;
        foreach (var cost in costs)
            presentation.QueueDelivery(receipt.facilityId, cost.id, cost.number * portions);

        if (productionSite == receipt.facilityId)
            CloseProduction();
    }

    /// <summary>Release visit controls without cancelling queued work.</summary>
    private void CloseProduction()
    {
        if (productionSite != 0)
            presentation.HideRecipes();

        productionSite = 0;
    }
}
