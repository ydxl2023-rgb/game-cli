# Recruit reward acknowledgement request convention repair

The shared rule at `skills/oathx/development-rules/SKILL.md:242` requires all UI-originated business request declarations in the main UI file and names `Req<System><Action>` using a verb or verb-object action. Actual Recruit main-file examples include ReqRecruitContinue and ReqRecruitClose. No applicable approved exception was found for the new reward event. Historical Call request names/locations are outside this repair.

`../recruit-reward-request.patch` supersedes the earlier declaration-location-only `ui-request-location.patch`. Apply this combined patch to the recorded current formal baseline; do not apply both patches. If M has already applied the old location-only patch, transplant only the new-name replacements into the already moved declaration. The isolated candidate files are review aids, not whole-file replacements.

The combined patch touches exactly three formal source files:

- UIRecruit.cs: declares `ReqRecruitCloseHeroReward` in the main UI source after ReqRecruitMovieFinished.
- UIHeroReward.cs: removes the old side-file declaration and changes Acknowledge's fresh Send request type to the new name.
- RecruitSystem.cs: changes the Subscribe generic and existing OnHeroRewardClose parameter type to the same new name. The callback name and every statement in its body remain unchanged.

Payload properties taskId/itemId, their types, comments, global namespace, UIRequestEvent inheritance and Send source widget remain identical. The same subscriber routes to the same HomeVillage.AcknowledgeHeroReward, next-item projection, CloseWidget and presentation notification. The request object/type is not persisted; pendingRewards and task receipt schemas are unchanged. No compatibility wrapper or alias of the rejected name is retained. Thus this corrects source convention without introducing a new runtime/business mechanism.

`manifest.json` records each current formal base SHA, isolated candidate SHA and patch SHA. The generation script asserts exact equivalence by reversing only the type-name replacement and declaration relocation: every original file is recovered byte-for-byte as normalized text, and the old/new reference counts both equal4 (declaration, Send, Subscribe, callback parameter). The rest of the three sources is unchanged. Current Roslyn and local architecture checks return0 issues; current311-source offline compile returns0 errors. This is not M's formal Unity compile or R's dynamic acknowledgement result.

External current-reference inventory:

- Formal Scripts/Editor: only the four source references listed above; no Editor probe reference.
- Executable `.cs/.py/.js/.ps1` under product tools outside B's isolated historical/candidate materials: no old-name reference found.
- Executable/JSON materials under current Library/GameCLI scanned for the old name: no saved reference found by this scan. Session-only code cannot be proven absent by a filesystem search.
- R explicitly confirmed its acceptance code only uses native CloseClick/TaskClick plus HeroActivationReviewObserver page/aggregate reads, with no old-name reference, reflection, or filtering. R's historical evidence remains unchanged.
- B's original frozen candidates, preparation scripts and raw historical inputs/outputs contain the old name and are retained as evidence. They must not be re-applied over the repaired candidate; this is not a reason to alter historical evidence hashes.

M should compile the formal combined candidate and let R assess reuse using the exact payload/target-handler equivalence plus one final native page close/actual acknowledgement route on that candidate. Existing original transaction, repeat, recovery and ledger results remain valid unless a further material change affects them. The simultaneous skill-anchor resource fix has its own narrow visual/restart check; neither correction requires mechanically replaying the entire chapter chain.

B did not edit formal source/asset/config, run Unity, control a window, change Metadata or touch a user save. The native source generation, framework Send/Subscribe and unload/close paths remain the ones previously inspected and recorded in MECHANISMS.md. No new lifecycle state, loader, timeout, cancellation generation, economic rule or persistence wrapper was added.
