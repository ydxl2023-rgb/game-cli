# Read-only multiplayer health consumers

Requested by M while shared Unity is exclusively owned by R. B only viewed the existing final-smoke battle-four.png and read source/asset-authoring files. No Unity tool, Assets/config change or product patch was made. This note is evidence for M/R, not a U3 defect decision or acceptance.

Observed image: `client/Library/GameCLI/MultiPartyBattle/development/20261204-153409-party/battle-four.png` shows the two125/139 models together in the third lane. That lane's upper-left detail shows125's identity and one green bar. The image does not provide the runtime cursor, entranceSequence position, per-indicator alpha or exact birth time. An initial visual suggestion that it was an entrance frame was only an inference and is not used here as a measured fact. Raw image/source hashes are retained in source-sha256.json.

## Original world-mounted health, one per living hero

`Dungeon/GroupBattleController.CreateHero():284` loops all attackers, and `CreateHero(CharacterData,Action):297` creates every hero whose status is neither Flee nor Dead, enters each into CharacterTeam, and awaits that hero's `LoadAttrBar(heroData,showMorale:true)`. `Battle/BattleCharacterEntity.LoadAttrBar:184` acquires one `CommonBattle/BattleCharacterAttr` from the source global text layer, sets visible=true/alpha1, and calls AttachCharacter on that individual entity/data.

`Zombie/UIBattleCharacterAttr.AttachCharacter:80` stores that entity's Idx and its own model child Text transform, copies that character's HP/shield/morale values, positions the UI at Text plus(0,-.2,0), and subscribes that entity's attribute/movement/death/flee/celebrate events. OnAttrChange:136 independently tweens its HP/shield in.1seconds. OnUpdate follows its own transform. There is no full-HP suppression or only-captain gate in this consumer.

Visibility is lifecycle-driven: `OnMoveInTeam:220` fades to0 over.3seconds while moving and to1 over.3seconds when movement ends; OnDiedOrFled:233 and OnCelebrate:239 fade to0 over.5seconds. `BattleCharacterEntity.MoveInTeam:620` emits the corresponding true/false callbacks. OnDestroy closes that character's attribute component. Bosses use their separate large HUD; that does not suppress allied per-hero bars.

## Original HUD, also one item per attacker

This is a separate consumer from the projected world-mounted attribute components. `Dungeon/UIGroupBattleCom.Init:78` reads all first-fight attackers, clears heroList and, for every attacker index, calls `heroList.AddItemFromPool()`, `UIGroupBattleHeroInfo.InitHeroData(characterData,i==0)` and keys the item by character idx. Each item becomes visible at1+i×.2seconds and plays its own in transition. The `i==0` argument controls the captain marker; it does not prevent creating the other items.

`UIGroupBattleHeroInfo.InitHeroData:64` assigns that hero's body icon, name, level and its own HP/max/morale, with individual dead/flee/live controller state. `AttachHero:101` subscribes the matching entity's HP, level, death, flee, attack, celebration and movement events. OnAttrChange:154 updates that item, not a sum over the team. Thus the original supports both per-character projected health and per-character HUD items.

## Current actual projected alliedBars chain

`UIFight.AttachIndicators:163 → BattleLaneView.AttachIndicators:412` iterates every `formation.GetMembers()` entry, calls AttachHealth against that member's exact alliedActors[instanceId], and records separate alliedBars/bars entries under its instanceId. AttachHealth:1106 selects that model's source Text mount and calls `BattleNumberPresenter.ShowHealth:81`. ShowHealth acquires one page-owned BattleHealthIndicator and attaches its room camera, viewport, actual model root, current HP and frozen max HP. This mechanism is not limited to the first hero. The existing `heroBar` first-member variable does not replace the dictionary loop.

`BattleHealthIndicator.Attach:78` sets attached=true, alpha1, the source hero/elite flags, the current health fill and active=true. LateUpdate/Project:175 projects that specific model's Text mount to the displayed lane surface. It has no full-health visibility threshold. Its separate Update samples health and opacity tweens on the unscaled UI clock.

Current showing gates must be observed at the correct time: AttachIndicators immediately requests Fade(0,.3) for every allied bar. `BattleLaneView.BeginEntrance:1221` moves the first-room allies for2seconds of lane playback (next rooms1.5seconds), then at the movement-duration callback requests `FadeHeroHealth(1,.3)` for every dictionary bar. Movement/death/celebration later request corresponding fades. `BattleHealthIndicator.Fade:112` uses the independent UI clock; its fade length is not itself multiplied by battle speed. `BattleLaneView.Apply:930` finds the target's bar by instanceId, changes that target's HP and fades death to0; it separately writes alliedHealth[instanceId]. Close releases all alliedBars through the page presenter; presenter Clear detaches/destroys them when its page is disabled. The template/presenter layer also must be active for normal sampling/rendering.

Creation of this code path is evidence that each member has an intended indicator; it is not evidence that the actual R run has the expected object count, correct live alpha, valid final projection, layer ordering or unobscured pixels. In particular, the screenshot alone cannot establish whether the movement fade gate explains the observed lack of world bars.

## Current left HUD has a different owner and meaning

`BattlePassageView.BindPartyCards:1277` explicitly selects `primary = roster[0]` and assigns routePortraits/routeNames from it. `BattlePassageView.UpdateRoom:1037` assigns the single routeHealth fill from `BattleLaneView.HeroHealth:630`, which is sum(current allied HP)/sum(frozen allied maximum HP). Consequently the current displayed left strip is a first-member identity plus a team-total ratio. It does not read only125's health, and it is not one of the independent alliedBars.

This describes the installed implementation's factual difference from the original per-attacker heroList. This note does not treat it as an approved product difference, declare a defect or waive any U3 requirement. M/R must assess it against the frozen delivery scope and visual acceptance requirements. Do not reinterpret the aggregate strip as proof that139 lacks an independent battle entity, and do not reinterpret a second visible model as proof that either kind of per-member UI has passed.

R's independent live evidence can distinguish the cases by correlating the same lane/instance IDs with alliedActors/alliedBars, current actor HP, active hierarchy, indicator CanvasGroup alpha, room entrance progress and actual projected rectangles after movement settles, then observing an action that changes one member's HP. Current code predicts separate target-specific bar changes; the left aggregate strip predicts a proportional team-total change. This is a suggested observation basis, not a request for B to operate the shared Editor or change the candidate.

Original source paths are relative to `research/code-study/managed/decompiled/HotUpdate/`. Current paths are under client/Assets/Scripts/Systems/BattleEntry. The reviewed source version remains HotUpdate.dll SHA744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415, original106 manifest SHAeaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7. No tests or native acceptance were run for this read-only study.
