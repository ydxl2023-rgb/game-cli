# Facility repair acceptance

Status: prepared; not executed. No production profile is touched.

Use a GUID-named LocalServer profile under this run folder. Bind HTTP/TCP through XLocalSession and click the actual Login Enter button using EventSystem raycast. Reuse FacilityTaskProbe's exception guard, server disposal, SQL reopen and screenshot helpers. Never initialize or overwrite Application.persistentDataPath data.

## First three facilities

1. Confirm all configured repair locations are reachable and task order comes from Facility.UnlockTask.
2. Click the real Home TaskClick button. Await arrival and a visible UIFacilityRepair button. At this point task progress, gold and unlockedFacilities must remain unchanged; NPC remains hidden.
3. Move outside Radius; button disappears and HomeWorld.RepairFacility rejects the operation without SQL changes. Navigate back.
4. On a paid task, set only the isolated SQL resource balance below cost. Click the real repair button; observe rejection, unchanged task/unlock rows and no repair effect. Restore isolated balance and refresh authoritative snapshot.
5. Click the real repair button, then invoke again while pending. Wait for RPC commit. Assert one debit, one reward, claimed task, one unlock row; a later direct duplicate RPC must be idempotent.
6. Immediately after commit, damaged geometry remains, repair effect exists and NPC is hidden. Pause both worlds during the effect. Compare effect progress/model visibility/NPC state before and after a real-time wait; all remain frozen. Resume and await configured RepairDuration.
7. Verify final mesh/material match RepairModel, old visual is gone, NPC appears at configured position, no duplicate NPC/effect. Collider/navigation occupancy and logical building identity remain stable.

## Lifecycle and compatibility

- Exit Home during facility 2's repair effect. Check effects/widgets/NPCs and outstanding callbacks are released. Reopen LocalServer with the same isolated database, log in: committed facility is immediately complete with NPC, no repeat effect/debit/reward.
- Separate fixture: upgrade a previous Ready record (progress=Target, claimed=0, costs already paid) for a RepairFacility task. Claim through the real task action. Assert no second debit, exactly one reward/unlock, normal repair presentation.
- Facilities 4/5 remain InteractFacility: arrival advances to Ready, explicit reward click unlocks; preserve existing behavior and rewards.
- Always-unlocked Well/Ruins are not counted as the five-task chain and remain visible throughout.
- SaveWorld stale checkpoint cannot erase master_facilities rows or repair state. Repeated login must not spawn duplicate NPCs.
- Observe full Unity Console, screenshots before/during/after repair, and real camera view for all three models. Keep results separate from static code review.

## Required implementation seams

- Existing public HomeWorld.RepairFacility(int facilityId).
- UIFacilityRepair actual Button binding/name; test locates a live widget and uses EventSystem raycast, not only method invocation.
- DisplayWorld repaired visual/effect owner and progress fields, or a narrow read-only inspection method.
- Existing MasterEntity.IsFacilityUnlocked, TaskParameters.Read, LocalServer database and HomeDisplayWorld facilityNpcs.

The prepared test helper below deliberately contains no assumptions about final widget private fields. Wire the repair button selection and model/effect state inspection after implementation lands.
