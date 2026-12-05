# Actor structure

Scope: initial C# battle structure, without damage, target geometry, skill execution or AI decision implementations.

## Confirmed structure

- IActor owns properties, skills, buffs and an optional IAIAgent. There are no Set classes and no runtime/context reference on the actor.
- XActor is the default storage implementation. IBuff, ISkill and IAIAgent remain extension contracts, not fake gameplay implementations.
- ActorUtility.cs is one static file. It currently implements skill level assignment, cooldown reset, buff removal with modifier cleanup, and basic dispelling. It has no Update/Tick and no static mutable state.
- Runtime creates actors through RegisterActor, owns their membership and team changes, and exposes them as IActor. Friends exclude self; equal camp IDs are friendly and different IDs are hostile. No neutral/alliance rules are inferred yet.
- Relationship lists are read-only live views, sorted by actor ID. Removal and fight destruction clear them, including references retained by callers.
- Initial ID-only creation uses camp zero; callers can set teams before submitting inputs. Existing creation defaults to 1/30 second; an overload accepts an explicit positive f64 step.
- Each accepted input frame updates every actor once. Missing frames do not advance timers. Update order is buff expiration, cooldowns, AI. Actor callbacks must not mutate the runtime roster or recursively step.
- Roster edits require no queued inputs and no active update. They fail explicitly rather than invalidating accepted frames. Spawn/despawn commands are emitted before movement in the next frame, or included in the final destruction frame.
- A callback exception faults simulation instead of replaying a partly updated frame; the owning system can still destroy and release the runtime. This is not transactional rollback.

## Properties

Property identifiers are positive configuration integers. The library does not reference generated product configuration.

`finalValue = (baseValue + sum(flat)) * (1 + sum(ratio))`

Numeric storage uses the existing f64 library. It does not introduce float conversion, per-property clamps or rounding rules. The underlying library's overflow behavior is unchanged.

Modifier data is copied on registration. IDs must be unique within an actor; source IDs identify instances, including buff instances. CopyProperties deep-copies all contributions. ApplyProperties replaces matching properties, adds missing ones and preserves the rest; conflicting modifier IDs are rejected before committing.

Snapshots preserve source identities. Applying another actor's snapshot does not transfer buffs or rewrite ownership; callers must resolve that ownership before applying it.

## Skill and buff boundaries

AddSkill/AddBuff are data registration operations, not gameplay casts or buff effect application. ISkill/IBuff scalar setters support the initial storage contract; callers must keep identity fields stable and use ActorUtility for business operations. Configuration validation, stacking/refresh policies, callbacks, passive effects and full cast requests remain future work.

Actor Update expires timed buffs and revokes property modifiers with the buff instance ID. Permanent buffs do not count down. Low-level RemoveBuff only removes data; use RemoveBuffEffects for normal removal with cleanup. No periodic damage or damage formula is implemented.

## Reference mapping

- Legacy XFightEntity.UpdateOpponentList -> runtime-owned symmetric friends/enemies lists; now deterministic order and no global current fight.
- Legacy XMoveShape.Update / XInput.Update -> delta-time update contract; driven by pure C# runtime instead of Unity presentation.
- Legacy XSkillEntity.StartCooling / XBuffEntity.StartTime -> fixed-step remaining durations rather than LuaTimer/Time.time.
- Existing XFightRuntime -> preserve copied authoritative inputs, input-gap waiting, movement output, runtime identity validation and Render frame ordering.
- Development FightManager / ActorEntity -> retain separation between simulation data and presentation. Its Unity/global singleton mechanisms are not copied into the noEngineReferences Battle assembly.

## Verification

Evidence: ../../../runs/20261202-actor-structure/. Standalone tests compile the actual Battle sources, not copied implementations. Unity compilation and Console are checked separately. Static source review by a separate agent found no blocking issue in this scope.

Remaining structure gap: positions still belong to the existing movement path. IActor does not yet expose position for distance-based targeting. No gameplay scene, visual behavior or full combat loop is claimed by these checks.
