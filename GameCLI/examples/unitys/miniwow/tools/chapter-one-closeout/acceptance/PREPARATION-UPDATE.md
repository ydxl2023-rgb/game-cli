# Current protection and chapter handoff update

2026-12-02. Readonly preparation, no Unity/Registry/ADB operations performed by this reviewer.

## Correct native namespace

`ProjectSettings.asset` currently contains companyName `GameCLI` and productName `Miniwow`. The historical native guard's `DefaultCompany/Miniwow` path is stale. The current `protect.py` derives `Software\Unity\UnityEditor\GameCLI\Miniwow`; its verify operation reads only, and it has no restore command. Do not use historical d4b as the current baseline.

Reviewer independently read `client/Library/GameCLI/ChapterOneCloseout/active-protection.json` and both referred files. Archive/mirror bytes agree; computed archive SHA256 is `ebcf493b53daae801f8412944e06aa8e6b2eb882fa86150820f5398a1d22d965`, equal to the recorded value. Archive identity matches the current GameCLIProject.json IDs, and native records have the expected three names and REG_BINARY/REG_DWORD/REG_BINARY types. This verifies retained files and namespace selection, not live Registry equality; live verification still belongs to the protected execution round.

The prep runner now independently checks archive/mirror/SHA, exact expected project identity, company/product and current native path. Before any fixture, it compares the Unity typed backup against the decoded immutable native records. A failed cache/native prerequisite pauses and preserves the Editor; it does not invoke Restore or Stop. Restore after actual fixture still compares typed fingerprint before Stop and native bytes afterward. Only explicit pre-action authorization rejection is retried for mutations; readonly startup observations may retry while the domain becomes ready.

The source `protect.verify` currently validates SID/path/native values but does not yet compare the recorded project identity/company/product against current files. The supplied archive is correct; root was asked to add these future-change guards in its own implementation. Reviewer did not modify this delivery tool.

## Chapter boundary now implemented, awaiting independent verification

Root added source-table `NextChapterID`, with chapter1→2 and all others0. `TaskCollectionEntity.AdvanceCompletedChapter` checks every current task is Claimed, reads the explicit successor and uses existing `OpenChapter`. `TaskSystem.OnClaim` calls it only after a successful reward claim, cancels the guide on transition and saves through the existing mechanism.

The independent strong battle fixture already claims other chapter1 tasks, so after the manual60111 reward the expected state is now chapter2/tracked60212. The runner records that state; retained chapter1 receipts must still reject duplicate60111. Further acceptance must cover actual re-login at chapter2 with balance unchanged and all18 first-chapter receipts retained. This is chapter-boundary coverage only; none of the five chapter2 gameplay tasks is to be executed for MW-026.

The active immutable archive was also decoded from files only: chapterId1, exactly18 first-chapter task records, allstatus2, with60111progress1. Root subsequently added `AdvanceCompletedChapter` followed by `Save` in `TaskSystem.InstallTasks` after the initial-chapter branch, to migrate this already-claimed historical boundary without requiring another reward. This startup change was reread from the current file; it still needs actual independent loading and no-reward-delta evidence. It supersedes the earlier finding that only a new successful claim could advance.

No frozen handoff has occurred. Current markers, source table/export and implementation changes remain unaccepted until the actual candidate is frozen and independently exercised.

## Editor render prerequisite

Root established that Application.isFocused can remain true while the actual native Editor HWND is minimized and VideoPlayer stays paused. Runners must restore native visibility before every Play, including midchapter restarts. `run_battle.py` now provides restore_visible_editor, which calls formal UnityCLI screenshot --dst and preserves its raw return; both battle rounds and every chapter restart call it. The installed ScreenshotService's existing RestoreWindow/IsIconic/ShowWindow9 mechanism was read directly. No custom window manipulation is introduced. Renderer/delay experiments are historical and cannot replace this environmental prerequisite or final natural-video evidence.
