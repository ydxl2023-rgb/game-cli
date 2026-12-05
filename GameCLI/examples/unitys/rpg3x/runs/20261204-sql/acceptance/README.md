# SQLite independent acceptance

36 assertions passed against actual Runtime sources and bundled sqlite3.dll (dotnet net9 host). Run `dotnet run --project Acceptance.csproj` here. Real temporary file database, no mocked SQL backend.

Coverage: parameterized CRUD, SQL injection literal, Unicode/embedded NUL text, signed 64-bit and REAL precision, null/empty blob distinction and detached blobs, malformed/unsupported parameters, multiple statement rejection without side effects, read-only Query, transaction/version control bypass prevention, rollback, migration and DDL/version atomicity, FK enforcement, serialized cross-thread transaction/read, disk reopening, disposal and file release.

Independent review found SQLite engine-triggered rollback could permit later autocommit writes when a callback swallowed the original error. Implementation was corrected by parent; added engine rollback/no-autocommit regression now passes. Callback disposal rejection also tested. Reviewed native buffer lifetime: SQL tail read before freeing buffer; transient parameter binding; result copies before next step/finalize. Unity/importer/Player validation belongs to parent, not this host test.

