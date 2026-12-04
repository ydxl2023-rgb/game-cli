# Typed item member acceptance — 2026-12-04

Run `dotnet run --project Acceptance.csproj` from this directory.

Result: 37 existing Hero regressions + 2113 existing UnitEntity assertions + 1178 item/skill/talent assertions = **3328 PASS**. Actual production Hero, Unit, Item, Skill, Talent, ItemSchema, generated configuration and XNumerical source are compiled. XEntity lifecycle and Unity Debug are host stubs. No Unity runtime validation is claimed here.

New coverage: actual typed dictionary ownership; no ItemEntity JToken/JObject fields; typed DTO/collection input and output isolation; scalar changes; ADD/MUL/SET mapping; decimal attributes; sockets and resource copies; skillAttrs/backAttrs persistence; unknown top-level fields retained; extension-name collision rejection; malformed nested typed fields rejection; legacy empty Lua table normalization; illegal operation and fractional ID rejection; atomic Hero failures; base XNumerical Clone dispatch; skill/talent rank mapping and query isolation.

The prior test used arbitrary objects/tuple arrays in recognized skillAttrs/backAttrs fields. Those fixtures were not valid legacy schemas. This acceptance deliberately corrects them using XItemFactory.lua ParseEntryEffectFunc.Attr/Skill and GenerateSlotAttrs structures: named attrId/type/value entries, effectType/entryId/skillId records, and type/value sockets. AttrOp strings ADD/MUL/SET come from define.lua. Unknown test data remains under the top-level custom extension instead.

Existing 37 and 2113 regression bodies are unchanged. This does not validate applying equipment or talent effects to combat.
