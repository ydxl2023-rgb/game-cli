# Paid horn completion and obtained-hero queue: isolated review

This is a source review pending R's actual same-Play result, not a confirmed defect or acceptance pass. B performed no Unity, formal source/config/resource, or user-save change. No patch is proposed while the existing indirect continuation must be assessed.

## Actual mechanism

|Original method/input/state/commit|Current target mechanism|Conclusion/difference|
|---|---|---|
|UIHornAnimationView.PlayStage1 waits the horn then calls VideoManager.PlayFullVideo; completion closes its view and TaskProxy.TaskReceiveRequest(currentTaskID, Backpack). PlayStage3 waits4.667 then closes and makes the same task claim. OnHide destroys its original UI effect|Current UIRecruit movie loopPointReached posts ReqRecruitMovieFinished; Fracture's RecruitWhistleView.Update sets completed and UIRecruitWhistle.CompletePresentation sends the same request. Current task economic owner is HomeVillage, not original remote TaskProxy|Retains presentation completion followed by task claiming, without duplicating wallet/save/framework ownership. The existing target movie failure/retry behavior is not changed in this review|
|VideoManager.PlayFullVideo's internal OnEnd calls StopVideo and closes Common/VideoPage before invoking the passed callback|RecruitSystem.OnMovieFinished calls HomeVillage.CompleteRecruitHorn first; it snapshots, RecruitEntity.CompleteHorn clears pendingHorn/adds completed, then commits. It then CloseRecruit, ReportProgress, Fire HomeVillageChanged|Completion commits once and does not deduct a second horn. A duplicate finish request after pendingHorn=0 returns false before further actions|
|Original horn callback claims its original task rather than sending a generic page-close intent|Current60112 Kind2/Horn and60218 Kind4/Fracture both have AutoClaim=1 in formal RecruitStepConfig|The current formal configurations explicitly supply a later success notification; absence of a direct ShowHeroReward call is not sufficient evidence of a missing continuation|

Actual success chain:

1. OnMovieFinished → CompleteRecruitHorn → pendingHorn=0 committed.
2. CloseRecruit immediately removes UIRecruit/UIRecruitWhistle/UIRecruitCall from the UISystem registry, cancels their existing loadingMap entries and resets openingStep/arrivalRequest plus transient Recruit selection. It fires HomeFacilityPresentationChanged(false).
3. ReportProgress snapshots completed recruitment steps and FireEvent(TaskProgressReported) for each. TaskSystem.OnProgress synchronously applies matching observations; an Active matching horn task becomes Completed before FireEvent returns.
4. ReportProgress sees AutoClaim!=0 and tasks.GetTask(id).status==Completed, then PostEvent(TaskClaimRequested).
5. XPluginUtility.DispatchEvents drains its queue until empty; posted requests can therefore generate additional posted notifications in the same dispatch cycle. TaskSystem.OnClaim calls the original entity-owned Claim, saves, and posts TaskClaimed(result).
6. RecruitSystem.OnTaskClaimed accepts result==Claimed and calls ShowHeroReward. At this point pendingHorn=0, openingStep=null and the paid page has left the registry. ShowHeroReward can open the existing durable pending reward queue if no pendingCall/other Recruit modal still owns it.

There is no indirect call from CloseRecruit itself, RecruitEntity.Cancel, HomeVillageChanged, UIWidget.Close/Unref/Deactive or a generic framework close notification to ShowHeroReward. The actual indirect call is the successful automatic task claim. HomeSystem.OnVillageChanged reports village observations and refreshes presentation, but does not fire HomeReady/HomeSessionAvailable as part of that handler. The current production sources do not subscribe a generic Widget event in RecruitSystem. UIRecruit.StopMovie detaches VideoPlayer callbacks; the Whistle OnDisable releases its stage/RenderTexture. Neither emits a second business completion or ReqRecruitClose during cleanup. No extra requested/ready/generation field or lifecycle wrapper is warranted by these paths.

## Input reachability and limits

RecruitEntity.Execute can create pendingHorn only if the step's prerequisite is Claimed, the target step is currently Active, required facility exists and recruit.completed does not already contain the step. A positive configured cost is checked/deducted only in this transaction. Consequently an input with pendingHorn=60112/60218 while that same task is already Claimed/completed is not an output of the current legal Execute path. It can occur in a deliberately constructed capability fixture, but that fixture shape must not be reported as a natural production failure.

If a fixture supplies pendingHorn on an already Claimed task, ReportProgress will not post a claim for that task; a claim explicitly retried would return AlreadyClaimed, which OnTaskClaimed ignores. In that shape no direct continuation currently occurs after the horn. This source fact does not by itself authorize adding redundant behavior or relaxing valid fixture requirements. R must record the originating input and task status/result before deciding whether a product gap exists.

Likewise, a real rejected/missing-receiver/overflow task claim would not produce Claimed. That is a distinct transaction failure to report and retain, not evidence that a successful horn cleanup omitted a callback. The existing queue still persists and can be retried by an authorized later trigger/restart. Whether such a deliberately failed task-claim shape requires another immediate presentation path is not established by this source-only review.

The separate external UILoader null-resource test described by M preserved ownership/receipts/money/pending queue, cleared loadingMap and restored Home with only the expected framework error. B did not repeat or reinterpret that independent evidence. This review does not add an automatic resource retry policy.

## Targeted independent parameters

R should retain raw event/result and ledger evidence for both formal paid-completion variants if their current testing inputs support them:

|Parameter|Required state and observation|
|---|---|
|60112 Horn/movie|A lawful paid pending60112 created while its task was Active; verify actual movie completion, one cost deduction, completed receipt once, pendingHorn→0, TaskClaimRequested→TaskClaimed(Claimed), then pending activation page in the same Play without re-login|
|60218 Fracture|A lawful pending60218 created while its task was Active, using original delayed fracture input/completion; cost0, same completed/claim/pending queue handoff; original stage/RenderTexture eventually cleaned|

For either parameter the reward activation identity can be30127→127 or30138→138 under a declared capability fixture; that does not prove a natural cross-chapter acquisition chain. Record whether the hero was new/duplicate and preserve the existing valid AutoUse transaction evidence. Additional failure, duplicate completion, loader failure and full restart evidence already valid on this exact candidate should be reused by impact, not repeated mechanically. A fixture with an already Claimed horn task must be labeled separately, with no natural-flow claim.

R has been asked to provide pendingHorn's task status/claimed receipt before completion, actual TaskClaimed result and same-Play display outcome. Until that response, this review has no dynamic verdict. If a legal current input fails despite the indirect path, inspect the event/claim outcome first and then prepare the smallest isolated change; do not add a second state machine, loading flag, cancel generation or lifecycle wrapper.
