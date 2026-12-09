# MW-059 development handoff

2026-12-04, developer A. Ready for M integration/independent R review; no independent pass or task-done declaration.

Isolation path: D:/sv_client/miniwow-mw-a/GameCLI/examples/unitys/miniwow. File hashes in handoff-manifest.json. Four modified Recruit files and one new independent Editor probe only; shared HomeVillage and Home recruitment bubble are minimal patches submitted separately. M applies authored source table changes and regenerates VM/Metadata/prefab via official tools. No commits/pushes/publication, no direct Unity use by A.

Implemented: original guaranteed first139, user-approved fixed three-candidate local20:20:20 repeat draw, unique ownership/duplicate10chips, durable request receipts, random state/result/count/cost atomic candidate, old pending compatibility, source-style result acknowledgement back to main page, persistent pending on close/restart, count replay to matching active issued tasks. No pool refresh, level progress, new rarity/star upgrade or chapter integration.

Actual entity offline self-check23/23 passed using linked RecruitEntity.cs with stubbed Task/framework types; raw output and limitations in offline-selfcheck-raw.txt/summary.json. It covers first139, seed4new127/seed8duplicate139, two actual independent candidate transactions, insufficient/wrong currency, retry after ack, pending rejection, count/fragment overflow, serialized old/new defaults and prerequisite. It does not test actual persistent aggregate Commit, actual task integration, Unity UI, graphics, random statistics or R acceptance.

M found a development compile error: target CommonText.Get(int) does not accept args. Corrected to string.Format in recruit-result-followup.patch, together with actual hero profession icon projection. RESULT-FIELD-AUDIT lists all source-dependent result/reveal fields, including all three candidates Epic2/InitStar1/15chip threshold, original source trade pages and pixel asset references. No other new config fields are requested beyond the complete configuration-request.json.

R interfaces: MiniwowRecruitTransactionProbe.Observe(), RetryOperation(token), RetryAcknowledgement(token), CheckDetached(). Retry injections prove only boundary semantics; actual DrawClick, ResultCloseClick, CloseClick, HornClick must use MiniwowChapterProbe.ClickButton raycast route. Old empty pending token remains acknowledgeable. State4(initialized) yields127; state8 yields139 under stable numeric candidate order127/139/143. Runtime initial seed uses freshGuid inside first accepted detached candidate, not these fixture values.

Outstanding: M final table/Metadata/native resource/source integrity, full code/architecture check, compile+Console, M self-run if needed, R frozen candidate R01-R06 + affected UI/compatibility and saved-user protection. MW-063 not begun pending059/062 independent gate.
