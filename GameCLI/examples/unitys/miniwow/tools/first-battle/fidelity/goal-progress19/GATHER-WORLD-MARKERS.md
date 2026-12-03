# Gathering world-marker difference — frozen19 read-only finding

This finding is outside the frozen candidate. Root has not operated Unity or changed delivery inputs. The independent reviewer still owns Unity and must confirm the rendered state before handing any defect back for repair.

## Direct visual evidence

- Reference `D:/sv_client/参考视频.mp4`, 251.155 and 252.218 seconds, extracted with analyze-video `frame` after the retained 248.5–252.5 atlas could not resolve the short bars. Files: `video-review/full-frame-000251155ms.png` and `video-review/full-frame-000252218ms.png`.
- Current frozen19: `../acceptance/independent-final19-native-presentation/strong-1x/gathering-native1080.png`; review derivative `gathering-derived720.png` is 720×1600, matching the reference raster.
- Short red bars beneath the three gathering heroes exist in the reference too. They are **not a defect**.
- Reference portal-ready gathering retains the green priest title, hospital patient icon/count0, and a stored-gold bubble50. The frozen19 screenshot lacks all three. Reference and current input state must be distinguished:50 is observed reference revenue, not an approved production constant.
- Reference252.218 and current screenshot are different animation phases. Portal pose, camera approach, NPC wandering and button effect phase cannot be classified as geometry defects from this pair alone.

## Actual reference mechanism

Paths below are relative to `research/code-study/managed/decompiled/HotUpdate/`.

1. `Zombie/BaseBuildingController.cs`, `OnInitialize`: creates title, people and resource-tip bubbles independently of the building's interactive module.
2. `CreateTitleBubble` (line300): `Building/BuildingTitleBubble` is parented to `UIMainView.GetBubbleLayer()`, follows `tipsPoint` with world offset(0,-.5,0), has `touchable=false`, and reads `buildingData.Cfg.NPCName` through the original language helper.
3. `CreatePeopleBubble` (line311): `Building/BuildingPeopleBubble` follows `peopleBubblePoint`; Hospital selects type1. Count comes from `consumableProxy.Shops[buildingConfig.ID].Count`; visibility is building unlock state. It is not contingent on player movement permission.
4. `CreateResTipsBubble` (line332): `Building/BuildingResTipsBubble` follows the same point plus(0,1.5,0), uses the original coin item icon and formatted `buildingData.StoreResCount`, and is visible only for an unlocked building with positive revenue.
5. `Zombie/UIGatherHeroView.cs`, `OnShow` (lines137–139): hides the main entrance bubbles, disables player movement, and hides ordinary main controls.
6. `Zombie/UIMainView.cs`, `HideMainUIBubble` (line411): hides **EntranceBubbleLayer**. It does not hide **BubbleLayer**, where the three passive building markers live. This distinction matches the actual reference frames.

## Current target mechanism and gap

- `client/Assets/Scripts/Systems/Home/UI/UIHomeHospitalEntry.cs`, `LateUpdate`: computes `visible = available && scene.AcceptsInput() && screen.z > 0f`; `buildingTitle` uses `visible && built`. Gathering disables scene input, so this passive title is hidden along with interaction.
- `client/Assets/Scripts/Systems/Home/Scene/HomeScene.cs`, `IsNpcTitleVisible`: uses `inputEnabled && npcSelections[index].IsVisible()`. Other passive NPC titles are similarly coupled to movement permission.
- `VMHomeHospitalEntry` has existing title/entry/repair/coin-flight bindings, but no patient-count or stored-revenue world-marker bindings. The existing `Coin` is repair-cost flight, not the source stored-revenue bubble.
- Restoring title visibility alone is insufficient: current `MiniwowHospitalSetup.ConfigureTitle` uses RGB(75,213,45), outlineRGB(34,49,22)/1, while the actual source title is HanYiJingKai22, RGB(83,228,37), outlineRGB(33,53,27)/2. Preserve original child/root pivots and projected offsets when restoring the marker.
- `HomeVillageSave.hospitalRevenue` already stores actual uncollected hospital income. `HeroEntity.BeginTreatment` increments it using the actual service price. `UIHomeHospital` already displays that same state inside the hospital page. Reuse this entity state rather than fabricating a new revenue ledger or setting50 for every account.
- Current recovery is a local single-hero model. A patient-count projection must follow actual treatment state, preserve the historical save contract, and explicitly retain this product boundary rather than claiming support for the original server queue.

## Repair and proof needed after ownership handback

Original resources are available locally; this gap does not require a missing full cache. `extracted-resources/fairygui/Building/images/hub_bg_4.png` is the98×100revenue backing, `hub_bg_26.png` is the201×40patient-count backing, and `hub_icon_14.png` is the60×58hospital icon selected by the source Hospital page1. Their metadata IDs match the actual source component children. The coin comes from original item70001, `ui://CommonIcon/big_gold`; a shared target `Assets/Data/Widgets/Common/Icons/big_gold.png` already exists.

Native root pivots are revenue(.48,1), people(.5,.5), title(.5,1), all `pivotAsAnchor=true`; do not approximate all three with the same bottom-center pivot. `original-world-markers.json` retains the parsed block0 bytes and component hashes. Actual source hospital `PeopleBubble` mount is already present in decoded `tools/main-scene/scene.json`, node1243 under Hospital_60018; its local position is(-33.22000122,37.00999832,-3.00999999). The existing title uses the separate `Bubble` mount. `UIMountCom.OnUpdate` projects root.position+offset via the scene camera; preserving this projection is preferable to fixed screen coordinates.

Preserve the existing Widget/VM, entity and page-owned projection mechanisms. Separate passive marker visibility from interaction permission, restore decoded original people/revenue components and authored mounts, and bind actual count/revenue through existing entity state. Keep entrances and raycast interaction disabled during gathering. Use original decoded resources and normal native authoring/Metadata generation, not screenshot textures, hand-written YAML, new UI loaders or hardcoded revenue.

Verification must include original-like count0/positive-revenue state, zero-revenue hidden state, disabled input with passive markers visible, cancellation/return cleanup, and repeat official authoring. Any new fixture must remain inside protected rounds and restore before Stop. Independent visual re-review is required on a newly frozen candidate; frozen19 functional passes do not close this gap.

The source drift check was rerun read-only and remains `stale`; no baseline refresh is authorized by this finding. Development-rules, development README, SYSTEMS and FRAMEWORK were read before target C# review. No C# or Unity asset was changed.
