# Main integration of the MW-024 checkpoint

Parents: battle checkpoint `488c155` and published main `f3439906`. This integration resolves20conflicted files without replacing either feature set wholesale. The exact-fidelity goal remains paused and incomplete; the known D19-01 visual issue is not repaired by this merge.

## Conflict decisions

- Keep the independently exercised native BattleEntry prefab, its25VM bindings, source-based map components and matching three sprite GUIDs. Retain the corresponding branch production design/material inputs and native authoring block. Main's new opening movie, recruitment dialogue and NPC import changes remain merged.
- Keep branch dispatch methods, frozen battle identity/report, end-of-all-lanes settlement and manual reward behavior. Preserve main's settlement data/migration/building-upgrade methods and the newer Home/Opening/Hospital presentations. Home task rendering keeps a null-task guard while adopting main's updated three-argument task format and completion marker.
- Keep main's495published common-text records and IDs. Move53branch-only battle texts from309xxx to319xxx in the CommonText source workbook through UnityCLI dry-run/write. Update the9affected branch-owned source-table references; the published HomeSettlement references remain unchanged. Existing report data does not persist these presentation text IDs, so this does not rewrite historical battle reports.
- Regenerate CommonText/Language/Fight/Recruit code and data with the normal `export-scene-config.ps1` pipeline. Retain both Fight and HomeSettlement tables in the export/install list. The source workbook had5real trailing records outside its stale worksheet dimension; the migration reader explicitly scans the full sheet.

## Verification actually completed

- No remaining Git unmerged entries or conflict markers in the resolved files.
- Normal source/export checks passed: task1397/chapter114/guide1594, expression validation, hospital, shop, blacksmith, exploration, dispatch and recruitment.
- `verify_merge.py`: all495published texts retain their displayed values; all53battle texts resolve to the branch's original content;291battle configuration fields compare with the checkpoint, allowing only declared TextID moves. Export contains548common texts and1558language records.
- Whole-project code and architecture checks passed. Merged Unity compilation completed; Console error count0. Existing Metadata validates on UIBattleEntry, UIFight, UIHome, UIHomeOpening and UIHomeHospital with zero missing references.
- Actual merged strong route through the real controls passed:stage selection→gathering→three rooms→65/58/44→settlement19000→return19000→manual400/19400→duplicate unchanged. Console0. Screenshots and state observations are retained under `evidence/`.
- The first smoke harness sampled Home before asynchronous scene initialization and failed; its raw record remains under `client/Library/MW024Merge/smoke/`. The corrected readiness wait completed under `smoke-retry1/`. Both rounds finally restored the exact **current** pre-Play native values and stopped. They do not claim to recover original account49841 or replace the older d4b archive.

## Save protection and evidence

Before each round, the Editor was stopped and the current three native values were archived twice with immutable bytes, together with a compatible PlayerPrefs backup. Teardown calls the existing idempotent `XApp.ShutdownRuntime` **before** `MiniwowFirstBattleProbe.Restore`, then stops Play and compares all three native registry values against the round's actual before-Play bytes. This uses existing plugin/entity/coroutine shutdown and the existing restore API; it prevents gameplay shutdown writers from running after restoration. The final byte comparison passed. Unity remained open and visible.

This does not erase the earlier final19 guard failure, repair the unrecovered original account, or certify unexecuted visual/legacy/reentry acceptance. Full raw CLI logs and private account backups remain local at `client/Library/MW024Merge`; account contents are excluded from Git. Compact results, screenshots and hashes are retained in `evidence/`.

The development source drift check remains stale and was not refreshed. Reference mechanisms used are the actual target `XApp.ShutdownRuntime`, `GamePlugin.Shutdown` and `ReflectionCallInvoker` nonpublic/static/instance overloads, normal UnityCLI Excel edits and the existing source exporter, Widget Metadata and battle probes. No new resource loader, system lifecycle, battle rule or Unity YAML authoring was introduced.
