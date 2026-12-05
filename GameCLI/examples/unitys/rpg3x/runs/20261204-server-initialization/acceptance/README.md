# Server initialization acceptance

Run from this directory: `dotnet run --project Acceptance.csproj`.

19 assertions pass against deployed WidgetGenerator, real RPC/SQL/native SQLite, product LocalServer/DataBaseService and exported configuration. Test-specific XEntity/Unity host stubs are inherited from prior acceptance; no real online server is used.

Checks constructor has no DB creation side effects; EnterHome never initializes missing hero; unauthenticated Home rejected; actual generated Host/Login/Home; server defaults equal HeroEntity skill/talent/equipment snapshots ignoring only random equipment GUIDs; account and hero persisted together; repeat Login retains GUIDs; reopened profile survives changed invalid initial configuration; invalid initial configuration rolls back account and hero; corrected config permits retry.

Configuration mutation is restricted to this standalone test process, via the fixture-owned dictionary. Product tables and player databases are not changed. Schema 1→2 upgrade and explicit legacy import are verified against a complete Hero graph including decimal modifiers, sockets, item skills and opaque extension data. SQL existing hero wins over even a broken legacy file. The schema-one fixture drops the account table and uses Python sqlite3 to change only its temporary database schema version; production migration remains actual DataBaseService. Existing earlier runtime and storage evidence remains historical. Unity acceptance is handled separately by the integrating agent.

