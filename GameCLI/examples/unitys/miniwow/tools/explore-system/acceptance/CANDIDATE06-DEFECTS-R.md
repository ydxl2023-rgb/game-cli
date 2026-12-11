# Candidate06 independent P2 return

R `/root/reviewer`, 2026-12-10. Manifest SHA256 `26e077454f9f73ffa8c88ba82867b1d9efe4211b0a4704c0cce08c970dad6223`. Run `client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-152821-party-explore-early`.

## D04 — Region entry has no native raycast surface

The actual `UIBattleEntry/RegionLabel` Button is active and interactable. Its screen rectangle is `(361.5,48.4875)..(718.5,190.0125)` in the real 1080×1920 viewport. Its center `(540,119.25)` hits `MapBackground`, so `ownsTopRaycast=false`. The frozen prefab's original bound Image has `m_RaycastTarget: 0`; adding a Button in `MiniwowExploreWorldSetup.Pages.InstallSmallMap` did not make that original Graphic accept a raycast. This blocks the required ordinary region-selection entry. Fix the native authoring and preserve the original object/Metadata identity; R does not patch the product or synthesize a selection request.

Raw same-frame Page evidence is extracted without alteration in `client/Library/GameCLI/ExploreSystem/acceptance/preparation/candidate06-region-button-native-raycast-failure-r01.json`. The complete original CLI log and closed real-window recordings remain in the run. This result is separate from T04 below; it is not a positive area-selection execution.

## T04 — Wrong native names in the acceptance runner

The Python runner requested VM binding name `RegionLabelClick` rather than the actual Button object name `RegionLabel`. No pointer was delivered. After normal restoration R corrected only this acceptance target and the analogous newly prepared preview target (`FirstDrop`, not `FirstDropClick`). The original failed execution source remains archived. The native raycast failure above would still prevent the corrected ordinary click and must not be bypassed with a UI event or direct entity request.

## Valid scope and restoration

Actual sanctuary build debited player item70001 by1100, opened/closed the native upgrade result, and the full detached graveyard group passed with live/typed/native/same-frame invariance. Region2 selection, actual deaths, free/paid revival and new departure were not executed and remain unsigned. This run's product manifest and 22 loaded tool sources had zero drift; Console contained no current business error.

Normal finally restored latest protection `20261210-072733Z-current-user-protected`: native7 exactly, activeBackup=false, Editor Stopped/unpaused/no transition. Independent after-run audit also confirms native7/typed3 and both mirrors exactly; canonical `f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928`. Original025628 and its original business typed3 remain preserved. No full-system signature is issued.
