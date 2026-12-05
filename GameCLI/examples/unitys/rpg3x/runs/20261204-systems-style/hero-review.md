# Hero style review

Read AUTHOR-STYLE.md and current development rules. All eight Hero source files reviewed. Preserved existing working-tree edits and public contracts.

- HeroEntity: multiline summaries and initializer braces; removed redundant constructor RequireLevel(initialLevel), because Install → Validate already checks the same level before committing state. Kept atomic candidate validation, equipment compatibility and snapshot independence.
- UnitEntity: normalized summaries. Kept sparse property IDs, fixed decimal rounding, checked encoding and configuration errors.
- ItemEntity: normalized summaries and initializer braces. Kept typed fields, independent snapshots and exact decimal rolls.
- ItemSchema: normalized summaries and initializer braces. Kept strict legacy input parsing and unknown field preservation; these protect actual imported data rather than hypothetical callers.
- HeroStore: normalized summaries and initializer braces. Kept last-good backup handling and atomic writes (explicit legacy compatibility interface).
- SkillEntity / TalentEntity: normalized summaries; existing direct setters and bool change results retained. Configuration/rank checks implement domain validity.
- UnitProperty: normalized enum summaries; identifiers unchanged.

No framework or generated file changed. This scope is mainly consistent formatting with one proven duplicate validation removed; it is not a rewrite of persistence behavior. Parent performs integrated compile, CodeVerify and business checks.
