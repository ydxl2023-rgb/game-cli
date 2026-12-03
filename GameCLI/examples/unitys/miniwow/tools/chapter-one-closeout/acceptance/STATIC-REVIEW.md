# Independent static review of rejected candidate

Candidate `5afb1d091599d53199d2a34d163647d3efcc0c0eb0a5fef0defe80a12675bc91`. This document records scope and evidence; runtime rejection A01 in `CURRENT-DEFECTS.md` takes precedence over static success.

Official `node integrations/codex/cli/gamecli.mjs verify code --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3` and `verify architecture` were independently executed. Only .NET10 runtime is installed, so the initial default .NET8 launch failed; setting process-local `DOTNET_ROLL_FORWARD=Major` allowed the unchanged official tools to run. Code report:129 handwritten files,0error,7review. Architecture:175 contextual source files,11systems,0issues. Raw reports retain policy versions, source hashes, exclusions and static coverage limits. This is syntax/source-symbol analysis without Unity assemblies; it does not establish runtime bindings or Player-build coverage.

## Existing manual review items reread

| Location | Assessment |
| --- | --- |
| GamePlugin.ReadConfigFiles | Null/empty resource inputs return false to the existing configuration-load failure contract. This is meaningful failure, not successful initialization. |
| ActorEntity.Initialize | Rejects missing/invalid actor initialization before installing a private route. The caller receives false; entity partial installation is rejected. |
| HomeEntity.InitializeActors | Validates an empty collection and every candidate, destroys rejected candidates and installs only after all inputs pass. |
| HomeScene.Initialize | Validates required scene/runtime/entity bindings before accepting interaction. Runtime reference presence still does not prove that every business ID exists, as A01 demonstrates. |
| TaskEntity.Claim | Missing reward receiver returns MissingRewardReceiver only when rewards/quest value require one. Claiming prevents reentry, and failed grants restore Completed. Zero-reward claims intentionally do not require a receiver. |
| UIHome.FormatAmount | Existing literal Chinese ten-thousand suffix remains a localization ownership review item. It was not changed or relabeled as resolved. |
| GamePlugin inactive preprocessor branches | Editor execution and default source analysis do not validate non-Editor bundle/config loading. No Android acceptance is claimed. |

## Reference mechanisms used by acceptance tools

| Actual method | Retained mechanism | Explicit test difference |
| --- | --- | --- |
| Installed UnityCliScreenshotService.NativeScreenCapture.RestoreWindow | Official screenshot restores an iconic Editor before every Play. | Evidence output outside client is copied from a unique client/Library destination; no parallel native window-control implementation. |
| MiniwowFirstBattleProbe.Backup/Restore plus protect.py | Immutable typed backup, pre-fixture comparison with actual current native bytes, synchronous paused restoration, full Stop then native equality. | Isolated fixtures are permitted only after protection checks; no historical DefaultCompany archive is restored. |
| FightRuntime.Prepare / FightReport.CapturePlayback | Runtime owns a detached snapshot; legacy missing choreography imports once from installed config. | External comparison uses CapturePlayback-normalized expected data and preserves original input bytes. Legacy format3 is not claimed to recover historical choreography. |
| FightResolver.Resolve | Current format4 freezes playback and first-clear reward. | The supplementary multi-effect test derives an explicit synthetic input: two target damage changes, then healing, and a3.2-second action with separated hit times. It is not a recovered original report or a natural new-player battle. |
| Existing final19 external room/hit/speed/Boss observers | Passive Editor frame and actual native object inspection; production owner-checked close events. | Copied outside Assets with new names/provenance, rebuilt against current assemblies; no manually ticking rooms or global tweens. Prepared tools do not establish executed acceptance. |
| SafeAreaLayout.Apply and retained native preview HomeSafeArea mapping | Existing normalized safe-area contract. | Tests may apply simulated96/64 insets only to live instances; they do not save prefab changes or represent physical Android device evidence. |
| UIResourceManager, UIFight load and existing reliability probe | Actual coroutine/no-callback failure, current resource ownership and production retry. | Intentional fault cases retain diagnostics separately; they cannot justify ignoring errors in the natural route. |

The required development source drift check was run and returned stale. No baseline was refreshed. It includes unrelated source changes and does not establish full source review. Relevant current Widget/resource/event and product methods were directly read; source inventories are not presented as full audits. No alternate UI loader, event router, storage implementation or delivery binding repair was introduced by acceptance.

The final movie source is Prepare→OnPrepared→borrow native texture→Play with APIOnly/None. It respects existing phase and confirmation state; Confirm stops/unsubscribes, Cancel resumes a prepared player/music. Earlier exploratory renderer, clock, seek, automatic preparation and minimized-window theories remain historical observations in `MOVIE-SOURCE-REVIEW.md`, not root-cause conclusions. Independent natural attempts did observe real natural endings after full Play restart; intermittent startup reliability and explicit skip/prepare-window cases remain open until their own independent execution.
