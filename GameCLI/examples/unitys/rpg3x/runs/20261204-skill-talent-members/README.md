# SkillEntity / TalentEntity JSON removal

Removed Newtonsoft imports and JObject serialization copies from both entities. Progression remains explicit configurationId/level members; Copy/Clone constructs independent progression directly. GetConfiguration/GetAttributes now return immutable generated table rows. All four row classes (Skill, SkillAttr, Talent, TalentAttr) were reviewed: only int/double/string values, private setters, no mutable collections. If those schemas later add mutable state, this read contract must be reviewed. No reflection or serialization clone was substituted.

Actual-source regression rerun: 37 Hero + 1178 typed child + 2113 Unit assertions = 3328 PASS. Unity compilation completed; console errors 0. Code errors 0 (six existing reviewed findings); architecture issues 0. No Play Mode rerun for this read-only configuration access change. Config expression strings and storage formats are unchanged; no new effect executor is claimed.
