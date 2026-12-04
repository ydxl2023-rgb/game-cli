# Independent direct-flow review

Read-only review of MasterSystem, PlayWorld, HomeWorld, HomeSystem, RuntimeSystem and remaining Systems boolean fields. Reviewed actual RPC registration/removal and message queue. Implementation was still the previous version when read; observations below review the planned removal and identify integration conditions, not a claim that final code passed.

## Confirmed redundant ownership mirrors

Master homeRequested/homeCreated/closing mirror module/world ownership; failure can be carried by the failure event/local continuation rather than retained on Master. responseRegistered duplicates the world's protocol lifetime: current UnregisterProtocol removes the sender if found and tolerates absent mappings. started duplicates active PlayWorld state after its synchronous PrepareActors method finishes.

## Integration risks to check without restoring parallel flags

- Load state persists throughout scene loading. Removing heroRequestId and checking only Load permits duplicate EnterHome replies to reapply hero and construct another presentation. Use existing loadingHero/presentation ownership or unregister the one-shot response after acceptance; no new boolean is needed.
- RPC queue stores packets, not receiver instances. Delivery resolves current registered handlers. After cancel/reopen, an old remote response could reach the new Load world; state alone cannot correlate it. Current synchronous local service plus deferred reentry can avoid that timing. Do not claim remote stale-response isolation without an actual transport contract. This does not justify speculative remote states in this local task.
- Removing Master cancellation flags means deferred EnterHome/FinishEntry must use actual current ownership or cancel their existing coroutine. In particular ReturnToLogin between ready event and deferred FinishEntry should not unload the restored Login. Validate real ordering, not old flag-based assertions.
- HomeWorld startup failure can synchronously emit failure then closed before deferred unload runs. Ensure closing an already-closed world does not leave Login busy waiting for a second HomeClosed. Carry failure in the event path rather than a Master field.
- PlayWorld PrepareActors runs synchronously before Load; state remains None during it. Actual Home preparation does not reenter Start, so replacing started with state is valid for current usage.

## Other fields reviewed

No further unambiguous lifecycle mirror was found in the remaining Systems fields. Hero isUnlocked is persistent domain data; pointerPressed/keyboardMoving/focused are input history; resource disposed fields have no separate equivalent state. LogicWorld stepping/preparing represent callback phases within Running (not copies of world lifecycle); published distinguishes failed initialization from a visible initial frame. Removing these needs changing those contracts, not merely querying Running. Render sampled distinguishes first pose from prior-pose interpolation. This review does not declare those broader designs optimal; it distinguishes them from the exact redundant Master ownership mirrors requested.

No production code or Unity assets edited. Final runtime acceptance belongs to the integrating parent.
