# LocalServer simplification acceptance

Run from this directory: `dotnet run --project Acceptance.csproj`.

63 assertions pass using the deployed WidgetGenerator analyzer, product Protocols/LocalServer/DataBaseService, real RPC serialization/queues, and native SQLite. No real remote server is contacted.

The harness uses generated Rpc methods and tagged HTTP receivers. Every Host/Login request checks that response delivery waits for XNetRpc.Update. Coverage retains authorization, ticket expiry/replay, token rotation, persistent identity, schema migration, complete Hero data, relational tables, precision, rollback, legacy import, response isolation, correlation, shutdown discard, custom protocol hashes, and recorded remote transport packet forwarding.

The old worker/nonblocking lock assertions were removed because database work is intentionally synchronous now. 100 outstanding requests verify deferred reply delivery, not parallel SQL throughput. Application shutdown closes LocalServer/DataBaseService and clears RPC without pumping queued replies.

The schema-one fixture first creates a persisted Hero graph using DataBaseService, drops the account table, and uses Python sqlite3 on that isolated temporary file to set user_version=1. This bypass is only fixture preparation; the production SQL authorizer correctly forbids direct schema-version writes. Subsequent migration runs through actual DataBaseService.

Evidence: results.txt. Prior test runs are historical and unchanged. Unity UI acceptance is performed separately by the integrating agent.
