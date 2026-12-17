using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using System.Linq;
using System.Collections;
using UnityEngine;

/// <summary>Requests the forge after its configured system becomes active.</summary>
public sealed class BlacksmithOpenRequested : IEvent
{
    /// <summary>Shop requested by a world entrance or the default weapon guide.</summary>
    public int buildingId
    { get; set; } = 60002;

    /// <summary>Selected roster owner, or zero for the usual village entrance.</summary>
    public int heroId
    { get; set; }

    /// <summary>Optional owner of an asynchronous guide opening.</summary>
    public TaskPresentationAction guide
    { get; set; }
}

/// <summary>Coordinates forge pages and delegates business rules to its entity.</summary>
public sealed class BlacksmithSystem : RuntimeSystem
{
    /// <summary>Request owning the framework's current page load.</summary>
    private BlacksmithOpenRequested openingRequest;

    /// <summary>Current formula press while its confirmation artwork is loading.</summary>
    private ReqBlacksmithSelect pendingRecipe;

    /// <summary>Original configured frame wait before showing a committed construction result.</summary>
    private Coroutine resultDelay;

    /// <summary>Installs this system's event handlers.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<BlacksmithOpenRequested>(OnOpen);
        Subscribe<ReqBlacksmithClose>(OnClose);
        Subscribe<ReqBlacksmithRefresh>(OnRefresh);
        Subscribe<ReqBlacksmithSelect>(OnSelect);
        Subscribe<ReqBlacksmithSelectHero>(OnSelectHero);
        Subscribe<ReqBlacksmithQuantity>(OnQuantity);
        Subscribe<ReqForgeMaterial>(OnForgeMaterial);
        Subscribe<ReqBlacksmithAction>(OnAction);
        Subscribe<ReqBlacksmithCancel>(OnCancel);
        Subscribe<ReqBlacksmithUpgrade>(OnUpgrade);
        Subscribe<ReqBlacksmithUpgradeGo>(OnUpgradeGo);
        Subscribe<ReqBlacksmithUpgradeClose>(OnUpgradeClose);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);
        Subscribe<BlacksmithPurchaseFinished>(OnPurchaseFinished);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<TaskPresentationCancelled>(OnGuideCancelled);

        return true;
    }

    /// <summary>Releases owned pages and subscriptions.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.CancelPurchases();
        CloseBlacksmith();
    }

    /// <summary>Checks original access rules before opening the page.</summary>
    /// <param name="message">Manual or guide-owned request.</param>
    private void OnOpen(BlacksmithOpenRequested message)
    {
        OpenBlacksmith(message);
    }

    /// <summary>Opens one page through the framework's asynchronous loader.</summary>
    /// <param name="request">Owner of this opening.</param>
    /// <returns>Whether the request was accepted.</returns>
    private bool OpenBlacksmith(BlacksmithOpenRequested request)
    {
        if (!IsActive())
            return false;

        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var ui = UISystem.GetSingleton();
        if (!Config.Excel.blacksmithShopConfig.ContainsKey(request.buildingId))
            return false;

        var villageHome = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!villageHome)
            return false;

        if (!villageHome.village.buildings.IsAvailable(request.buildingId, tasks))
        {
            if (ui.TryGetWidget<UIHome>(out var home))
            {
                int feature = Config.Excel.homeBuildingConfig[request.buildingId].FeatureID;
                var condition = Config.Excel.homeBuildingConditionConfig.Values.Single(row =>
                    (HomeBuildingConditionOwner)row.OwnerKind == HomeBuildingConditionOwner.Feature
                    && row.OwnerID == feature);
                home.ShowFeedback(condition.DescriptionTextID);
            }

            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = request.buildingId,
                succeeded = false
            });

            return false;
        }

        ReportProgress();
        if (request.guide != null && request.guide.status != TaskActionStatus.Running)
            return false;

        int owner = request.heroId == 0 ? villageHome.village.hero.configurationId : request.heroId;
        if (!villageHome.village.heroes.Contains(owner))
            return false;

        if (openingRequest != null)
        {
            if (openingRequest.buildingId == request.buildingId && openingRequest.heroId == request.heroId
                && ReferenceEquals(openingRequest.guide, request.guide))
                return true;

            var previous = openingRequest.guide;
            CloseBlacksmith();
            if (previous != null && !ReferenceEquals(previous, request.guide))
                previous.Cancel();
        }

        if (ui.TryGetWidget<UIBlacksmith>(out _)
            && (entity.buildingId != request.buildingId || entity.selectedHero != owner))
            CloseBlacksmith();

        if (villageHome.village.buildings.Level(request.buildingId) == 0)
        {
            var repair = new BuildingRepairOpenRequested { buildingId = request.buildingId, guide = request.guide };
            XPluginUtility.FireEvent(repair);

            return repair.accepted;
        }

        if (ui.TryGetWidget<UIBlacksmith>(out _))
        {
            RefreshBlacksmith();
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = request.buildingId,
                succeeded = true
            });

            return true;
        }

        entity.SelectShop(request.buildingId);
        if (!entity.SelectHero(villageHome.village, owner))
            return false;

        openingRequest = request;
        WidgetSpritePath.Prepare(CatalogSprites(entity, villageHome.village), OnPrepared);

        return true;

        /// <summary>Opens only the catalog still owned by the original request.</summary>
        /// <param name="loaded">Whether all required images are available.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(openingRequest, request))
                return;

            if (!loaded)
            {
                OnBlacksmithOpened(null, request);

                return;
            }

            ui.OpenWidget<UIBlacksmith>(OnLoaded);
        }

        /// <summary>Retains request identity until the framework completes.</summary>
        /// <param name="widget">Loaded page.</param>
        void OnLoaded(UIBlacksmith widget)
        {
            OnBlacksmithOpened(widget, request);
        }
    }

    /// <summary>Collects actual recipe, shelf and recommendation art from the selected shop.</summary>
    /// <param name="forge">Current shop selection.</param>
    /// <param name="village">Live roster and inventory.</param>
    /// <returns>Addresses consumed by the existing sprite bindings.</returns>
    private static System.Collections.Generic.IEnumerable<string> CatalogSprites(BlacksmithEntity forge,
        HomeVillageEntity village)
    {
        var saved = village.CaptureEquipmentView();
        var recipes = forge.GetRecipes(village);
        var stock = saved.blacksmith.shelf.Where(item =>
            Config.Excel.blacksmithRecipeConfig[item.recipeId].BuildingID == forge.buildingId).ToArray();
        foreach (var recipe in recipes)
        {
            yield return recipe.PaperID == 0 ? recipe.IconPath : recipe.PaperIconPath;
            yield return recipe.QualityFramePath;
        }

        // The upgrade refreshes the shelf before the result overlay captures it.
        int level = village.buildings.Level(forge.buildingId);
        foreach (int id in village.buildings.GetAddedNormalFormula(forge.buildingId, level, level + 1))
        {
            yield return Config.Excel.homeBuildingFormulaConfig[id].IconPath;
            if (Config.Excel.blacksmithRecipeConfig.TryGetValue(id, out var recipe))
            {
                yield return recipe.IconPath;
                yield return recipe.QualityFramePath;
            }
        }

        foreach (var item in stock)
        {
            var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];
            yield return recipe.IconPath;
            yield return recipe.QualityFramePath;
        }

        int hero = forge.Recommend(saved, village.heroes, stock, recipes, out _, out _);
        if (hero != 0)
            yield return Config.Excel.blacksmithHeroConfig[hero].HeadIconPath;
    }

    /// <summary>Completes only the page load owned by this request.</summary>
    /// <param name="widget">Loaded page.</param>
    /// <param name="request">Original owner.</param>
    private void OnBlacksmithOpened(UIBlacksmith widget, BlacksmithOpenRequested request)
    {
        if (!ReferenceEquals(openingRequest, request))
            return;

        openingRequest = null;
        if (widget)
        {
            RefreshBlacksmith();
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                systemId = 10008,
                buildingId = request.buildingId,
                visible = true
            });
        }

        XPluginUtility.FireEvent(new HomeFacilityOpened {
            action = request.guide,
            buildingId = request.buildingId,
            succeeded = widget
        });
    }

    /// <summary>Closes a canceled guide-owned pending page.</summary>
    /// <param name="message">Canceled presentation.</param>
    private void OnGuideCancelled(TaskPresentationCancelled message)
    {
        if (openingRequest != null && ReferenceEquals(openingRequest.guide, message.action))
            CloseBlacksmith();
    }

    /// <summary>Forwards a displayed forge upgrade to the unique village transaction owner.</summary>
    /// <param name="message">Displayed input level captured by the actual original control.</param>
    private void OnUpgrade(ReqBlacksmithUpgrade message)
    {
        if (pendingRecipe != null)
            CloseConfirmation();

        var shop = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        if (message.expectedLevel == 0)
        {
            XPluginUtility.FireEvent(new BuildingRepairOpenRequested { buildingId = shop.buildingId });

            return;
        }

        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested {
            buildingId = shop.buildingId,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Starts the original displayed building-level guide without changing any prerequisite.</summary>
    /// <param name="message">Original condition-region navigation intention.</param>
    private void OnUpgradeGo(ReqBlacksmithUpgradeGo message)
    {
        var shop = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        int levelId = shop.buildingId * 1000 + home.village.buildings.Level(shop.buildingId);
        if (Config.Excel.homeBuildingLevelConfig.TryGetValue(levelId, out var definition)
            && definition.JumpGuideID != 0)
            XPluginUtility.FireEvent(new ContextGuideRequested { guideId = definition.JumpGuideID });
    }

    /// <summary>Shows the original new-formula result only after a successful forge commit.</summary>
    /// <param name="message">Exact successful transaction output.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        if (message.buildingId == 60002 || Config.Excel.blacksmithShopConfig.ContainsKey(message.buildingId)
            && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out _))
        {
            if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
                page.PlayUpgrade();

            int frames = Config.Excel.homeBuildingLevelConfig[message.buildingId * 1000 + message.level]
                .PopupDelayMilliseconds / 1000;
            if (frames > 0)
                resultDelay = XCoroutine.Run(DelayUpgradeResult(message, frames));
            else
                OpenUpgradeResult(message);
        }
    }

    /// <summary>Matches the original ShowUpgradeView integer DelayFrame conversion for construction.</summary>
    /// <param name="result">Exact successful construction output.</param>
    /// <param name="frames">Original configured wait in frames, independent of upgrade completion.</param>
    /// <returns>The owned original presentation wait.</returns>
    private IEnumerator DelayUpgradeResult(HomeBuildingUpgraded result, int frames)
    {
        for (int frame = 0; frame < frames; frame++)
            yield return null;

        resultDelay = null;
        OpenUpgradeResult(result);
    }

    /// <summary>Opens the framework-owned result using the already committed level pair.</summary>
    /// <param name="result">Immutable successful building output.</param>
    /// <returns>Whether the asynchronous page request was accepted.</returns>
    private bool OpenUpgradeResult(HomeBuildingUpgraded result)
    {
        if (!IsActive())
            return false;

        UISystem.GetSingleton().OpenWidget<UIBlacksmithUpgrade>(widget =>
        {
            if (widget)
            {
                var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                if (home)
                {
                    widget.Invalidate(home.village.buildings, result.buildingId, result.previousLevel, result.level);
                    widget.PrepareBackdrop(null);
                }
            }
            else if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
                page.CompleteUpgrade();
        });

        return true;
    }

    /// <summary>Displays a real unchanged transaction result without granting or reverting resources.</summary>
    /// <param name="message">Rejected building request.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        if (Config.Excel.blacksmithShopConfig.ContainsKey(message.buildingId)
            && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
        {
            page.CompleteUpgrade();
            page.ShowUpgradeRejected();
        }
    }

    /// <summary>Closes only the original forge upgrade result.</summary>
    /// <param name="message">Completed-result background intention.</param>
    private void OnUpgradeClose(ReqBlacksmithUpgradeClose message)
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIBlacksmithUpgrade)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            page.CompleteUpgrade();
    }

    /// <summary>Handles the page back intention.</summary>
    /// <param name="message">Back intention.</param>
    private void OnClose(ReqBlacksmithClose message)
    {
        CloseBlacksmith();
    }

    /// <summary>Releases presentation before Home ownership ends.</summary>
    /// <param name="message">Closing session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.CancelPurchases();
        CloseBlacksmith();
    }

    /// <summary>Confirms production quantities but reserves a chosen buyer's deal immediately.</summary>
    /// <param name="message">Selected row.</param>
    private void OnSelect(ReqBlacksmithSelect message)
    {
        if (!message.shelf && pendingRecipe != null && pendingRecipe.identity == message.identity)
            return;

        if (pendingRecipe != null)
            CloseConfirmation();

        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.Cancel();
        if (message.shelf)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var item = home.village.CaptureEquipment().shelf.FirstOrDefault(row => row.id == message.identity);
            if (item == null || !UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
                return;

            if (!message.trade)
            {
                page.ShowDetail(item);

                return;
            }

            entity.SelectEquipment(message.identity);
            ExecuteAction(BlacksmithAction.Sell);

            return;
        }

        int recipeId = checked((int)message.identity);
        var recipe = Config.Excel.blacksmithRecipeConfig[recipeId];
        var paths = Config.Excel.blacksmithCostConfig.Values.Where(cost => cost.RecipeID == recipeId)
            .Select(cost => Config.Excel.blacksmithMaterialConfig[cost.ItemID].FullIconPath)
            .Concat(new[] { recipe.IconPath, recipe.PaperIconPath, recipe.QualityFramePath });
        pendingRecipe = message;
        WidgetSpritePath.Prepare(paths, OnPrepared);

        /// <summary>Opens only the selected formula still available in this catalog.</summary>
        /// <param name="loaded">Whether all sprites in the confirmation are ready.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(pendingRecipe, message))
                return;

            var ui = UISystem.GetSingleton();
            if (!loaded || !IsActive() || !ui.TryGetWidget<UIBlacksmith>(out var catalog)
                || !catalog.DisplaysRecipe(recipeId))
            {
                pendingRecipe = null;

                return;
            }

            ui.OpenWidget<UIBlacksmithConfirm>(OnLoaded);
        }

        /// <summary>Retains request ownership until the native window has actually opened.</summary>
        /// <param name="widget">Original confirmation page.</param>
        void OnLoaded(UIBlacksmithConfirm widget)
        {
            if (!ReferenceEquals(pendingRecipe, message))
                return;

            pendingRecipe = null;
            if (!widget || !UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var catalog)
                || !catalog.DisplaysRecipe(recipeId))
            {
                CloseConfirmation();

                return;
            }

            entity.SelectRecipe(recipeId);
            RefreshBlacksmith();
        }
    }

    /// <summary>Accepts the owned buyer before showing equipment choices.</summary>
    /// <param name="message">Actual row identity.</param>
    private void OnSelectHero(ReqBlacksmithSelectHero message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!entity.SelectHero(home.village, message.heroId))
            return;

        CloseConfirmation();
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIBlacksmith>(out var page))
            page.ShowTradingShelf();

        RefreshBlacksmith();
    }

    /// <summary>Changes pending quantity without spending.</summary>
    /// <param name="message">Quantity step.</param>
    private void OnQuantity(ReqBlacksmithQuantity message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.ChangeQuantity(message.delta);
        RefreshBlacksmith();
    }

    /// <summary>Shows or follows a current recipe cost through the existing contextual guide.</summary>
    /// <param name="message">Selected ingredient and action.</param>
    private void OnForgeMaterial(ReqForgeMaterial message)
    {
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        if (!Config.Excel.blacksmithCostConfig.Values.Any(cost => cost.RecipeID == forge.selectedRecipe
            && cost.ItemID == message.itemId)
            || !UISystem.GetSingleton().TryGetWidget<UIBlacksmithConfirm>(out var page))
            return;

        var material = Config.Excel.blacksmithMaterialConfig[message.itemId];
        if (message.jump)
        {
            if (message.sourceIndex < 0 || message.sourceIndex >= material.JumpIDs.Count)
                return;

            CloseBlacksmith();
            XPluginUtility.FireEvent(new ContextGuideRequested {
                guideId = material.JumpIDs[message.sourceIndex],
                sourceItemId = material.ID
            });
        }
        else
            page.ShowSource(message.itemId);
    }

    /// <summary>Commits one validated transaction and refreshes from its durable result.</summary>
    /// <param name="message">Explicit operation intention.</param>
    private void OnAction(ReqBlacksmithAction message)
    {
        var shop = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        if (message.action == BlacksmithAction.Collect)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (home.village.CaptureEquipment().Income(shop.buildingId) == 0)
                return;
        }

        if (message.action == BlacksmithAction.Repair)
        {
            XPluginUtility.FireEvent(new BuildingRepairOpenRequested { buildingId = shop.buildingId });

            return;
        }

        if (message.action != BlacksmithAction.Sell)
            ExecuteAction(message.action);
    }

    /// <summary>Submits the exact selection to the village transaction owner once.</summary>
    /// <param name="action">Operation requested by the active shop page.</param>
    private void ExecuteAction(BlacksmithAction action)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        bool battleOccupied = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        int count = entity.quantity;
        int result = home.village.ExecuteBlacksmith(entity, action, tasks, battleOccupied);
        var ui = UISystem.GetSingleton();
        if (action == BlacksmithAction.Sell)
        {
            int feedbackId = result;
            if (result == 0)
            {
                int buyer = entity.selectedHero == 0 ? home.village.hero.configurationId : entity.selectedHero;
                feedbackId = Config.Excel.TEXT_BLACKSMITH_PURCHASING;
                if (home.village.IsInnServing(buyer))
                    feedbackId = Config.Excel.TEXT_BLACKSMITH_RESTING;
                else if (home.village.IsHospitalServing(buyer))
                    feedbackId = Config.Excel.TEXT_BLACKSMITH_HEALING;
            }

            entity.Cancel();
            RefreshBlacksmith();
            if (ui.TryGetWidget<UIBlacksmith>(out var catalog))
                catalog.ShowFeedback(feedbackId);

            return;
        }

        if (result == 0)
        {
            CloseConfirmation();
            XPluginUtility.FireEvent(new HomeVillageChanged());

            int feedback = action == BlacksmithAction.Forge ? Config.Excel.TEXT_BLACKSMITH_SUCCESS
                : action == BlacksmithAction.Repair ? Config.Excel.TEXT_BLACKSMITH_REPAIRED : 0;
            if (feedback != 0 && ui.TryGetWidget<UIBlacksmith>(out var page))
            {
                if (action == BlacksmithAction.Forge)
                {
                    var stock = home.village.CaptureEquipment().shelf;
                    page.PlayProduction(stock.Skip(stock.Count - count).ToArray(), entity.buildingId);
                }
                else
                    page.ShowFeedback(feedback);
            }
        }
        else if (ui.TryGetWidget<UIBlacksmithConfirm>(out var confirmation))
        {
            if (action == BlacksmithAction.Forge && result == Config.Excel.TEXT_BLACKSMITH_NO_MATERIAL)
            {
                var missing = entity.Quote(home.village.CaptureActivity(), out long price);
                if (missing.Count != 0)
                {
                    confirmation.ShowSupply(entity, missing, price);

                    return;
                }
            }

            confirmation.ShowFeedback(result);
        }
        else if (ui.TryGetWidget<UIBlacksmith>(out var page))
            page.ShowFeedback(result);
    }

    /// <summary>Reports a completed counter exchange after the village owner committed it.</summary>
    /// <param name="message">Exact counter action and its terminal business result.</param>
    private void OnPurchaseFinished(BlacksmithPurchaseFinished message)
    {
        if (message.result == 0)
            XPluginUtility.FireEvent(new HomeVillageChanged());
        else
            RefreshBlacksmith();

        int feedback = message.result == 0 ? Config.Excel.TEXT_BLACKSMITH_SOLD : message.result;
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIBlacksmith>(out var page))
            page.ShowFeedback(feedback);
        else if (message.result != 0 && ui.TryGetWidget<UIHome>(out var home))
            home.ShowFeedback(feedback);
    }

    /// <summary>Cancels the transaction selection.</summary>
    /// <param name="message">Cancel intention.</param>
    private void OnCancel(ReqBlacksmithCancel message)
    {
        CloseConfirmation();
    }

    /// <summary>Refreshes pages after committed economy changes.</summary>
    /// <param name="message">Committed change.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportProgress();
        RefreshBlacksmith();
    }

    /// <summary>Replays committed observations when a new task is dispatched.</summary>
    /// <param name="message">Updated task collection.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportProgress();
    }

    /// <summary>Reports absolute totals without coupling progress to task identities.</summary>
    private void ReportProgress()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        ReportConstructionTask(home.village);
        VillageTaskObservations.ReportEquipment(home.village);
        foreach (var shop in Config.Excel.blacksmithShopConfig.Values)
        {
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = Config.ETaskConditionType.BuildingUpLevelTo,
                param1 = shop.ID,
                value = home.village.buildings.Level(shop.ID)
            });
        }
    }

    /// <summary>Issues and observes a satisfied local construction task without granting its rewards.</summary>
    /// <param name="village">Committed village state, including restored constructed buildings.</param>
    /// <returns>Whether legal construction permits the configured task to be observed.</returns>
    private bool ReportConstructionTask(HomeVillageEntity village)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var definition = entity.GetConstructionTask(village, tasks);
        if (definition == null)
            return false;

        XPluginUtility.FireEvent(new TaskDispatchRequested { taskId = definition.ID });
        XPluginUtility.FireEvent(new TaskProgressReported {
            taskId = definition.ID,
            condition = definition.TaskConditionType,
            param1 = definition.Param1,
            param2 = definition.Param2,
            param3 = definition.Param3,
            value = village.buildings.Level(definition.Param1)
        });

        return true;
    }

    /// <summary>Refreshes entity inputs after a presentation tab selection.</summary>
    /// <param name="message">Page refresh intention.</param>
    private void OnRefresh(ReqBlacksmithRefresh message)
    {
        if (pendingRecipe != null)
            CloseConfirmation();

        RefreshBlacksmith();
    }

    /// <summary>Projects entities through Widget APIs.</summary>
    private void RefreshBlacksmith()
    {
        var ui = UISystem.GetSingleton();
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (ui.TryGetWidget<UIBlacksmith>(out var page))
        {
            var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
            bool gathering = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
                || runtime && runtime.IsGatheringPresented();
            page.Invalidate(entity, home.village, tasks, gathering);
        }

        if ((entity.selectedRecipe != 0 || entity.selectedEquipment != 0)
            && ui.TryGetWidget<UIBlacksmithConfirm>(out var confirmation))
        {
            if (confirmation.Invalidate(entity, home.village) && page)
                page.SetDealCovered(entity.selectedEquipment != 0);
        }
    }

    /// <summary>Releases confirmation and its pending selection.</summary>
    private void CloseConfirmation()
    {
        pendingRecipe = null;
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.Cancel();

        System.Type[] widgets = new System.Type[] {
            typeof(UIBlacksmithConfirm)
        };

        var ui = UISystem.GetSingleton();
        ui.CloseWidget(widgets, immediate: true);
        if (ui.TryGetWidget<UIBlacksmith>(out var page))
            page.SetDealCovered(false);
    }

    /// <summary>Releases all presentation and scene-input ownership.</summary>
    private void CloseBlacksmith()
    {
        openingRequest = null;
        pendingRecipe = null;
        if (resultDelay != null)
            XCoroutine.StopCoroutine(resultDelay);

        resultDelay = null;
        var entity = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        entity.Cancel();

        System.Type[] widgets = new System.Type[] {
            typeof(UIBlacksmithUpgrade),
            typeof(UIBlacksmithConfirm),
            typeof(UIBlacksmith)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
            systemId = 10008,
            visible = false
        });
    }
}

