# Original hit colors and battle idle — next implementation evidence

This is offline skeletal-source evidence. Unity/Assets/config remain exclusively owned by the final13 reviewer. No frozen delivery file is modified here, and the final13 scoped numbers pass cannot close these battle-presentation gaps.

HitAudit.csproj compiles the installed Spine pure C#parser directly from its existing source without modifying it, loads the actual eight original .skel.bytes and atlas text files, and records original timeline types/keyframes plus21actual skeleton/slot color samples per relevant clip. It creates no GPU textures and does not call Unity. source-clips.json preserves binary and atlas SHA,Spine versions4.2.43/4.2.36 and actual values. The build's existing third-party Stream.Read analyzer warning remains in run.stdout.txt; parsing succeeds.

All eight original hit clips have RGBATimeline color changes. Native skeleton-level RGBA remains white; the native slot tracks apply per-part colors, leaving some slots white. Examples:

| Original model | hit duration | Actual source RGB behavior |
|---|---|---|
|hero_20025|.16666667|white→(.5019608,0,0) at.033333335,hold through.13333334,returnwhite at end|
|hero_20029|.20000002|white→(.5019608,0,0) at.06666667→white.13333334→red.16666667→whiteend|
|hero_20033|.16666667|same basic color keys as hero_20025|
|moster_1_yezhu|.20000002|(.60784316,.24705882,.24705882) fromtime0through.10000001,returnwhiteend|
|moster_33_heilang|.16666667|white→(.6117647,.14509805,.14509805) at.033333335,hold,returnwhiteend|
|moster_5_chailangren|.16666667|white→(.5019608,0,0) at.033333335,thenreturnwhiteend|
|moster_3_chailangren|.16666667|redkeys from.033333335through.10000001,returnwhiteend|

Current BattleLaneView.Play(hit,false) already plays those recovered clips. Current extra Flash writes whole Skeleton.G=.16/B=.12 for.10seconds. This changes the original per-slot colors: for example nativewolfG=.14509805 becomes about.02321569 while the global pulse is active, and source-white slots also acquire the global tint. A red/dark frame in the video therefore cannot by itself justify that extra pulse. Original BattleHeroEntity/BattleMonsterEntity.Injured call animator.SetAnim(hit),queuebattle_idle,andShowDamageText. Their native animator body is external; this study does not pretend its complete implementation was recovered. The supplied native hit data now provides direct evidence for the existing source-color mechanism, beyond absence of C#alone. Use impact-aligned actual video/Unity frames and source slot values to remove unjustified additional tint while retaining native hit reactions.

All eight models have battle_idle. The original three ordinary monsters have no idle clip. Current BattleLaneView uses constidle="idle" for room readiness and returns after attacks/hits/evades; that misses ordinary enemy resting tracks and chooses townidle on heroes. Original BattleHeroEntity.Init explicitly starts battle_idle and sets defaultSpineMix0,with specialrun/jump/death→battle_idlemixes; Injured/Evade explicitly queuebattle_idle. hero_20029 recovered SkeletonDataAsset defaultMix0 matches current asset. Restore source battleidle at the actual combat states, retaining run movement and action-completion ownership, then verify actual room tracks under1x/2x.

Additional source death behavior: BattleMonsterEntity.Die immediately hides its renderer, asynchronously plays sourceef_guai_dead at worldposition, then destroys the entity after1second. It does not play the Boss death skeletal track merely because one exists. Current Apply plays death when found and otherwise deactivates the object, plus its authored debris. This needs its own sourceeffect/timing audit rather than treating nativeSpinedeath existence as the original battle behavior.

Next verification: source/target binary identities; event-aligned hit colors and ready/return tracks; no duplicated global pulse; actual source death effect/renderer lifetime; current three-lane strong/weak results unchanged; speed/old callback cleanup; protected saves; independent review. Source shader/native externalAnimator and full attacks/skills/VFX remain separately bounded until inspected.


## Implemented delta after final13 handback

After the independent reviewer explicitly returned Unity, root reverified the Studio identity and source drift(stale, no refresh), then removed the extra global Flash and restored battle_idle through the original actor states. Damage still plays each actual native hit color/motion track. Positive healing no longer triggers an injured animation. Death now distinguishes hero death animation from source monster behavior: monsters including Boss immediately hide their MeshRenderer and play the already bound ef_guai_dead effect; heroes keep their death clip and receive no monster debris. Hidden local monster actor roots remain owned by their room until the next wave/room disposal rather than being independently destroyed after the source1second, preserving current report references; the rendered body is hidden immediately. Full original drop/name logic is not introduced or claimed.

All8original/target skeletal binaries match in binary-identity8.json. dev-native-hit-tracks is the intermediate recording before monster-death correction and is retained. Final dev-native-hit-tracks-2 retains1111rawGPUframes/58.2941132seconds, ZIP SHA0126bb1f95760c2371fdf0ac20f8eb47fd2f949952ee3b0a7c31d4992422b2aa, plus3207actual actor-frame observations. Real UI1x→2x,3wins65/58/44, return19000/manual19400/duplicateunchanged/Console0 and protected d4b restore passed. All8actual model types show battle_idle; no visible monster skeletal death sample remains. Five actual nonlethally hit model types supply187hit observations/5639slotRGBA comparisons against original byte-identical clip inputs at captured animation times: maximum slot error5.960464477539063e-8;0global-tinted skeletons. This is original-data versus current runtime comparison, not source-video pixel equality. Other first-wave enemies die directly in this local v2 run, so no living hit trajectory is claimed for them merely from availability of source data.

The initial broad diagnostic wrongly expected every original model to have a nonlethal hit in this actual route, and initially omitted the actual first-stage spider. That assertion failed and led to the corrected8model inventory and honest5model runtime-hit coverage above. It did not indicate a changed v2 outcome. Full8native source timelines are retained offline. Independent runtime review and the final weak/cleanup run remain pending in this record until their actual reports arrive.


Latest dev-native-hit-boundaries also passed on this final code: real weak0/0/44,19000/unpassed/unclaimed; close with active/pending numbers, fresh3room entry, old completion twice, cleanup and Console0.1145rawGPUframes/59.044754seconds,ZIP96fec9f219e53344bb1f3110de3eeea23c7d14852b005f06ce36d0635462a2ff. Native d4b restoration passed. Full-project code-final/architecture-final pass, compile-final completes and Console0; original49841account remains unrecovered. Independent final14 review is next; final13numbers scoped report is now complete and remains prior-version scoped evidence.
