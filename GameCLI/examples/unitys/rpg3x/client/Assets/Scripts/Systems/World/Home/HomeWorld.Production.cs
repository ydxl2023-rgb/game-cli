using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Route visits to the recipes learned at each facility.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Facility currently serving the player.</summary>
    private int productionSite;

    /// <summary>Last inventory revision displayed.</summary>
    private long productionRevision;

    /// <summary>Remaining time shown on the next delivery.</summary>
    private int productionSeconds;

    /// <summary>Visit the selected NPC at a completed simulation boundary.</summary>
    private void UpdateNpcVisit()
    {
        var position = logic.position;
        int selected = presentation.UpdateNpcPrompt(new UnityEngine.Vector2(position.X.Float, position.Z.Float),
            !menuVisible && departure == null && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero);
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
            OrderRecipe, CloseProduction);
        UpdateProduction();

        return true;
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

    /// <summary>Invite the first diner only when a portion can actually be sold.</summary>
    internal void RefreshDining(MasterEntity master)
    {
        bool open = mealOffer.openAfter == 0 || master.tasks.GetStatus(mealOffer.openAfter) == TaskStatus.Claimed;
        var sale = DirectorSystem.MealOrder(master.tasks.Capture(), mealOffer);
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

        var recipe = Config.Excel.taskConfig[taskId];

        return recipe.Condition == "ProduceItem" && recipe.Rewards[0].Id == mealOffer.materialId;
    }

    /// <summary>Close on departure and update only changed counters.</summary>
    private void UpdateProduction()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        int kitchen = mealOffer.facilityId;
        bool cooking = activeTaskId != 0 && activity.facilityId == kitchen && IsMealRecipe(activeTaskId);
        presentation.SetCooking(kitchen, cooking || IsMealRecipe(master.GetProductionRecipe(kitchen)));

        if (productionSite == 0)
            return;

        var facility = Config.Excel.facilityConfig[productionSite];
        if (!IsNearFacility(facility) || (facility.NpcCharacterId != 0 && !presentation.CanVisit(facility))
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
        {
            CloseProduction();

            return;
        }

        int seconds = master.GetProductionSeconds(productionSite);
        if (productionRevision == master.revision && productionSeconds == seconds)
            return;

        productionRevision = master.revision;
        productionSeconds = seconds;
        presentation.RefreshRecipes(master, master.GetProductionCount(productionSite), seconds);
    }

    /// <summary>Release visit controls without cancelling queued work.</summary>
    private void CloseProduction()
    {
        if (productionSite != 0)
            presentation.HideRecipes();

        productionSite = 0;
    }
}
