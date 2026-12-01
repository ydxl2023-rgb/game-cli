# Independent Launch / Login acceptance plan

Scope: UIStudio rpg3x, project p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9, Unity identity f07967e6-d02e-446b-a1da-374ec97b101c. Source design: SvStart v7, SvLogin v11, 1920 x 1080. This plan is not acceptance evidence; implementation remains in progress.

## Entry conditions

- Parent confirms implementation frozen and relinquishes Unity Editor operations.
- Recheck verified binding and both IDs, then record hashes of actual scripts, prefabs, scenes, settings, configuration sources and generated data.
- Read implementation contract and allowed adaptations. No real authentication or extra Master/Home/Notice systems. Pending service actions must not simulate login success.

## Launch

- XApp serializes the intended Launch instance and camera; prefab and scene references are complete; no duplicate/disabled old placeholder.
- Actual startup shows Loading, then Login readiness triggers background-only display. Background cannot obscure/intercept Login.
- ShowLoading/ShowUpdate and progress 0, 0.375, 1, below/above bounds and NaN match XLauncher API. Read actual text, fill/handle horizontal coordinates and preserved vertical geometry.
- Hide/Show/ShowBackground are reversible; loading/update panels and background obey their contracts.
- Full-screen Stretch, Canvas sorting/scaling and template animation run correctly at 1920 x 1080.

## Login

- Actual activation opens page. Deactivation, reopening and in-flight close leave no page/callback subscriptions; no duplicated UI events.
- Server selector opens from real Change hit target; group lists, server rows, selection return, maintenance status and configured demo labeling work.
- Main Metadata, ServerSelect Metadata and both inline Fancy cells bind to their actual VM sources and preserve field order.
- Entity owns selected/recent server and detached catalog; invalid input does not mutate it. Saved selection uses canonical StorageKey. No unearned recent-login update.
- Enter and all visible ancillary buttons have a defined visible result and raycast hit; pending services never set authenticated PID or emit login success. Hidden Friends is separately documented.
- Repeated Invalidate does not duplicate handlers/replay animation or alter selection. UI intent goes via UISender and typed events.
- CommonText and Language source/export/load agree; required aliases and final row resolve. No invented inline business constants or credentials.

## Automated checks and evidence

- Run verify code (whole project plus Login), verify architecture, verify prefab against Studio roots T1T2Start0 and T1T1Login0 with exact paths. Retain raw statuses/differences/unverified/bindings.
- Read-only child-page/cell evidence complements prefab tool coverage gaps.
- Independently check compilation/Console, actual click/raycast and timing; method invocation alone does not prove pointer accessibility.
- Save raw CLI JSON, screenshots, measurements and module reports here, not only Library.
- No acceptance edits to delivery. Defects return to implementation; refreeze and rerun affected checks after repairs. Restore edit mode and remove only reviewer-owned temporary test instances without saving runtime mutations.

## Result semantics

passed / failed / incomplete / not-applicable per item. An unsupported generic prefab diagnostic stays incomplete even when supplemented by scoped manual evidence. Separate Launch and Login verdicts from untested Player deployment or service integration.
