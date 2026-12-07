
## 2026-12-07 Render migration — self-tested

Moved IRenderWorld, ActorShape and XFightRenderer from Systems/Fight/Render to Assets/Scripts/World using AssetDatabase with GUID checks. Deleted the independent oathx.battle.render asmdef and old folder; retained namespaces and APIs. Existing Home/PlayWorld integration stays under Systems/World. Battle frame contracts remain in the independent pure logic assembly. No gameplay changes or new wrappers.

Verified: actual renderer assembly is Assembly-CSharp; Unity Login/Home entry, joystick motion and animation, return, loading cancellation, injected failure recovery and reentry PASS ALL. Console has zero errors. CodeVerify code and architecture checks have zero errors. Source drift check current (559 files). Temporary Editor migration/test helpers archived and removed. Historical runs retain their original paths as evidence of earlier revisions.

Evidence: runs/20261207-render-migration.
