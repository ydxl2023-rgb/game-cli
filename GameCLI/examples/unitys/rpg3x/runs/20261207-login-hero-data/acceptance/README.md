# Independent login snapshot acceptance

Run from this directory: `dotnet run --project Acceptance.csproj`.

PASS ALL: generated Host/Login send calls, actual XLocalSession and XNetRpc deferred dispatch, SQLite account and hero graph, login full snapshot, repeated login, server restart, precise decimal attributes, sockets/skill grants/reward, 18 KB extension, client graph and nested-copy isolation, failed login without data.

Uses current product source files and generator, rather than duplicate DTO/storage implementations. Host.cs supplies configuration loading and minimal Entity/Unity host shims. TransportHost.cs rejects actual remote transports; this is local serialized RPC acceptance, not remote HTTP/TCP verification or Unity scene validation. Test creates its own temporary database and never touches the player save. SQL writes in the fixture enrich persisted data to exercise nondefault fields.

Current ItemEntity.GetConfiguration returns shared configuration under an explicit read-only calling convention, matching SkillEntity. This is not immutable at the CLR type level; callers must not edit its list fields. No mutation was found in the examined initialization chain.
