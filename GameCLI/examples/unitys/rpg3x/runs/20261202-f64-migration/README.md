# Unified Battle maths

Deleted Battle/Fix.cs and its Unity metadata. FightInput displacements and RenderCommand coordinates now use Oathx.Battle.Maths.f64 (Q32.32), matching Actor timers and properties. Render converts with f64.Float only when assigning Unity Vector3. The upstream Maths implementation is unchanged.

Movement addition uses checked raw Int64 addition before committing any actor positions. This preserves explicit overflow rejection from the previous movement path while expanding range and precision. The previous Q16.16 raw values are not binary-compatible with Q32.32; old saved raw movement data must not be interpreted without conversion. There is no persisted fight-frame loader in the current implementation.

The old runtime did not use Fix multiplication/division in movement. Other operations now follow existing f64 behavior; this change does not promise old Fix rounding or overflow semantics for arbitrary calculations.

Validation:

- Development drift check: current, 559 files.
- UnityCLI compile --wait completed after source deletion and migration; console.json records zero errors.
- results.json: 30 checks against actual Battle sources, including negative displacement, Q32.32 sub-Q16 precision, Float conversion, opposite displacement cancellation, and overflow without partial position commits.
- runtime-results.json: all four original runtime regression groups passed against Unity-built oathx.battle.dll, including stable replay and multi-runtime isolation. Run verify-runtime.ps1 with pwsh.exe.
- code-report.json: Battle/Render root files have zero errors and three existing null-boundary review findings. architecture-report.json: zero issues for this scoped source set. These are direct GameCLI CodeVerify engine reports, not a full-project clean pass; prior third-party Maths exclusions/limitations remain documented in the Actor structure evidence.
- layout.json: no inline control bodies in handwritten Battle root files. The touched Render constructor was also changed to multiline form.
- No remaining Fix type reference in client/Assets C# sources. Third-party Fixed32/Fixed64 and f32 remain supported library types, not references to the deleted custom Fix.

Executable earlier regression scripts were updated to the new API; historical JSON reports retain their original evidence. No gameplay/visual scene acceptance, commit or push was performed.
