# Exact pre/post restoration — current source findings

2026-12-01. Candidate remains under development. Historical sections below describe superseded candidates. CURRENT.md is the current evidence and remaining-work index. Earlier strict-round5 is not proof of visual identity.

## Party presentation ownership

`BuildingGameMode.OnGatherHeroes/GatherMove` routes each configured hero instance to its GatherPoint and retains the hero identity. Miniwow currently projects frozen participants through BattlePassageView while HomeScene retains the logical town actors. Accordingly only the original world renderers for those actors hand off to the deployment view; actor updates continue. TownVisitor uses actorId=1/configId=20025 whereas FightModel uses 125. The missing visitor-ID comparison caused its duplicate renderer. HomeScene now passes visitorId explicitly into TownActorBinding.ShowOutsideGathering. Normal residents and npc_mage are not party duplicates.

Development dev-exact-7 intentionally failed its world-renderer assertion. dev-exact-8 passed all six identity checks: three UGUI party images and zero original world party renderers before filtering, after each real filter click, and after a further two-second wait. The full run returned to town, restored the isolated save, and matched the three stored-field fingerprints. Independent repeat is pending.

## Original geometry and image layout

`UIGroupBattleOverviewView.SetTeam` assigns cfgHero.BodyIcon to MVPHero. `GLoader.LoadFromPackage/UpdateLayout` uses package item sourceWidth/sourceHeight, FillType.None, centered horizontal content, and bottom alignment. The reference loader is 234×268 with 0.8 scale and a non-anchor centered pivot. Unity imported image pivots are already centered. A second horizontal shift during source-size adjustment is therefore wrong: retain its center and adjust vertical center by half the source-height difference.

`UIHeroHead.SetHero`, HeroHead and HeroHeadMask compose a native 160×160 quality backing and a 226×226 head image translated (-33,-34), clipped by the native hero_head_01 alpha mask. Packed head PNGs have nonzero offsets. They must be restored to their original atlas dimensions before composing; stretching the trimmed crop changes the face and border sizes. The new native head assets are deterministic compositions of recovered source pixels, not video screenshots.

`GatherTeam.join` invokes GatherHead.in. Its icon starts at scale 0, expands at 0.875s to 1.3 over 1/6s, then returns to 1 over 0.125s; level elements use 1→1.1→1. World arrival state must not use Image.enabled as its completion flag.

`GatherTeam` and `OverviewTeamCom` draw expl_bg_66 before power icon/text. `BossListCom` locked state uses tansuo_liebiap_bg_2, not an estimated tint of the selected row. BossListPage.n22 uses image color (195,167,131). TaskFinishTips.n1 uses (136,103,74). GroupBattleOverviewPage.MapName uses (245,166,29) with dark outline.

## Camera correction to earlier interpretation

`BuildingGameMode.OnGatherHeroes` requests zoom 160 with speed 1; UIGatherHeroView handles GatherHeroAllFinish by requesting zoom 145 with speed .75. `CameraController.OnUpdate` uses Lerp factor speed*5*deltaTime. The extra Vector2(0,100) goes to SetVerticalRange and clamps camera-handle z; it is NOT a 100-pixel screen offset. Earlier notes that called it a screen offset are superseded. The current candidate emits BattleGatheringStarted when deployment actually opens and BattleGatheringReady only when every arrived flag is true. HomeScene interpolates the existing camera using the original 160→145 destinations and 1→.75 speeds, and restores the previous zoom on cancellation/return. This is under independent repeat verification.

## Framework/source baseline

Read current development-rules, development README, SYSTEMS, FRAMEWORK, battle and actor skills. Re-ran index_sources.py: baseline stale across unrelated reference files; no hash baseline refreshed. The local ActorShape keeps its existing state machine and SetPresentationVisible changes only MeshRenderer.enabled; HomeRecruitScene.ShowActor controls GameObject eligibility separately. This prevents presentation ownership from pausing entity logic.

## Current independent status

exact-round1 independently passed party ownership, five-second late observation, native profession filter/unfilter, cancellation, immediate reassembly and post-battle restoration. The visible golden-haired role_01 is the local player at its real saved/spawn position, not a fourth party hero; source BuildingPlayer.EnableMove does not hide that model. Do not hide or move it merely to imitate the reference player's different location. Still compare its presence as a scene-state difference.

dev-exact-9 completed a 72.418-second real playthrough, with 1,427 original 720-wide JPEG frames archived and hashed. Fixed native head padding, body center/bottom alignment, blood-bar following, circle texture margins, portal placement, power glow order, source locked-row art/colors, task badge tint, golden map name, return-button position, and two-stage camera interpolation. This is development evidence; independent exact-round2 is in progress.

The formally imported source-level correction is: OverviewTeamCom.TradeList is SingleRow, whose GList.UpdateBounds auto-resizes item height only. Three 66-wide items plus 3-pixel gaps occupy 204 pixels centered in 220. Therefore cell positions are team.x+12+j*69 with 66×33 backgrounds and 57×29 captions. The previous equal-width 71.333 assumption is superseded; it still requires an independent Play-mode recording before final acceptance.

The reference ready header describes hero editing with server PartyActionCharges. Miniwow currently shows its local deployment status instead. That remains a disclosed UI/interaction difference; no fake server charge count has been introduced.

## Verification incident — not resolved

Independent exact-round2 passed duplicate-renderer ownership, cancellation/reentry, real filters, strong-party manual 400-gold claim, duplicate claim, and stale-session callbacks. Its legacy fixture passed the gameplay read checks, but the final village fingerprint did not restore. The deleted temporary backup and continued live fixture writes left a legacy fixture in PlayerPrefs. Task/opening fingerprints stayed equal at the recorded checkpoint. Do not treat this run as an overall pass or the current village as the original account.

Original village fingerprint: 49841f5a727cf0ffe56ae3693dec06ed. Seven exact strings recovered read-only from Unity process memory did not match. With explicit human approval, a read-only administrator script read this user's NTUSER.DAT/LOG1/LOG2 through file extents and extracted 26 complete candidate JSON strings. Actual Unity Hash128.Compute and cross-checked SpookyHash128 found no match, including trailing NUL/LF/CRLF boundaries. No unmatched candidate was written back. The already-authorized elevated follow-up succeeded: it replayed 309 HvLE transactions in memory and reconstructed allocated/unallocated big-data segments. Its six candidates all failed the calibrated external Unity Hash128 check. The 18,940-byte complete value matches the known post-test fixture, not the original. No recovery process is still running and no repeated permission question is pending.

The verification helper now creates an immutable original.json plus same-call fingerprint.json for every Backup, pauses Play before Restore, verifies the three values within the same call, and retains the restored backup instead of deleting it. record.py consumes the backup's own fingerprint. This hardening compiles but has not been exercised against the original account while exact recovery is pending. Current code/architecture checks pass. No further Play-mode fixture runs have been performed while exact original recovery is pending.

The pending 66-pixel centered result-profession geometry has now been formally reimported with bindings; it is not yet independently re-recorded. The first hero's health bar still needs the measured position/width correction, and the local ready header still differs from the reference server-driven edit-charge header. Overall precise restoration remains incomplete and the goal remains active.

## Native world deployment candidate (2026-12-01 continuation)

Read actual BuildingHero.InitModel/MoveTo/MoveHero, BuildingHeroAI.ForceGather, BuildingGameMode.GetTransferHeroPos/OnGatherHeroes/EnterGroupBattle, Utility.RadicalInverse and CameraToFocus, the recovered model prefab child transforms, AttrBar prefab transforms/material texture references, and original scene camera 668. Source model scale is 1.65; hero_20025 has an additional native child scale of 1.053. ForceGather uses 3.2 world units/second multiplied by 3 and run animation speed 3/1.5=2. These source facts supersede run-pose-dependent normalization to 125 UI units.

Editor-only geometry measurement through the original FOV25 camera, original navigation and original GatherPoints samples ground y=35.1613922. Native 1.65-scale models render head/foot positions close to the original. Independent reviewer measured Kai and Toby within approximately ±3 pixels, Garen head about 3px high and foot about 2px high. Source HP uses world -0.1 offset and the original hpBar child local y=-0.08, scale=(0.6,0.1,0.1), with recovered fight_bg_4 textures. The original overall 18–21px right and 14–17px up error is removed in the isolated editor preview; Kai's red-core right edge remains approximately 4px short against the compressed reference, pending actual scene-background rendering.

Runtime candidate now creates native world SkeletonAnimation presentations and native world health quads from the frozen formation. HomeScene supplies its serialized camera plus detached GatherPoint/TransferPoint/BattlePoint data through a synchronous scene notification. The original world party renderers continue to hand ownership off, while their entity logic remains untouched. The native presentation follows original NavMesh paths and uses the source return-point spread; it no longer interpolates party positions in screen space. Native circles track the borrowed camera projection. The authoring and Metadata were regenerated with formal Unity/UGUI tools. Code/architecture checks pass; no new account fixture was run.

An edit-mode integration preview invokes the actual GamePlugin configuration reader without Install or Startup, builds only detached HeroEntity inputs, and calls the actual BattlePassageView.Assemble/TickGather/Depart methods. It records native actor source IDs, clips, positions and images. It hashes the three native registry values before/after and restores the temporary static Excel references. First motion run reached ready, performed the three jumps/runs, completed departure, and left all three native registry hashes unchanged. This supports native presentation mechanics only; it does not prove live UI raycasts, runtime event handoff, cancellation, return, persistence or overall acceptance. Full Play-mode recording and independent acceptance remain required.


## Portal lead-in correction and retained native evidence (2026-12-01 13:06)

Read BuildingGameMode.HandleNotification(GatherHeroAllFinish), PlayEntranceEffect and EnterGroupBattle. Original PlayEntranceEffect waits for the actual npc_mage skill_start clip duration, then switches to skill and creates the portal. Candidate previously created it at the same instant as the lead-in. BattlePassageView now waits the source clip duration (0.433333367 seconds in the recovered skeleton) on its owning presentation clock. No detached delayed callback survives the view. The original immediate ready/depart availability is preserved. Removed the invented sinusoidal whole-portal scaling; the existing isolated portal camera and UI caster are still product differences pending native scene restoration and full visual validation.

Native edit-mode integration evidence is retained under native-motion-3/ with original PNGs, evidence.json, code.json, architecture.json and sha256.json. The actual three models finish gathering, perform ordered jumps/runs and finish departure. Head entrance starts independently of arrival. Portal remains hidden during skill_start and appears with the looping skill. All three native registry byte hashes are identical before/after. This remains edit-mode evidence only, not full runtime acceptance or original-save recovery.

The recording ownership assertion now requires exactly three distinct source hero skeletons under NativeGathering, no other visible party world renderer and no visible party SkeletonGraphic. It does not count the separate mage or role_01 player as a fourth participant.


## Native caster and portal candidate

BuildingGameMode uses the scene NPC_mage and creates e_chuansongmen_1 beneath that transform with local Y rotation 180 degrees. Scene node 707 provides the actual world matrix (root scale 2), and the recovered npc_mage prefab skeleton child is identity. HomeScene now serializes that original mount and sends a copied matrix with the existing camp context. BattlePassageView owns a native SkeletonAnimation at that matrix and parents the recovered portal beneath it. Removed the separate UI SkeletonGraphic caster, fixed-pixel bounds normalization, offscene portal camera and transparent RenderTexture. The camp camera now projects both natively along with the heroes. The portal's text label remains the existing UGUI label, and the then-unported original particle shader was an explicit fidelity limit; the later source-program recovery supersedes that claim.

Edit-mode native-motion-4/ retains the actual native caster/portal frames and registry before/after bytes. Its content and five-file candidate summary were independently recomputed. Full Home runtime ownership and cancellation remain pending.

## Safe continuation with the known current fixture

The independent reviewer audited native_prefs_guard.py and returned three issues: process enumeration failure handling, validating all payloads before writing, and rejecting a live Editor before snapshot. All three were fixed and read-only re-reviewed. A real live-editor snapshot attempt was correctly rejected. The tool requires the separately recorded archive SHA-256, SID/path, both byte-identical immutable files and exact native type/value schema; restoration refuses any running Unity editor.

The editor saved scenes/assets and fully exited before native-candidate-1.json was created in two directories. Its archive SHA-256 is 5d700305bd13e3997ed89dc9b6c630613267e325d0ac7412b2e908b841580e05. A second Python process verified all three registry values against both copies before the Editor was restarted. This archive is the known pre-test fixture, not the missing original account. New Play recording is allowed to exercise that fixture; final restore and independent external readback must occur with the Editor fully exited, and both copies remain retained. Original-account recovery is still unresolved.
