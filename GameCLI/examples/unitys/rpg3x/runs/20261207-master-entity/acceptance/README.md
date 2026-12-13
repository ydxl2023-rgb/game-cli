# Master initialization independent acceptance

Run `dotnet run --project Acceptance.csproj` here. Actual generated Rpc Host/Login, XLocalSession deferred serialization/dispatch, product DataBaseService/SQLite and MasterEntity/HeroEntity are compiled from source. Entity lifetime and Unity host APIs use small host shims; actual remote network factories reject calls. This is local RPC/database verification, not Unity or remote transport testing.

PASS: current configured roster (5), one initial unlock, complete equipment/skills/talents, stable repeats and restart, resources above JavaScript exact integer range, chapter fields, detached DTO graph. A synthetic SQL fixture expands to 40 distinct hero IDs using the same legal template with unique equipment GUIDs; all 40 arrive and initialize independently. This is capacity verification, not a change to product defaults or free unlocks.

legacy-v2.json records a real v2 fixture with high-precision modifier, socket, skill, reward and 18 KB extension. legacy-v2.db is ignored binary fixture. Upgrade checks original identity/GUIDs, exact child values, selection, locks, foreign keys, reopen without reinitialization, and rollback to version 2 on initializer failure. No user save is modified.
For a fresh checkout run python prepare_fixture.py before dotnet run; the SQL fixture is versioned and restores the ignored test database.
