# D063-UI01 isolated fix proposal: consume the existing grid layout on viewport change

This is an isolated, reviewable development candidate. R still owns shared Unity; A has performed **no Unity operation and no main Assets/config write**. M must apply only after independent review returns ownership. No offline calculation or compilation is represented as a runtime/UI pass.

## Exact failure and cause

R's source evidence is `acceptance/20261204-155512-party-deployment-ui`: initial1920 card139 center is(909,783.75); after a2400 page is reopened and the same page returns to1920, its center is(909,1023.75), above the actual mask top982.5. The actual pointer is rejected and hits InputBlock. The follow-up `20261204-160019-party-resize-settle-diagnostic/diagnostic-result.json` reports false after more than7.5s. No business event or raycast bypass was used.

The viewport keeps the correct existing anchors: top937.5 and bottom370.5. Thus its height is612 at1920,1092 at2400. Existing source cell height397.5 requires first-row local center `(viewportHeight-cellHeight)/2`:107.25 or347.25. Retaining the tall local center after shrinking shifts the screen center by240, exactly the recorded failure. `D063-UI01-source-geometry.json` checks this source/recorded-coordinate equality only.

Actual target `FancyScrollRect.Initialize`, `Refresh`, `Relayout`, `UpdateContents` and editor `OnValidate` call `AdjustCellIntervalAndScrollOffset`. Neither the installed FancyGrid nor Scroller consumes `OnRectTransformDimensionsChange`. The page retains its stable VList; unchanged hero membership does not invoke UpdateContents. The inherited editor LateUpdate checks changes to cached loop/cellInterval/scrollOffset, not viewport dimensions. Waiting cannot update those cached layout parameters. `FancyScrollRectCell.UpdatePosition` and `FancyGridViewCell.UpdatePosition` derive visual positions from the context only when UpdatePosition is called. This is a missing layout consumer, not a wrong resource, hero identity, anchor or fraction.

## Actual original and target mechanism

Original `UIDeployHeroView.OnInitialize` calls heroList.SetVirtual, binds its renderer and actual click identities. Source GList's inspected public format-reader implementation has `HandleSizeChanged → SetBoundsChangedFlag → SetVirtualListChangedFlag(true)` for virtual lists; the latter schedules RefreshVirtualList. Its Dispose removes pending refresh callbacks. This is evidence that source list geometry participates in viewport-size changes; the public reader revision is not claimed as the exact game DLL revision.

Target already provides the required mechanism: protected `FancyScrollRect.Relayout → AdjustCellIntervalAndScrollOffset → RefreshScroller → base.Relayout → UpdatePosition(currentPosition,false)`. It retains the existing virtual pool, VM identities and scroll conversion. RefreshScroller updates drag/range/sensitivity; assigning existing Scroller.Position resets stale velocity/drag/autoscroll by that source contract. There is no need to reassign the VList, force selected-index changes, rebuild a page or introduce another list manager.

## Minimal runtime consumer

New product `BattleDeploymentGrid : FancyGridScrollView` contains only two Unity lifecycle methods:

- OnRectTransformDimensionsChange calls inherited Relayout only when the inherited protected `initialized` flag is true and this component is active/enabled.
- OnEnable calls inherited Relayout only for an already initialized component. This handles a size change while disabled without touching initial setup.

The actual protected initialized field becomes true only after inherited Initialize establishes Context, template, pool ownership and Scroller callback. A callback before VM binding/initialization does nothing; the normal first initialization reads current viewport dimensions. No duplicate ready flag, size cache, coroutine, global event subscription or update polling is added. Inactive size notifications do nothing; normal enable restores layout. Destruction needs no additional unsubscribe because the consumer registered no callbacks. Existing page close/Widget unbind/pool lifecycle remains unchanged.

Relayout changes cell positions/range, not the viewport's RectTransform dimensions. The target viewport/content has no new fitter/layout group, and the source virtual cells are children of that viewport. Their position changes do not resize the ancestor, so this callback introduces no dimension feedback loop. The base method can grow its existing pool normally when more rows become visible; it does not reconstruct the page or replace row VMs. Actual UI resize, no-recursion/no-extra-click, disabled/enable and close/reopen still require native execution.

## Narrow native migration, not full authoring

New Editor `MiniwowBattleDeploymentGridSetup.Install(bool)` is explicit and refuses Play/pending Play. M first calls `Install(true)` after normal source import/compile. Its dry-run reads the existing single Heroes grid and reports actual page GUID, component hierarchy, old script GUID, new product script GUID, all inherited serialized settings, exact existing Scroller and both Metadata consumers. It requires exactly one already bound Scroller whose viewport is Heroes, and exactly two current Metadata references. No placeholder GUID is generated in the proposal.

After inspecting that dry-run, M calls `Install(false)`. It replaces ONLY the grid component on the same Heroes GameObject. The12 inherited fields are copied through the actual available `SerializedObject.CopyFromSerializedProperty(SerializedProperty)` overload: cellPrefab, cellContainer, startAxisCellCount, cellSize, startAxisSpacing, reuseCellMarginCount, paddingHead, paddingTail, spacing, loop, cellInterval, scrollOffset. Enabled state is preserved. The Scroller remains the identical component and is serialized before/after; any change aborts before prefab save. All anchors, fractional dimensions, original images/paths/GUIDs, VM order and qualifications/transactions remain intact.

The two Metadata component entries that pointed to the old grid are changed to the new derived instance; their GameObject targets, field names and synchronization types stay intact. No full Metadata generation or full Install is invoked. The actual base sync actions use `component is FancyGridScrollView`, so the derived target still uses the already registered SyncFancyGridScrollView and SyncFancyGridClick. Existing observer queries for the base type also retain the actual identities.

Context is the framework's nonserialized `protected TContext Context {get;} = new TContext()` owned by each UI instance. The edit-only migration does not attempt to serialize or clone a live Context, selection callback or pool. Fresh normal Widget.Ref/Sync binds the same existing context/cell-template/click mechanisms when M/R next opens the page. During an actual resize the product subclass calls Relayout on its existing instance; it does not replace Context, callbacks, VList or cell identities.

The original general deployment authoring tool receives only a3-to1 line hunk using this scoped binder, so future formal authoring installs the same consumer. **For this defect use the narrow new Install(true/false), not the full59-image/page Install.** If any source type/field/Scroller/binding is missing, installation throws and PrefabUtility.UnloadPrefabContents in finally discards unsaved modifications; there is no fallback grid or resource substitution. Repeated installation recognizes the derived type and keeps the existing component. No runtime hot migration is supported or attempted.

## Validation and required recheck

`compile-resize/build-raw.txt`:295 actual source files against151 installed Unity/framework assemblies, actual protected initialized/Relayout and actual CopyFromSerializedProperty API compile successfully,0errors; the two existing warnings remain (compression-reference version and RecruitCallingView.light). This proves API compatibility only. Source drift check remains stale,559 indexed files; its raw result is retained without refreshing the baseline.

M should preserve the prior R failure and diagnostic, inspect the actual dry-run GUIDs/12 fields/two targets, apply in exclusive edit mode, inspect the single-prefab diff and Console, and freeze a new manifest/hash. R must rerun the failed multi-size/safe-area cycle and return2400→1920 on the same page, verify all four complete cards and actual139 center raycast, include a meaningful two-row6hero case, confirm filters/close/reopen/disabled re-enable and no business/credit delta, then cover affected U4/U5/U6 and downstream2/1/1 persistence/battle as required. Unchanged images/qualification/rules may be reused only with explicit candidate differences. No R pass is claimed by this proposal.
