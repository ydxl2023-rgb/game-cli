using System.Collections.Generic;
using System.Linq;

/// <summary>Projects only the records needed by readers, retaining mutable ledgers inside the village.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Primary hero key used by equipment confirmations.</summary>
    internal int primaryHeroId
    { get { return state.heroId; } }

    /// <summary>Current daily horn purchases.</summary>
    internal int hornPurchases
    { get { return state.explore.horn?.purchased ?? 0; } }

    /// <summary>Next supply boundary, absent on a legacy profile.</summary>
    internal long? hornDeadline
    { get { return state.explore.horn?.nextRefreshTicks; } }

    /// <summary>Pending conversation identity.</summary>
    internal int pendingHorn
    { get { return state.recruit.pendingHorn; } }

    /// <summary>Unacknowledged result hero identity.</summary>
    internal int pendingCall
    { get { return state.recruit.pendingCall; } }

    /// <summary>Completed normal calls.</summary>
    internal long regularCalls
    { get { return state.recruit.regularCount; } }

    /// <summary>Whether a presentation is still owed.</summary>
    internal bool hasHeroRewards
    { get { return state.recruit.pendingRewards.Count > 0; } }

    /// <summary>Unpresented call reward identity.</summary>
    internal string pendingCallReward
    { get { return state.recruit.HasPendingCallReward() ? state.recruit.pendingCallReceipt : null; } }

    /// <summary>Actual level change of the pending receipt.</summary>
    internal (int before, int after) pendingCallLevels
    { get { return (state.recruit.pendingCallLevelBefore, state.recruit.pendingCallLevelAfter); } }

    /// <summary>Counts search purchases independently of active map entrances.</summary>
    internal int searchPurchases
    { get { return state.explore.search?.purchases.Count ?? 0; } }

    /// <summary>Counts paid calls for one stage.</summary>
    /// <param name="stageId">Fixed stage identity.</param>
    /// <returns>Committed assembly count.</returns>
    internal int AssemblyCount(int stageId)
    {
        return state.assemblies.TryGetValue(stageId, out var receipts) ? receipts.Count : 0;
    }

    /// <summary>Freezes assembly observations before synchronous progress callbacks.</summary>
    /// <returns>Counts without the receipt histories.</returns>
    internal Dictionary<int, int> CaptureAssemblyCounts()
    {
        return state.assemblies.ToDictionary(pair => pair.Key, pair => pair.Value.Count);
    }

    /// <summary>Returns the current cleared stage identities.</summary>
    /// <returns>Detached set for entry widgets.</returns>
    internal HashSet<int> CapturePassedStages()
    {
        return VillageCopy.Copy(state.passedStages);
    }

    /// <summary>Projects only service fields required for the inn.</summary>
    /// <returns>Detached diners and automatic service preference.</returns>
    internal InnSave CaptureDiners()
    {
        return new InnSave { automatic = state.inn.automatic, visits = VillageCopy.Copy(state.inn.visits) };
    }

    /// <summary>Reads a hero's actual unlocked star level.</summary>
    /// <param name="heroId">Owned or previewed identity.</param>
    /// <returns>Zero before ownership.</returns>
    internal int OwnedStar(int heroId)
    {
        return state.growth.TryGetValue(heroId, out var progress) ? progress.star : 0;
    }

    /// <summary>Reads the selected region using original area rules.</summary>
    /// <param name="explore">Area rule owner.</param>
    /// <returns>Original region identity.</returns>
    internal int CurrentArea(ExploreEntity explore)
    {
        return explore.ReadCurrentArea(state);
    }

    /// <summary>Reads the saved region level.</summary>
    /// <param name="explore">Level rule owner.</param>
    /// <param name="areaId">Original region.</param>
    /// <returns>Current configuration row.</returns>
    internal Config.ExploreLevel ExploreLevel(ExploreEntity explore, int areaId)
    {
        return explore.ReadLevel(state, areaId);
    }

    /// <summary>Reads map visibility and requirements.</summary>
    /// <param name="explore">Area rule owner.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Detached area rows.</returns>
    internal ExploreAreaSnapshot[] CaptureAreas(ExploreEntity explore, long now)
    {
        return explore.ReadAreas(state, now);
    }

    /// <summary>Reads the known stages.</summary>
    /// <param name="explore">Area rule owner.</param>
    /// <returns>Detached stage rows.</returns>
    internal ExploreStageSnapshot[] CaptureStages(ExploreEntity explore)
    {
        return explore.ReadStages(state);
    }

    /// <summary>Projects dispatches using their committed timing and hunting outcomes.</summary>
    /// <param name="explore">Map rule owner.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Detached display positions and health.</returns>
    internal ExploreMapHeroSnapshot[] CaptureMapHeroes(ExploreEntity explore, long now)
    {
        return explore.CaptureMapHeroes(state, now);
    }

    /// <summary>Freezes counters before synchronous task notifications.</summary>
    /// <returns>Per-event and per-region counts.</returns>
    internal ExploreSave CaptureExploreProgress()
    {
        return new ExploreSave
        {
            counts = VillageCopy.Copy(state.explore.counts),
            areaSelections = VillageCopy.Copy(state.explore.areaSelections),
            areaLevels = VillageCopy.Copy(state.explore.areaLevels)
        };
    }

    /// <summary>Reads current roster capacity and ordered deployment.</summary>
    /// <param name="capacity">Number of unlocked slots.</param>
    /// <returns>Detached roster.</returns>
    internal BattleDeploymentSave CaptureDeployment(out int capacity)
    {
        capacity = BattleDeploymentEntity.Capacity(state);

        return BattleDeploymentEntity.Capture(state, heroes);
    }

    /// <summary>Checks a detached formation against the authoritative service state.</summary>
    /// <param name="deployment">Requested roster.</param>
    /// <param name="gathering">Whether the roster is departing for battle.</param>
    /// <returns>Original deployment decision.</returns>
    internal BattleDeploymentStatus ValidateDeployment(BattleDeploymentSave deployment, bool gathering)
    {
        return BattleDeploymentEntity.Validate(state, heroes, deployment, gathering);
    }

    /// <summary>Freezes defeat guidance and area context once at assembly.</summary>
    /// <param name="stageId">Selected stage.</param>
    /// <param name="tasks">Current chapter progress.</param>
    /// <param name="explore">Area rule owner.</param>
    /// <returns>Independent settlement inputs.</returns>
    internal FightSettlementContext CaptureSettlement(int stageId, TaskCollectionEntity tasks, ExploreEntity explore)
    {
        return BattleSettlementEntity.Capture(stageId, state, tasks, explore);
    }

    /// <summary>Builds only the hero cards and one independent inventory projection.</summary>
    /// <returns>Owned and preview cards.</returns>
    internal HeroCard[] CaptureHeroCards()
    {
        return HeroCard.Build(state, BattleDeploymentEntity.Capture(state, heroes));
    }

    /// <summary>Computes one hero's stats with detached equipment instances.</summary>
    /// <param name="heroId">Owned identity.</param>
    /// <returns>Current attributes.</returns>
    internal BlacksmithAttributes CaptureAttributes(int heroId)
    {
        return BlacksmithEntity.CaptureAttributes(state, heroId);
    }

    /// <summary>Tests one equipment condition against the three authoritative slot maps.</summary>
    /// <param name="heroId">Owned identity.</param>
    /// <param name="tier">Minimum tier.</param>
    /// <param name="quality">Minimum quality.</param>
    /// <param name="slot">Required equipment type or minus one.</param>
    /// <returns>Whether a matching piece is equipped.</returns>
    internal bool WearsEquipment(int heroId, int tier, int quality, int slot)
    {
        for (int index = 0; index < 3; index++)
        {
            if (!state.blacksmith.Owners(index).TryGetValue(heroId, out var item))
                continue;

            var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];
            if (recipe.Tier >= tier && recipe.Quality >= quality && (slot == -1 || recipe.Slot == slot))
                return true;
        }

        return false;
    }

    /// <summary>Counts actual occupied equipment slots for one owner.</summary>
    /// <param name="heroId">Owned identity.</param>
    /// <returns>Occupied slot count.</returns>
    internal int WornCount(int heroId)
    {
        int count = 0;
        for (int slot = 0; slot < 3; slot++)
            if (state.blacksmith.Owners(slot).ContainsKey(heroId))
                count++;

        return count;
    }

    /// <summary>Retrieves one shelf recipe with the original single match requirement.</summary>
    /// <param name="equipmentId">Selected instance.</param>
    /// <returns>Recipe identity.</returns>
    internal int ShelfRecipe(long equipmentId)
    {
        return state.blacksmith.shelf.Single(item => item.id == equipmentId).recipeId;
    }

    /// <summary>Counts shelf space occupied in one building.</summary>
    /// <param name="forge">Production rule owner.</param>
    /// <returns>Current stock.</returns>
    internal int Stock(BlacksmithEntity forge)
    {
        return forge.Stock(state);
    }

    /// <summary>Quotes a batch without exposing holdings.</summary>
    /// <param name="forge">Production rule owner.</param>
    /// <param name="price">Total diamond cost.</param>
    /// <returns>Current missing material totals.</returns>
    internal Dictionary<int, long> Quote(BlacksmithEntity forge, out long price)
    {
        return forge.Quote(state, out price);
    }

    /// <summary>Resolves one available conversation.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="buildingId">Conversation source.</param>
    /// <param name="tasks">Current chapter progress.</param>
    /// <returns>Matching rule or no conversation.</returns>
    internal Config.RecruitStep FindStep(RecruitEntity recruit, int buildingId, TaskCollectionEntity tasks)
    {
        return recruit.FindStep(buildingId, state, tasks);
    }

    /// <summary>Quotes a call using actual drawn candidates.</summary>
    /// <param name="multiplier">Requested multiplier.</param>
    /// <returns>Actual cost in diamonds.</returns>
    internal long CallCost(int multiplier)
    {
        return RecruitEntity.GetCallDiamondCost(state, multiplier);
    }

    /// <summary>Reads only the next unpresented reward.</summary>
    /// <returns>Detached receipt or null.</returns>
    internal HeroRewardReceipt NextHeroReward()
    {
        var rewards = state.recruit.pendingRewards;

        return rewards.Count == 0 ? null : VillageCopy.Copy(rewards[0]);
    }

    /// <summary>Captures accepted conversations before dispatching chapter observations.</summary>
    /// <returns>Detached completed steps.</returns>
    internal HashSet<int> CompletedSteps()
    {
        return VillageCopy.Copy(state.recruit.completed);
    }

    /// <summary>Projects current call results, candidates, growth and inventory.</summary>
    /// <returns>Independent inputs for retained recruit popups.</returns>
    internal HomeVillageSave CaptureCallView()
    {
        return new HomeVillageSave
        {
            heroId = state.heroId,
            items = VillageCopy.Copy(state.items),
            growth = VillageCopy.Copy(state.growth),
            recruit = new RecruitSave
            {
                heroes = VillageCopy.Copy(state.recruit.heroes),
                regularCount = state.recruit.regularCount,
                pendingCall = state.recruit.pendingCall,
                pendingCallReceipt = state.recruit.pendingCallReceipt,
                pendingCallCandidates = VillageCopy.Copy(state.recruit.pendingCallCandidates),
                pendingCallFragments = state.recruit.pendingCallFragments,
                callDrawn = VillageCopy.Copy(state.recruit.callDrawn),
                callCandidates = VillageCopy.Copy(state.recruit.callCandidates),
                callPoolSequence = state.recruit.callPoolSequence,
                callLevel = state.recruit.callLevel,
                callExp = state.recruit.callExp,
                callMultiplier = state.recruit.callMultiplier,
                callExpiresAt = state.recruit.callExpiresAt,
                callFreeRefreshes = state.recruit.callFreeRefreshes,
                callAbandonWarningDay = state.recruit.callAbandonWarningDay
            }
        };
    }
}
