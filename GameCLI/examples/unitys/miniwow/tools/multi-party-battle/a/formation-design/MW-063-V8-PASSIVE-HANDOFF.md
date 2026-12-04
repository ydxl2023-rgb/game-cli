# MW-063 v8: actual passive exploration ownership and UI startup prerequisites

This addendum supersedes the earlier broad `IsAway(heroId)` qualification conclusion. It records two **M integration defects**, not R acceptance passes. No framework package, public save, journey completion, dispatch progression or scene actor is modified by A's fix.

## Source and target mechanism comparison

Original HotUpdate DLL SHA256 remains `744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415`. Exact original/target source hashes are in `source-evidence-v8.json`.

|Actual original method chain|Inputs, checks, state/submit and cleanup|Existing target mechanism|Reuse / necessary difference|
|---|---|---|---|
|HeroProxy.RequestDeployHero / RequestFastDeployHero|Only the client IsGathered gate rejects deployment changes. Successful server ack changes deployed IDs and returned HP/area/status, then notifies. A passive exploration area is not itself a client-side deployment prohibition.|BattleEntrySystem gate refuses mutations while FightRuntime exists; aggregate Snapshot→A domain validation→Commit remains the only deployment transaction.|No broad village-service IsAway(heroId) rule is added to original deployment. HP/hospital/rest and real ownership/capacity restrictions remain the product's already accepted local qualification, rather than copying server treatment/rebirth fees.|
|HeroProxy.GroupMatchRequest → GatherHero notification → BuildingGameMode.OnGatherHeroes / local GatherMove|Requires more than two deployed IDs. Ack gives groupMap, updates HeroData.Group and IsGathered, then all three groups/all members are passed to GatherMove. GatherMove finds the actual hero and calls ForceGather with real camp destination.|BattleEntry.Gather validates complete ordered deployment, captures B's real attributes and resolves the report. Then BattleEntrySystem creates FightRuntime and Prepare; readiness remains a later actual callback.|Validation must admit passive explorers before the runtime can own them; rejecting their ordinary departing state before runtime creation deadlocks this already accepted path.|
|BuildingHeroAI.ForceGather → AddAction / CheckNextAction|If an ExploreHero exists, settle delayed local modifiers and force GotoTransfer. Queue force-overlap rebirth/tax/healing/gather actions; state priority and CanBreak decide interruption. This is an actual takeover sequence, not a requirement to wait until autonomous exploration returns by itself.|Existing HomeExploreDispatchRuntime.Tick observes FightRuntime, stops only its owned actor routes with a one-point current-position route, and clears its route IDs. Existing ExploreSystem.UpdateExplore sees the same runtime and advances dispatches with paused=true.|No new recall API, fake arrival, forced story completion or preemptive phase rewrite. Current signed local map-energy/credit rules remain unchanged; unknown server delayed-modifier formulas are not invented.|
|BuildingHeroStateExplore.OnBreak / OnExit; BuildingHeroStateGotoGather.OnEnter / OnBreak; BuildingHeroStateGather.OnEnter|Breaking Explore removes its actual map hero and stops movement; GotoGather walks to its real destination, then finishes and queues Gather. Breaking GotoGather stops movement. Gather enters and emits the single-hero-ready notification.|ExploreEntity.AdvanceDispatches(paused=true) changes each non-Home/non-Suspended dispatch to Suspended, retires dispatchId and zeros only deadline, preserving stamina/pending stamina/counts/energy. Timed map snapshots no longer include Suspended. ArriveDispatch rejects retired identity/phase; ExploreSystem.OnDispatchArrived rejects during FightRuntime.|The target's existing native gathering visual owner and route cleanup remain as signed. A does not teleport village business actors or mark arrival/assembly/victory. M/R must still verify the actual rendered takeover, travel and final ready callback.|
|Original dissolve notification returns heroes to their AI selection|Dissolve clears gathered ownership and selects actions again; no fake battle reward or victory on cancel.|FightRuntime destruction clears the live owner. Existing ExploreSystem clock passes paused=false; AdvanceDispatches changes Suspended→Home and accepts normal eligible Departing with current legal energy. No pending event credit is granted by pause or resume.|Reuses MW-026's committed pause/resume policy; this fix changes no transaction rules and does not introduce a new cancel/reward receipt.|

## Exact qualification correction

Actual target `ExploreSave.IsAway()` means the explicit introductory journey has an active phase other than None/Completed. Actual `ExploreSave.IsAway(heroId)` adds ANY non-Home passive dispatch to that service exclusion, including Departing and Suspended. Hospital/services legitimately use that broader overload, but it is unsuitable for the battle takeover boundary.

The single predicate becomes:

```csharp
&& !(saved.explore.IsAway()
    && Config.Excel.exploreJourneyConfig[saved.explore.journeyId].HeroID == hero.configurationId)
```

Only an active explicit journey excludes its own configured hero. This exclusion remains necessary because the existing HomeVillageRuntime.MoveExplorer explicit journey route does not use the passive battle-pause ownership path. The passive dispatch fields do not imply such a nonpreemptible explicit journey. This is a business category correction supported by the source call chain and target ownership methods, rather than removing all away/recovery checks to satisfy the sample.

A changes only BattleDeploymentEntity.IsEligible and its summary. Null old-save projection, unique owned identity, compact lane/slot positions, capacity4/6, primary rest, hospital state and HP remain unchanged. Runtime/System already provide actual ownership gates; no new route, event, guard flag or shared Home file change is required.

## Real input evidence and development verification

M's second real player-entry run `client/Library/GameCLI/MultiPartyBattle/development/20261204-145141-party/initial.json` has explicit journey1 phaseCompleted(5), deployment=null and actual125/129/133 passive dispatches phaseDeparting(1). Each has IsAway(id)=true, while parameterless IsAway()=false. The previous rule therefore projected zero default heroes before the existing pause owner could be created. The failed2/1/1 assertion and screenshot are preserved in that original run directory; M restored the protected original save and verified its hash.

`passive-source-save-check/inputs.json` identifies and hashes a read-only copy of that exact input. The check links unchanged production ExploreEntity (including actual ExploreSave), ExploreDispatchRules, ExploreDispatchSave, ExploreMapHeroSnapshot, A deployment/entry and B resolver/report/snapshot. Framework/roster/attribute-provider boundaries and mathematical vector helpers are explicitly stubbed; no Unity lifecycle or aggregate Commit claim is made.

`results.json` and `raw.txt`: **26 additional development checks / zero failures**. Covers exact actual source phase/owned/health values → three default heroes without save changes → actual139 membership produces2/1/1 → four members reach real101002 resolution; real production dispatch pause retires IDs/setsSuspended, grants no stamina/count/energy, repeat-pause no-op, stale world arrival rejected, normal release resumes eligible departure; all seven passive phases can yield; all four active explicit story phases still exclude only their owner; dead/hospital/rest remain rejected. Initial33 stubbed checks alone did not prove this actual away-state distinction and are not presented as independent acceptance or a substitute for this补证.

## Target extension synchronizer registration prerequisite

M's first real Home402 run `20261204-144614-party/failure-console.json` failed UIWidget.Ref with `no implement sync action by type SyncFancyGridClick`. The actual base MetadataSyncFactory constructor registers only its base synchronizers; classes being present and offline compilation succeeding does not register widget-extension actions. GetAction throws before page binding if the action name is absent.

M's shared GamePlugin.InstallUISystem now explicitly registers both `SyncFancyGridScrollView` and `SyncFancyGridClick` alongside the existing `SyncAnchoredPosition`, **before** UISystem.Startup. This is the actual target startup prerequisite. No framework package was modified or made to silently fall back. Source hashes include GamePlugin and MetadataSyncFactory. This correction and compilationConsole0 are integration evidence; the earlier offline291-source compile did not prove factory registration and is not used to claim runtime readiness.

Final native UIU1-U6, real player deployment/gathering,101002 victory/return/restart, cancel/late arrival, MW-026 compatibility and protected-save restoration still require M's concrete candidate followed by R's independent acceptance. No new063 pass/done is claimed here.
