# SQLite standalone acceptance

Run `dotnet run --project Acceptance.csproj` from this directory with .NET 10 SDK on Windows x64. No NuGet dependencies. Compiles actual ../Runtime sources and loads bundled official SQLite Windows x64 DLL.

Tests use a unique GUID-named database under the OS temporary directory and delete it plus SQLite sidecars in finally. They never access game saves or user databases. Covers parameterized SQL, metadata, Unicode/NUL/blob values, transaction isolation and rollback, engine-triggered rollback, migrations, FK and disposal. This is a host test, not Unity Player certification.
