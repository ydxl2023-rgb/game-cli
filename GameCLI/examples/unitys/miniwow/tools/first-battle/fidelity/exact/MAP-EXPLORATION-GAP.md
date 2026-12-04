# Map exploration projection: confirmed remaining defect

2026-12-01. Source review by root while final7 is frozen under independent acceptance. This is a development finding and repair basis, not a completed implementation or an independent verdict.

## What is actually wrong

The final7 map has one bare selected portrait at a fixed map position, and fills the footer from every owned hero. Original `UIExploreMapView.InitHeroes` (line748) creates `UIExploreHeroCom` only for actual `exploreSystem.GetHeroes()` entries whose AreaID matches selectedAreaID. `RefreshDispatchList` (line895) uses that same actual exploration collection for the footer. Ownership is not its data source. `SelectHero` changes the selected exploration hero, not the battle formation.

Current `BattleEntrySystem.RefreshEntry` passes `home.village.heroes` to `InvalidateRoster`; `BattleMapRosterView.Show` enumerates `GetHeroIds()`, selects index0, and enables the single mapHero whenever any hero is owned. The view has no selected-identity update or footer-item click binding: the first name/selection is fixed on every refresh. Original `SelectedMap` binds actual dispatch-item clicks and `SelectHero` selects by identity. Therefore the marker does not prove that its hero is dispatched, and the footer cannot provide the original selection behavior. This is an implementation defect; absence of an original effect asset does not explain it. The already accepted source stars and shared-icon bindings do not close it.

## Available original presentation mechanism

- `UIExploreHeroCom.SetHero` consumes the actual exploration hero, original HeadIcon, HeroQuality and TradeType. `SetPosition`/`OnUpdate` follows that exploration instance's currentPos; selection is by hero identity.
- Its State controller distinguishes moving, herb picking, fishing, mining, battle and leaving through the actual exploration notifications. Original frames, image inputs, dimensions and controller data are retained in map-profile-source.json. A fixed naked portrait is not this component.
- `UpdateActionPower` calculates floor(stamina / AdventureInitPower * 5), then fills the native item list. Full bars must not be fabricated from ownership or assumed health.
- `UIExploreMapView.SelectedMap` selects the first actual explorer, or calls `eventCom.Show(-1)` when there are none. `UIExploreEventCom.Show` maps -1 to State index0; a missing/returning instance maps to index2; an active explorer maps to index1. The source empty/returned states use the resting board; a selected active explorer instead drives the actual event presentation.
- `ExploreSystem.NewHero` initializes a real exploration instance at (345,698). Movement creates a bounded random path; an arbitrary fixed map point is not the source movement mechanism.

## Actual local data boundary

The local ExploreSave currently represents one configured introductory excursion, with journeyId, phase, endTicks, event counts and completed IDs. ExploreEntity moves it through Leaving, Traveling, Executing, Returning and Completed. It has no collection of per-hero dispatched AreaID/currentPos/eventState/stamina snapshots. The owned roster has three heroes but cannot be substituted for that absent collection. The save's primary hero action power does not establish independent stamina values for all recruits.

Consequently there are two separate repair obligations: project genuine available excursion/empty states without showing an invented explorer, and restore the native exploration-hero UI for actual dispatched snapshots. Creating three portraits/full bars to resemble reference244 would satisfy neither obligation. A synthetic rendering sample can test component geometry, but must stay labeled as such and cannot establish real dispatch gameplay.

The original external Zombie.Framework CurveSampler.Tick/Sample method bodies are absent from the current supplied files, as established in the prior retained search. This limits claims about exact random-path interpolation; it does not prevent using the available original UI geometry, controller, selection and action-power formula. Do not repeat requests for the extra package: the user already said it is unavailable.

## Native visual inputs prepared during independent review

`prepare_map_explorer_assets.py` now prepares14 original static images plus the original10×5 action-power segment, with source URL/metadata identity, SHA256, original atlas size and padding recorded in `map-explorer-assets/sources.json`. The five original status clips are decoded directly from level_fui.bytes: Herb16frames/66ms interval, Fishing20/66ms, Mining15/66ms, Move12/133ms and Battle10/66ms. All five have swing=false and repeatDelay=0; per-frame addDelay values and rectangles are retained rather than discarded. Their73frames are restored into the original128×128 coordinate space, and every source crop was verified upright and equal to the frame rectangle's dimensions. Contact sheets are preparation artifacts, not Unity screenshots.

The format reader was checked against public FairyGUI UIPackage.LoadMovieClip; its URL/download time/SHA is retained under `map-explorer-assets/source-reader/provenance.json`. That public revision is not asserted to be the original game's library revision. The actual component identities, interval/addDelay fields, sprite IDs and pixels above come from the supplied native package, not the public example or video estimates. No missing status artwork is asserted for these five clips. No Unity assets or runtime projection were installed during final7 acceptance.

## Acceptance boundary

Independent final7 review is requested to mark this source/data discrepancy explicitly failed and to distinguish other current pre/post picture defects from account-state differences. Overall exact-reproduction acceptance remains incomplete. No delivery asset, source configuration, Unity state or save was changed during this source review.
