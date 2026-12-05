# Local HTTP runtime acceptance

## Reproduce

From this directory, run `dotnet run --project ./HttpRuntimeTests.csproj -c Release --nologo` in PowerShell 7 with .NET 9. `results.txt` records 27 passing assertions. Build outputs are ignored.

## Actual source boundary

The project compiles the product XNetRpc, XLocalSession, XNetSession, XNetPacket, XNetInternalParser, parser interface, packet utilities and queues. It also compiles the actual XHttpSession; XHttp and network factories are explicit test substitutes that reject real network operations. No Unity Editor, SQLite, real server, generated protocol, certificate policy, or HTTP address is exercised or modified here. Business Host/Login integration is covered separately.

## Runtime contract

Bind `new XLocalSession(server)` to the Http route using the existing `XNetRpc.BindSession`. Public handlers marked RpcOfflineCallLocal have the form `void ReqHost(ReqHost request, Action<int, HostResponse> complete)`. XLocalSession.Post serializes and decodes only the request body using the configured original parser, then attaches the callback directly in memory. The server owns worker scheduling and must deliver its callback from the session owner's thread, normally via LocalServer.Update. Incorrect-thread delivery throws before consuming the callback; a later correct-thread delivery can still succeed.

The callback supplies the same `(code, data)` pair already exposed by XHttpSession after XHttpResponse decoding. There is no second HTTP envelope: failure codes and a null body are preserved. Existing remote transport failure behavior and security/address policies are unchanged.

CallHttpServer serializes and decodes `(code, data)` before delivery, dispatches to the original registered client receiver when present, and then invokes complete. Receiver and completion receive independent decoded bodies. If no receiver is registered, the completion still works. Request and response packets are recycled in finally blocks, including delivery exceptions. Binding replacement or Close rejects old callbacks; a callback already being delivered continues its current completion even if a receiver switches sessions.

## Coverage

The executable verifies deferred callback delivery, one-body serialization without delegates in payload or schema, nested request/response isolation, receiver and completion isolation, duplicate callbacks, Close, replacement during reception, rejected worker-thread callback and successful owner-thread retry, missing/closed/unsupported sessions, schema mismatch, missing handler, failure code with null body, request/response recycling, receiver/completion exceptions, callback-only usage, and unchanged local TCP packet dispatch. Local session closure is owner-controlled; no timeout or automatic retry policy is introduced.
