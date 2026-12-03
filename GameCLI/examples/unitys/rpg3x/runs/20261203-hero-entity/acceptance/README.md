# Independent HeroEntity acceptance

Run `dotnet run --project Acceptance.csproj` from this directory. net9.0 and Newtonsoft.Json 13.0.3 compile the actual HeroEntity/HeroStore and generated Config sources. Tables load from deployed Assets/Data/Jsons/Excels bytes. XEntity is a minimal constructor/dirty stub: this does not constitute Unity lifecycle acceptance.

37 assertions passed (results.txt): all five real playable characters initialize; snapshots/equipment are isolated; invalid identity, progression and equipment changes are atomic; experience crosses exact/multiple thresholds, rejects negatives/overflow and respects maximum level; disk save/load, backup recovery and corrupt-primary repair preserve last-good data; missing/null/future schema is rejected.

Initially found nonempty Talents arrays prevented heroes 10003–10005 constructing. Reported to implementation owner; fixed there to map Lua 1-based slots, then rerun successfully. No production source modified by reviewer.


Additional checks: valid skill/talent ranks and unchanged false returns; SetLevel preserves skills/equipment; invalid level is atomic; fractional and string equipment integer fields are rejected.
