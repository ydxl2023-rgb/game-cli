# Original particle Animator mechanism delta

This package authors four original single-layer, single-default-state controllers. It installs no chapter particles, models, skills, tables, ownership or rewards. Existing asset packages and GUIDs are unchanged.

## Source evidence

`source.json` freezes original controller/clip source SHA256, all raw controller state/transition data, the actual Animator host subtree, compiled curve binding hashes, decoded polynomial segments represented as native Hermite/discrete keys, and independent scalar samples. Controllers have no parameters, state transitions or AnyState transitions. The four source clips contain 20 scalar curves: Transform `m_LocalPosition.x/y/z` and GameObject `m_IsActive` only. No dense, constant, PPtr, script or other property bindings occur.

The active controllers belong to `skill/e_skil_monster_46_skill_1`, `skill/e_skill_monster_11_skill`, `skill/e_skill_moster_44_skill`, and `skill/e_skill_moster_71_skill_01`. The last Animator is nested at `root/ani`; the other three are root components. The two null-controller Animators remain null: `skill/e_skill_moster_73_youerda_attack_zidan` and `skill/e_skill_moster_81_aoliselazuier_attack_zidan`.

One source visibility binding in monster46 has path hash 898085059 with no matching source prefab node under the offline UTF-8 path hash calculation. It remains explicitly recorded, never rebound to another node. The native author resolves every path through actual `Animator.StringToHash`; if the source node still cannot be found it reports this known missing original binding. Any other unresolved binding fails.

## Native authoring

Copy `client/Assets/Editor/MiniwowBattleParticleAnimationSetup.cs` and this directory's `source.json` to the identical relative paths. Source controller/clip artifacts are read from the existing main extracted-resource paths frozen in the JSON; no binary copy is needed. On the exclusive Unity owner, write `{"operation":"plan"}` to `client/Library/GameCLI/BattleSystem/particle-animation.request.json`. Read `particle-animation.result.json` and require `ok:true`. Plan uses temporary native clips and an isolated Editor preview scene; it samples actual Transform/active bindings against original polynomial values with tolerance .001, then closes the preview scene. It saves no persistent assets. Apply uses the same verification and writes four native `.anim`/`.controller` assets under `Assets/Data/Widgets/Battle/SourceAnimations/`, preserving GUIDs on repeat.

`Attach(root, exactParticleKey)` is the explicit future content-author hook. It requires the original host path and already-authored controller. It does not save prefabs or create absent chapter particle content. It preserves native Animator enabled/root-motion/culling/update fields. Original `ParticleObject.Speed` modifies only the root Animator; a nested Animator retains its source clock. No blanket descendant speed rewrite is introduced.

Original `ParticleObject.Speed` does not modify `TrailRenderer.time`; original Play clears trails. The separate projectile fixture preserves .2/.3 second source trail lifetimes. There is no fabricated speed-normalized trail expectation.

## Validation boundary

Offline polynomial/Hermite verification passes 489 continuous scalar samples. Actual main Unity assemblies compile the Editor author with zero errors. CodeVerify reports zero errors and one reviewed OX015 advisory: `root.transform.Find(path)` locates the original non-UI particle Animator host; this is an explicit Editor authoring source path, not runtime UI lookup. The native preview/sample, asset import and runtime visual checks require A/R's exclusive Unity and have not been run by this offline package.
