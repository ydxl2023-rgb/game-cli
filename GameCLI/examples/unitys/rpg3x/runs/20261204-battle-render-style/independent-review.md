# Independent code-style review

Scope: Fight/Battle, Fight/Render, Fight/World and Home world bridge source. Production files were read only by this reviewer.

Reviewed against development-rules/SKILL.md: property declaration layout, explicit accessor bodies, single-line control-flow prohibition, member and lifecycle order, boolean continuation layout, comment accuracy, and logical-block spacing.

Findings returned to implementation:
- Boolean continuation operators belong at the beginning of the continuation line. This has been corrected in the inspected Battle files.
- Inline explicit getter bodies and same-line property declarations were present; current inspected Fight files no longer contain these layouts.
- New world lifecycle overrides should precede ordinary public methods; current HomeWorld/HomeLogicWorld ordering now follows this requirement. Existing syntax checker recognition must not override the written rule.
- `this.RemoveBuffEffects(...)` is a required extension-method receiver, not parameter/member name disambiguation, and should remain.

Boundary requiring explicit record: immutable FightInput/RenderCommand use readonly structs and constructors. Converting these to mutable DTOs solely for the generic object-initializer rule would alter the approved frame immutability contract. Retaining this protocol shape is a deliberate contract-preservation choice, not a claim that these are ordinary mutable data objects.

This review does not certify arbitrary null checks or all semantic grouping automatically. Compilation and automated reports are produced separately by the integration agent. No new behavior change is requested by this audit.
